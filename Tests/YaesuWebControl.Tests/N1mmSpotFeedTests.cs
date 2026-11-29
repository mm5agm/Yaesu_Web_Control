using RadioWebControl.Core.Services.Spots;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.N1mm;

namespace YaesuWebControl.Tests;

// YWC #394: a call clicked in the CW Reader is spotted for N1MM Logger+'s band
// map. The line YWC sends must read back as the same spot through a cluster
// parser, and the mode word N1MM reads from the comment must be right.
public sealed class N1mmSpotFeedTests
{
    [Theory]
    [InlineData("MM5AGM-#", 14_025_000L, "DL1ABC", "CW clicked in YWC")]
    [InlineData("YWC-#", 7_012_300L, "VP2E/W1AW", "")]
    [InlineData("K1ABC-#", 28_074_000L, "JA1XYZ", "RTTY clicked in YWC")]
    public void SpotLine_ParsesBackAsTheSameSpot(string spotter, long hz, string call, string comment)
    {
        var line = ClusterSpotLine.Format(spotter, hz, call, comment, new DateTime(2026, 11, 29, 9, 5, 0, DateTimeKind.Utc));
        Assert.True(DxClusterService.TryParseSpot(line, out var spot));
        Assert.Equal(spotter.TrimEnd('-', '#'), spot.Spotter);
        Assert.Equal(hz, spot.FrequencyHz);
        Assert.Equal(call, spot.Callsign);
        // The comment is padded to a fixed width, as clusters send it.
        Assert.Equal((comment + " 0905Z").Trim(), string.Join(' ', spot.Comment.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
    }

    [Theory]
    [InlineData("CW", "CW")]
    [InlineData("CW-R", "CW")]
    [InlineData("RTTY-LSB", "RTTY")]
    [InlineData("USB", "SSB")]
    [InlineData("LSB", "SSB")]
    [InlineData("DATA-USB", "")]
    [InlineData("FM", "")]
    [InlineData(null, "")]
    public void ModeWord_IsWhatN1mmReads(string? radioMode, string expected)
        => Assert.Equal(expected, N1mmSpotFeed.ModeWord(radioMode));

    [Theory]
    [InlineData(7373, 7373)]
    [InlineData(80, N1mmSpotFeed.DefaultPort)]
    [InlineData(70000, N1mmSpotFeed.DefaultPort)]
    public void ClampPort_KeepsAUserPort(int port, int expected)
        => Assert.Equal(expected, N1mmSpotFeed.ClampPort(port));
}
