using System.Text.RegularExpressions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// A user who can't connect should land on the setup wizard, not on the
// long Settings page. The COM port failures at start-up open it, the pages'
// "COM port error" overlay links to it, and the tray has a Setup wizard item.
// A radio that is switched off still opens Settings: the port works there.
public class SetupWizardRouteTests
{
    [Fact]
    public void The_setup_url_is_the_wizard_on_this_host()
    {
        Assert.Equal("http://localhost:8080/setup", LaunchPage.SetupAt("http://localhost:8080"));
        Assert.Equal("http://localhost:8081/setup", LaunchPage.SetupAt("http://localhost:8081/"));
    }

    [Fact]
    public void Port_failures_at_start_up_open_the_wizard_and_radio_off_opens_settings()
    {
        string src = Read("Services/RadioInitializationService.cs");
        // No port, the port won't open, initialisation threw, fatal error.
        Assert.Equal(4, Regex.Matches(src, @"OpenOnce\(LaunchPage\.SetupAt\(_portInfo\.RootUrl\)\)").Count);
        // Only the radio-off branch still opens Settings.
        Assert.Single(Regex.Matches(src, @"OpenOnce\(\$""\{_portInfo\.RootUrl\}/Settings""\)"));
        int radioOff = src.IndexOf("AppStatus.InitializationStatus = \"radio_off\"", StringComparison.Ordinal);
        int settings = src.IndexOf("/Settings\")", StringComparison.Ordinal);
        Assert.True(radioOff > 0 && settings > radioOff, "the Settings link belongs to the radio-off branch");
    }

    [Theory]
    [InlineData("wwwroot/js/ui/site.js")]
    [InlineData("wwwroot/js/flexui/site.js")]
    public void The_pages_send_a_port_error_to_the_wizard(string file)
    {
        string js = Read(file);
        Assert.Contains("window.location.href = \"/setup\";", js);
        Assert.DoesNotContain("window.location.href = \"/Settings\";", js);
        // Someone already on Settings is left there to fix it by hand.
        Assert.Contains("path === \"/settings\" || path === \"/setup\"", js);
        Assert.Contains("<a href='/setup' id='initErrorSetupLink'", js);
        Assert.Contains("Run the setup wizard", js);
        Assert.Contains("<a href='/Settings'", js);
    }

    // Most users never find the tray icon, so Settings has the wizard as the
    // first thing in its tab row: a link, outside the tab list.
    [Fact]
    public void Settings_has_a_setup_wizard_tab_before_the_tabs()
    {
        string page = Read("Pages/Settings.cshtml");
        int link = page.IndexOf("<a href=\"/setup\" id=\"settingsSetupWizardTab\"", StringComparison.Ordinal);
        int nav = page.IndexOf("<nav id=\"settingsTabs\"", StringComparison.Ordinal);
        Assert.True(link > 0, "Setup wizard tab missing");
        Assert.True(nav > link, "the wizard tab comes before the tab list, not inside it");
        Assert.Contains("<span>Setup wizard</span>", page);
    }

    [Theory]
    [InlineData("Services/SystemTrayService.cs", "new ToolStripMenuItem(\"Setup wizard\"")]
    [InlineData("Services/MacSystemTrayService.cs", "new NativeMenuItem(\"Setup wizard\")")]
    public void The_tray_menu_opens_the_wizard(string file, string item)
    {
        string src = Read(file);
        Assert.Contains(item, src);
        Assert.Contains("LaunchPage.SetupAt(_portInfo.RootUrl)", src);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(FindRepoRoot(), file));

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
