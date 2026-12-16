using System.Text.Json;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The band keys go back to the frequency a band was left on (D#379).
public class BandMemoryTests
{
    private static string BandOf(long hz) => hz switch
    {
        >= 7_000_000 and <= 7_200_000 => "40m",
        >= 14_000_000 and <= 14_350_000 => "20m",
        _ => BandPlanService.UnknownBand
    };

    private static BandProfile Kept(long hz) => new() { FrequencyHz = hz };

    [Fact]
    public void TheFirstVisitToABand_GoesToItsStartingFrequency()
    {
        Assert.Equal(14_074_000, BandMemory.FrequencyFor("20m", 14_074_000, null, BandOf));
        Assert.Equal(14_074_000, BandMemory.FrequencyFor("20m", 14_074_000, Kept(0), BandOf));
    }

    [Fact]
    public void ComingBack_GoesToTheFrequencyTheBandWasLeftOn() =>
        Assert.Equal(14_251_500, BandMemory.FrequencyFor("20M", 14_074_000, Kept(14_251_500), BandOf));

    [Fact]
    public void AKeptFrequencyOutsideTheBand_IsNotUsed() =>
        Assert.Equal(14_074_000, BandMemory.FrequencyFor("20m", 14_074_000, Kept(7_100_000), BandOf));

    [Fact]
    public void LeavingABand_KeepsItsFrequency() =>
        Assert.Equal(7_155_000, BandMemory.FrequencyToKeep("40m", 7_155_000, Kept(7_100_000), BandOf));

    [Fact]
    public void AFrequencyThatIsNotInTheBand_LeavesTheKeptOneAlone()
    {
        Assert.Equal(7_100_000, BandMemory.FrequencyToKeep("40m", 14_200_000, Kept(7_100_000), BandOf));
        Assert.Equal(7_100_000, BandMemory.FrequencyToKeep("40m", 0, Kept(7_100_000), BandOf));
        Assert.Equal(0, BandMemory.FrequencyToKeep("40m", 14_200_000, null, BandOf));
    }

    [Fact]
    public void AProfileSavedByAnOlderVersion_HasNoFrequency() =>
        Assert.Equal(0, JsonSerializer.Deserialize<BandProfile>("{\"IfWidthCode\":\"10\",\"Mode\":\"USB\"}")!.FrequencyHz);
}
