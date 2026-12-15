using System.Net;
using RadioWebControl.Core.Services.WebAccess;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The ASP.NET side of the optional web page password (#552). The rules are
    /// in core (<see cref="WebAccessGate"/>); this gathers the request facts,
    /// turns the gate's answer into a redirect or a 401, and maps the sign-in
    /// page and the Settings API.
    /// </summary>
    public static class WebAccessEndpoints
    {
        public const string CookieName = "ywc_access";
        public const string AppName = "Yaesu Web Control";

        /// <summary>
        /// Headers a reverse proxy or tunnel adds. A connection from loopback that
        /// carries any of them is a visitor from elsewhere relayed by something on
        /// this PC (cloudflared, Tailscale Funnel, nginx), not this PC's own browser.
        /// </summary>
        private static readonly string[] ProxyHeaders =
        {
            "X-Forwarded-For", "X-Forwarded-Host", "X-Forwarded-Proto", "Forwarded", "X-Real-IP",
            "CF-Connecting-IP", "True-Client-IP", "Tailscale-User-Login",
        };

        public static string DefaultStorePath() => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", WebAccessStore.FileName);

        /// <summary>
        /// The facts the gate needs. Call it BEFORE UseForwardedHeaders, which
        /// rewrites the remote address from a header.
        /// </summary>
        public static WebAccessRequest Facts(HttpContext ctx)
        {
            var req = ctx.Request;
            var remote = ctx.Connection.RemoteIpAddress;
            bool loopback = remote is not null && IPAddress.IsLoopback(remote);
            bool proxied = ProxyHeaders.Any(h => req.Headers.ContainsKey(h));

            string? key = null;
            var auth = req.Headers.Authorization.ToString();
            if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                key = auth[7..].Trim();
            else if (req.Headers.TryGetValue("X-Api-Key", out var k))
                key = k.ToString().Trim();

            bool isWs = ctx.WebSockets.IsWebSocketRequest
                || string.Equals(req.Headers.Upgrade.ToString(), "websocket", StringComparison.OrdinalIgnoreCase);
            bool wantsPage = HttpMethods.IsGet(req.Method) && !isWs
                && !req.Path.StartsWithSegments("/api")
                && req.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

            return new WebAccessRequest(
                req.Path.Value ?? "/",
                FromThisPc: loopback && !proxied,
                Cookie: req.Cookies[CookieName],
                ApiKey: key,
                InternalKey: req.Headers[WebAccessGate.InternalKeyHeader].ToString(),
                WantsPage: wantsPage);
        }

        /// <summary>The gate itself: first after the Host check, ahead of static files and forwarded headers.</summary>
        public static void UseWebAccessGate(this WebApplication app)
        {
            var gate = app.Services.GetRequiredService<WebAccessGate>();
            app.Use(async (ctx, next) =>
            {
                var facts = Facts(ctx);
                ctx.Items[typeof(WebAccessRequest)] = facts;
                switch (gate.Check(facts, DateTimeOffset.UtcNow))
                {
                    case WebAccessDecision.Allow:
                        await next();
                        return;
                    case WebAccessDecision.SignIn:
                        var back = ctx.Request.Path + ctx.Request.QueryString;
                        ctx.Response.Redirect(WebAccessGate.SignInPath + "?return=" + Uri.EscapeDataString(back));
                        return;
                    default:
                        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        ctx.Response.ContentType = "text/plain; charset=utf-8";
                        ctx.Response.Headers.CacheControl = "no-store";
                        await ctx.Response.WriteAsync("Sign in to Yaesu Web Control first (it has a password).");
                        return;
                }
            });
        }

        public static void MapWebAccessEndpoints(this WebApplication app)
        {
            app.MapGet(WebAccessGate.SignInPath, (HttpContext ctx, WebAccessGate gate, string? @return, string? e, int? wait) =>
            {
                if (!gate.Store.IsEnabled)
                    return Results.Redirect(WebAccessGate.SafeReturnPath(@return));
                var message = e switch
                {
                    "wrong" => LoginPage.Message.WrongPassword,
                    "wait" => LoginPage.Message.TooManyTries,
                    "out" => LoginPage.Message.SignedOut,
                    _ => LoginPage.Message.None,
                };
                ctx.Response.Headers.CacheControl = "no-store";
                return Results.Content(LoginPage.Render(AppName, @return, message, wait ?? 0), "text/html; charset=utf-8");
            });

            app.MapPost(WebAccessGate.SignInPostPath, async (HttpContext ctx, WebAccessGate gate) =>
            {
                var form = await ctx.Request.ReadFormAsync();
                var ret = WebAccessGate.SafeReturnPath(form["return"].ToString());
                var client = ctx.Connection.RemoteIpAddress?.ToString() ?? "?";
                var r = gate.SignIn(client, form["password"].ToString(), form["remember"] == "1", DateTimeOffset.UtcNow);
                switch (r.Outcome)
                {
                    case SignInOutcome.Ok:
                        ctx.Response.Cookies.Append(CookieName, r.Cookie!, new CookieOptions
                        {
                            HttpOnly = true,
                            SameSite = SameSiteMode.Lax,
                            Secure = ctx.Request.IsHttps,
                            Path = "/",
                            MaxAge = r.CookieLifetime,
                            IsEssential = true,
                        });
                        Serilog.Log.Information("Web page sign-in from {Client}", client);
                        return Results.Redirect(ret);
                    case SignInOutcome.NotEnabled:
                        return Results.Redirect(ret);
                    case SignInOutcome.TooManyTries:
                        Serilog.Log.Warning("Web page sign-in refused from {Client}: too many wrong passwords", client);
                        return Results.Redirect($"{WebAccessGate.SignInPath}?e=wait&wait={(int)Math.Ceiling(r.RetryAfter.TotalSeconds)}&return={Uri.EscapeDataString(ret)}");
                    default:
                        Serilog.Log.Warning("Web page sign-in from {Client}: wrong password", client);
                        return Results.Redirect($"{WebAccessGate.SignInPath}?e=wrong&return={Uri.EscapeDataString(ret)}");
                }
            });

            app.MapPost(WebAccessGate.SignOutPath, (HttpContext ctx) =>
            {
                ctx.Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
                return Results.Redirect(WebAccessGate.SignInPath + "?e=out");
            });

            // Settings API. Already behind the gate: with a password set, only a
            // signed-in browser (or this PC) gets here.
            app.MapGet("/api/access/status", (HttpContext ctx, WebAccessGate gate) =>
            {
                var s = gate.Store.State();
                var facts = ctx.Items[typeof(WebAccessRequest)] is WebAccessRequest f ? f : default;
                return Results.Json(new
                {
                    passwordSet = s.PasswordSet,
                    apiKeySet = s.ApiKeySet,
                    apiKeyHint = s.ApiKeyHint,
                    thisPcNeedsPassword = s.ThisPcNeedsPassword,
                    fromThisPc = facts.FromThisPc,
                });
            });

            app.MapPost("/api/access/password", (WebAccessGate gate, PasswordBody body) =>
            {
                var p = body?.Password ?? "";
                if (p.Length < 8) return Results.BadRequest(new { error = "The password needs at least 8 characters." });
                if (p.Length > 200) return Results.BadRequest(new { error = "That password is too long." });
                gate.Store.SetPassword(p);
                Serilog.Log.Information("Web page password set");
                return Results.Json(new { ok = true });
            });

            app.MapDelete("/api/access/password", (WebAccessGate gate) =>
            {
                gate.Store.ClearPassword();
                Serilog.Log.Information("Web page password turned off");
                return Results.Json(new { ok = true });
            });

            app.MapPost("/api/access/this-pc", (WebAccessGate gate, ThisPcBody body) =>
            {
                if (!gate.Store.IsEnabled) return Results.BadRequest(new { error = "Set a password first." });
                gate.Store.SetThisPcNeedsPassword(body?.NeedsPassword == true);
                return Results.Json(new { ok = true });
            });

            app.MapPost("/api/access/key", (WebAccessGate gate) =>
            {
                if (!gate.Store.IsEnabled) return Results.BadRequest(new { error = "Set a password first." });
                return Results.Json(new { key = gate.Store.CreateApiKey() });
            });

            app.MapDelete("/api/access/key", (WebAccessGate gate) =>
            {
                gate.Store.ClearApiKey();
                return Results.Json(new { ok = true });
            });
        }

        public sealed record PasswordBody(string? Password);
        public sealed record ThisPcBody(bool NeedsPassword);
    }
}
