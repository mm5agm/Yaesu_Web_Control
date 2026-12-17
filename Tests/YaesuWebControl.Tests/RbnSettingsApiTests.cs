using System.Text.Json;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Spots.Rbn;

namespace YaesuWebControl.Tests;

/// <summary>
/// The app's end of the Reverse Beacon Network spots: the settings the strip
/// in the DX Spots list saves. The feed and its filters are tested in the core.
/// </summary>
public class RbnSettingsApiTests
{
    private sealed class MemorySettings(ApplicationSettings s) : ISettingsService
    {
        public int Saves;
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) { Saves++; return Task.CompletedTask; }
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public ApplicationSettings GetCachedSettings() => s;
        public void Dispose() { }
    }

    private static async Task<JsonElement> Save(ApplicationSettings s, DxClusterController.RbnDto dto)
    {
        var result = Assert.IsType<OkObjectResult>(await new DxClusterController(null!, new MemorySettings(s)).SaveRbn(dto));
        return JsonSerializer.SerializeToElement(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    [Fact]
    public void It_is_off_until_switched_on()
        => Assert.False(new ApplicationSettings().Rbn!.Enabled);

    [Fact]
    public async Task The_filters_are_saved_and_come_back()
    {
        var s = new ApplicationSettings { DxClusterLoginCallsign = "AA9ZZZ" };
        var back = await Save(s, new() { Enabled = true, Continent = "EU", ContinentOfSkimmer = true, WwaOnly = true, NearMiles = 250, Grid = "AB12" });

        Assert.True(s.Rbn is { Enabled: true, Continent: "EU", ContinentOfSkimmer: true, WwaOnly: true, NearMiles: 250, Grid: "AB12" });
        Assert.True(back.GetProperty("enabled").GetBoolean());
        Assert.Equal("EU", back.GetProperty("continent").GetString());
        Assert.Equal(250, back.GetProperty("nearMiles").GetInt32());
        Assert.Equal("AA9ZZZ", back.GetProperty("callsign").GetString());
    }

    [Theory]
    [InlineData("", "aa9zzz", "AA9ZZZ")]
    [InlineData("AA9ZZZ", "AA9YYY", "AA9ZZZ")]      // set already: changed in Settings, not here
    [InlineData("", "AA9ZZZ\r\nset/x", "")]       // would be sent to the server as typed
    public async Task The_callsign_only_fills_an_empty_one(string before, string typed, string after)
    {
        var s = new ApplicationSettings { DxClusterLoginCallsign = before };
        await Save(s, new() { Enabled = true, Callsign = typed });
        Assert.Equal(after, s.DxClusterLoginCallsign);
    }

    [Fact]
    public async Task The_spot_maps_switches_and_the_dx_spots_switch_are_separate()
    {
        var s = new ApplicationSettings();
        var api = new DxClusterController(null!, new MemorySettings(s));
        await Save(s, new() { Enabled = true, Continent = "EU" });

        await api.SaveRbnHeardMe(new() { Enabled = true, Callsign = "aa9zzz" });
        Assert.True(s.Rbn is { HeardMe: true, Enabled: true, Continent: "EU" });
        Assert.Equal("AA9ZZZ", s.DxClusterLoginCallsign);

        await api.SaveRbnStations(new() { Enabled = true });
        Assert.True(s.Rbn is { OnMap: true, HeardMe: true, Enabled: true, Continent: "EU" });

        await Save(s, new() { Enabled = false, Continent = "EU" });
        Assert.True(s.Rbn is { HeardMe: true, OnMap: true, Enabled: false });

        var got = JsonSerializer.SerializeToElement(Assert.IsType<OkObjectResult>(await api.GetRbnStations()).Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.True(got.GetProperty("enabled").GetBoolean());
        Assert.Equal("EU", got.GetProperty("continent").GetString());
        await api.SaveRbnStations(new() { Enabled = false });
        Assert.True(s.Rbn is { HeardMe: true, OnMap: false });

        await api.SaveRbnHeardMe(new() { Enabled = false });
        Assert.False(s.Rbn!.HeardMe);
    }

    [Fact]
    public void Settings_from_before_it_existed_still_load()
    {
        Assert.False(JsonSerializer.Deserialize<ApplicationSettings>("{}")!.Rbn!.Enabled);
        Assert.Null(JsonSerializer.Deserialize<ApplicationSettings>("{\"Rbn\":null}")!.Rbn);
    }
}
