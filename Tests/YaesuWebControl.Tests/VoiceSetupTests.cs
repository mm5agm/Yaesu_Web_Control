using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Voice;

namespace YaesuWebControl.Tests;

/// <summary>
/// Voice Setup tiles (docs/design/voice-setup-tiles.md): the tile groups built
/// from the pack, the judgement of one try, and the progress file. Nothing
/// here listens or touches a radio.
/// </summary>
public class VoiceSetupCatalogTests
{
    // A pack shaped like the shipped English one, small enough to read.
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
            Triggers = ["go to"],
            Vocabulary = new() { ["20"] = ["twenty metres", "two zero metres"], ["4"] = ["four metres"] },
        },
    };

    private static VoiceSetupGroup Group(string id, Func<long, bool>? canTune = null) =>
        VoiceSetupCatalog.Find(VoiceSetupCatalog.Build(Pack(), canTune), id)!;

    [Fact]
    public void Groups_come_in_order() =>
        Assert.Equal(["numbers", "frequencies", "modes", "bands"],
            VoiceSetupCatalog.Build(Pack()).Select(g => g.Id));

    [Fact]
    public void Number_words_are_single_words_each_once()
    {
        var words = Group("numbers").Words;
        Assert.Equal(words.Count, words.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains("fourteen", words);
        Assert.Contains("twenty", words);
        Assert.Contains("hundred", words);
        Assert.DoesNotContain("twenty one", words);   // "twenty" and "one" cover it
        Assert.DoesNotContain("and", words);
    }

    [Fact]
    public void Number_group_has_the_decimal_unit_and_start_words()
    {
        var words = Group("numbers").Words;
        foreach (var w in new[] { "point", "megahertz", "tune to", "set frequency to" })
            Assert.Contains(w, words);
        Assert.Equal("zero", words[0]);   // numbers first, in number order, zero leading
        Assert.Equal("one", words[1]);
    }

    [Fact]
    public void Number_words_go_in_number_order()
    {
        var words = Group("numbers").Words.ToList();
        int At(string w) => words.IndexOf(w);
        Assert.True(At("zero") < At("one"));
        Assert.True(At("nine") < At("ten"));
        Assert.True(At("twenty") < At("thirty"));
        Assert.True(At("thirty") < At("forty"));     // forty only appears inside 144 and 440 names
        Assert.True(At("forty") < At("fifty"));
        Assert.True(At("seventy") < At("hundred"));  // hundred has no value: after the numbers
        Assert.True(At("hundred") < At("point"));
    }

    [Fact]
    public void Number_values_come_from_the_pack()
    {
        var f = Pack().SetFrequency;
        Assert.Equal(0, VoiceSetupCatalog.NumberValue(f, "zero"));
        Assert.Equal(14, VoiceSetupCatalog.NumberValue(f, "fourteen"));
        Assert.Equal(40, VoiceSetupCatalog.NumberValue(f, "forty"));
        Assert.Null(VoiceSetupCatalog.NumberValue(f, "point"));
        Assert.Null(VoiceSetupCatalog.NumberValue(f, "hundred"));
    }

    [Fact]
    public void A_word_lists_every_use()
    {
        var one = Group("numbers").Tiles.Single(t => t.Word == "one");
        Assert.Contains("1 MHz", one.Uses);
        Assert.Contains("after the decimal word", one.Uses);
    }

    [Fact]
    public void Changing_the_pack_changes_the_tiles()
    {
        var pack = Pack();
        pack.SetFrequency.Point = ["komma"];
        var words = VoiceSetupCatalog.Find(VoiceSetupCatalog.Build(pack), "numbers")!.Words;
        Assert.Contains("komma", words);
        Assert.DoesNotContain("point", words);
    }

    [Fact]
    public void Whole_frequencies_are_built_from_the_pack() =>
        Assert.Contains("tune to fourteen point zero seven four megahertz", Group("frequencies").Words);

    [Fact]
    public void Two_metre_examples_only_for_a_radio_that_tunes_them()
    {
        bool hfOnly(long hz) => hz < 75_000_000;
        Assert.DoesNotContain(Group("frequencies", hfOnly).Words, w => w.Contains("one four four"));
        Assert.Contains("tune to one four four point one seven four megahertz", Group("frequencies").Words);
    }

    [Fact]
    public void No_frequency_examples_when_a_word_is_missing()
    {
        var pack = Pack();
        pack.SetFrequency.Point = [];
        Assert.Null(VoiceSetupCatalog.Find(VoiceSetupCatalog.Build(pack), "frequencies"));
    }

    [Fact]
    public void Modes_have_each_phrase_and_the_start_word() =>
        Assert.Equal(["u s b", "upper sideband", "c w", "mode"], Group("modes").Words);

    [Fact]
    public void Mode_tiles_are_labelled_and_ordered_like_the_dropdown()
    {
        var pack = Pack();
        pack.SetMode.Vocabulary = VoiceModeWords.Defaults();
        var tiles = VoiceSetupCatalog.Find(VoiceSetupCatalog.Build(pack, null, "FTDX101MP"), "modes")!.Tiles;
        var labels = tiles.Where(t => t.Label != null).Select(t => t.Label).Distinct().ToList();
        Assert.Equal(["LSB", "USB", "CW-U", "CW-L", "FM", "FM-N", "AM", "AM-N", "RTTY-L", "RTTY-U",
            "DATA-L", "DATA-U", "DATA-FM", "D-FM-N", "PSK"], labels);   // 15, as in the dropdown
        Assert.Equal("RTTY-L", tiles.Single(t => t.Word == "ritty").Label);
        Assert.DoesNotContain(tiles, t => t.Word == "see double you");
        Assert.Null(tiles.Single(t => t.Word == "mode").Label);
    }

    [Fact]
    public void FT991A_mode_tiles_have_C4FM_not_PSK()
    {
        var pack = Pack();
        pack.SetMode.Vocabulary = VoiceModeWords.Defaults();
        var labels = VoiceSetupCatalog.Find(VoiceSetupCatalog.Build(pack, null, "FT-991A"), "modes")!.Tiles.Select(t => t.Label).ToList();
        Assert.Contains("C4FM", labels);
        Assert.DoesNotContain("PSK", labels);
    }

    [Fact]
    public void Bands_follow_the_radio()
    {
        Assert.Contains("four metres", Group("bands").Words);
        Assert.DoesNotContain("four metres", Group("bands", hz => hz < 60_000_000).Words);
        Assert.Contains("two zero metres", Group("bands", hz => hz < 60_000_000).Words);
    }

    [Fact]
    public void Ftdx101_gets_no_2m_examples() =>
        Assert.DoesNotContain(Group("frequencies", hz => RadioCapabilities.IsTunableFrequency("FTdx101MP", hz)).Words,
            w => w.Contains("one four four"));

    [Theory]
    [InlineData("fourteen", true, "fourteen", true, null, false)]
    [InlineData("fourteen", true, "Fourteen", true, null, false)]
    [InlineData("fourteen", true, "forty", false, "forty", false)]     // a near miss
    [InlineData("fourteen", false, "forty", false, null, false)]       // unsure: noise, not a near miss
    [InlineData("fourteen", false, "fourteen", false, null, true)]     // its own word, but unsure: Nearly
    [InlineData("fourteen", false, null, false, null, false)]          // nothing heard
    public void Judging_a_try(string word, bool clear, string? heardText, bool heard, string? wrong, bool nearly)
    {
        var t = VoiceSetupCatalog.Judge(word, clear, heardText, 0.6f);
        Assert.Equal(heard, t.Heard);
        Assert.Equal(wrong, t.WrongWord);
        Assert.Equal(nearly, t.Nearly);
    }

    // The engine mixes up -teen and -ty words (Colin, 2026-12-02), so only
    // whole MHz in or at the edge of a ham band are in the grammar.
    [Theory]
    [InlineData(1, true)] [InlineData(3, true)] [InlineData(7, true)] [InlineData(14, true)]
    [InlineData(21, true)] [InlineData(28, true)] [InlineData(50, true)] [InlineData(70, true)]
    [InlineData(144, true)] [InlineData(432, true)]
    [InlineData(13, false)] [InlineData(15, false)] [InlineData(17, false)] [InlineData(30, false)]
    [InlineData(40, false)] [InlineData(71, false)] [InlineData(6, false)] [InlineData(200, false)]
    public void Only_ham_band_mhz_are_spoken(int mhz, bool allowed) =>
        Assert.Equal(allowed, VoiceHamMhz.IsAllowed(mhz));

    [Fact]
    public void Number_tiles_skip_mhz_outside_the_ham_bands()
    {
        var words = Group("numbers").Words;
        foreach (var w in new[] { "thirteen", "fifteen", "sixteen", "seventeen", "nineteen", "eleven", "twelve" })
            Assert.DoesNotContain(w, words);
        foreach (var w in new[] { "fourteen", "eighteen", "ten", "twenty", "fifty", "seventy", "six" })
            Assert.Contains(w, words);
    }
}

public class VoiceSetupProgressStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ywc-voice-setup-" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "Voice", "setup-progress.json");
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static VoiceSetupTry T(bool heard) => new() { Heard = heard };

    [Fact]
    public void Results_round_trip_through_the_file()
    {
        new VoiceSetupProgressStore(FilePath).Save("en-GB", "", "numbers", "Fourteen", [T(true), T(true), T(false)]);
        var run = new VoiceSetupProgressStore(FilePath).Get("en-GB", "");
        var r = run[VoiceSetupProgressStore.WordKey("numbers", "fourteen")];
        Assert.Equal([true, true, false], r.Tries.Select(t => t.Heard));
    }

    [Fact]
    public void Only_the_last_three_tries_are_kept()
    {
        var store = new VoiceSetupProgressStore(FilePath);
        var r = store.Save("en-GB", "", "numbers", "one", [T(false), T(true), T(true), T(true)]);
        Assert.All(r.Tries, t => Assert.True(t.Heard));
        Assert.Equal(3, r.Tries.Count);
    }

    [Fact]
    public void Each_language_and_mic_has_its_own_results()
    {
        var store = new VoiceSetupProgressStore(FilePath);
        store.Save("en-GB", "Headset", "numbers", "one", [T(true)]);
        Assert.Empty(store.Get("en-GB", "Desk mic"));
        Assert.Empty(store.Get("en-US", "Headset"));
        Assert.Single(store.Get("en-GB", "Headset"));
        Assert.Equal(VoiceSetupProgressStore.RunKey("en-GB", ""), VoiceSetupProgressStore.RunKey("en-GB", null));
    }

    [Fact]
    public void Start_again_clears_only_this_run()
    {
        var store = new VoiceSetupProgressStore(FilePath);
        store.Save("en-GB", "", "numbers", "one", [T(true)]);
        store.Save("en-GB", "Headset", "numbers", "one", [T(true)]);
        store.Clear("en-GB", "");
        Assert.Empty(store.Get("en-GB", ""));
        Assert.Single(store.Get("en-GB", "Headset"));
    }

    [Fact]
    public void A_damaged_file_starts_fresh()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        var store = new VoiceSetupProgressStore(FilePath);
        Assert.Empty(store.Get("en-GB", ""));
        store.Save("en-GB", "", "numbers", "one", [T(true)]);
        Assert.Single(store.Get("en-GB", ""));
    }

    [Fact]
    public void Grid_defaults_to_three_by_three()
    {
        var s = new ApplicationSettings();
        Assert.Equal(3, s.VoiceSetupGridColumns);
        Assert.Equal(3, s.VoiceSetupGridRows);
    }
}

/// <summary>Hear tries: the last clip per tile, in memory only.</summary>
public class VoiceSetupClipStoreTests
{
    private static readonly byte[] Wav = { 1, 2, 3 };

    [Fact]
    public void Keeps_the_last_clip_per_word_language_and_mic()
    {
        var s = new VoiceSetupClipStore();
        s.Put("en-GB", "Mic A", "numbers", "Zero", Wav);
        Assert.Equal(Wav, s.Get("en-GB", "Mic A", "numbers", "zero"));
        Assert.Null(s.Get("en-GB", "Mic B", "numbers", "zero"));
        Assert.Null(s.Get("en-US", "Mic A", "numbers", "zero"));
        Assert.Equal(new[] { "numbers|zero" }, s.Words("en-GB", "Mic A"));
    }

    [Fact]
    public void A_try_that_heard_nothing_removes_the_old_clip()
    {
        var s = new VoiceSetupClipStore();
        s.Put("en-GB", null, "numbers", "zero", Wav);
        s.Put("en-GB", null, "numbers", "zero", null);
        Assert.Null(s.Get("en-GB", null, "numbers", "zero"));
        Assert.Empty(s.Words("en-GB", null));
    }

    [Fact]
    public void The_oldest_clip_goes_past_the_limit()
    {
        var s = new VoiceSetupClipStore();
        for (int i = 0; i <= VoiceSetupClipStore.MaxClips; i++)
            s.Put("en-GB", null, "numbers", $"w{i}", Wav);
        Assert.Null(s.Get("en-GB", null, "numbers", "w0"));
        Assert.NotNull(s.Get("en-GB", null, "numbers", $"w{VoiceSetupClipStore.MaxClips}"));
        Assert.Equal(VoiceSetupClipStore.MaxClips, s.Words("en-GB", null).Count);
    }

    [Fact]
    public void Clear_only_clears_that_language_and_mic()
    {
        var s = new VoiceSetupClipStore();
        s.Put("en-GB", "Mic A", "numbers", "zero", Wav);
        s.Put("en-GB", "Mic B", "numbers", "zero", Wav);
        s.Clear("en-GB", "Mic A");
        Assert.Null(s.Get("en-GB", "Mic A", "numbers", "zero"));
        Assert.NotNull(s.Get("en-GB", "Mic B", "numbers", "zero"));
    }
}
