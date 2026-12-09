using System.Net;
using Microsoft.AspNetCore.Http;
using RadioWebControl.Core.Services.WebAccess;
using Yaesu_Web_Control.Services;
using Xunit;

namespace YaesuWebControl.Tests;

/// <summary>#552: what the web page password's middleware reads off a request.</summary>
public class WebAccessFactsTests
{
    private static DefaultHttpContext Ctx(string ip, string path = "/", string method = "GET", string? accept = "text/html")
    {
        var c = new DefaultHttpContext();
        c.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        c.Request.Path = path;
        c.Request.Method = method;
        if (accept is not null) c.Request.Headers.Accept = accept;
        return c;
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("192.168.1.20", false)]
    public void Only_a_loopback_connection_is_this_pc(string ip, bool expected) =>
        Assert.Equal(expected, WebAccessEndpoints.Facts(Ctx(ip)).FromThisPc);

    [Theory]
    [InlineData("X-Forwarded-For")]
    [InlineData("CF-Connecting-IP")]
    [InlineData("Forwarded")]
    [InlineData("Tailscale-User-Login")]
    public void A_tunnel_on_this_pc_is_not_this_pc(string header)
    {
        var c = Ctx("127.0.0.1");
        c.Request.Headers[header] = "203.0.113.7";
        Assert.False(WebAccessEndpoints.Facts(c).FromThisPc);
    }

    [Fact]
    public void Pages_redirect_but_api_calls_and_websockets_get_401()
    {
        Assert.True(WebAccessEndpoints.Facts(Ctx("10.0.0.2", "/radio")).WantsPage);
        Assert.False(WebAccessEndpoints.Facts(Ctx("10.0.0.2", "/api/cat/frequency")).WantsPage);
        Assert.False(WebAccessEndpoints.Facts(Ctx("10.0.0.2", "/radio", "POST")).WantsPage);
        Assert.False(WebAccessEndpoints.Facts(Ctx("10.0.0.2", "/radio", accept: "application/json")).WantsPage);
        var ws = Ctx("10.0.0.2", "/audio");
        ws.Request.Headers.Upgrade = "websocket";
        Assert.False(WebAccessEndpoints.Facts(ws).WantsPage);
    }

    [Fact]
    public void Keys_and_cookie_are_read_from_their_headers()
    {
        var c = Ctx("10.0.0.2", "/api/x");
        c.Request.Headers.Authorization = "Bearer abc123";
        c.Request.Headers.Cookie = WebAccessEndpoints.CookieName + "=v1.1.sig";
        c.Request.Headers[WebAccessGate.InternalKeyHeader] = "inner";
        var f = WebAccessEndpoints.Facts(c);
        Assert.Equal("abc123", f.ApiKey);
        Assert.Equal("v1.1.sig", f.Cookie);
        Assert.Equal("inner", f.InternalKey);

        var k = Ctx("10.0.0.2", "/api/x");
        k.Request.Headers["X-Api-Key"] = " def456 ";
        Assert.Equal("def456", WebAccessEndpoints.Facts(k).ApiKey);
    }

    [Fact]
    public void The_password_file_is_not_in_the_backup()
    {
        var src = File.ReadAllText(Path.Combine(RepoRoot(), "Controllers", "BackupController.cs"));
        Assert.DoesNotContain(WebAccessStore.FileName, src);
    }

    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Yaesu_Web_Control.csproj"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
