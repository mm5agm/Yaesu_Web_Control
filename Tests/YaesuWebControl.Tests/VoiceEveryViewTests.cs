namespace YaesuWebControl.Tests;

/// <summary>
/// Voice control is on every main view: Classic, Experimental and Radio
/// (Colin, 2026-12-02, after a tester said he uses Classic and Experimental).
/// voice-control.js drives all three by the same element ids, so each view
/// must load the script, have the mic ids and the command-list dialog, and
/// give the script a SignalR connection for the recogniser's status.
/// The binding itself (mics that appear after the script runs) is
/// tests/js/voice-control-binding.test.mjs.
/// </summary>
public class VoiceEveryViewTests
{
    private static string Read(string rel) => File.ReadAllText(Path.Combine(RepoRoot(), rel));

    [Theory]
    [InlineData("Pages/Shared/_Layout.cshtml")]        // Classic
    [InlineData("Pages/Shared/_FlexLayout.cshtml")]    // Experimental
    [InlineData("Pages/RadioPanel.cshtml")]            // Radio
    public void Each_view_loads_voice_control_and_its_styles(string page)
    {
        var text = Read(page);
        Assert.Contains("~/js/ui/voice-control.js", text);
        Assert.Contains("~/css/voice-mic.css", text);
        Assert.Contains("window.ywcVoiceEnabled", text);
    }

    [Theory]
    [InlineData("Pages/Index.cshtml", "A")]
    [InlineData("Pages/Index.cshtml", "B")]
    [InlineData("Pages/FlexPartials/_VfoA.cshtml", "A")]
    [InlineData("Pages/FlexPartials/_VfoB.cshtml", "B")]
    public void Classic_and_Experimental_have_the_mic_ids(string page, string vfo)
    {
        var text = Read(page);
        foreach (var id in new[] { "voiceMicContainer", "voiceMicBtn", "voiceNudgeStepSelect", "voiceLastHeard" })
            Assert.Contains($"id=\"{id}{vfo}\"", text);
    }

    [Fact]
    public void The_radio_page_builds_the_mic_ids_in_its_voice_window()
    {
        var windows = Read("wwwroot/js/ui/radio-panel-yaesu-windows.js");
        foreach (var id in new[] { "voiceMicContainer", "voiceMicBtn", "voiceNudgeStepSelect", "voiceLastHeard" })
            Assert.Contains($"'{id}' + vfo", windows);
        Assert.Contains("window.ywcVoice?.scan()", windows);
        Assert.Contains("shows['voice/voiceA'] = scan", windows);
        Assert.Contains("voiceWindow(dual)", Read("wwwroot/js/ui/radio-panel-yaesu.js"));
    }

    [Theory]
    [InlineData("Pages/Index.cshtml")]
    [InlineData("Pages/FlexPartials/_FlexDialogs.cshtml")]
    [InlineData("Pages/RadioPanel.cshtml")]
    public void Each_view_has_the_command_list_dialog(string page)
    {
        var text = Read(page);
        Assert.Contains("id=\"voiceHelpDialog\"", text);
        Assert.Contains("id=\"voiceHelpBody\"", text);
        Assert.Contains("href=\"/voice-setup\"", text);   // the list starts with Voice Setup
    }

    // Classic and Experimental get it from site.js; the Radio page has no
    // site.js and makes its own connection.
    [Fact]
    public void The_radio_page_shares_its_connection_with_voice_control()
    {
        Assert.Contains("window.signalRConnection = conn", Read("Pages/RadioPanel.cshtml"));
    }

    // Experimental clones the VFO panels from templates after the script has
    // run, so the script has to look again when they mount.
    [Fact]
    public void Voice_control_binds_mics_that_mount_later()
    {
        var text = Read("core/js/ui/voice-control.js");
        Assert.Contains("ywc-flex-template-mounted", text);
        Assert.Contains("window[APP + 'Voice'] = { scan: scan", text);
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }
}
