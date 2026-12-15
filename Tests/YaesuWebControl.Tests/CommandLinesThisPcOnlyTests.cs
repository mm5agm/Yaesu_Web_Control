using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.WebAccess;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Pages;
using Yaesu_Web_Control.Services;
using Xunit;

namespace YaesuWebControl.Tests;

/// <summary>
/// Review 2026-12-10 item 2: the external app command lines are programs YWC
/// starts on this PC, so only a browser on this PC may change them. From a
/// tablet or over the internet, Save and imports keep the saved ones.
/// </summary>
public class CommandLinesThisPcOnlyTests : IDisposable
{
    private const string Saved = @"C:\WSJT\wsjtx\bin\wsjtx.exe --rig-name=WebApp";
    private const string Evil = @"C:\Windows\System32\cmd.exe /c calc";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ywc-cmdline-" + Guid.NewGuid().ToString("N"));

    public CommandLinesThisPcOnlyTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    private static DefaultHttpContext Ctx(string ip, string? proxyHeader = null)
    {
        var c = new DefaultHttpContext();
        c.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        if (proxyHeader is not null) c.Request.Headers[proxyHeader] = "203.0.113.7";
        return c;
    }

    [Theory]
    [InlineData("127.0.0.1", null, true)]
    [InlineData("::1", null, true)]
    [InlineData("192.168.1.20", null, false)]
    [InlineData("127.0.0.1", "X-Forwarded-For", false)]
    [InlineData("127.0.0.1", "Tailscale-User-Login", false)]
    public void FromThisPc_matches_the_gate(string ip, string? header, bool expected)
        => Assert.Equal(expected, ExternalAppCommandLines.FromThisPc(Ctx(ip, header)));

    [Fact]
    public void FromThisPc_uses_the_facts_the_gate_stored()
    {
        // The gate runs before UseForwardedHeaders rewrites the address, so its
        // stored answer wins over the (possibly rewritten) connection.
        var c = Ctx("127.0.0.1");
        c.Items[typeof(WebAccessRequest)] = new WebAccessRequest("/", false, null, null, null, false);
        Assert.False(ExternalAppCommandLines.FromThisPc(c));
    }

    [Fact]
    public void Restore_puts_every_command_line_back()
    {
        var s = new ApplicationSettings { WsjtxCommandLine = Saved, FldigiCommandLine = "fldigi.exe" };
        var snap = ExternalAppCommandLines.Take(s);
        s.WsjtxCommandLine = s.JtalertCommandLine = s.Log4omCommandLine = s.GridtrackerCommandLine = s.FldigiCommandLine = Evil;

        Assert.True(ExternalAppCommandLines.Restore(s, snap));
        Assert.Equal(Saved, s.WsjtxCommandLine);
        Assert.Equal("fldigi.exe", s.FldigiCommandLine);
        Assert.NotEqual(Evil, s.JtalertCommandLine);
        Assert.False(ExternalAppCommandLines.Restore(s, snap));
    }

    [Theory]
    [InlineData("192.168.1.20", null)]
    [InlineData("127.0.0.1", "CF-Connecting-IP")]
    public async Task Save_from_another_device_keeps_command_lines_but_saves_the_rest(string ip, string? header)
    {
        var store = new MemorySettings(new ApplicationSettings { WsjtxCommandLine = Saved, App1Name = "WSJT-X" });
        var page = Page(store, Ctx(ip, header));
        page.App1Name = "FT8";
        page.App1CommandLine = Evil;
        page.App5CommandLine = Evil;

        await page.OnPostAsync();

        Assert.Equal(Saved, store.Current.WsjtxCommandLine);
        Assert.NotEqual(Evil, store.Current.FldigiCommandLine);
        Assert.Equal("FT8", store.Current.App1Name);
        Assert.Equal(ExternalAppCommandLines.NotThisPcMessage, page.TempData["Message"]);
        Assert.True(page.CommandLinesLocked);
    }

    [Fact]
    public async Task Save_from_this_pc_changes_command_lines()
    {
        var store = new MemorySettings(new ApplicationSettings { WsjtxCommandLine = Saved });
        var page = Page(store, Ctx("127.0.0.1"));
        page.App1CommandLine = @"D:\wsjtx\bin\wsjtx.exe";

        await page.OnPostAsync();

        Assert.Equal(@"D:\wsjtx\bin\wsjtx.exe", store.Current.WsjtxCommandLine);
        Assert.Equal("Application settings saved successfully.", page.TempData["Message"]);
        Assert.False(page.CommandLinesLocked);
    }

    [Fact]
    public void Restore_puts_the_logger_command_lines_back_too()
    {
        var s = new ApplicationSettings();
        var snap = ExternalAppCommandLines.Take(s);
        foreach (var app in LoggerApps.All) LoggerApps.SetCommandLine(s, app, Evil);

        Assert.True(ExternalAppCommandLines.Restore(s, snap));
        foreach (var app in LoggerApps.All)
            Assert.Equal(app.DefaultCommandLine, LoggerApps.CommandLine(s, app));
    }

    [Theory]
    [InlineData("192.168.1.20", null, false)]
    [InlineData("127.0.0.1", "X-Forwarded-For", false)]
    [InlineData("127.0.0.1", null, true)]
    public async Task Logger_command_lines_change_only_from_this_pc(string ip, string? header, bool changes)
    {
        var store = new MemorySettings(new ApplicationSettings());
        var page = Page(store, Ctx(ip, header));
        page.LoggerCommandLine["n1mm"] = Evil;
        page.LoggerShow["n1mm"] = true;

        await page.OnPostAsync();

        Assert.Equal(changes ? Evil : LoggerApps.N1mm.DefaultCommandLine, store.Current.N1mmCommandLine);
        Assert.True(store.Current.ShowN1mmButton); // Show isn't a program path: saved from anywhere
        Assert.False(store.Current.ShowAclogButton);
    }

    [Theory]
    [InlineData("192.168.1.20", false)]
    [InlineData("127.0.0.1", true)]
    public async Task Settings_import_changes_command_lines_only_from_this_pc(string ip, bool changes)
    {
        var path = Path.Combine(_dir, "appsettings.user.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new ApplicationSettings { WsjtxCommandLine = Saved }));
        var store = new FileSettings(path);
        var controller = new SettingsBackupController(store, NullLogger<SettingsBackupController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = Ctx(ip) },
        };

        var upload = JsonSerializer.Serialize(new ApplicationSettings { WsjtxCommandLine = Evil, App1Name = "Imported" });
        var bytes = Encoding.UTF8.GetBytes(upload);
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "settings.json");

        Assert.IsType<OkObjectResult>(await controller.Import(file));

        var after = JsonSerializer.Deserialize<ApplicationSettings>(File.ReadAllText(path))!;
        Assert.Equal(changes ? Evil : Saved, after.WsjtxCommandLine);
        Assert.Equal("Imported", after.App1Name);
    }

    private static ApplicationSetupModel Page(ISettingsService store, HttpContext http)
    {
        var page = new ApplicationSetupModel(store)
        {
            PageContext = new Microsoft.AspNetCore.Mvc.RazorPages.PageContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new NullTempDataProvider()),
        };
        // OnGet's values, as the browser would post them back unchanged.
        var s = store.GetSettingsAsync().Result;
        page.App1Name = s.App1Name;
        page.App1CommandLine = s.WsjtxCommandLine;
        page.App2CommandLine = s.JtalertCommandLine;
        page.App3CommandLine = s.Log4omCommandLine;
        page.App4CommandLine = s.GridtrackerCommandLine;
        page.App5CommandLine = s.FldigiCommandLine;
        page.WsjtxUdpAddress = s.WsjtxUdpAddress;
        page.WsjtxUdpPort = s.WsjtxUdpPort;
        return page;
    }

    private sealed class NullTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private sealed class MemorySettings(ApplicationSettings initial) : ISettingsService
    {
        public ApplicationSettings Current { get; private set; } = initial;
        public string GetSettingsFilePath() => "";
        public ApplicationSettings GetCachedSettings() => Current;
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(Current);
        public Task SaveSettingsAsync(ApplicationSettings settings) { Current = settings; return Task.CompletedTask; }
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    private sealed class FileSettings(string path) : ISettingsService
    {
        public string GetSettingsFilePath() => path;
        public ApplicationSettings GetCachedSettings() => GetSettingsAsync().Result;
        public Task<ApplicationSettings> GetSettingsAsync()
            => Task.FromResult(JsonSerializer.Deserialize<ApplicationSettings>(File.ReadAllText(path)) ?? new());
        public Task SaveSettingsAsync(ApplicationSettings settings)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(settings));
            return Task.CompletedTask;
        }
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
