using Xunit;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// CW WEIGHT (dot:dash ratio) per model, YWC D#686. The addresses come
    /// from the CAT manuals; none has been read on a radio yet.
    /// </summary>
    public class CwWeightCodesTests
    {
        [Theory]
        [InlineData("FTdx101MP", "020205")]
        [InlineData("FTdx101D", "020205")]
        [InlineData("FTdx10", "020203")]
        [InlineData("FT-710", "020203")]
        [InlineData("FTX-1", "020203")]
        [InlineData("FT-991A", "014")]
        [InlineData("FTDX3000", "022")]
        [InlineData("FTDX1200", "023")]
        [InlineData("FTDX5000MP", "065")]
        [InlineData("FTDX5000D", "065")]
        public void Address(string model, string addr) => Assert.Equal(addr, CwWeightCodes.ExAddress(model));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("FT-891")]
        public void NoAddress(string? model)
        {
            Assert.Null(CwWeightCodes.ExAddress(model));
            Assert.False(CwWeightCodes.Supported(model));
            Assert.Null(CwWeightCodes.SetCommand(model, 30));
        }

        [Theory]
        [InlineData("FTDX3000", 35, "EX02235;")]
        [InlineData("FTdx101MP", 30, "EX02020530;")]
        [InlineData("FT-991A", 20, "EX01425;")]    // clamped up
        [InlineData("FTX-1", 50, "EX02020345;")]   // clamped down
        public void SetCommand(string model, int tenths, string cmd) => Assert.Equal(cmd, CwWeightCodes.SetCommand(model, tenths));

        [Theory]
        [InlineData("FTDX3000", "EX02235;", 35)]
        [InlineData("FTdx101MP", "EX02020530;", 30)]
        [InlineData("FTDX3000", "EX02324;", null)]    // another menu item
        [InlineData("FTDX3000", "EX02250;", null)]    // out of range
        [InlineData("FTDX3000", "EX022;", null)]
        [InlineData("FT-891", "EX02235;", null)]      // model without one
        public void Parse(string model, string msg, int? tenths) => Assert.Equal(tenths, CwWeightCodes.Parse(model, msg));
    }
}
