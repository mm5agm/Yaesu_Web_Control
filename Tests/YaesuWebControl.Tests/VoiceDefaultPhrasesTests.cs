using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace YaesuWebControl.Tests;

/// <summary>
/// A new install gets the built-in voice phrases (VoicePhraseStore.BuildDefaults).
/// They must not have a real duplicate (a phrase said on its own that matches two
/// commands), and the Settings editor must not warn about value words such as
/// "off" that repeat across commands ("attenuator off", "preamp off", "AGC off").
///
/// VoicePhraseStore is Windows-only and not in the test build, so this reads
/// BuildDefaults from the source.
/// </summary>
public class VoiceDefaultPhrasesTests
{
    // "oh" was taken out of the decimal digits in pack v11: the recogniser took
    // "two" for "oh" and set a 0. New installs don't get it, and the v11 upgrade
    // takes it out of older packs unless it is their only word for 0.
    [Fact]
    public void Decimal_digits_have_no_oh()
    {
        var src = File.ReadAllText(Locate("Services/Voice/VoicePhraseStore.cs"));
        var frac = Regex.Match(src, @"FracDigits\s*=\s*\[([^\]]*)\]");
        Assert.True(frac.Success, "FracDigits not found in BuildDefaults");
        Assert.Contains("\"zero\"", frac.Groups[1].Value);
        Assert.DoesNotContain("\"oh\"", frac.Groups[1].Value);
        Assert.Contains("if (config.Version < 11)", src);
        Assert.Contains("MigrateToV11(config);", src);
    }

    // "mega hertz" was taken out in pack v12: it is the same sound as
    // "megahertz", so Voice Setup showed two tiles for one word.
    [Fact]
    public void Megahertz_is_said_one_way()
    {
        var src = File.ReadAllText(Locate("Services/Voice/VoicePhraseStore.cs"));
        var mhz = Regex.Match(src, @"Megahertz\s*=\s*\[([^\]]*)\]");
        Assert.True(mhz.Success, "Megahertz not found in BuildDefaults");
        Assert.Contains("\"megahertz\"", mhz.Groups[1].Value);
        Assert.DoesNotContain("\"mega hertz\"", mhz.Groups[1].Value);
        Assert.Contains("Version = 13,", src);
        Assert.Contains("if (config.Version < 12)", src);
        Assert.Contains("MigrateToV12(config);", src);
    }

    // (scope, phrase): scope is "" for phrases said on their own, or the
    // command name ("SetAttenuator") for its value words.
    private static List<(string Scope, string Phrase)> DefaultPhrases()
    {
        var src = File.ReadAllText(Locate("Services/Voice/VoicePhraseStore.cs"));
        var start = src.IndexOf("public static VoicePhrasesConfig BuildDefaults()");
        Assert.True(start > 0, "BuildDefaults not found");
        var src2 = src.Replace("\r\n", "\n");
        start = src2.IndexOf("public static VoicePhrasesConfig BuildDefaults()");
        var end = src2.IndexOf("\n        };", start);
        Assert.True(end > start, "end of BuildDefaults not found");
        var lines = src2[start..end].Split('\n');

        var result = new List<(string, string)>();
        var section = "";
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            var head = Regex.Match(line, @"^(\w+)\s*=\s*new\(\)");
            if (head.Success)
            {
                // "Vocabulary = new()" sits inside a command; keep the command's name.
                if (head.Groups[1].Value != "Vocabulary") section = head.Groups[1].Value;
                continue;
            }

            string? scope = null;
            string list;
            if (Regex.IsMatch(line, @"^(Triggers|Phrases)\s*=") || line.StartsWith("new() {"))
            {
                var m = Regex.Match(line, @"(Triggers|Phrases)\s*=\s*\[([^\]]*)\]");
                if (!m.Success) continue;
                scope = ""; list = m.Groups[2].Value;
            }
            else if (line.StartsWith("["))
            {
                var m = Regex.Match(line, @"^\[[^\]]+\]\s*=\s*\[([^\]]*)\]");
                if (!m.Success) continue;
                scope = section == "SimpleCommands" ? "" : section;
                list = m.Groups[1].Value;
            }
            else continue;

            foreach (Match q in Regex.Matches(list, "\"([^\"]*)\""))
                result.Add((scope, q.Groups[1].Value.Trim().ToLowerInvariant()));
        }
        return result;
    }

    [Fact]
    public void TheDefaultsAreRead()
    {
        var all = DefaultPhrases();
        Assert.Contains(("", "swap v f o"), all);
        Assert.Contains(("", "attenuator"), all);
        Assert.Contains(("SetAttenuator", "off"), all);
        Assert.Contains(("", "copy a to b"), all);
    }

    [Fact]
    public void PhrasesSaidOnTheirOwnAreUnique()
    {
        var dupes = DefaultPhrases().Where(p => p.Scope == "").GroupBy(p => p.Phrase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(dupes.Count == 0, "Duplicate phrases in the defaults: " + string.Join(", ", dupes));
    }

    [Fact]
    public void ValueWordsAreUniqueWithinEachCommand()
    {
        var dupes = DefaultPhrases().Where(p => p.Scope != "").GroupBy(p => p)
            .Where(g => g.Count() > 1).Select(g => g.Key.Scope + " " + g.Key.Phrase).ToList();
        Assert.True(dupes.Count == 0, "A command uses a value word twice: " + string.Join(", ", dupes));
    }

    [Fact]
    public void OffIsAValueWordInMoreThanOneCommand()
    {
        // The case Colin saw flagged. It is fine: each is said after its trigger.
        Assert.True(DefaultPhrases().Count(p => p.Phrase == "off" && p.Scope != "") > 1);
    }

    [Fact]
    public void TheEditorScopesValueWordsToTheirCommand()
    {
        var src = File.ReadAllText(Locate("Pages/Settings.cshtml"));
        var start = src.IndexOf("function ywcCheckDuplicatePhrases");
        Assert.True(start > 0);
        Assert.Contains("'.vocab.'", src.Substring(start, 2000));
    }

    private static string Locate(string relative)
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, relative);
    }
}
