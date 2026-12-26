using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The SQ command's P2 in each model's CAT manual (docs/manuals): 000-100 on
// some, 000-255 on the others. The Squelch sliders and SetSquelch use it.
public sealed class SquelchRangeTests
{
    [Theory]
    [InlineData("FTdx101MP", 100)]
    [InlineData("FTdx101D", 100)]
    [InlineData("FTdx10", 100)]
    [InlineData("FT-710", 100)]
    [InlineData("FT-991A", 100)]
    [InlineData("FTDX3000", 255)]
    [InlineData("FTDX1200", 255)]
    [InlineData("FTDX5000MP", 255)]
    [InlineData("FTDX5000D", 255)]
    [InlineData("FTX-1", 255)]
    public void SquelchMax_IsTheTopOfTheRadiosSqCommand(string model, int max) =>
        Assert.Equal(max, RadioCapabilities.SquelchMax(model));
}
