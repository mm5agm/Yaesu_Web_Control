using Yaesu_Web_Control.Services.Voice;

namespace YaesuWebControl.Tests;

/// <summary>
/// The shipped pack's whole-MHz words: 2 m and 70 cm, digit by digit, and the v10
/// upgrade of a pack saved by an older build. Nothing here touches a radio.
/// </summary>
public class VoiceMhzPackTests
{
    private static Dictionary<string, List<string>> Mhz() => VoiceMhzWords.Defaults();

    [Theory]
    [InlineData("144", "one four four")]
    [InlineData("144", "one forty four")]
    [InlineData("144", "one hundred forty four")]
    [InlineData("144", "one hundred and forty four")]
    [InlineData("148", "one four eight")]
    [InlineData("430", "four three zero")]
    [InlineData("432", "four thirty two")]
    [InlineData("440", "four hundred and forty")]
    [InlineData("450", "four fifty")]
    [InlineData("14", "fourteen")]
    [InlineData("14", "one four")]
    [InlineData("50", "five zero")]
    [InlineData("10", "one zero")]
    [InlineData("7", "seven")]
    public void Shipped_pack_has_the_phrase(string mhz, string phrase) =>
        Assert.Contains(phrase, Mhz()[mhz]);

    [Fact]
    public void No_phrase_means_two_frequencies()
    {
        var seen = new Dictionary<string, string>();
        foreach (var (key, words) in Mhz())
            foreach (var w in words)
            {
                Assert.False(seen.TryGetValue(w, out var other), $"\"{w}\" is both {other} and {key}");
                seen[w] = key;
            }
    }

    [Fact]
    public void Single_digits_stay_single_words() =>
        Assert.Equal(["seven"], Mhz()["7"]);

    private static Dictionary<string, List<string>> OldEnglishPack() => new()
    {
        ["14"] = ["fourteen", "my fourteen"],
        ["21"] = ["twenty one"],
    };

    [Fact]
    public void Upgrade_adds_to_an_english_pack_and_keeps_the_users_words()
    {
        var mhz = OldEnglishPack();
        VoiceMhzWords.AddToEnglishPack(mhz);
        Assert.Equal(["fourteen", "my fourteen", "one four"], mhz["14"]);
        Assert.Contains("one forty four", mhz["144"]);
        Assert.Contains("four thirty two", mhz["432"]);
        Assert.Equal(["seven"], mhz["7"]);
    }

    [Fact]
    public void Upgrade_twice_adds_nothing_more()
    {
        var mhz = OldEnglishPack();
        VoiceMhzWords.AddToEnglishPack(mhz);
        int count = mhz.Sum(kv => kv.Value.Count);
        VoiceMhzWords.AddToEnglishPack(mhz);
        Assert.Equal(count, mhz.Sum(kv => kv.Value.Count));
    }

    [Fact]
    public void Upgrade_leaves_a_translated_pack_alone()
    {
        var mhz = new Dictionary<string, List<string>> { ["14"] = ["vierzehn"] };
        VoiceMhzWords.AddToEnglishPack(mhz);
        Assert.Single(mhz);
        Assert.Equal(["vierzehn"], mhz["14"]);
    }
}
