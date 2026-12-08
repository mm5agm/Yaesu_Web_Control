using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public class WebBindAddressTests
{
    [Theory]
    [InlineData("0.0.0.0", WebBindMode.Any, "localhost", "0.0.0.0")]
    [InlineData("*", WebBindMode.Any, "localhost", "0.0.0.0")]
    [InlineData("localhost", WebBindMode.Localhost, "localhost", "localhost")]
    [InlineData("LOCALHOST", WebBindMode.Localhost, "localhost", "localhost")]
    [InlineData("127.0.0.1", WebBindMode.SpecificIp, "localhost", "127.0.0.1")]
    [InlineData("::1", WebBindMode.SpecificIp, "localhost", "::1")]
    [InlineData("[::1]", WebBindMode.SpecificIp, "localhost", "::1")]
    [InlineData("192.168.1.50", WebBindMode.SpecificIp, "192.168.1.50", "192.168.1.50")]
    [InlineData("fd00::1", WebBindMode.SpecificIp, "[fd00::1]", "fd00::1")]
    [InlineData("[fd00::1]", WebBindMode.SpecificIp, "[fd00::1]", "fd00::1")]
    public void TryParse_ValidValues_ParsesExpectedModeAndHost(
        string input, WebBindMode expectedMode, string expectedUrlHost, string expectedDisplay)
    {
        Assert.True(WebBindAddress.TryParse(input, out var parsed, out var error), error);
        Assert.NotNull(parsed);
        Assert.Null(error);
        Assert.Equal(expectedMode, parsed!.Mode);
        Assert.Equal(expectedUrlHost, parsed.UrlHost);
        Assert.Equal(expectedDisplay, parsed.DisplayLabel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("localhos")]
    [InlineData("192.168.1.999")]
    [InlineData("192")]
    [InlineData("127.1")]
    [InlineData("http://localhost:8080")]
    [InlineData("example.com")]
    public void TryParse_InvalidValues_RejectedWithoutFallback(string? input)
    {
        Assert.False(WebBindAddress.TryParse(input, out var parsed, out var error));
        Assert.Null(parsed);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("::")]
    [InlineData("[::]")]
    public void TryParse_IPv6Unspecified_IsAny(string input)
    {
        Assert.True(WebBindAddress.TryParse(input, out var parsed, out _));
        Assert.Equal(WebBindMode.Any, parsed!.Mode);
    }

    [Fact]
    public void ResolveForStartup_UnassignedSpecificIp_FallsBackToLocalhostWithWarning()
    {
        Assert.True(WebBindAddress.TryParse("192.168.77.5", out var bind, out _));
        var local = new[] { IPAddress.Parse("192.168.1.10") };

        var resolved = bind!.ResolveForStartup(out var warning, local);

        Assert.Equal(WebBindMode.Localhost, resolved.Mode);
        Assert.Contains("192.168.77.5", warning);
    }

    [Fact]
    public void ResolveForStartup_AssignedLoopbackAnyAndLocalhost_AreKept()
    {
        var local = new[] { IPAddress.Parse("192.168.1.10") };
        foreach (var raw in new[] { "192.168.1.10", "127.0.0.1", "0.0.0.0", "localhost" })
        {
            Assert.True(WebBindAddress.TryParse(raw, out var bind, out _));
            var resolved = bind!.ResolveForStartup(out var warning, local);
            Assert.Same(bind, resolved);
            Assert.Null(warning);
        }
    }

    [Fact]
    public void TryLoadFromFile_MissingFile_DefaultsToAny()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"ywc-missing-{Guid.NewGuid():N}.json");
        Assert.True(WebBindAddress.TryLoadFromFile(missing, out var parsed, out var error));
        Assert.Null(error);
        Assert.Equal(WebBindMode.Any, parsed!.Mode);
    }

    [Fact]
    public void TryLoadFromFile_OmittingWebAddress_DefaultsToAny()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"HttpPort": 8080}""");
            Assert.True(WebBindAddress.TryLoadFromFile(path, out var parsed, out var error));
            Assert.Null(error);
            Assert.Equal(WebBindMode.Any, parsed!.Mode);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TryLoadFromFile_Localhost_ReturnsLocalhost()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"WebAddress": "localhost", "HttpPort": 8080}""");
            Assert.True(WebBindAddress.TryLoadFromFile(path, out var parsed, out var error));
            Assert.Null(error);
            Assert.Equal(WebBindMode.Localhost, parsed!.Mode);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("""{"WebAddress": "not-an-ip"}""")]
    [InlineData("""{"WebAddress": ""}""")]
    [InlineData("""{"WebAddress": 12345}""")]
    [InlineData("""{not valid json""")]
    public void TryLoadFromFile_InvalidValueOrMalformedJson_FailsClosed(string json)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, json);
            Assert.False(WebBindAddress.TryLoadFromFile(path, out var parsed, out var error));
            Assert.Null(parsed);
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ConflictsWith_RespectsBindScope()
    {
        var any = WebBindAddress.Any;
        var localhost = WebBindAddress.Localhost;
        Assert.True(WebBindAddress.TryParse("192.168.1.50", out var specific, out _));

        var onLoopback = new IPEndPoint(IPAddress.Loopback, 8080);
        var onOtherNic = new IPEndPoint(IPAddress.Parse("192.168.1.99"), 8080);
        var onSameNic = new IPEndPoint(IPAddress.Parse("192.168.1.50"), 8080);
        var onAny = new IPEndPoint(IPAddress.Any, 8080);
        var onOtherPort = new IPEndPoint(IPAddress.Any, 8081);

        Assert.True(any.ConflictsWith(onLoopback, 8080));
        Assert.True(any.ConflictsWith(onOtherNic, 8080));
        Assert.False(any.ConflictsWith(onOtherPort, 8080));

        Assert.True(localhost.ConflictsWith(onLoopback, 8080));
        Assert.True(localhost.ConflictsWith(onAny, 8080));
        Assert.False(localhost.ConflictsWith(onOtherNic, 8080));

        Assert.True(specific!.ConflictsWith(onSameNic, 8080));
        Assert.True(specific.ConflictsWith(onAny, 8080));
        Assert.False(specific.ConflictsWith(onLoopback, 8080));
        Assert.False(specific.ConflictsWith(onOtherNic, 8080));
    }

    [Fact]
    public void HttpPortInfo_UsesConfiguredHost()
    {
        var info = new HttpPortInfo(8080, 8443, httpsActive: true, host: "192.168.1.50");
        Assert.Equal("http://192.168.1.50:8080", info.HttpRootUrl);
        Assert.Equal("https://192.168.1.50:8443", info.HttpsRootUrl);
        Assert.Equal("https://192.168.1.50:8443", info.RootUrl);
    }

    private static int GetFreeLoopbackPort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    [Fact]
    public async Task Kestrel_LocalhostBind_ListensOnlyOnLoopback()
    {
        var bind = WebBindAddress.Localhost;
        int port = GetFreeLoopbackPort();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o => bind.ConfigureListener(o, port));
        await using var app = builder.Build();
        app.MapGet("/ping", () => "ok");
        await app.StartAsync();

        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses;

        Assert.NotEmpty(addresses);
        Assert.All(addresses, a =>
        {
            var uri = new Uri(a);
            Assert.True(
                uri.Host is "127.0.0.1" or "[::1]" or "localhost",
                $"Expected loopback bind, got {a}");
            Assert.Equal(port, uri.Port);
        });

        await app.StopAsync();
    }

    [Fact]
    public async Task Kestrel_SpecificIpBind_ListensOnExactIp()
    {
        Assert.True(WebBindAddress.TryParse("127.0.0.1", out var bind, out _));
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o => bind!.ConfigureListener(o, 0));
        await using var app = builder.Build();
        app.MapGet("/ping", () => "ok");
        await app.StartAsync();

        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses;

        var single = Assert.Single(addresses);
        Assert.Equal("127.0.0.1", new Uri(single).Host);

        await app.StopAsync();
    }

    [Fact]
    public async Task Kestrel_AnyBind_ListensOnAllInterfaces()
    {
        var bind = WebBindAddress.Any;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o => bind.ConfigureListener(o, 0));
        await using var app = builder.Build();
        app.MapGet("/ping", () => "ok");
        await app.StartAsync();

        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses;

        var single = Assert.Single(addresses);
        var host = new Uri(single).Host;
        Assert.True(host is "0.0.0.0" or "[::]", $"Expected wildcard bind, got {single}");

        await app.StopAsync();
    }

    [Fact]
    public async Task Kestrel_UnassignableSpecificIp_ThrowsInsteadOfFallingBackToAny()
    {
        // TEST-NET-3 (RFC 5737) address that is never assigned to a local interface.
        Assert.True(WebBindAddress.TryParse("203.0.113.1", out var bind, out _));
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o => bind!.ConfigureListener(o, 0));
        await using var app = builder.Build();

        await Assert.ThrowsAnyAsync<Exception>(() => app.StartAsync());
    }

    [Fact]
    public void LoadForStartup_MissingFile_ReturnsAnyWithoutCreatingFile()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"ywc-missing-{Guid.NewGuid():N}.json");
        var bind = WebBindAddress.LoadForStartup(missing, out var notice, out var warning);

        Assert.Equal(WebBindMode.Any, bind.Mode);
        Assert.Null(notice);
        Assert.Null(warning);
        Assert.False(File.Exists(missing));
    }

    [Theory]
    [InlineData("""{"WebAddress": "localhost", "HttpPort": 8080, "SerialPort": "COM5"}""")]
    [InlineData("""{"WebAddress": "192.168.1.50", "HttpPort": 8080, "SerialPort": "COM5"}""")]
    [InlineData("""{"WebAddress": "not-an-ip", "HttpPort": 8080, "SerialPort": "COM5"}""")]
    [InlineData("""{"WebAddress": "", "HttpPort": 8080, "SerialPort": "COM5"}""")]
    [InlineData("""{"WebAddress": 12345, "HttpPort": 8080, "SerialPort": "COM5"}""")]
    public void LoadForStartup_UnmigratedNonAny_ResetsToAnyMarksMigratedAndPreservesOtherKeys(string initialJson)
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-mig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.user.json");
        try
        {
            File.WriteAllText(path, initialJson);

            var bind = WebBindAddress.LoadForStartup(path, out var notice, out var warning);

            Assert.Equal(WebBindMode.Any, bind.Mode);
            Assert.NotNull(notice);
            Assert.Null(warning);

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal("0.0.0.0", doc.RootElement.GetProperty("WebAddress").GetString());
            Assert.True(doc.RootElement.GetProperty("WebAddressMigrated").GetBoolean());
            Assert.Equal(8080, doc.RootElement.GetProperty("HttpPort").GetInt32());
            Assert.Equal("COM5", doc.RootElement.GetProperty("SerialPort").GetString());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void LoadForStartup_UnmigratedAlreadyAny_MarksMigratedWithoutResetNotice()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-mig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.user.json");
        try
        {
            File.WriteAllText(path, """{"WebAddress": "0.0.0.0", "HttpPort": 8080}""");

            var bind = WebBindAddress.LoadForStartup(path, out var notice, out var warning);

            Assert.Equal(WebBindMode.Any, bind.Mode);
            Assert.Null(notice);
            Assert.Null(warning);

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal("0.0.0.0", doc.RootElement.GetProperty("WebAddress").GetString());
            Assert.True(doc.RootElement.GetProperty("WebAddressMigrated").GetBoolean());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Theory]
    [InlineData("localhost", WebBindMode.Localhost)]
    [InlineData("192.168.1.50", WebBindMode.SpecificIp)]
    public void LoadForStartup_AlreadyMigrated_RespectsSavedAddress(string saved, WebBindMode expectedMode)
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-mig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.user.json");
        try
        {
            File.WriteAllText(path, $$"""{"WebAddress": "{{saved}}", "WebAddressMigrated": true}""");

            var bind = WebBindAddress.LoadForStartup(path, out var notice, out var warning);

            Assert.Equal(expectedMode, bind.Mode);
            Assert.Null(notice);
            Assert.Null(warning);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Theory]
    [InlineData("""{"WebAddress": "not-an-ip", "WebAddressMigrated": true}""")]
    [InlineData("""{"WebAddress": "", "WebAddressMigrated": true}""")]
    [InlineData("""{"WebAddress": 12345, "WebAddressMigrated": true}""")]
    [InlineData("""{not valid json""")]
    public void LoadForStartup_InvalidOrMalformed_FallsBackToAnyWithWarningWithoutModifyingFile(string json)
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-mig-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.user.json");
        try
        {
            File.WriteAllText(path, json);

            var bind = WebBindAddress.LoadForStartup(path, out var notice, out var warning);

            Assert.Equal(WebBindMode.Any, bind.Mode);
            Assert.Null(notice);
            Assert.NotNull(warning);
            Assert.Equal(json, File.ReadAllText(path));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
