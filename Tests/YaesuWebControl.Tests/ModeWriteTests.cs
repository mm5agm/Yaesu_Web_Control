using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// POST /api/cat/mode/{a|b} takes the MD P2 code. A mode name used to be sent
// as it stood ("MD0DATA-L;"), the radio ignored it, and the reply and the app's
// state said the mode had changed.
public sealed class ModeWriteTests
{
    [Theory]
    [InlineData("1", '1')]
    [InlineData("8", '8')]
    [InlineData("C", 'C')]
    [InlineData("c", 'C')]
    public void ModeCodeFor_AcceptsACodeTheModelUses(string mode, char expected)
        => Assert.Equal(expected, CatCommands.ModeCodeFor(mode, "FT-991A"));

    [Theory]
    [InlineData("DATA-L")]
    [InlineData("USB")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("G")]
    [InlineData("12")]
    [InlineData(null)]
    public void ModeCodeFor_RejectsNamesAndUnknownCodes(string? mode)
        => Assert.Null(CatCommands.ModeCodeFor(mode, "FT-991A"));

    [Fact]
    public void CheckModeReadback_AppliedWhenTheRadioReportsTheWrittenMode()
    {
        Assert.Equal(CatCommands.ModeWriteOutcome.Applied,
            CatCommands.CheckModeReadback('8', "MD08;", "FT-991A", out var actual));
        Assert.Equal("DATA-L", actual);
    }

    [Fact]
    public void CheckModeReadback_NotAppliedWhenTheRadioStaysInAnotherMode()
    {
        Assert.Equal(CatCommands.ModeWriteOutcome.NotApplied,
            CatCommands.CheckModeReadback('8', "MD0C;", "FT-991A", out var actual));
        Assert.Equal("DATA-U", actual);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("?;")]
    [InlineData("MD0")]
    [InlineData("MD0G;")]
    public void CheckModeReadback_NoAnswerWhenThereIsNothingToParse(string? readback)
    {
        Assert.Equal(CatCommands.ModeWriteOutcome.NoAnswer,
            CatCommands.CheckModeReadback('8', readback, "FT-991A", out var actual));
        Assert.Null(actual);
    }

    [Fact]
    public void CheckModeReadback_ReadsCodeEAsC4fmOnTheFt991aAndPskElsewhere()
    {
        Assert.Equal(CatCommands.ModeWriteOutcome.Applied, CatCommands.CheckModeReadback('E', "MD0E;", "FT-991A", out var a));
        Assert.Equal("C4FM", a);
        Assert.Equal(CatCommands.ModeWriteOutcome.Applied, CatCommands.CheckModeReadback('E', "MD0E;", "FTdx101MP", out var b));
        Assert.Equal("PSK", b);
    }

    [Theory]
    [InlineData("CW-U", true)]
    [InlineData("CW-L", true)]
    [InlineData("DATA-U", false)]
    [InlineData("USB", false)]
    [InlineData("RTTY-L", false)]
    [InlineData(null, false)]
    public void ModeHasApf_OnlyInCw(string? mode, bool expected)
        => Assert.Equal(expected, CatCommands.ModeHasApf(mode));
}
