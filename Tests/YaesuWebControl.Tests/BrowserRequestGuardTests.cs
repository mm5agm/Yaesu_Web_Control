using System.Net;
using System.Net.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public sealed class BrowserRequestGuardTests
{
    private static BrowserRequestGuard CreateGuard(params string[] extraHosts) =>
        new(
            extraAllowedHosts: extraHosts,
            localHostNames: new[] { "shack-pc", "shack-pc.local" },
            localIps: new[] { IPAddress.Parse("192.168.1.10") });

    private static DefaultHttpContext MakeCtx(
        string method, string scheme, string host,
        string? origin = null, string? secFetchSite = null, bool wsUpgrade = false)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Scheme = scheme;
        ctx.Request.Host = new HostString(host);
        if (origin is not null) ctx.Request.Headers.Origin = origin;
        if (secFetchSite is not null) ctx.Request.Headers["Sec-Fetch-Site"] = secFetchSite;
        if (wsUpgrade) ctx.Request.Headers.Upgrade = "websocket";
        return ctx;
    }

    [Theory]
    [InlineData("localhost:8080", true)]
    [InlineData("127.0.0.1:8080", true)]
    [InlineData("[::1]:8080", true)]
    [InlineData("sub.localhost:8080", true)]
    [InlineData("192.168.1.10:8080", true)]
    [InlineData("shack-pc:8080", true)]
    [InlineData("shack-pc.local:8080", true)]
    [InlineData("radio.example.com", true)]
    [InlineData("attacker.evil:8080", false)]
    [InlineData("192.168.1.99:8080", false)]
    public void HostCheck_BlocksDnsRebindingAndAllowsLocalOrConfiguredHosts(string host, bool expectedAllowed)
    {
        var guard = CreateGuard("radio.example.com");
        var ctx = MakeCtx("GET", "http", host);
        var verdict = guard.Evaluate(ctx);
        Assert.Equal(expectedAllowed, verdict.Allowed);
        if (!expectedAllowed) Assert.Equal(StatusCodes.Status400BadRequest, verdict.StatusCode);
    }

    [Fact]
    public void StateChangingPost_SameOriginBrowser_IsAllowed()
    {
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "localhost:8080", origin: "http://localhost:8080", secFetchSite: "same-origin");
        Assert.True(guard.Evaluate(ctx).Allowed);
    }

    [Fact]
    public void StateChangingPost_HttpsDefaultPort_NormalizesPortCorrectly()
    {
        var guard = CreateGuard("radio.example.com");
        var ctx = MakeCtx("POST", "https", "radio.example.com", origin: "https://radio.example.com:443", secFetchSite: "same-origin");
        Assert.True(guard.Evaluate(ctx).Allowed);
    }

    [Fact]
    public void StateChangingPost_NonBrowserClientWithoutOrigin_IsAllowed()
    {
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "127.0.0.1:8080");
        Assert.True(guard.Evaluate(ctx).Allowed);
    }

    [Theory]
    [InlineData("https://evil.example", "cross-site")]
    [InlineData("http://localhost:9999", "same-site")]
    [InlineData("https://localhost:8080", "cross-site")] // scheme mismatch
    [InlineData("null", "cross-site")]                   // sandboxed iframe
    public void StateChangingPost_CrossOriginOrMismatch_IsRejectedWith403(string origin, string sfs)
    {
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "localhost:8080", origin: origin, secFetchSite: sfs);
        var verdict = guard.Evaluate(ctx);
        Assert.False(verdict.Allowed);
        Assert.Equal(StatusCodes.Status403Forbidden, verdict.StatusCode);
    }

    [Fact]
    public void StateChangingPost_SecFetchSiteCrossSiteWithoutOrigin_IsRejectedWith403()
    {
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "localhost:8080", origin: null, secFetchSite: "cross-site");
        var verdict = guard.Evaluate(ctx);
        Assert.False(verdict.Allowed);
        Assert.Equal(StatusCodes.Status403Forbidden, verdict.StatusCode);
    }

    [Fact]
    public void WebSocketUpgrade_CrossOrigin_IsRejectedWith403_SameOriginAllowed()
    {
        var guard = CreateGuard();
        var bad = MakeCtx("GET", "http", "localhost:8080", origin: "https://evil.example", wsUpgrade: true);
        var badVerdict = guard.Evaluate(bad);
        Assert.False(badVerdict.Allowed);
        Assert.Equal(StatusCodes.Status403Forbidden, badVerdict.StatusCode);

        var ok = MakeCtx("GET", "http", "localhost:8080", origin: "http://localhost:8080", secFetchSite: "same-origin", wsUpgrade: true);
        Assert.True(guard.Evaluate(ok).Allowed);
    }

    [Fact]
    public async Task LiveKestrel_EnforcesHostOriginAndWebSocketAndReverseProxyTrustBoundary()
    {
        var guard = CreateGuard("radio.example.com");
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();

        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
        });
        app.Use(async (ctx, next) =>
        {
            var v = guard.Evaluate(ctx);
            if (!v.Allowed)
            {
                ctx.Response.StatusCode = v.StatusCode;
                await ctx.Response.WriteAsync(v.Reason ?? "rejected");
                return;
            }
            await next();
        });
        app.UseWebSockets();
        app.MapPost("/api/cat/tx", () => Results.Ok("ok"));
        app.Map("/audio", async ctx =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "ok", CancellationToken.None);
        });

        await app.StartAsync();
        var url = app.Urls.Single();
        int port = new Uri(url).Port;

        using var http = new HttpClient(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}"),
        };

        // 1. Same-origin POST -> 200
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/cat/tx"))
        {
            req.Headers.Add("Origin", $"http://127.0.0.1:{port}");
            req.Headers.Add("Sec-Fetch-Site", "same-origin");
            using var resp = await http.SendAsync(req);
            string body = await resp.Content.ReadAsStringAsync();
            Assert.True(resp.StatusCode == HttpStatusCode.OK, $"Expected 200, got {(int)resp.StatusCode}: {body}");
        }

        // 2. Cross-origin POST -> 403
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/cat/tx"))
        {
            req.Headers.Add("Origin", "https://evil.example");
            req.Headers.Add("Sec-Fetch-Site", "cross-site");
            using var resp = await http.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }

        // 3. DNS rebinding Host -> 400
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/cat/tx"))
        {
            req.Headers.Host = $"attacker.evil:{port}";
            using var resp = await http.SendAsync(req);
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        }

        // 4. Reverse-proxy (loopback) X-Forwarded-Proto/Host + matching Origin -> 200
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/cat/tx"))
        {
            req.Headers.Add("X-Forwarded-Proto", "https");
            req.Headers.Add("X-Forwarded-Host", "radio.example.com");
            req.Headers.Add("Origin", "https://radio.example.com");
            req.Headers.Add("Sec-Fetch-Site", "same-origin");
            using var resp = await http.SendAsync(req);
            string body = await resp.Content.ReadAsStringAsync();
            Assert.True(resp.StatusCode == HttpStatusCode.OK, $"Expected 200, got {(int)resp.StatusCode}: {body}");
        }

        // 5. Cross-origin WebSocket /audio -> rejected (403)
        using (var wsBad = new ClientWebSocket())
        {
            wsBad.Options.Proxy = null;
            wsBad.Options.SetRequestHeader("Origin", "https://evil.example");
            await Assert.ThrowsAsync<WebSocketException>(() =>
                wsBad.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/audio"), CancellationToken.None));
        }

        // 6. Same-origin WebSocket /audio -> accepted
        using (var wsOk = new ClientWebSocket())
        {
            wsOk.Options.Proxy = null;
            wsOk.Options.SetRequestHeader("Origin", $"http://127.0.0.1:{port}");
            wsOk.Options.SetRequestHeader("Sec-Fetch-Site", "same-origin");
            await wsOk.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/audio"), CancellationToken.None);
            Assert.True(wsOk.State is WebSocketState.Open or WebSocketState.CloseReceived);
        }

        await app.StopAsync();
    }
}
