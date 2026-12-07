using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

// RSP gain validation and the overload guard base. API calls need a bench check.
public sealed class SdrGainTests
{
    [Theory]
    [InlineData(GainMode.Guard, 40, 0, true)]
    [InlineData(GainMode.Agc, 20, 9, true)]
    [InlineData(GainMode.Fixed, 59, 4, true)]
    [InlineData(GainMode.Fixed, 19, 0, false)]
    [InlineData(GainMode.Fixed, 60, 0, false)]
    [InlineData(GainMode.Fixed, 40, -1, false)]
    [InlineData(GainMode.Fixed, 40, 10, false)]
    [InlineData((GainMode)3, 40, 0, false)]
    public void IsValid_FollowsTheRsp1bRanges(GainMode mode, int grDb, int lna, bool valid)
        => Assert.Equal(valid, new GainSettingsPayload(mode, grDb, lna).IsValid);

    [Fact]
    public void Default_IsWhatYwcRanBefore()
        => Assert.Equal(new GainSettingsPayload(GainMode.Guard, OverloadGainPolicy.StartGrDb, 0), GainSettingsPayload.Default);

    [Fact]
    public void GainFor_ReadsThePerVfoFields()
    {
        var s = new ApplicationSettings { SdrGainModeA = 1, SdrGrDbA = 30, SdrLnaStateA = 3, SdrGainModeB = 2, SdrGrDbB = 50, SdrLnaStateB = 7 };
        Assert.Equal(new GainSettingsPayload(GainMode.Fixed, 30, 3), SdrManager.GainFor("A", s));
        Assert.Equal(new GainSettingsPayload(GainMode.Agc, 50, 7), SdrManager.GainFor("B", s));
    }

    [Fact]
    public void GainFor_FallsBackToTheDefault_WhenStoredValuesAreNotValid()
    {
        var s = new ApplicationSettings { SdrGrDbA = 5, SdrLnaStateB = 99 };
        Assert.Equal(GainSettingsPayload.Default, SdrManager.GainFor("A", s));
        Assert.Equal(GainSettingsPayload.Default, SdrManager.GainFor("B", s));
    }

    [Fact]
    public void Guard_StepsFromTheChosenBase_AndReturnsToIt()
    {
        var p = new OverloadGainPolicy();
        p.Reset(30);
        var t = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(30, p.BaseGrDb);
        Assert.Equal(33, p.OnOverload(t));
        Assert.Equal(30, p.OnTick(t + OverloadGainPolicy.QuietBeforeStepDown + TimeSpan.FromSeconds(1), overloaded: false));
        Assert.Null(p.OnTick(t + TimeSpan.FromMinutes(5), overloaded: false)); // already at the base
    }

    [Fact]
    public void Guard_BaseIsKeptInsideTheRange()
    {
        var p = new OverloadGainPolicy();
        p.Reset(5);
        Assert.Equal(GainSettingsPayload.MinGrDb, p.GrDb);
        p.Reset(500);
        Assert.Equal(OverloadGainPolicy.MaxGrDb, p.GrDb);
    }
}
