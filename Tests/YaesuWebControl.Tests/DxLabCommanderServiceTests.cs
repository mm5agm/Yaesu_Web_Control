using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.Loggers.DxLab;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.DxLab;
using Yaesu_Web_Control.Services.Loggers;

namespace YaesuWebControl.Tests;

/// <summary>
/// The DXLab Commander stand-in (Rick W2JAZ, 2026-12-08: DXKeeper logged a
/// 20 m CW QSO as 40 m because Commander couldn't open the radio). The DDE
/// protocol itself is tested in core (CommanderDdeServerTests); these check
/// YWC's settings, the spot-call path and the modes DXLab may set.
/// </summary>
[Collection("DXLab DDE")]
public class DxLabCommanderServiceTests
{
    [Fact]
    public void OffByDefault_TuneAndSpotCallsOnceTurnedOn()
    {
        var s = new ApplicationSettings();
        Assert.False(s.DxLabCommanderEnabled);
        Assert.True(s.DxLabCommanderAllowTune);
        Assert.True(s.DxKeeperSendSpotCalls);
    }

    [Theory]
    [InlineData("CW-U", "CW-U")]
    [InlineData("cw-l", "CW-L")]
    [InlineData("RTTY-L", "RTTY-L")]
    [InlineData("DATA-U", "DATA-U")]
    [InlineData("USB", "USB")]
    [InlineData("WFM", null)]
    [InlineData("C4FM", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void OnlyModesYwcCanSet_AreSet(string? appMode, string? expected) =>
        Assert.Equal(expected, YwcCommanderRadio.SettableMode(appMode));

    [Fact]
    public void SpotCall_NotWantedWhenOff_FalseWhenNotRunning()
    {
        var s = new ApplicationSettings();
        var service = new DxLabCommanderService(new StillRadio(), new FakeSettings(s), NullLogger<DxLabCommanderService>.Instance);

        Assert.Null(service.SendSpotCall("DL1ABC"));
        s.DxLabCommanderEnabled = true;
        Assert.False(service.SendSpotCall("DL1ABC"));
        s.DxKeeperSendSpotCalls = false;
        Assert.Null(service.SendSpotCall("DL1ABC"));
    }

    [Fact]
    public async Task LoggerCallsign_ListsDxKeeper_AndSaysWhenTheStandInIsntRunning()
    {
        var s = new ApplicationSettings { DxLabCommanderEnabled = true };
        var settings = new FakeSettings(s);
        var dx = new DxLabCommanderService(new StillRadio(), settings, NullLogger<DxLabCommanderService>.Instance);
        var service = new LoggerCallsignService(settings, NullLogger<LoggerCallsignService>.Instance, dxLab: dx);

        Assert.True(service.DxKeeperEnabled);
        var r = await service.SendCallsignAsync("dl1abc");
        Assert.False(r.Sent);
        Assert.Equal("The DXLab Commander stand-in isn't running", r.Message);

        s.DxKeeperSendSpotCalls = false;
        Assert.False(service.DxKeeperEnabled);
    }

    [Fact]
    public async Task TurningItOn_StartsTheStandIn_AndASpotCallIsQueued()
    {
        if (!OperatingSystem.IsWindows()) return;
        var s = new ApplicationSettings { DxLabCommanderEnabled = true };
        using var service = new DxLabCommanderService(new StillRadio(), new FakeSettings(s), NullLogger<DxLabCommanderService>.Instance);
        await service.StartAsync(default);
        try
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            while (!service.Status.Running && service.Status.Error is null && DateTime.UtcNow < until)
                await Task.Delay(50);
            if (service.Status.Error is { } why && why.Contains("already running")) return; // real Commander on this PC
            Assert.True(service.Status.Running, service.Status.Error);
            Assert.True(service.SendSpotCall("DL1ABC"));

            s.DxLabCommanderEnabled = false;
            until = DateTime.UtcNow.AddSeconds(10);
            while (service.Status.Running && DateTime.UtcNow < until) await Task.Delay(50);
            Assert.False(service.Status.Running);
        }
        finally
        {
            await service.StopAsync(default);
        }
    }

    [Fact]
    public void ASpotCall_TakesTheRadiosFrequencyAndMode()
    {
        // On the bench DXKeeper filled no mode when it got the call alone.
        var s = new ApplicationSettings { DxLabCommanderEnabled = true };
        var service = new DxLabCommanderService(new StillRadio(), new FakeSettings(s), NullLogger<DxLabCommanderService>.Instance);
        var radio = service.SafeSnapshot();
        Assert.Equal(
            "004newentry<entrycallsign:5>W2JAZ<entryfreq:9>14025.000<entrymode:2>CW",
            CommanderDde.NewEntryCommand("W2JAZ", radio.RxHz, radio.Mode));
    }

    [Fact]
    public void ARadioThatThrows_StillLetsTheCallGo()
    {
        var s = new ApplicationSettings { DxLabCommanderEnabled = true };
        var service = new DxLabCommanderService(new ThrowingRadio(), new FakeSettings(s), NullLogger<DxLabCommanderService>.Instance);
        Assert.Equal(CommanderSnapshot.Empty, service.SafeSnapshot());
    }

    private sealed class ThrowingRadio : ICommanderRadio
    {
        public CommanderSnapshot Snapshot() => throw new InvalidOperationException("radio gone");
        public void RequestTune(long hz, string? appMode) => throw new InvalidOperationException("no tuning in this test");
    }

    private sealed class StillRadio : ICommanderRadio
    {
        public CommanderSnapshot Snapshot() => new(14_025_000, 0, false, "CW-U", "FTdx101MP", false, DateTime.UtcNow);
        public void RequestTune(long hz, string? appMode) => throw new InvalidOperationException("no tuning in this test");
    }

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
