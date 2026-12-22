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
}
