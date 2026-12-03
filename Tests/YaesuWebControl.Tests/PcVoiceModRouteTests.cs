using Yaesu_Web_Control.Services.VoiceKeyer;

namespace YaesuWebControl.Tests;

/// <summary>
/// A Yaesu takes transmit audio from the mic or the rear/USB input, not both,
/// so the PC voice keyer switches the mode's source to USB for a message and
/// puts it back after. These pin which items it touches on each radio.
/// </summary>
public class PcVoiceModRouteTests
{
    [Theory]
    [InlineData("FTdx101MP", "USB", "SSB MOD SOURCE=REAR", "REAR SELECT=USB")]
    [InlineData("FTdx101MP", "LSB", "SSB MOD SOURCE=REAR", "REAR SELECT=USB")]
    [InlineData("FTdx101D", "AM", "AM MOD SOURCE=REAR", "REAR SELECT=USB")]
    [InlineData("FTdx101MP", "FM", "FM MOD SOURCE=REAR", "REAR SELECT=USB")]
    [InlineData("FTdx10", "USB", "SSB MOD SOURCE=REAR", "REAR SELECT=USB")]
    [InlineData("FTdx10", "FM-N", "FM MOD SOURCE=REAR", "REAR SELECT=USB")]
    public void TheFtdx101AndFtdx10SetModSourceRearAndRearSelectUsb(string model, string mode, string first, string second)
    {
        var steps = PcVoiceModRoute.For(model, mode);
        Assert.NotNull(steps);
        Assert.Equal(new[] { first, second }, steps!.Select(s => $"{s.Item.Function}={s.WantText}"));
        Assert.All(steps, s => Assert.Equal($"MODE {PcVoiceModRoute.ModeGroup(mode)}", s.Item.Group));
    }

    [Theory]
    [InlineData("USB")]
    [InlineData("AM")]
    [InlineData("FM")]
    public void TheFt710SetsModSourceUsb(string mode)
    {
        var steps = PcVoiceModRoute.For("FT-710", mode);
        Assert.NotNull(steps);
        var s = Assert.Single(steps!);
        Assert.Equal("MOD SOURCE", s.Item.Function);
        Assert.Equal("USB", s.WantText);
    }

    [Theory]
    [InlineData("USB", "SSB MIC SELECT")]
    [InlineData("AM", "AM MIC SELECT")]
    [InlineData("FM", "FM MIC SELECT")]
    public void TheFt991aSetsMicSelectRear(string mode, string function)
    {
        var s = Assert.Single(PcVoiceModRoute.For("FT-991A", mode)!);
        Assert.Equal(function, s.Item.Function);
        Assert.Equal("REAR", s.WantText);
    }

    [Theory]
    [InlineData("FT-891", "USB")]      // no menu table: the operator's setup is trusted
    [InlineData("", "USB")]
    [InlineData("FTdx101MP", "CW")]    // not a voice mode
    [InlineData("FTdx101MP", "DATA-U")]
    public void NothingIsChangedWithoutATableOrOutsideAVoiceMode(string model, string mode)
    {
        Assert.Null(PcVoiceModRoute.For(model, mode));
    }

    [Fact]
    public void TheRawValueKeepsTheWidthOfTheRadiosAnswer()
    {
        var step = PcVoiceModRoute.For("FTdx101MP", "USB")![0];
        Assert.Equal("1", PcVoiceModRoute.RawFor(step.Item, step.Want, "0"));
    }
}
