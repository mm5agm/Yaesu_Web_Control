using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Xunit;

namespace YaesuWebControl.Tests;

/// <summary>
/// Logger buttons at the top of Home and in the Experimental Apps menu:
/// N1MM Logger+, DXLab, HRD Logbook, N3FJP ACL (Rick W2JAZ, 2026-12-10).
/// </summary>
public class LoggerAppButtonsTests
{
    [Fact]
    public void The_four_loggers_are_listed_once_each()
    {
        Assert.Equal(["n1mm", "dxlab", "hrdlog", "aclog"], LoggerApps.All.Select(a => a.Id));
        Assert.Equal(LoggerApps.All.Count, LoggerApps.All.Select(a => a.Id).Distinct().Count());
        Assert.All(LoggerApps.All, a => Assert.NotEmpty(a.ProcessNames));
    }

    [Fact]
    public void Default_command_lines_are_quoted_and_buttons_start_hidden()
    {
        var s = new ApplicationSettings();
        foreach (var app in LoggerApps.All)
        {
            Assert.StartsWith("\"", app.DefaultCommandLine);
            Assert.EndsWith(".exe\"", app.DefaultCommandLine);
            Assert.Equal(app.DefaultCommandLine, LoggerApps.CommandLine(s, app));
            Assert.False(LoggerApps.Show(s, app));
        }
    }

    [Fact]
    public void Each_logger_reads_and_writes_its_own_settings()
    {
        var s = new ApplicationSettings();
        foreach (var app in LoggerApps.All)
        {
            LoggerApps.SetCommandLine(s, app, $"\"C:\\{app.Id}.exe\"");
            LoggerApps.SetShow(s, app, true);
        }
        foreach (var app in LoggerApps.All)
        {
            Assert.Equal($"\"C:\\{app.Id}.exe\"", LoggerApps.CommandLine(s, app));
            Assert.True(LoggerApps.Show(s, app));
        }
    }

    [Theory]
    [InlineData("N1MM", "n1mm")]
    [InlineData("aclog", "aclog")]
    [InlineData("calc", null)]
    [InlineData(null, null)]
    public void Find_by_id_ignores_case_and_rejects_others(string? id, string? expected)
        => Assert.Equal(expected, LoggerApps.Find(id)?.Id);

    [Fact]
    public void A_missing_program_counts_as_not_set_up()
    {
        Assert.False(ExternalAppsController.CommandLineFound(""));
        Assert.False(ExternalAppsController.CommandLineFound(@"""C:\No Such Folder\nothing.exe"""));
        var real = Environment.ProcessPath!;
        Assert.True(ExternalAppsController.CommandLineFound($"\"{real}\" --arg"));
    }

    [Fact]
    public void Buttons_are_hidden_in_docker_and_shown_on_both_views()
    {
        Assert.Contains("LoggerButtons = canLaunchApps", Read("Pages/Index.cshtml.cs"));
        Assert.Contains("data-logger-app=\"@logger.Id\"", Read("Pages/Index.cshtml"));
        Assert.Contains("/js/apps/logger-apps.js", Read("Pages/Index.cshtml"));
        Assert.Contains("logger = true", Read("Pages/FlexPartials/_FlexToolbar.cshtml"));
        Assert.Contains("/js/apps/logger-apps.js", Read("Pages/FlexPartials/_FlexScripts.cshtml"));
        Assert.Contains("window.launchLoggerApp", Read("wwwroot/js/flexui/app/ui/vfo-key-buttons.js"));
    }

    [Fact]
    public void Not_set_up_offers_application_setup()
    {
        Assert.Contains("id=\"loggerButtons\"", Read("Pages/ApplicationSetup.cshtml"));
        Assert.Equal("/ApplicationSetup#loggerButtons", ExternalAppsController.LoggerSetupUrl);
        Assert.Contains("data.setup", Read("wwwroot/js/apps/logger-apps.js"));
    }

    [Fact]
    public void Radio_page_has_the_ticked_loggers_as_lamp_keys()
    {
        // Rick W2JAZ asked; Colin agreed 2026-12-10. Hidden until ticked Show.
        var page = Read("Pages/RadioPanel.cshtml");
        Assert.Contains("loggers: @Html.Raw", page);
        Assert.Contains("Model.LoggerButtons", page);
        Assert.Contains("/js/apps/logger-apps.js", page);
        Assert.Contains("addLoggerKeys(root, cfg.loggers", Read("wwwroot/js/ui/radio-panel-yaesu.js"));
        Assert.Contains(".rp-lamp", Read("wwwroot/js/apps/logger-apps.js"));
    }

    [Fact]
    public void Logger_messages_use_the_styled_box_not_browser_popups()
    {
        // confirm()/alert() always say "localhost:8080 says" (Colin, 2026-12-10).
        var js = Read("wwwroot/js/apps/logger-apps.js");
        Assert.Contains("showModal()", js);
        Assert.DoesNotMatch(@"(?<![\w.])(confirm|alert)\(", js);
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(RepoRoot(), path));

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }
}
