using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.QuickSettings;
using Xunit;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Rtty;

namespace YaesuWebControl.Tests;

/// <summary>Quick settings: the API, and switching off the RTTY mode hold with the tuner open.</summary>
public class QuickSettingsTests
{
    private readonly ApplicationSettings _s = new() { SerialPort = "COM3" };
    private readonly FakeSettings _store;
    private readonly List<(string Name, object Value)> _told = [];
    private readonly QuickSettingsController _c;

    public QuickSettingsTests()
    {
        _store = new FakeSettings(_s);
        _c = new QuickSettingsController(_store, (n, v) => _told.Add((n, v)));
    }

    private static List<string> Ids(IActionResult r) =>
        ((IReadOnlyList<QuickSwitchState>)((OkObjectResult)r).Value!).Select(x => x.Id).ToList();

    [Fact]
    public async Task A_change_is_saved_and_every_page_is_told()
    {
        Assert.Contains("auto-mode", Ids(await _c.Get()));
        Assert.IsType<OkObjectResult>(await _c.Set(new("auto-mode", false)));
        Assert.False(_s.AutoModeChangeOnTune);
        Assert.Equal(1, _store.Saves);
        var (name, value) = Assert.Single(_told);
        Assert.Equal("QuickSetting", name);
        Assert.Equal("{\"id\":\"auto-mode\",\"on\":false}", System.Text.Json.JsonSerializer.Serialize(value));
    }

    [Fact]
    public async Task Neither_on_nor_off_and_an_unknown_switch_are_refused()
    {
        Assert.IsType<BadRequestObjectResult>(await _c.Set(new("auto-mode", null)));
        Assert.IsType<NotFoundObjectResult>(await _c.Set(new("swr-stop", false)));
        Assert.Equal(0, _store.Saves);
        Assert.Empty(_told);
    }

    [Fact]
    public async Task Only_what_this_setup_has_is_listed()
    {
        _s.TxAlertEnabled = false;
        _s.AcLogEnabled = _s.DxLabCommanderEnabled = false;
        var ids = Ids(await _c.Get());
        Assert.DoesNotContain("alc-alert", ids);
        Assert.DoesNotContain("n3fjp-spots", ids);
        Assert.DoesNotContain("dxkeeper-spots", ids);
        _s.TxAlertEnabled = _s.AcLogEnabled = _s.DxLabCommanderEnabled = true;
        ids = Ids(await _c.Get());
        Assert.Contains("alc-alert", ids);
        Assert.Contains("n3fjp-spots", ids);
        Assert.Contains("dxkeeper-spots", ids);
    }

    [Theory]
    [InlineData("FTdx101MP", true)]
    [InlineData("FTdx10", false)]
    public async Task Sound_follows_the_VFO_is_for_the_radios_that_can_mute(string radio, bool listed)
    {
        _s.RadioModel = radio;
        Assert.Equal(listed, Ids(await _c.Get()).Contains("sound-vfo"));
    }

    /// <summary>Every switch must change the setting it reads, and no other switch's.</summary>
    [Fact]
    public void Each_switch_changes_its_own_setting_only()
    {
        foreach (var x in QuickSettingsController.Switches.All)
        {
            var s = new ApplicationSettings();
            var before = QuickSettingsController.Switches.All.Select(y => y.Get(s)).ToList();
            x.Set(s, !x.Get(s));
            var changed = QuickSettingsController.Switches.All.Where((y, i) => y.Get(s) != before[i]).Select(y => y.Id);
            Assert.Equal([x.Id], changed);
        }
    }

    [Fact]
    public async Task Switched_off_with_the_tuner_open_the_RTTY_mode_is_let_go()
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.ModeA = "USB";
        var tuner = new RttyTunerModeService(null!, null!, state, _store, null!, null!,
            NullLogger<RttyTunerModeService>.Instance);
        // As it is after the tuner has put the radio in RTTY.
        typeof(RttyTunerModeService).GetField("_heldMode", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(tuner, "RTTY-L");
        _s.RttyTunerSetMode = false;
        Assert.Null(await tuner.ReassertAsync());
        Assert.Null(tuner.HeldMode);
        Assert.False(tuner.IsOn);
        Assert.Equal("USB", state.ModeA);
    }

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public int Saves { get; private set; }
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) { Saves++; return Task.CompletedTask; }
        public ApplicationSettings GetCachedSettings() => s;
        public void Dispose() { }
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
    }
}
