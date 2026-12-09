using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Audio;

namespace YaesuWebControl.Tests;

/// <summary>
/// The setup wizard's extra pages (About you and one page per feature):
/// each page writes only its own fields, whatever else the request holds.
/// </summary>
public class SetupWizardExtrasTests
{
    private static AudioDeviceInfo Dev(string name) => new(0, name, "Windows WASAPI", 0, 2, 2, 48000);

    private static string[] Labels(object[] list) =>
        list.Select(o => (string)o.GetType().GetProperty("label")!.GetValue(o)!).ToArray();

    [Fact]
    public void Remote_Audio_stars_only_the_Yaesus_own_sound_device_when_it_is_found_by_hub()
    {
        var devices = new[] { Dev("Microphone (3- USB Audio Device)"), Dev("Line (USB AUDIO  CODEC)"), Dev("Digital Audio Interface (USB Audio)") };
        var found = new RadioAudioDevices.Found(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Line (USB AUDIO  CODEC)" },
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Speakers (USB AUDIO  CODEC)" });
        var labels = Labels(SetupWizardController.StarRadio(devices, input: true, found));
        Assert.StartsWith("★ Line (USB AUDIO  CODEC)", labels[0]);
        Assert.Single(labels, l => l.StartsWith("★"));
    }

    [Fact]
    public void Remote_Audio_falls_back_to_the_name_when_no_Yaesu_is_found_by_hub()
    {
        var devices = new[] { Dev("Microphone (Webcam)"), Dev("Line (USB AUDIO  CODEC)") };
        var labels = Labels(SetupWizardController.StarRadio(devices, input: true, RadioAudioDevices.Found.None));
        Assert.StartsWith("★ Line (USB AUDIO  CODEC)", labels[0]);
        Assert.DoesNotContain(labels, l => l.StartsWith("★ Microphone"));
    }

    [Fact]
    public async Task About_you_saves_the_callsign_as_the_cluster_login_and_nothing_else()
    {
        var (c, s) = New(new ApplicationSettings { DxClusterHost = "dx.example", SerialPort = "COM3" });
        Assert.IsType<OkObjectResult>(await c.You(new(" g4abc ")));
        Assert.Equal("G4ABC", s.Saved!.DxClusterLoginCallsign);
        Assert.Equal("dx.example", s.Saved.DxClusterHost);
        Assert.Equal("COM3", s.Saved.SerialPort);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABCDEF")]
    [InlineData("G4<script>")]
    [InlineData(null)]
    public async Task About_you_refuses_what_is_not_a_callsign(string? call)
    {
        var (c, s) = New(new ApplicationSettings());
        Assert.IsType<BadRequestObjectResult>(await c.You(new(call)));
        Assert.Null(s.Saved);
    }

    [Fact]
    public async Task A_page_ignores_fields_that_are_not_its_own()
    {
        var (c, s) = New(new ApplicationSettings { SerialPort = "COM3", WsjtxIntegrationEnabled = true, AudioStreamingEnabled = false });
        var r = Ok(await c.SaveExtra("ft8", Body(new { WsjtxIntegrationEnabled = false, SerialPort = "COM9", AudioStreamingEnabled = true, DxClusterEnabled = true })));
        Assert.Equal(true, Prop(r, "success"));
        Assert.False(s.Saved!.WsjtxIntegrationEnabled);
        Assert.Equal("COM3", s.Saved.SerialPort);
        Assert.False(s.Saved.AudioStreamingEnabled);
        Assert.False(s.Saved.DxClusterEnabled);
    }

    [Fact]
    public async Task Spots_needs_an_address_a_port_and_the_callsign_from_About_you()
    {
        var (c, s) = New(new ApplicationSettings { DxClusterLoginCallsign = "" });
        var r = Ok(await c.SaveExtra("spots", Body(new { DxClusterEnabled = true, DxClusterHost = "dx.example", DxClusterPort = 7300 })));
        Assert.Equal(false, Prop(r, "success"));
        Assert.Contains("About you", (string)Prop(r, "error")!);
        Assert.Null(s.Saved);

        (c, s) = New(new ApplicationSettings { DxClusterLoginCallsign = "G4ABC" });
        Assert.Equal(false, Prop(Ok(await c.SaveExtra("spots", Body(new { DxClusterEnabled = true, DxClusterHost = "", DxClusterPort = 7300 }))), "success"));
        Assert.Equal(false, Prop(Ok(await c.SaveExtra("spots", Body(new { DxClusterEnabled = true, DxClusterHost = "dx.example", DxClusterPort = 70000 }))), "success"));
        Assert.Null(s.Saved);

        Assert.Equal(true, Prop(Ok(await c.SaveExtra("spots", Body(new { DxClusterEnabled = true, DxClusterHost = " dx.example ", DxClusterPort = 7373 }))), "success"));
        Assert.True(s.Saved!.DxClusterEnabled);
        Assert.Equal("dx.example", s.Saved.DxClusterHost);
        Assert.Equal(7373, s.Saved.DxClusterPort);
        Assert.Equal("G4ABC", s.Saved.DxClusterLoginCallsign);
    }

    [Fact]
    public async Task Spots_can_be_turned_off_without_an_address()
    {
        var (c, s) = New(new ApplicationSettings { DxClusterEnabled = true, DxClusterHost = "old" });
        Assert.Equal(true, Prop(Ok(await c.SaveExtra("spots", Body(new { DxClusterEnabled = false, DxClusterHost = "", DxClusterPort = 0 }))), "success"));
        Assert.False(s.Saved!.DxClusterEnabled);
        Assert.Equal(7300, s.Saved.DxClusterPort);
    }

    [Fact]
    public async Task Logger_sets_the_three_switches()
    {
        var (c, s) = New(new ApplicationSettings());
        Ok(await c.SaveExtra("logger", Body(new { Log4omCallsignEnabled = true, N1mmCatServerEnabled = true, N1mmSpotFeedEnabled = false })));
        Assert.True(s.Saved!.Log4omCallsignEnabled);
        Assert.True(s.Saved.N1mmCatServerEnabled);
        Assert.False(s.Saved.N1mmSpotFeedEnabled);
        Assert.False(s.Saved.N1mmCatServerAllowNetwork);
    }

    [Fact]
    public async Task Logger_turns_on_the_HRD_port()
    {
        var (c, s) = New(new ApplicationSettings());
        Ok(await c.SaveExtra("logger", Body(new { HrdServerEnabled = true })));
        Assert.True(s.Saved!.HrdServerEnabled);
        Assert.Equal(7809, s.Saved.HrdServerPort);
        Assert.False(s.Saved.HrdServerAllowNetwork);
    }

    [Fact]
    public async Task Remote_audio_needs_both_devices_and_a_blank_one_keeps_the_saved_one()
    {
        var (c, s) = New(new ApplicationSettings { AudioRadioRxDevice = "", AudioRadioTxDevice = "" });
        Assert.Equal(false, Prop(Ok(await c.SaveExtra("audio", Body(new { AudioStreamingEnabled = true, AudioRadioRxDevice = "Mic (USB Audio CODEC) [Windows WASAPI]", AudioRadioTxDevice = "" }))), "success"));
        Assert.Null(s.Saved);

        (c, s) = New(new ApplicationSettings { AudioRadioRxDevice = "old rx", AudioRadioTxDevice = "old tx", AudioStreamingEnabled = true });
        Ok(await c.SaveExtra("audio", Body(new { AudioStreamingEnabled = false, AudioRadioRxDevice = "", AudioRadioTxDevice = "new tx" })));
        Assert.False(s.Saved!.AudioStreamingEnabled);
        Assert.Equal("old rx", s.Saved.AudioRadioRxDevice);
        Assert.Equal("new tx", s.Saved.AudioRadioTxDevice);
    }

    [Fact]
    public async Task Radio_Display_needs_a_device_when_on_and_saves_device_and_auto_start()
    {
        var (c, s) = New(new ApplicationSettings());
        Assert.Equal(false, Prop(Ok(await c.SaveExtra("display", Body(new { VideoDisplayEnabled = true, VideoCaptureDeviceKey = "", VideoAutoStart = true }))), "success"));
        Assert.Null(s.Saved);

        (c, s) = New(new ApplicationSettings { VideoAutoStart = true });
        Ok(await c.SaveExtra("display", Body(new { VideoDisplayEnabled = true, VideoCaptureDeviceKey = "uid:usb#vid_534d&pid_2109", VideoAutoStart = false, SerialPort = "COM9" })));
        Assert.True(s.Saved!.VideoDisplayEnabled);
        Assert.Equal("uid:usb#vid_534d&pid_2109", s.Saved.VideoCaptureDeviceKey);
        Assert.False(s.Saved.VideoAutoStart);
        Assert.NotEqual("COM9", s.Saved.SerialPort);
    }

    [Fact]
    public async Task Radio_Display_refuses_a_made_up_device_key_and_off_keeps_the_saved_device()
    {
        var (c, s) = New(new ApplicationSettings());
        Assert.IsType<BadRequestObjectResult>(await c.SaveExtra("display", Body(new { VideoDisplayEnabled = true, VideoCaptureDeviceKey = "webcam please" })));
        Assert.Null(s.Saved);

        (c, s) = New(new ApplicationSettings { VideoDisplayEnabled = true, VideoCaptureDeviceKey = "uid:saved" });
        Ok(await c.SaveExtra("display", Body(new { VideoDisplayEnabled = false, VideoCaptureDeviceKey = "" })));
        Assert.False(s.Saved!.VideoDisplayEnabled);
        Assert.Equal("uid:saved", s.Saved.VideoCaptureDeviceKey);
    }

    [Theory]
    [InlineData("radio")]
    [InlineData("spectrum")]
    [InlineData("../settings")]
    public async Task A_page_with_no_fields_or_an_unknown_page_saves_nothing(string id)
    {
        var (c, s) = New(new ApplicationSettings());
        Assert.IsType<NotFoundObjectResult>(await c.SaveExtra(id, Body(new { SerialPort = "COM9" })));
        Assert.Null(s.Saved);
    }

    [Fact]
    public void Every_field_on_the_Setup_page_is_one_its_page_saves_and_none_keys_the_radio()
    {
        var root = RepoRoot();
        var page = File.ReadAllText(Path.Combine(root, "Pages", "Setup.cshtml"));
        var controller = File.ReadAllText(Path.Combine(root, "Controllers", "SetupWizardController.cs"));
        var keys = Regex.Matches(page, @"key: '(\w+)'").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(keys);
        foreach (var k in keys)
        {
            Assert.Contains($"nameof(s.{k})", controller);
            // AudioRadioTxDevice only names the sound device; WSJT-X's own
            // PTT is by CAT through rigctld, as before.
            Assert.DoesNotMatch("(?i)ptt|tune|keying|keyer|dtr|rts|vox|transmit|power", k);
        }
        foreach (var id in Regex.Matches(page, @"id: '(\w+)', label").Select(m => m.Groups[1].Value))
            Assert.True(page.Contains($"id: '{id}'"), id);
    }

    // Users have thought YWC downloads, installs and sets up WSJT-X and the
    // loggers. Every page with steps for another program says it does not.
    [Fact]
    public void Every_page_with_steps_for_another_program_says_the_user_installs_it()
    {
        var page = File.ReadAllText(Path.Combine(RepoRoot(), "Pages", "Setup.cshtml"));
        var blocks = Regex.Split(page, @"(?=\bid: '\w+', label)").Skip(1).ToList();
        Assert.NotEmpty(blocks);
        foreach (var b in blocks.Where(b => b.Contains("how: [")))
        {
            var id = Regex.Match(b, @"id: '(\w+)'").Groups[1].Value;
            Assert.True(b.Contains("install: {"), $"{id} has steps for another program but no install box");
            Assert.Matches(@"title: 'YWC does not download or install", b);
            Assert.Matches(@"short: 'You download, install and set up", b);
        }
        Assert.Equal(2, blocks.Count(b => b.Contains("install: {")));
    }

    [Fact]
    public async Task Extras_state_returns_the_fields_and_the_device_lists()
    {
        var (c, _) = New(new ApplicationSettings { DxClusterLoginCallsign = "G4ABC", DxClusterPort = 7373 });
        var r = Ok(await c.Extras());
        var values = (Dictionary<string, object?>)Prop(r, "values")!;
        Assert.Equal("G4ABC", values["callsign"]);
        Assert.Equal(7373, values["DxClusterPort"]);
        Assert.Equal(true, values["VideoAutoStart"]);
        Assert.Equal("", values["VideoCaptureDeviceKey"]);
        Assert.NotNull(Prop(r, "lists"));
    }

    private static OkObjectResult Ok(IActionResult r) => Assert.IsType<OkObjectResult>(r);

    private static Dictionary<string, JsonElement> Body(object o) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(o))!;

    private static object? Prop(OkObjectResult r, string name) =>
        r.Value!.GetType().GetProperty(name)!.GetValue(r.Value);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static (SetupWizardController, FakeSettings) New(ApplicationSettings s)
    {
        var fake = new FakeSettings(s);
        return (new SetupWizardController(fake, null, NullLogger<SetupWizardController>.Instance), fake);
    }

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public ApplicationSettings? Saved { get; private set; }
        public bool IsFirstRun => false;
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) { Saved = settings; return Task.CompletedTask; }
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
