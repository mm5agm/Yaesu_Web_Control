using Xunit;
using Yaesu_Web_Control.Controllers;

namespace YaesuWebControl.Tests;

/// <summary>Which radios get the memory Scan button.</summary>
public class MemoryScanTests
{
    [Theory]
    [InlineData("FTdx101MP")]
    [InlineData("FTdx101D")]
    [InlineData("FTdx10")]
    [InlineData("FT-710")]
    [InlineData("FT-991A")]
    [InlineData("FTDX3000")]
    [InlineData("FTDX1200")]
    [InlineData("FTDX5000MP")]
    public void RadiosWithScInTheirManualCanScan(string model)
        => Assert.True(MemoryController.CanScan(model));

    [Theory]
    [InlineData("FTX-1")]      // its SC takes a MAIN/SUB digit, and a bare VM; stores a channel
    [InlineData("FT-817")]     // no memory commands over CAT
    [InlineData("FT-857")]
    public void OtherRadiosCannot(string model)
        => Assert.False(MemoryController.CanScan(model));

    // IF replies: "IF" + channel (3) + frequency (9) + clarifier (5) + P4..P10.
    [Theory]
    [InlineData("IF001014074000+000000C10000", true)]
    [InlineData("IF099007074000+000000210000", true)]
    [InlineData("IFP1L003700210+000000C20000", false)]   // FTdx101 PMS channel (seen on Colin's radio)
    [InlineData("IF100003700000+000000250000", false)]   // older radios number PMS 100-117
    [InlineData("IF117003700000+000000250000", false)]
    [InlineData("IF501005357000+000000210000", false)]   // 5 MHz channel
    [InlineData("IFEMG007074000+000000210000", false)]
    [InlineData("IF000014074000+000000200000", false)]   // VFO
    public void OnlyChannels01To99AreScanned(string info, bool ordinary)
        => Assert.Equal(ordinary, MemoryController.IsOrdinaryMemoryChannel(info));
}
