using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

public class SpectrumStreamServiceTests
{
    [Fact]
    public void Publish_WithNoSubscribers_IsNoOp()
    {
        var svc = new SpectrumStreamService();
        Assert.False(svc.HasSubscribers("A"));
        Assert.False(svc.HasSubscribers("B"));
        byte[] dummy = new byte[16];
        svc.Publish("A", 69_450_000L, 2_000_000L, rfOrdered: false, dummy);
    }

    private sealed class Server : IAsyncDisposable
    {
        public readonly WebApplication App;
        public readonly Uri Url;

        private Server(WebApplication app, Uri url) { App = app; Url = url; }

        public static async Task<Server> Start(SpectrumStreamService stream, bool trustLoopbackProxy = true)
        {
            var b = WebApplication.CreateSlimBuilder();
            b.WebHost.UseUrls("http://127.0.0.1:0");
            var app = b.Build();
            var fh = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto,
            };
            if (!trustLoopbackProxy)
            {
                // Trust only an unrelated proxy IP so loopback (127.0.0.1) is treated as an untrusted client.
                fh.KnownProxies.Clear();
                fh.KnownIPNetworks.Clear();
                fh.KnownProxies.Add(System.Net.IPAddress.Parse("10.255.255.1"));
            }
            app.UseWebSockets();
            app.Map("/ws/spectrum", branch =>
            {
                branch.UseForwardedHeaders(fh);
                branch.Run(c => stream.HandleWebSocketAsync(c));
            });
            app.MapGet("/other", (HttpContext c) => $"{c.Request.Scheme}://{c.Request.Host}");
            await app.StartAsync();
            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            return new Server(app, new Uri(addr.Replace("http", "ws") + "/ws/spectrum"));
        }

        public ValueTask DisposeAsync() => App.DisposeAsync();
    }

    private static async Task<(SpectrumStreamService Svc, Server Srv)> Start(bool trustLoopbackProxy = true)
    {
        var svc = new SpectrumStreamService { SendTimeout = TimeSpan.FromMilliseconds(500) };
        return (svc, await Server.Start(svc, trustLoopbackProxy));
    }

    private static async Task<ClientWebSocket> Connect(
        Uri url, string subscribe, string? origin = null,
        string? forwardedHost = null, string? forwardedProto = null)
    {
        var ws = new ClientWebSocket();
        ws.Options.Proxy = null;
        if (origin != null) ws.Options.SetRequestHeader("Origin", origin);
        if (forwardedHost != null) ws.Options.SetRequestHeader("X-Forwarded-Host", forwardedHost);
        if (forwardedProto != null) ws.Options.SetRequestHeader("X-Forwarded-Proto", forwardedProto);
        await ws.ConnectAsync(url, CancellationToken.None);
        await ws.SendAsync(Encoding.UTF8.GetBytes(subscribe), WebSocketMessageType.Text, true, CancellationToken.None);
        return ws;
    }

    private static async Task<byte[]> Receive(ClientWebSocket ws, int timeoutMs = 5000)
    {
        using var cts = new CancellationTokenSource(timeoutMs);
        var buf = new byte[1 << 16];
        var all = new MemoryStream();
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(buf, cts.Token);
            all.Write(buf, 0, r.Count);
        } while (!r.EndOfMessage);
        return all.ToArray();
    }

    private static async Task WaitFor(Func<bool> done, int ms = 5000)
    {
        for (int t = 0; t < ms && !done(); t += 20) await Task.Delay(20);
        Assert.True(done());
    }

    [Fact]
    public async Task A_client_receives_only_the_streams_it_asked_for_and_follows_a_change()
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        using var ws = await Connect(srv.Url, "B");
        await WaitFor(() => svc.HasSubscribers("B"));
        Assert.False(svc.HasSubscribers("A"));

        svc.Publish("A", 1, 2, false, new byte[] { 1, 0 });
        svc.Publish("B", 3, 4, true, new byte[] { 7, 0, 8, 0 });
        var f = await Receive(ws);
        Assert.Equal((byte)'B', f[0]);
        Assert.Equal(1, f[1]);
        Assert.Equal(new byte[] { 7, 0, 8, 0 }, f[SpectrumStreamService.HeaderBytes..]);

        await ws.SendAsync(Encoding.UTF8.GetBytes("AB"), WebSocketMessageType.Text, true, CancellationToken.None);
        await WaitFor(() => svc.HasSubscribers("A"));
        svc.Publish("A", 1, 2, false, new byte[] { 5, 0 });
        Assert.Equal((byte)'A', (await Receive(ws))[0]);

        await ws.SendAsync(Encoding.UTF8.GetBytes(""), WebSocketMessageType.Text, true, CancellationToken.None);
        await WaitFor(() => !svc.HasSubscribers("A") && !svc.HasSubscribers("B"));
    }

    [Fact]
    public async Task Two_clients_each_get_their_own_streams()
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        using var a = await Connect(srv.Url, "A");
        using var b = await Connect(srv.Url, "B");
        using var both = await Connect(srv.Url, "AB");
        await WaitFor(() => svc.ClientCount == 3);
        await Task.Delay(200);
        svc.Publish("A", 1, 2, false, new byte[] { 1, 0 });
        svc.Publish("B", 1, 2, false, new byte[] { 2, 0 });
        Assert.Equal((byte)'A', (await Receive(a))[0]);
        Assert.Equal((byte)'B', (await Receive(b))[0]);
        var got = new[] { (await Receive(both))[0], (await Receive(both))[0] }.Order().ToArray();
        Assert.Equal(new[] { (byte)'A', (byte)'B' }, got);
    }

    [Fact]
    public async Task A_client_that_never_reads_is_dropped_and_does_not_hold_back_another_or_the_publisher()
    {
        var (svc, srv) = await Start();
        // Long enough that a pause on a busy build machine doesn't drop the client that does read.
        svc.SendTimeout = TimeSpan.FromSeconds(2);
        await using var _ = srv;
        using var stuck = await Connect(srv.Url, "A");
        using var fast = await Connect(srv.Url, "A");
        await WaitFor(() => svc.ClientCount == 2);
        await Task.Delay(200);

        // One source buffer, rewritten for every frame: what a client gets must still be whole.
        var src = new byte[1 << 20];
        int whole = 0, mixed = 0;
        var reader = Task.Run(async () =>
        {
            while (true)
            {
                var f = await Receive(fast, 20000);
                var body = f.AsSpan(SpectrumStreamService.HeaderBytes);
                if (body.Length != src.Length || body.IndexOfAnyExcept(body[0]) >= 0) mixed++; else whole++;
                if (body[0] == 199) break;
            }
        });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int sent = 0;
        async Task Send(int value)
        {
            Array.Fill(src, (byte)value);
            svc.Publish("A", 1, 2, false, src);
            sent++;
            await Task.Delay(5);
        }
        while (sent < 200) await Send(sent % 199);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"publishing took {sw.Elapsed}");

        // Linux can hold tens of MB unread for a client, so keep sending until the stuck one shows.
        while (svc.ClientCount == 2 && sw.Elapsed < TimeSpan.FromSeconds(20)) await Send(sent % 199);
        Assert.True(svc.ClientCount == 1, $"{svc.ClientCount} clients left after {sent} frames and {sw.Elapsed}");
        await Send(199);   // tells the reader to stop
        await reader;
        Assert.Equal(0, mixed);
        Assert.True(whole >= 1);
    }

    [Fact]
    public async Task A_closed_or_aborted_client_leaves_nothing_behind()
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        var polite = await Connect(srv.Url, "A");
        var rude = await Connect(srv.Url, "AB");
        await WaitFor(() => svc.ClientCount == 2);
        await polite.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
        rude.Abort();
        await WaitFor(() => svc.ClientCount == 0);
        Assert.False(svc.HasSubscribers("A"));
        svc.Publish("A", 1, 2, false, new byte[2]);
    }

    [Fact]
    public async Task Clients_beyond_the_cap_are_refused_and_a_freed_place_is_reusable()
    {
        var (svc, srv) = await Start();
        svc.MaxClients = 2;
        await using var _ = srv;
        var a = await Connect(srv.Url, "A");
        using var b = await Connect(srv.Url, "A");
        await WaitFor(() => svc.ClientCount == 2);

        await Assert.ThrowsAsync<WebSocketException>(() => Connect(srv.Url, "A"));
        Assert.Equal(2, svc.ClientCount);

        a.Abort();
        await WaitFor(() => svc.ClientCount == 1);
        using var c = await Connect(srv.Url, "A");
        await WaitFor(() => svc.ClientCount == 2);
    }

    [Theory]
    [InlineData("http://evil.example", false)]
    [InlineData("null", false)]
    [InlineData("http://127.0.0.1", false)]   // port missing: not this origin
    [InlineData(null, true)]
    public async Task A_page_from_another_origin_is_refused(string? origin, bool allowed)
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        if (allowed)
        {
            using var ok = await Connect(srv.Url, "A", origin);
            return;
        }
        await Assert.ThrowsAsync<WebSocketException>(() => Connect(srv.Url, "A", origin));
        Assert.Equal(0, svc.ClientCount);
    }

    [Theory]
    [InlineData("same-origin", "https://radio.example.com", true)]   // proxy on another host hid the scheme
    [InlineData("cross-site", "http://localhost:8080", false)]
    [InlineData("same-site", "http://localhost:8080", false)]
    [InlineData("", "https://radio.example.com", false)]            // no Sec-Fetch-Site: Origin is compared
    [InlineData("", "http://localhost:8080", true)]
    public void SameOrigin_prefers_Sec_Fetch_Site(string sfs, string origin, bool expected)
    {
        var ctx = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        ctx.Request.Scheme = "http";
        ctx.Request.Host = new Microsoft.AspNetCore.Http.HostString("localhost:8080");
        ctx.Request.Headers.Origin = origin;
        if (sfs.Length > 0) ctx.Request.Headers["Sec-Fetch-Site"] = sfs;
        Assert.Equal(expected, SpectrumStreamService.SameOrigin(ctx.Request));
    }

    [Fact]
    public async Task A_page_on_the_same_origin_is_served()
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        using var ok = await Connect(srv.Url, "A", $"http://{srv.Url.Authority}");
        await WaitFor(() => svc.HasSubscribers("A"));
    }

    [Theory]
    [InlineData("https://radio.example.com", "radio.example.com", "https")]
    [InlineData("https://radio.example.com:8443", "radio.example.com:8443", "https")]
    [InlineData("http://radio.local:8088", "radio.local:8088", "http")]
    public async Task Trusted_reverse_proxy_forwarded_headers_are_served(string origin, string fwdHost, string fwdProto)
    {
        var (svc, srv) = await Start(trustLoopbackProxy: true);
        await using var _ = srv;
        using var ok = await Connect(srv.Url, "A", origin, fwdHost, fwdProto);
        await WaitFor(() => svc.HasSubscribers("A"));
    }

    [Fact]
    public async Task Trusted_reverse_proxy_still_refuses_mismatched_origin()
    {
        var (svc, srv) = await Start(trustLoopbackProxy: true);
        await using var _ = srv;
        await Assert.ThrowsAsync<WebSocketException>(() =>
            Connect(srv.Url, "A", "https://evil.example", "radio.example.com", "https"));
        Assert.Equal(0, svc.ClientCount);
    }

    [Fact]
    public async Task Untrusted_client_spoofing_forwarded_headers_is_refused()
    {
        var (svc, srv) = await Start(trustLoopbackProxy: false);
        await using var _ = srv;
        await Assert.ThrowsAsync<WebSocketException>(() =>
            Connect(srv.Url, "A", "https://evil.example", "evil.example", "https"));
        Assert.Equal(0, svc.ClientCount);
    }

    [Fact]
    public async Task Scheme_mismatch_without_forwarded_proto_is_refused()
    {
        var (svc, srv) = await Start();
        await using var _ = srv;
        await Assert.ThrowsAsync<WebSocketException>(() =>
            Connect(srv.Url, "A", $"https://{srv.Url.Authority}"));
        Assert.Equal(0, svc.ClientCount);
    }

    [Fact]
    public async Task ForwardedHeaders_ScopedToSpectrumWebSocket_DoesNotMutateOtherRoutes()
    {
        var (_, srv) = await Start(trustLoopbackProxy: true);
        await using var _ = srv;
        var httpUrl = srv.Url.ToString().Replace("ws://", "http://").Replace("/ws/spectrum", "/other");
        using var handler = new HttpClientHandler { UseProxy = false };
        using var client = new HttpClient(handler);
        using var req = new HttpRequestMessage(HttpMethod.Get, httpUrl);
        req.Headers.Add("X-Forwarded-Proto", "https");
        req.Headers.Add("X-Forwarded-Host", "radio.example.com");
        using var resp = await client.SendAsync(req);
        var body = await resp.Content.ReadAsStringAsync();

        Assert.StartsWith("http://127.0.0.1:", body, StringComparison.Ordinal);
    }
}
