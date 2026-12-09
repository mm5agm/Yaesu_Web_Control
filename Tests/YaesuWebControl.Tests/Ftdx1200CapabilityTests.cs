using System.Text.Json;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FTDX1200 as its own model (#364). It shares the FTDX3000's CAT command
// set (Hamlib's newcat driver takes the same branch for both), so most of it
// rides on RadioCapabilities.IsFtdx3000Family. These tests hold the places
// where the two differ, from the FTDX1200 Operating Manual menu list and
// Hamlib's ft1200.c / ft1200.h. None of it is bench-verified yet.
public sealed class Ftdx1200CapabilityTests
{
    [Fact]
    public void Shares_the_Ftdx3000_command_set()
    {
        Assert.True(RadioCapabilities.IsFtdx3000Family("FTDX1200"));
        Assert.True(RadioCapabilities.IsFtdx3000Family("FTDX3000"));
        Assert.False(RadioCapabilities.IsFtdx3000Family("FTDX5000MP"));
        Assert.False(RadioCapabilities.IsFtdx3000Family(null));

        Assert.True(RadioCapabilities.SplitViaFtOnly("FTDX1200"));
        Assert.True(RadioCapabilities.IsSingleReceiver("FTDX1200"));
        Assert.False(CwBreakInCodes.UsesStepIndex("FTDX1200"));
    }

    [Fact]
    public void Is_a_100_W_radio_to_56_MHz()
    {
        Assert.Equal(100, RadioCapabilities.MaxPowerWatts("FTDX1200"));
        Assert.Equal((30_000L, 56_000_000L), RadioCapabilities.FrequencyRangeHz("FTDX1200"));
    }

    [Fact]
    public void Has_ANT_1_and_2_only()
    {
        Assert.True(RadioCapabilities.HasAntennaSelector("FTDX1200"));
        Assert.Equal(new[] { "1", "2" }, RadioCapabilities.AntennaPorts("FTDX1200"));
        Assert.Equal(new[] { "1", "2", "3" }, RadioCapabilities.AntennaPorts("FTDX3000"));
    }

    [Fact]
    public void Has_no_AM_N_DATA_FM_N_or_PSK()
    {
        foreach (var mode in new[] { "AM-N", "DATA-FM-N", "PSK" })
        {
            Assert.False(RadioCapabilities.HasMode("FTDX1200", mode));
            Assert.True(RadioCapabilities.HasMode("FTDX3000", mode));
        }
        foreach (var mode in new[] { "LSB", "USB", "CW-U", "AM", "FM", "FM-N", "RTTY-L", "DATA-U", "DATA-FM" })
            Assert.True(RadioCapabilities.HasMode("FTDX1200", mode));
    }

    [Fact]
    public void Has_no_PA_temperature_meter()
    {
        Assert.False(RadioCapabilities.HasPaTemperatureMeter("FTDX1200"));
        Assert.False(RadioCapabilities.PollsTemperature("FTDX1200"));
    }

    [Fact]
    public void Roofing_filters_are_auto_15_6_3_kHz_with_no_options()
    {
        Assert.True(RadioCapabilities.HasRoofingFilterCat("FTDX1200"));
        Assert.Equal(new List<string> { "0", "1", "2", "3" },
            RoofingFilters.For("FTDX1200", new[] { "4", "5" }));
    }

    [Fact]
    public void Width_tables_are_the_Ftdx3000_ones()
    {
        Assert.Contains("FTDX1200", YaesuIfWidth.KnownModels);
        Assert.Equal(YaesuIfWidth.HzFor("FTDX3000", "USB", 14), YaesuIfWidth.HzFor("FTDX1200", "USB", 14));
        Assert.Equal(YaesuIfWidth.HzFor("FTDX3000", "CW-U", 10), YaesuIfWidth.HzFor("FTDX1200", "CW-U", 10));
    }

    [Fact]
    public void Rtty_tone_menus_match_the_manual()
    {
        var a = RttyToneMap.For("FTDX1200");
        Assert.NotNull(a);
        Assert.Equal("094", a!.PolarityRx);
        Assert.Equal("098", a.MarkFreq);
        Assert.Equal("097", a.ShiftFreq);
    }

    [Fact]
    public void Is_offered_in_the_setup_wizard()
    {
        Assert.True(SetupWizardOptions.IsModel("FTDX1200"));
    }

    // FTDX1200 Operating Manual menu list: AM 050-053, CW 057-060,
    // DATA 073-076, FM 081-084, RTTY 090-093, SSB 099-102.
    [Theory]
    [InlineData("SSB", "099", "100", "101", "102")]
    [InlineData("AM", "050", "051", "052", "053")]
    [InlineData("FM", "081", "082", "083", "084")]
    [InlineData("DATA", "073", "074", "075", "076")]
    [InlineData("RTTY", "090", "091", "092", "093")]
    [InlineData("CW", "057", "058", "059", "060")]
    public void Audio_filter_menus_match_the_manual(string mode, string lcut, string lslope, string hcut, string hslope)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(RepoRoot(), "wwwroot", "data", "audio-filter-ex-map.json")));
        var radio = doc.RootElement.GetProperty("radios").GetProperty("FTDX1200");
        Assert.Equal("flat", radio.GetProperty("exFormat").GetString());
        var m = radio.GetProperty("modes").GetProperty(mode);
        Assert.Equal(lcut, m.GetProperty("lcutFreq").GetProperty("id").GetString());
        Assert.Equal(lslope, m.GetProperty("lcutSlope").GetProperty("id").GetString());
        Assert.Equal(hcut, m.GetProperty("hcutFreq").GetProperty("id").GetString());
        Assert.Equal(hslope, m.GetProperty("hcutSlope").GetProperty("id").GetString());
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }
}
