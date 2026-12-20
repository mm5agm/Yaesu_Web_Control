using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public sealed class Ftdx3000FilterCommandsTests
{
    [Theory]
    [InlineData(0, "SH000;")]
    [InlineData(3, "SH003;")]
    [InlineData(14, "SH014;")]
    [InlineData(25, "SH025;")]
    public void WidthUsesTwoDigitCode(int code, string expected)
        => Assert.Equal(expected, CatCommands.FormatIfWidth("FTDX3000", "0", code));

    [Theory]
    [InlineData(-1000, "IS0-1000;")]
    [InlineData(0, "IS0+0000;")]
    [InlineData(240, "IS0+0240;")]
    public void ShiftUsesSignAndFourDigits(int hz, string expected)
        => Assert.Equal(expected, CatCommands.FormatIfShift("FTDX3000", "0", hz));

    [Fact]
    public async Task ShortRepliesUpdateActiveReceiver()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 1);
        state.RadioModel = "FTDX3000";
        dispatcher.DispatchMessage("SH014;");
        dispatcher.DispatchMessage("IS0-0240;");
        for (int i = 0; i < 50 && (state.IfWidthB != "14" || state.IfShiftB != -240); i++)
            await Task.Delay(20);
        Assert.Equal("14", state.IfWidthB);
        Assert.Equal(-240, state.IfShiftB);
    }
}