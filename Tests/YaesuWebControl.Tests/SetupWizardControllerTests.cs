using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// The setup wizard writes six settings and nothing else, and only values
/// the Settings page offers. No radio: reconnecting is skipped (null init).
/// </summary>
public class SetupWizardControllerTests
{
    [Fact]
    public async Task Radio_saves_model_port_and_baud_and_leaves_the_rest()
    {
        var (c, s) = New(new ApplicationSettings { RadioModel = "FTdx101MP", SerialPort = "COM3", BaudRate = 38400, BandPlan = "Region2", DxClusterHost = "dx.example" });
        var r = Assert.IsType<OkObjectResult>(await c.Radio(new("FTdx10", " COM7 ", 9600)));
        Assert.Equal("FTdx10", s.Saved!.RadioModel);
        Assert.Equal("COM7", s.Saved.SerialPort);
        Assert.Equal(9600, s.Saved.BaudRate);
        Assert.Equal("Region2", s.Saved.BandPlan);
        Assert.Equal("dx.example", s.Saved.DxClusterHost);
        Assert.Equal(true, Prop(r, "changed"));
        Assert.Equal(true, Prop(r, "restartNeeded"));
    }

    [Fact]
    public async Task A_new_radio_gets_its_standard_roofing_filters()
    {
        var (c, s) = New(new ApplicationSettings { RadioModel = "FTdx101MP", InstalledRoofingFilters = ["6", "7", "8", "9", "A"] });
        await c.Radio(new("FTdx10", "COM7", 38400));
        Assert.Equal(["6", "7", "9"], s.Saved!.InstalledRoofingFilters);
    }

    [Fact]
    public async Task The_same_radio_keeps_its_ticked_filters()
    {
        var (c, s) = New(new ApplicationSettings { RadioModel = "FTdx10", SerialPort = "COM3", InstalledRoofingFilters = ["6", "7", "9", "A"] });
        var r = await c.Radio(new("FTdx10", "COM9", 38400));
        Assert.Equal(["6", "7", "9", "A"], s.Saved!.InstalledRoofingFilters);
        Assert.Equal(false, Prop(Assert.IsType<OkObjectResult>(r), "restartNeeded"));
    }

    [Fact]
    public async Task On_a_new_installation_a_model_change_needs_no_restart()
    {
        var (c, _) = New(new ApplicationSettings { RadioModel = "FTdx101MP" }, firstRun: true);
        var r = Assert.IsType<OkObjectResult>(await c.Radio(new("FT-710", "COM4", 38400)));
        Assert.Equal(false, Prop(r, "restartNeeded"));
    }

    [Fact]
    public async Task Nothing_changed_reports_unchanged()
    {
        var (c, _) = New(new ApplicationSettings { RadioModel = "FTdx10", SerialPort = "COM5", BaudRate = 38400 });
        var r = Assert.IsType<OkObjectResult>(await c.Radio(new("FTdx10", "com5", 38400)));
        Assert.Equal(false, Prop(r, "changed"));
    }

    [Theory]
    [InlineData("IC-7300", "COM3", 38400)]
    [InlineData(null, "COM3", 38400)]
    [InlineData("FTdx10", "", 38400)]
    [InlineData("FTdx10", "   ", 38400)]
    [InlineData("FTdx10", "COM3", 12345)]
    public async Task Values_Settings_does_not_offer_are_refused_and_nothing_saved(string? model, string port, int baud)
    {
        var (c, s) = New(new ApplicationSettings());
        Assert.IsType<BadRequestObjectResult>(await c.Radio(new(model, port, baud)));
        Assert.Null(s.Saved);
    }

    [Fact]
    public async Task Band_plan_saves_only_the_band_plan()
    {
        var (c, s) = New(new ApplicationSettings { RadioModel = "FTdx10", BandPlan = "Region1" });
        Assert.IsType<OkObjectResult>(await c.BandPlan(new("Japan")));
        Assert.Equal("Japan", s.Saved!.BandPlan);
        Assert.Equal("FTdx10", s.Saved.RadioModel);
        Assert.IsType<BadRequestObjectResult>(await New(new ApplicationSettings()).Item1.BandPlan(new("Region9")));
    }

    [Fact]
    public async Task Swr_stop_saves_only_itself_and_refuses_a_limit_out_of_range()
    {
        var (c, s) = New(new ApplicationSettings { BandPlan = "Region2" });
        Assert.True(new ApplicationSettings().SwrStopEnabled);
        Assert.Equal(3.0, new ApplicationSettings().SwrStopLimit);
        Assert.IsType<OkObjectResult>(await c.SwrStop(new(false, 2.5)));
        Assert.False(s.Saved!.SwrStopEnabled);
        Assert.Equal(2.5, s.Saved.SwrStopLimit);
        Assert.Equal("Region2", s.Saved.BandPlan);
        Assert.Equal(2.5, Prop(Assert.IsType<OkObjectResult>(await c.State()), "swrStopLimit"));
        foreach (var bad in new[] { 1.0, 9.0, double.NaN })
            Assert.IsType<BadRequestObjectResult>(await c.SwrStop(new(true, bad)));
    }

    [Fact]
    public async Task State_blanks_values_the_wizard_does_not_offer()
    {
        var (c, _) = New(new ApplicationSettings { RadioModel = "Mystery", SerialPort = "Not Set", BaudRate = 4800, BandPlan = "Region3" }, firstRun: true);
        var r = Assert.IsType<OkObjectResult>(await c.State());
        Assert.Equal("", Prop(r, "radioModel"));
        Assert.Equal("", Prop(r, "serialPort"));
        Assert.Equal(4800, Prop(r, "baudRate"));
        Assert.Equal("Region3", Prop(r, "bandPlan"));
        Assert.Equal(true, Prop(r, "firstRun"));
    }

    [Fact]
    public void The_options_match_the_Settings_page()
    {
        var page = File.ReadAllText(Path.Combine(RepoRoot(), "Pages", "Settings.cshtml"));
        foreach (var m in SetupWizardOptions.Models) Assert.Contains($"<option value=\"{m.Value}\">", page);
        foreach (var b in SetupWizardOptions.Bauds) Assert.Contains($"<option value=\"{b}\">", page);
        foreach (var p in SetupWizardOptions.BandPlans) Assert.Contains($"<option value=\"{p.Value}\">", page);
        Assert.Equal(4800, SetupWizardOptions.SuggestedBaud("FT-817"));
        Assert.Equal(38400, SetupWizardOptions.SuggestedBaud("FTdx10"));
    }

    [Theory]
    [InlineData("FTdx101MP", null, new[] { "6", "7", "8", "9", "A" })]
    [InlineData("FTdx101D", new[] { "8", "4" }, new[] { "6", "7", "9", "8" })]
    [InlineData("FTdx10", new[] { "A", "8" }, new[] { "6", "7", "9", "A" })]
    [InlineData("FTDX3000", new[] { "5" }, new[] { "0", "1", "2", "3", "5" })]
    [InlineData("FT-817", new[] { "A" }, new string[0])]
    public void Roofing_filters_are_the_standard_ones_plus_ticked_optional_ones(string model, string[]? ticked, string[] expected)
    {
        Assert.Equal(expected, RoofingFilters.For(model, ticked));
    }

    [Fact]
    public void Roofing_filters_leave_an_uncovered_model_alone()
    {
        Assert.Null(RoofingFilters.For("FTDX5000MP", ["8"]));
    }

    private static object? Prop(OkObjectResult r, string name) =>
        r.Value!.GetType().GetProperty(name)!.GetValue(r.Value);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static (SetupWizardController, FakeSettings) New(ApplicationSettings s, bool firstRun = false)
    {
        var fake = new FakeSettings(s, firstRun);
        return (new SetupWizardController(fake, null, NullLogger<SetupWizardController>.Instance), fake);
    }

    private sealed class FakeSettings(ApplicationSettings s, bool firstRun) : ISettingsService
    {
        public ApplicationSettings? Saved { get; private set; }
        public bool IsFirstRun => firstRun;
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) { Saved = settings; return Task.CompletedTask; }
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
