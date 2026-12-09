namespace YaesuWebControl.Tests;

/// <summary>
/// Radio Display is chosen once in Settings (or the Setup Wizard) and shows on
/// every GUI except RTTY Contest, each with a pop-out into its own window.
/// Auto start is one saved setting, not a per-browser box.
/// </summary>
public class RadioDisplayEveryGuiTests
{
    private static string Read(params string[] parts) =>
        File.ReadAllText(Path.Combine([RepoRoot(), .. parts]));

    [Fact]
    public void Classic_and_Experimental_panels_have_a_pop_out_button()
    {
        Assert.Contains("id=\"radioDisplayPopoutBtn\"", Read("Pages", "Index.cshtml"));
        Assert.Contains("id=\"radioDisplayPopoutBtn\"", Read("Pages", "FlexPartials", "_RadioDisplay.cshtml"));
    }

    [Theory]
    [InlineData("Index.cshtml")]
    [InlineData("RadioDisplay.cshtml")]
    [InlineData("FlexPartials", "_RadioDisplay.cshtml")]
    public void Panels_have_no_device_list_because_Settings_chooses_it(params string[] page)
    {
        var html = Read(["Pages", .. page]);
        Assert.DoesNotContain("radioDisplayDeviceSelect", html);
        Assert.DoesNotContain("radioDisplayRefreshDevicesBtn", html);
    }

    [Fact]
    public void Radio_page_has_a_pop_out_to_the_Radio_Display_window()
    {
        Assert.Contains("/RadioDisplay", Read("wwwroot", "js", "ui", "radio-panel-yaesu-windows.js"));
    }

    [Fact]
    public void RTTY_Contest_does_not_show_the_Radio_Display()
    {
        Assert.DoesNotContain("radioDisplay", Read("Pages", "RttyContest.cshtml"));
        Assert.DoesNotContain("radioDisplay", Read("Pages", "RttyContestWindow.cshtml"));
    }

    [Theory]
    [InlineData("video")]
    [InlineData("flexui", "app", "video")]
    public void Both_panel_scripts_take_auto_start_from_the_saved_setting(params string[] dir)
    {
        var js = Read(["wwwroot", "js", .. dir, "radio-display-ui.js"]);
        Assert.Contains("/api/video/auto-start", js);
        Assert.Contains("data.autoStart", js);
    }

    [Fact]
    public void Settings_page_chooses_the_capture_device_and_auto_start()
    {
        var page = Read("Pages", "Settings.cshtml");
        Assert.Contains("asp-for=\"Settings.VideoCaptureDeviceKey\"", page);
        Assert.Contains("asp-for=\"Settings.VideoAutoStart\"", page);
        var model = Read("Pages", "Settings.cshtml.cs");
        Assert.Contains("current.VideoAutoStart = Settings.VideoAutoStart", model);
        Assert.Contains("VideoDeviceKey.IsPersistableKey(videoKey)", model);
    }

    [Fact]
    public void Experimental_lets_go_of_the_picture_when_the_pop_out_has_it()
    {
        var js = Read("wwwroot", "js", "flexui", "app", "video", "radio-display-ui.js");
        var start = js.IndexOf("function onPopoutReady()", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var body = js.Substring(start, js.IndexOf("\n}", start, StringComparison.Ordinal) - start);
        Assert.Contains("wantStream = false", body);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
