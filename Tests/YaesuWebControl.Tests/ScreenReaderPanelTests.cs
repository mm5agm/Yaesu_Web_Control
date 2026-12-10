namespace YaesuWebControl.Tests;

/// <summary>
/// The Radio panel and the RTTY Contest page speak to screen readers
/// (Colin, 2026-11-22: "Do it through core so both apps get it"). Both get
/// it from core/js/ui/sr-announce.js; this checks the two views still use it
/// and keep their labels, so a refactor can't drop it quietly. IWC has the
/// same test.
/// </summary>
public class ScreenReaderPanelTests
{
    private static string Core(params string[] parts) =>
        File.ReadAllText(Path.Combine([RepoRoot(), "core", "js", .. parts]));

    [Fact]
    public void The_announcer_is_in_core()
    {
        var js = Core("ui", "sr-announce.js");
        Assert.Contains("export function createRadioAnnouncer", js);
        Assert.Contains("export function liveRegion", js);
        Assert.Contains("aria-live", js);
    }

    [Fact]
    public void The_radio_panel_speaks_and_labels()
    {
        var js = Core("radio-panel", "radio-panel.js");
        Assert.Contains("from '../ui/sr-announce.js'", js);
        foreach (var call in new[] { "sr.frequency(", "sr.mode(", "sr.tx(", "sr.selected(", "sr.split(", "sr.outOfBand(" })
            Assert.Contains(call, js);
        Assert.Contains("'aria-pressed'", js);
        Assert.Contains("role', 'slider'", js);
    }

    [Fact]
    public void The_contest_page_speaks_and_labels()
    {
        var js = Core("rtty-contest", "contest-view.js");
        Assert.Contains("from '../ui/sr-announce.js'", js);
        foreach (var call in new[] { "sr?.frequency(", "sr?.mode(", "sr?.tx(", "sr?.selected(" })
            Assert.Contains(call, js);
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }
}
