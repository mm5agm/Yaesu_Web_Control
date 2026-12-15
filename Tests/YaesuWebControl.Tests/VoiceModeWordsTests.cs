using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services.Voice;

namespace YaesuWebControl.Tests;

/// <summary>
/// The mode words: one key per mode in the mode dropdown, each phrase once, and
/// the v13 upgrade (drop "see double you", add "ritty" and the missing modes).
/// Nothing here touches a radio.
/// </summary>
public class VoiceModeWordsTests
{
    [Fact]
    public void Every_dropdown_mode_has_words() =>
        Assert.Equal(VoiceModeWords.Order.OrderBy(k => k), VoiceModeWords.Defaults().Keys.OrderBy(k => k));

    [Fact]
    public void No_phrase_means_two_modes()
    {
        var seen = new Dictionary<string, string>();
        foreach (var (key, words) in VoiceModeWords.Defaults())
            foreach (var w in words)
            {
                Assert.False(seen.TryGetValue(w, out var other), $"\"{w}\" is both {other} and {key}");
                seen[w] = key;
            }
    }

    [Fact]
    public void Ritty_is_rtty_and_see_double_you_is_gone()
    {
        var d = VoiceModeWords.Defaults();
        Assert.Contains("ritty", d["RTTY-L"]);
        Assert.DoesNotContain(d.Values.SelectMany(v => v), w => w == "see double you");
    }

    [Fact]
    public void Labels_match_the_dropdown()
    {
        Assert.Equal("D-FM-N", VoiceModeWords.Label("DATA-FM-N"));
        Assert.Equal("DATA-U", VoiceModeWords.Label("DATA-U"));
    }

    [Theory]
    [InlineData("C4FM", "FT-991A", true)]
    [InlineData("C4FM", "FTDX101MP", false)]
    [InlineData("PSK", "FT-991A", false)]
    [InlineData("PSK", "FTDX10", true)]
    [InlineData("DATA-U", "FT-991A", true)]
    public void PSK_or_C4FM_by_radio(string mode, string model, bool on) =>
        Assert.Equal(on, VoiceModeWords.OnRadio(mode, model));

    [Fact]
    public void Upgrade_drops_see_double_you_and_adds_the_rest()
    {
        var vocab = new Dictionary<string, List<string>>
        {
            ["USB"] = ["u s b", "upper sideband"],
            ["CW-U"] = ["c w", "see double you"],
            ["RTTY-L"] = ["r t t y"],
            ["DATA-U"] = ["data", "my data word"],
        };
        VoiceModeWords.AddToEnglishPack(vocab);
        Assert.DoesNotContain("see double you", vocab["CW-U"]);
        Assert.Contains("ritty", vocab["RTTY-L"]);
        Assert.Contains("my data word", vocab["DATA-U"]);   // the user's own word stays
        foreach (var key in VoiceModeWords.Order) Assert.True(vocab.ContainsKey(key), key);
    }

    [Fact]
    public void Upgrade_leaves_another_language_alone()
    {
        var vocab = new Dictionary<string, List<string>> { ["USB"] = ["banda lateral superior"], ["CW-U"] = ["ce uve"] };
        VoiceModeWords.AddToEnglishPack(vocab);
        Assert.Equal(2, vocab.Count);
        Assert.Equal(["ce uve"], vocab["CW-U"]);
    }

    [Fact]
    public void Upgrade_twice_adds_nothing_more()
    {
        var vocab = new Dictionary<string, List<string>> { ["USB"] = ["u s b"] };
        VoiceModeWords.AddToEnglishPack(vocab);
        var once = vocab.Sum(kv => kv.Value.Count);
        VoiceModeWords.AddToEnglishPack(vocab);
        Assert.Equal(once, vocab.Sum(kv => kv.Value.Count));
    }
}
