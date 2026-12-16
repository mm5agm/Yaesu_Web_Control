using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FT-991A as its own model rather than a radio posing as an FT-710.
// Every expectation here comes from the FT-991A CAT manual
// (docs/manuals/FT-991A_CAT_OM_ENG_1711-D.pdf); none of it is bench-verified
// until a 991A owner has run it. What these tests hold is that the gates say
// what the manual says, and that the existing models are left exactly as they
// were.
public sealed class Ft991aCapabilityTests
{
    private static readonly string[] OtherModels =
        { "FTdx101MP", "FTdx101D", "FTdx10", "FT-710", "FTDX3000", "FTDX5000MP", "FTDX5000D" };

    // MD code E is C4FM on the 991A and PSK everywhere else. Reading a C4FM
    // signal as PSK would label a digital-voice FM signal as a data mode.
    [Fact]
    public void ModeCodeE_IsC4fm_OnTheFt991a()
    {
        Assert.Equal("C4FM", CatCommands.ModeFromCode('E', "FT-991A"));
        Assert.Equal("C4FM", CatCommands.ParseMode("MD0E;", "FT-991A"));
    }

    [Fact]
    public void ModeCodeE_StaysPsk_OnEveryOtherModel()
    {
        foreach (var model in OtherModels)
            Assert.Equal("PSK", CatCommands.ModeFromCode('E', model));
        Assert.Equal("PSK", CatCommands.ModeFromCode('E', null));
        Assert.Equal("PSK", CatCommands.ParseMode("MD0E;"));
    }

    [Fact]
    public void C4fm_IsSentAsCodeE()
        => Assert.Equal("MD0E;", CatCommands.FormatMode("C4FM", isSubVfo: false));

    // EX139 / EX140: 144 and 430 MHz top out at 50 W; HF and 6 m are 100 W.
    [Theory]
    [InlineData(14_074_000L, 100)]
    [InlineData(50_313_000L, 100)]
    [InlineData(144_300_000L, 50)]
    [InlineData(432_200_000L, 50)]
    public void MaxPowerWattsAt_DropsTo50_On2mAnd70cm(long hz, int expected)
        => Assert.Equal(expected, RadioCapabilities.MaxPowerWattsAt("FT-991A", hz));

    [Fact]
    public void MaxPowerWattsAt_MatchesMaxPowerWatts_OnEveryOtherModel()
    {
        foreach (var model in OtherModels)
            Assert.Equal(RadioCapabilities.MaxPowerWatts(model),
                         RadioCapabilities.MaxPowerWattsAt(model, 144_300_000L));
    }

    // No RM9 in the 991A's meter table; polling it every 2 s would only
    // collect "?;" answers.
    [Fact]
    public void Ft991a_HasNoTemperatureMeter_AndIsNotPolledForOne()
    {
        Assert.False(RadioCapabilities.HasPaTemperatureMeter("FT-991A"));
        Assert.False(RadioCapabilities.PollsTemperature("FT-991A"));
    }

    [Fact]
    public void TemperaturePoll_IsUnchanged_OnEveryOtherModel()
    {
        foreach (var model in OtherModels)
            Assert.True(RadioCapabilities.PollsTemperature(model), model);
    }

    [Fact]
    public void Ft991a_HasNoRoofingFilterCommand()
    {
        Assert.False(RadioCapabilities.HasRoofingFilterCat("FT-991A"));
        Assert.False(RadioCapabilities.HasRoofingFilterCat("FT-710"));
        Assert.True(RadioCapabilities.HasRoofingFilterCat("FTdx101MP"));
        Assert.True(RadioCapabilities.HasRoofingFilterCat("FTdx10"));
        Assert.True(RadioCapabilities.HasRoofingFilterCat("FTDX3000"));
    }

    // No ST: split is FT alone, as on the FTDX3000.
    [Fact]
    public void Ft991a_DrivesSplitWithFtOnly_LikeTheFtdx3000()
    {
        Assert.True(RadioCapabilities.SplitViaFtOnly("FT-991A"));
        Assert.True(RadioCapabilities.SplitViaFtOnly("FTDX3000"));
        Assert.False(RadioCapabilities.SplitViaFtOnly("FTdx10"));
        Assert.False(RadioCapabilities.SplitViaFtOnly("FT-710"));
        Assert.False(RadioCapabilities.SplitViaFtOnly("FTdx101MP"));
    }

    // No VS and no FR: the receive VFO cannot be chosen over CAT.
    [Fact]
    public void Ft991a_CannotSelectItsReceiveVfo()
    {
        Assert.False(RadioCapabilities.CanSelectRxVfo("FT-991A"));
        foreach (var model in OtherModels)
            Assert.True(RadioCapabilities.CanSelectRxVfo(model), model);
    }

    // 470 MHz is what makes the VFO display nine digits wide on this model
    // only (site.js vfoDigitCount); every other model must stay under 100 MHz
    // or its display would gain a leading zero.
    [Fact]
    public void OnlyTheFt991a_ReachesAbove100MHz()
    {
        Assert.Equal(470_000_000L, RadioCapabilities.FrequencyRangeHz("FT-991A").MaxHz);
        foreach (var model in OtherModels)
            Assert.True(RadioCapabilities.FrequencyRangeHz(model).MaxHz < 100_000_000L, model);
    }

    // SH widths, from the 991A manual's SH table. The Narrow and Wide columns
    // are merged: a code in both columns means the same width in both.
    [Theory]
    [InlineData("USB", 1, 200)]
    [InlineData("USB", 6, 1350)]
    [InlineData("USB", 9, 1800)]
    [InlineData("USB", 14, 2400)]
    [InlineData("LSB", 21, 3200)]
    [InlineData("CW-U", 1, 50)]
    [InlineData("CW-U", 10, 500)]
    [InlineData("CW-U", 11, 800)]
    [InlineData("CW-L", 17, 3000)]
    [InlineData("RTTY-L", 12, 1200)]
    [InlineData("DATA-U", 16, 2400)]
    public void IfWidth_MatchesTheManualsShTable(string mode, int code, int hz)
        => Assert.Equal(hz, YaesuIfWidth.HzFor("FT-991A", mode, code));

    [Theory]
    [InlineData("USB", 0)]    // default: 1500 or 2400 depending on NARROW
    [InlineData("USB", 22)]   // past the end of the SSB column
    [InlineData("CW-U", 18)]  // past the end of the CW column
    [InlineData("C4FM", 9)]   // no IF width in FM modes
    public void IfWidth_IsUnknown_WhereTheManualGivesNoSingleAnswer(string mode, int code)
        => Assert.Null(YaesuIfWidth.HzFor("FT-991A", mode, code));

    // SH set: SH P1 P2P2; on the 991A, with no fixed '0' before the code.
    [Fact]
    public void IfWidthSet_HasNoFixedZero_OnTheFt991a()
    {
        Assert.Equal("SH014;", CatCommands.FormatIfWidth("FT-991A", "0", 14, null));
        Assert.Equal("SH003;", CatCommands.FormatIfWidth("FT-991A", "0", 3, null));
    }

    // The CAT manuals of these give the same short SH and IS as the 991A's.
    private static readonly string[] ShortFormModels =
        { "FTDX3000", "FTDX1200", "FTDX5000MP", "FTDX5000D" };

    [Fact]
    public void IfWidthAndShiftSet_HaveNoFixedZero_OnTheOlderFtdxModels()
    {
        foreach (var model in ShortFormModels)
        {
            Assert.Equal("SH014;", CatCommands.FormatIfWidth(model, "0", 14, null));
            Assert.Equal("IS0-0240;", CatCommands.FormatIfShift(model, "0", -240));
        }
    }

    [Fact]
    public void IfWidthSet_IsUnchanged_OnEveryOtherModel()
    {
        foreach (var model in OtherModels)
        {
            if (ShortFormModels.Contains(model)) continue;
            Assert.Equal("SH0014;", CatCommands.FormatIfWidth(model, "0", 14, null));
            Assert.Equal("SH1003;", CatCommands.FormatIfWidth(model, "1", 3, null));
        }
    }

    // A tester's diagnostics log showed IfWidthA "1;": the 991A's answer was
    // read one character too far along.
    [Theory]
    [InlineData("SH014;", "14")]
    [InlineData("SH009;", "9")]
    [InlineData("SH000;", "0")]
    public void IfWidthAnswer_ReadsTheTwoDigitCode_OnTheFt991a(string answer, string code)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = "FT-991A";
        dispatcher.DispatchMessage(answer);
        Assert.Equal(code, state.IfWidthA);
    }

    [Theory]
    [InlineData("SH0014;", "14")]
    [InlineData("SH0009;", "9")]
    [InlineData("SH0000;", "0")]
    public void IfWidthAnswer_StillReadsTheFixedZeroForm(string answer, string code)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        dispatcher.DispatchMessage(answer);
        Assert.Equal(code, state.IfWidthA);
    }

    // IS has the same missing '0' as SH; the manual's own example is IS0+1000.
    [Fact]
    public void IfShiftSet_HasNoFixedZero_OnTheFt991a()
    {
        Assert.Equal("IS0+1000;", CatCommands.FormatIfShift("FT-991A", "0", 1000));
        Assert.Equal("IS0-0240;", CatCommands.FormatIfShift("FT-991A", "0", -240));
    }

    [Fact]
    public void IfShiftSet_IsUnchanged_OnEveryOtherModel()
    {
        foreach (var model in OtherModels)
        {
            if (ShortFormModels.Contains(model)) continue;
            Assert.Equal("IS00+1000;", CatCommands.FormatIfShift(model, "0", 1000));
            Assert.Equal("IS10-0240;", CatCommands.FormatIfShift(model, "1", -240));
        }
    }

    [Theory]
    [InlineData("IS0+0100;", 100)]     // FT-991A
    [InlineData("IS0-1200;", -1200)]   // FT-991A
    [InlineData("IS00+0100;", 100)]    // every other model
    [InlineData("IS00-0640;", -640)]
    public void IfShiftAnswer_IsReadInBothForms(string answer, int hz)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.IfShiftA = 12345;
        dispatcher.DispatchMessage(answer);
        Assert.Equal(hz, state.IfShiftA);
    }

    // RTTY tone settings: flat EX addresses from the 991A menu table.
    [Fact]
    public void RttyTones_AreReadFromTheFt991aMenu()
    {
        var a = RttyToneMap.For("FT-991A");
        Assert.NotNull(a);
        Assert.Equal("097", a!.PolarityRx);
        Assert.Equal("101", a.MarkFreq);
        Assert.Equal("100", a.ShiftFreq);
    }
}
