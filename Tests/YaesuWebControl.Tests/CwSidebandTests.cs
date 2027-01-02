using Yaesu_Web_Control.Services.Cw;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// Zero-in, Auto and the list of all stations all go by this. Wrong, and
    /// they tune away from the station: CW-U has its carrier below the signal.
    /// </summary>
    public class CwSidebandTests
    {
        [Theory]
        [InlineData("CW-L", true)]
        [InlineData("CW-U", false)]
        public void Which_way_the_dial_goes(string mode, bool lower)
            => Assert.Equal(lower, CwReaderService.IsLowerSideband(mode));
    }
}
