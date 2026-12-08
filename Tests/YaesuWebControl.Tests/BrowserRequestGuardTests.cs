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
            localHostNames: new[] { "shack-pc", "shack-pc.local" });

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
    [InlineData("203.0.113.7:8080", true)]   // any IP literal: not a rebound name (Docker mapping, NAT, VPN)
    [InlineData("[2001:db8::1]:8080", true)]
    [InlineData("attacker.evil.", false)]
    public void HostCheck_BlocksDnsRebindingAndAllowsLocalOrConfiguredHosts(string host, bool expectedAllowed)
    {
        var guard = CreateGuard("radio.example.com");
        var ctx = MakeCtx("GET", "http", host);
        var verdict = guard.Evaluate(ctx);
        Assert.Equal(expectedAllowed, verdict.Allowed);
        if (!expectedAllowed) Assert.Equal(StatusCodes.Status400BadRequest, verdict.StatusCode);
    }

    [Fact]
    public void ExtraHosts_FromSettingsSource_ApplyWithoutRestart()
    {
        string? raw = "";
        var guard = new BrowserRequestGuard(
            localHostNames: new[] { "shack-pc" },
            extraHostsSource: () => raw);
        Assert.False(guard.IsAllowedHost(new HostString("radio.example.net:8080")));

        raw = "radio.example.net\nother.example.net";
        Assert.True(guard.IsAllowedHost(new HostString("radio.example.net:8080")));
        Assert.True(guard.IsAllowedHost(new HostString("OTHER.example.net")));

        raw = "";
        Assert.False(guard.IsAllowedHost(new HostString("radio.example.net:8080")));
    }

    [Fact]
    public void RejectedHost_VerdictDoesNotReflectTheHostHeader()
    {
        var guard = CreateGuard();
        var v = guard.EvaluateHost(MakeCtx("GET", "http", "attacker.evil:8080"));
        Assert.False(v.Allowed);
        Assert.DoesNotContain("attacker", v.Reason);
    }

    [Fact]
    public void EvaluateHost_DoesNotLookAtOriginOrSecFetchSite()
    {
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "localhost:8080", origin: "https://evil.example", secFetchSite: "cross-site");
        Assert.True(guard.EvaluateHost(ctx).Allowed);
        Assert.False(guard.EvaluateOrigin(ctx).Allowed);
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
    public void SecFetchSite_SameOrigin_IsTrustedWhenAProxyHidesTheRealSchemeAndHost()
    {
        // Proxy on another host: not a trusted proxy, so Request.Scheme/Host stay the upstream values.
        var guard = CreateGuard();
        var ctx = MakeCtx("POST", "http", "localhost:8080", origin: "https://radio.example.com", secFetchSite: "same-origin");
        Assert.True(guard.Evaluate(ctx).Allowed);
    }

    [Fact]
    public void NoSecFetchSite_FallsBackToOriginComparison()
    {
        var guard = CreateGuard();
        Assert.False(guard.Evaluate(MakeCtx("POST", "http", "localhost:8080", origin: "https://radio.example.com")).Allowed);
        Assert.True(guard.Evaluate(MakeCtx("POST", "http", "localhost:8080", origin: "http://localhost:8080")).Allowed);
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

        // Same order as Program.cs: Host check on the raw Host, then forwarded headers, then Origin.
        static async Task Reject(HttpContext ctx, BrowserRequestGuard.GuardVerdict v)
        {
            ctx.Response.StatusCode = v.StatusCode;
            ctx.Response.ContentType = "text/plain; charset=utf-8";
            await ctx.Response.WriteAsync("Request rejected.");
        }
        app.Use(async (ctx, next) =>
        {
            var v = guard.EvaluateHost(ctx);
            if (!v.Allowed) { await Reject(ctx, v); return; }
            await next();
        });
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
        });
        app.Use(async (ctx, next) =>
        {
            var v = guard.EvaluateOrigin(ctx);
            if (!v.Allowed) { await Reject(ctx, v); return; }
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

        // 3b. DNS rebinding that spoofs X-Forwarded-Host: localhost (the peer is loopback, so it is a
        //     trusted proxy) must still be refused on the Host the client actually sent -> 400,
        //     with a fixed text/plain body that does not echo the Host.
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/cat/tx"))
        {
            req.Headers.Host = $"attacker.evil:{port}";
            req.Headers.Add("X-Forwarded-Host", $"localhost:{port}");
            using var resp = await http.SendAsync(req);
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
            Assert.StartsWith("text/plain", resp.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("attacker", await resp.Content.ReadAsStringAsync());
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

    [Theory]
    [InlineData("shackpc", true)]
    [InlineData("shackpc.local", true)]
    [InlineData("shackpc.lan", true)]
    [InlineData("shackpc.home", true)]
    [InlineData("shackpc.fritz.box", true)]
    [InlineData("shackpc.tail1234.ts.net", true)]
    [InlineData("SHACKPC.LAN", true)]
    [InlineData("shackpc2.lan", false)]
    [InlineData("evil-shackpc.com", false)]
    [InlineData("foo.shackpc.lan", false)]
    [InlineData("localhost.evil.com", false)]
    public void IsAllowedHost_FirstLabelMatchesLocalMachineName(string host, bool expected)
    {
        var guard = new BrowserRequestGuard(localHostNames: new[] { "shackpc" });
        Assert.Equal(expected, guard.IsAllowedHost(new HostString(host, 8080)));
    }
}
