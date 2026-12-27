using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using RadioWebControl.Core.Services.Profiles;
using RadioWebControl.Core.Services.TxSafety;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Asks what to copy from another radio, the first time a named profile
    /// starts (core NewRadioSetup). It has a web server of its own, on this PC
    /// only, and is finished with before the app is built.
    /// </summary>
    public static class NewRadioPage
    {
        /// <summary>The page is waiting for the app and will move to it, so no second one is opened.</summary>
        public static bool BrowserIsWaiting { get; private set; }

        /// <summary>
        /// False when this copy must exit: the page was closed, or another copy was chosen.
        /// Not async: the rest of start-up has to stay on the main thread.
        /// </summary>
        public static bool Ask(OneCopy oneCopy)
        {
            if (HostRuntime.IsContainer || (OperatingSystem.IsLinux() && !HasScreen())) return true;
            var setup = NewRadioSetup.IfNeeded(AppFolder.AppName, NewRadioMap.Map);
            if (setup is null) return true;
            try { return Task.Run(() => RunAsync(setup, oneCopy)).GetAwaiter().GetResult(); }
            catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException)
            {
                Console.Error.WriteLine($"The page for a new radio could not be shown: {ex.Message}");
                return true;
            }
        }

        private static bool HasScreen() =>
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));

        private static async Task<bool> RunAsync(NewRadioSetup setup, OneCopy oneCopy)
        {
            var clock = Stopwatch.StartNew();
            // Empty: no settings file or environment variable may add an address to listen on.
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            builder.WebHost.UseKestrelCore().ConfigureKestrel(o =>
            {
                o.Listen(IPAddress.Loopback, 0);
                o.Limits.MaxRequestBodySize = 16 * 1024;
            });
            builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(2));
            await using var app = builder.Build();
            string host = "";
            app.Run(ctx => AnswerAsync(ctx, setup, host, clock, app.Lifetime.ApplicationStopping));
            await app.StartAsync();

            var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            host = new Uri(url).Authority;
            oneCopy.SetUrl(url);
            Console.WriteLine($"Choose what to copy for the new radio at {url}");
            if (Environment.GetEnvironmentVariable("YWC_NO_BROWSER") != "1" && !OpenBrowser(url)) return true;

            while (true)
            {
                await Task.Delay(250);
                if (oneCopy.CloseAsked().Asked) return false;
                var next = setup.Next(clock.Elapsed);
                if (next == NewRadioNext.Wait) continue;
                BrowserIsWaiting = next == NewRadioNext.Start && setup.Chosen;
                await app.StopAsync();
                return next == NewRadioNext.Start;
            }
        }

        private static async Task AnswerAsync(HttpContext ctx, NewRadioSetup setup, string host, Stopwatch clock, CancellationToken stopping)
        {
            // A web page elsewhere can point a name of its own at this PC; only the real address is answered.
            if (host.Length == 0 || ctx.Request.Host.Value != host)
            {
                ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            ctx.Response.Headers.CacheControl = "no-store";
            ctx.Response.Headers.XFrameOptions = "DENY";

            if (ctx.Request.Method == "GET" && ctx.Request.Path == "/open")
            {
                using var open = setup.PageOpened(clock.Elapsed);
                using var end = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted, stopping);
                try
                {
                    await ctx.Response.StartAsync(end.Token);
                    await ctx.Response.Body.FlushAsync(end.Token);
                    await Task.Delay(Timeout.Infinite, end.Token);
                }
                catch (OperationCanceledException) { }
                return;
            }

            using var reader = new StreamReader(ctx.Request.Body);
            var body = ctx.Request.Method == "POST" ? await reader.ReadToEndAsync(ctx.RequestAborted) : "";
            var reply = setup.Answer(ctx.Request.Method, ctx.Request.Path.Value ?? "", ctx.Request.Headers["X-Token"], body);
            ctx.Response.StatusCode = reply.Status;
            ctx.Response.ContentType = reply.ContentType;
            await ctx.Response.WriteAsync(reply.Body, ctx.RequestAborted);
        }

        private static bool OpenBrowser(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                return true;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
            {
                return false;
            }
        }
    }
}
