using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FTDX3000, FTDX1200 and FT-991A have no MD1 (CAT manuals: MD P1 "0:
// Fixed" / "0: MAIN RX"). MD0 is the VFO the radio is receiving on and OI
// carries the other one's mode. D#673: VFO B showed a stale USB on an
// FTDX3000 and "Switch VFO B to CW" answered HTTP 502.
public sealed class ModeReceivingVfoOnlyTests
{
    [Theory]
    [InlineData("FTDX3000", true)]
    [InlineData("FTDX1200", true)]
    [InlineData("FT-991A", true)]
    [InlineData("FTdx10", false)]
    [InlineData("FT-710", false)]
    [InlineData("FTdx101MP", false)]
    [InlineData("FTDX5000MP", false)]
    public void OnlyTheThreeModelsLackMd1(string model, bool expected)
        => Assert.Equal(expected, RadioCapabilities.ModeIsReceivingVfoOnly(model));

    [Fact]
    public void ForModel_ReadsOiInsteadOfMd1_OnTheThreeModels()
    {
        var queries = new[] { "FA;", "MD0;", "MD1;", "SH0;" };
        Assert.Equal(new[] { "FA;", "MD0;", "OI;", "SH0;" }, CatCommands.ForModel(queries, "FTDX3000"));
        Assert.Equal(queries, CatCommands.ForModel(queries, "FTdx10"));
    }

    [Theory]
    // FTDX3000/1200: P2 eight digits. Mode 3 (CW) in P6.
    [InlineData("OI00107010000+000000300000;", '3')]
    // FT-991A: P2 nine digits. Mode C (DATA-USB) in P6.
    [InlineData("OI001007074000+000000C00000;", 'C')]
    public void ParseOiModeCode_CountsFromTheEnd(string answer, char expected)
        => Assert.Equal(expected, CatCommands.ParseOiModeCode(answer));

    [Fact]
    public void ParseOiModeCode_IsNullForAShortAnswer()
        => Assert.Null(CatCommands.ParseOiModeCode("OI;"));

    [Fact]
    public async Task Md0_LandsOnTheReceivingVfo_AndOi_OnTheOther()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        state.RadioModel = "FTDX3000";
        state.ModeA = "USB";
        state.ModeB = "USB";

        dispatcher.DispatchMessage("MD0C;");                          // A: DATA-U
        dispatcher.DispatchMessage("OI00107010000+000000300000;");  // B: CW

        for (int i = 0; i < 50 && (state.ModeA == "USB" || state.ModeB == "USB"); i++)
            await Task.Delay(20);
        Assert.Equal("DATA-U", state.ModeA);
        Assert.Equal("CW-U", state.ModeB);
    }

    [Fact]
    public async Task WithVfoBReceiving_Md0IsVfoB_AndOiIsVfoA()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 1);
        state.RadioModel = "FTDX3000";
        state.ModeA = "USB";
        state.ModeB = "USB";

        dispatcher.DispatchMessage("MD03;");                          // B: CW
        dispatcher.DispatchMessage("OI00107010000+000000C00000;");  // A: DATA-U

        for (int i = 0; i < 50 && (state.ModeA == "USB" || state.ModeB == "USB"); i++)
            await Task.Delay(20);
        Assert.Equal("DATA-U", state.ModeA);
        Assert.Equal("CW-U", state.ModeB);
    }

    [Theory]
    [InlineData("FTdx101MP", "PR0;")]
    [InlineData("FTdx10", "PR0;")]
    [InlineData("FT-710", "PR0;")]
    [InlineData("FT-991A", "PR0;")]
    [InlineData("FTX-1", "PR0;")]
    [InlineData("FTDX3000", "PR0;")]
    [InlineData("FTDX5000MP", "PR;")]   // PR0; would turn its processor off
    [InlineData("FTDX5000D", "PR;")]
    [InlineData(null, "PR;")]
    public void The_processor_is_read_the_way_the_model_wants(string? model, string expected)
        => Assert.Equal(new[] { expected, "PL;" }, CatCommands.ForModel(new[] { "PR;", "PL;" }, model));
}
