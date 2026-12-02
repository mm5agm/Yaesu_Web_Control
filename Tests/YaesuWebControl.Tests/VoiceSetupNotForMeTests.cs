using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services.Voice;

namespace YaesuWebControl.Tests;

/// <summary>
/// "Not for me" on the Voice Setup page: a tile's word leaves the pack only
/// where something else still says the same thing, comes back on Undo, and
/// the tile stays hidden.
/// </summary>
public class VoiceSetupNotForMeTests
{
    private static VoicePhrasesConfig Pack() => new()
    {
        SetFrequency = new()
        {
            Triggers = ["tune to", "set frequency to"],
            Megahertz = ["megahertz"],
            Point = ["point"],
            FracDigits = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine"],
            Mhz = VoiceMhzWords.Defaults(),
        },
        SetMode = new() { Triggers = ["mode"], Vocabulary = new() { ["USB"] = ["u s b", "upper sideband"], ["CW-U"] = ["c w"] } },
        SetBand = new()
        {
            Triggers = ["go to", "band"],
            Vocabulary = new() { ["17"] = ["seventeen metres", "one seven metres"], ["4"] = ["four metres"] },
        },
    };

    [Fact]
    public void A_band_word_with_another_word_for_the_band_leaves_the_pack()
    {
        var pack = Pack();
        var r = VoiceSetupNotForMe.Remove(pack, "bands", "one seven metres");
        Assert.Equal(["seventeen metres"], pack.SetBand.Vocabulary["17"]);
        Assert.Single(r.Removed);
        Assert.Null(r.Note);
    }

    [Fact]
    public void The_only_word_for_a_band_stays_and_the_tile_is_only_hidden()
    {
        var pack = Pack();
        var r = VoiceSetupNotForMe.Remove(pack, "bands", "Four Metres");
        Assert.Equal(["four metres"], pack.SetBand.Vocabulary["4"]);
        Assert.Empty(r.Removed);
        Assert.Contains("only word for 4 m", r.Note);
    }

    [Fact]
    public void A_trigger_goes_only_if_another_is_left()
    {
        var pack = Pack();
        Assert.Single(VoiceSetupNotForMe.Remove(pack, "bands", "band").Removed);
        Assert.Equal(["go to"], pack.SetBand.Triggers);

        var r = VoiceSetupNotForMe.Remove(pack, "modes", "mode");
        Assert.Empty(r.Removed);
        Assert.Equal(["mode"], pack.SetMode.Triggers);
        Assert.Contains("starts the command", r.Note);
    }

    [Fact]
    public void A_mode_word_leaves_the_pack()
    {
        var pack = Pack();
        VoiceSetupNotForMe.Remove(pack, "modes", "upper sideband");
        Assert.Equal(["u s b"], pack.SetMode.Vocabulary["USB"]);
    }

    [Fact]
    public void Hundred_goes_from_the_long_names_but_every_number_keeps_a_name()
    {
        var pack = Pack();
        var r = VoiceSetupNotForMe.Remove(pack, "numbers", "hundred");
        Assert.NotEmpty(r.Removed);
        foreach (var (key, names) in pack.SetFrequency.Mhz)
        {
            Assert.NotEmpty(names);
            Assert.DoesNotContain(names, n => n.Split(' ').Contains("hundred"));
        }
        Assert.Contains("one forty four", pack.SetFrequency.Mhz["144"]);
    }

    [Fact]
    public void Words_every_frequency_needs_are_only_hidden()
    {
        var before = Pack();
        foreach (var w in new[] { "seven", "point", "megahertz" })
        {
            var pack = Pack();
            var r = VoiceSetupNotForMe.Remove(pack, "numbers", w);
            Assert.Empty(r.Removed);
            Assert.Contains("every frequency needs it", r.Note);
            Assert.Equal(before.SetFrequency.Mhz["17"], pack.SetFrequency.Mhz["17"]);
        }
    }

    [Fact]
    public void A_number_word_in_every_name_for_a_number_stays_there()
    {
        var pack = Pack();
        var r = VoiceSetupNotForMe.Remove(pack, "numbers", "seventeen");
        // 17 is "seventeen" and "one seven": "seventeen" can go.
        Assert.Equal(["one seven"], pack.SetFrequency.Mhz["17"]);
        Assert.Single(r.Removed);

        pack = Pack();
        pack.SetFrequency.Mhz["17"] = ["seventeen"];
        r = VoiceSetupNotForMe.Remove(pack, "numbers", "seventeen");
        Assert.Empty(r.Removed);
        Assert.Contains("every name for 17 MHz", r.Note);
    }

    [Fact]
    public void A_frequency_start_word_follows_the_trigger_rule()
    {
        var pack = Pack();
        VoiceSetupNotForMe.Remove(pack, "numbers", "set frequency to");
        Assert.Equal(["tune to"], pack.SetFrequency.Triggers);
        Assert.Empty(VoiceSetupNotForMe.Remove(pack, "numbers", "tune to").Removed);
    }

    [Fact]
    public void Whole_frequencies_are_only_hidden()
    {
        var pack = Pack();
        var r = VoiceSetupNotForMe.Remove(pack, "frequencies", "tune to fourteen point zero seven four");
        Assert.Empty(r.Removed);
        Assert.NotNull(r.Note);
    }

    [Fact]
    public void Restore_puts_back_what_was_removed_once()
    {
        var pack = Pack();
        var removed = new List<VoiceSetupRemoved>();
        removed.AddRange(VoiceSetupNotForMe.Remove(pack, "bands", "seventeen metres").Removed);   // the first one
        removed.AddRange(VoiceSetupNotForMe.Remove(pack, "bands", "go to").Removed);
        removed.AddRange(VoiceSetupNotForMe.Remove(pack, "numbers", "tune to").Removed);
        removed.AddRange(VoiceSetupNotForMe.Remove(pack, "numbers", "hundred").Removed);
        removed.AddRange(VoiceSetupNotForMe.Remove(pack, "modes", "upper sideband").Removed);

        VoiceSetupNotForMe.Restore(pack, removed);
        VoiceSetupNotForMe.Restore(pack, removed);   // twice adds nothing more

        var fresh = Pack();
        Assert.Equal(fresh.SetBand.Vocabulary["17"], pack.SetBand.Vocabulary["17"]);   // same order too
        Assert.Equal(fresh.SetBand.Triggers, pack.SetBand.Triggers);
        Assert.Equal(fresh.SetMode.Vocabulary["USB"], pack.SetMode.Vocabulary["USB"]);
        Assert.Equal(fresh.SetFrequency.Triggers, pack.SetFrequency.Triggers);
        foreach (var (key, names) in fresh.SetFrequency.Mhz)
            Assert.Equal(names, pack.SetFrequency.Mhz[key]);
    }

    [Fact]
    public void Restore_makes_a_missing_key()
    {
        var pack = Pack();
        VoiceSetupNotForMe.Restore(pack, [new VoiceSetupRemoved { Where = VoiceSetupRemoved.Band, Key = "60", Phrase = "sixty metres" }]);
        Assert.Equal(["sixty metres"], pack.SetBand.Vocabulary["60"]);
    }

    [Fact]
    public void Hidden_tiles_leave_the_catalog_and_an_empty_group_goes()
    {
        var groups = VoiceSetupCatalog.Build(Pack());
        var modes = VoiceSetupCatalog.Find(groups, "modes")!;
        var hidden = modes.Words.Select(w => new VoiceSetupHiddenTile { Group = "modes", Word = w })
            .Append(new VoiceSetupHiddenTile { Group = "Bands", Word = "Four Metres" }).ToList();

        var left = VoiceSetupCatalog.WithoutHidden(groups, hidden);
        Assert.Null(VoiceSetupCatalog.Find(left, "modes"));
        Assert.DoesNotContain("four metres", VoiceSetupCatalog.Find(left, "bands")!.Words);
        Assert.Contains("seventeen metres", VoiceSetupCatalog.Find(left, "bands")!.Words);
    }
}

public class VoiceSetupHiddenStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ywc-voice-hidden-" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "Voice", "setup-hidden.json");
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static VoiceSetupRemoved R(string phrase) => new() { Where = VoiceSetupRemoved.Band, Key = "17", Phrase = phrase };

    [Fact]
    public void Hidden_tiles_round_trip_per_language()
    {
        new VoiceSetupHiddenStore(FilePath).Add("en-GB", "Bands", "one seven metres", [R("one seven metres")]);
        var store = new VoiceSetupHiddenStore(FilePath);
        var tile = Assert.Single(store.Get("en-GB"));
        Assert.Equal("bands", tile.Group);
        Assert.Equal("one seven metres", Assert.Single(tile.Removed).Phrase);
        Assert.Empty(store.Get("en-US"));
        Assert.True(VoiceSetupHiddenStore.IsHidden(store.Get("en-GB"), "bands", "One Seven Metres"));
    }

    [Fact]
    public void Undo_takes_the_newest_one_and_show_all_takes_the_rest()
    {
        var store = new VoiceSetupHiddenStore(FilePath);
        store.Add("en-GB", "bands", "one seven metres", []);
        store.Add("en-GB", "modes", "upper sideband", []);
        store.Add("en-GB", "numbers", "hundred", []);

        Assert.Equal("hundred", Assert.Single(store.Take("en-GB", null, null, newestOnly: true)).Word);
        Assert.Equal("upper sideband", Assert.Single(store.Take("en-GB", "modes", "Upper Sideband")).Word);
        Assert.Equal("one seven metres", Assert.Single(store.Take("en-GB", null, null)).Word);
        Assert.Empty(store.Get("en-GB"));
        Assert.Empty(store.Take("en-GB", null, null, newestOnly: true));
    }

    [Fact]
    public void Hiding_twice_keeps_both_lots_of_removed_phrases()
    {
        var store = new VoiceSetupHiddenStore(FilePath);
        store.Add("en-GB", "bands", "x", [R("a")]);
        store.Add("en-GB", "bands", "x", [R("b")]);
        var tile = Assert.Single(store.Get("en-GB"));
        Assert.Equal(["a", "b"], tile.Removed.Select(r => r.Phrase));
    }

    [Fact]
    public void A_damaged_file_shows_every_tile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        Assert.Empty(new VoiceSetupHiddenStore(FilePath).Get("en-GB"));
    }
}
