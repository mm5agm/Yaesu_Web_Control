using System.Text.RegularExpressions;
using Xunit;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// The SH code to Hz tables exist twice: in the browser for the Filter
    /// Function Display, and in C# for the CW decoder, which runs server-side
    /// and cannot reach the browser's copy. Two transcriptions of the same CAT
    /// manual drift apart, so these tests parse the JavaScript and hold the C#
    /// to it.
    ///
    /// If this fails after an edit to one copy, the fix is to make the other
    /// match. Relaxing the test just restores the drift it exists to prevent.
    /// </summary>
    public class YaesuIfWidthTests
    {
        [Theory]
        [InlineData("FTdx101MP", "USB", 8, 1650)]
        [InlineData("FTdx101MP", "CW-U", 8, 400)]   // same code, different mode
        [InlineData("FTdx101MP", "CW-U", 10, 500)]
        [InlineData("FTdx10", "USB", 12, 2250)]     // differs from the 101's 2200
        [InlineData("FT-710", "CW-U", 12, 800)]
        [InlineData("FT-710", "CW-U", 2, 100)]
        [InlineData("FT-710", "USB", 20, 3000)]     // Table 3: was 3200, one step too wide
        [InlineData("FT-710", "USB", 21, 3200)]
        [InlineData("FT-710", "USB", 22, 3500)]
        [InlineData("FT-710", "USB", 23, 4000)]
        [InlineData("FTdx10", "USB", 20, 3000)]
        [InlineData("FTdx10", "USB", 23, 4000)]
        [InlineData("FTDX3000", "CW-U", 10, 500)]
        [InlineData("FTDX3000", "USB", 10, 1950)]
        [InlineData("FTDX1200", "USB", 24, 3800)]
        [InlineData("FTDX5000MP", "USB", 12, 2250)]     // FTDX3000: 2200
        [InlineData("FTDX5000D", "USB", 13, 2400)]      // FTDX3000: 2300
        [InlineData("FTDX5000D", "CW-U", 10, 500)]
        [InlineData("FTdx101MP", "DATA-U", 13, 1200)]   // DATA reads the PSK/CW column: measured 1166, 2026-09-24
        [InlineData("FTdx101MP", "DATA-L", 9, 450)]     // measured 428; the SSB column said 1800
        public void KnownWidths(string model, string mode, int code, int expected)
            => Assert.Equal(expected, YaesuIfWidth.HzFor(model, mode, code));

        [Theory]
        [InlineData("FTDX3000", "CW-U", 5, 250)]
        [InlineData("FTDX5000MP", "CW-L", 1, 50)]
        public void NarrowWidths(string model, string mode, int code, int expected)
            => Assert.Equal(expected, YaesuIfWidth.HzFor(model, mode, code));

        // The Narrow and Wide columns of each CAT manual's SH table.
        [Theory]
        [InlineData("FTDX5000MP", "USB", 6, "NA01;SH006;")]
        [InlineData("FTDX5000MP", "USB", 7, "SH007;")]      // 1500 Hz is in both
        [InlineData("FTDX5000MP", "USB", 8, "NA00;SH008;")]
        [InlineData("FTDX3000", "LSB", 8, "NA01;SH008;")]
        [InlineData("FTDX3000", "LSB", 9, "SH009;")]        // 1800 Hz is in both
        [InlineData("FTDX1200", "LSB", 10, "NA00;SH010;")]
        [InlineData("FT-991A", "USB", 3, "NA01;SH003;")]
        [InlineData("FTDX5000D", "CW-U", 5, "NA01;SH005;")]
        [InlineData("FTDX5000D", "CW-U", 10, "SH010;")]     // 500 Hz is in both
        [InlineData("FTDX5000D", "RTTY-L", 11, "NA00;SH011;")]
        [InlineData("FTDX5000D", "USB", 0, "SH000;")]       // the radio's default
        [InlineData("FTDX5000D", "USB", 14, "SH014;")]      // not a width it has
        [InlineData("FTDX5000D", "FM", 5, "SH005;")]        // NA is FM-N there
        [InlineData("FTDX5000D", null, 5, "SH005;")]
        [InlineData("FTdx101MP", "CW-U", 5, "SH0005;")]     // no columns
        [InlineData("FTX-1", "USB", 3, "SH0003;")]
        public void SettingAWidth_SwitchesNarrowWhenTheRadioNeedsIt(string model, string? mode, int code, string sent)
            => Assert.Equal(sent, CatCommands.FormatIfWidth(model, "0", code, mode));

        [Fact]
        public void TheNarrowSwitch_IsSentToTheSameReceiver()
            => Assert.Equal("NA11;SH103;", CatCommands.FormatIfWidth("FTDX5000MP", "1", 3, "CW-U"));

        [Theory]
        [InlineData("FTdx101MP", "AM", 8)]      // AM offers no IF width at all
        [InlineData("FTdx101MP", "FM", 8)]
        [InlineData("FTdx101MP", "CW-U", 0)]    // 0 is the radio's own default
        [InlineData("FTdx101MP", "CW-U", 99)]   // not a code the radio exposes
        [InlineData("FT-710", "CW-U", 22)]      // CW stops at 21
        [InlineData("FTX-1", "C4FM-DN", 8)]     // FM, so no IF width
        [InlineData("FTDX5000MP", "USB", 14)]   // its SH table skips 14
        [InlineData("NoSuchRig", "CW-U", 8)]
        public void NoAnswerIsNull(string model, string mode, int code)
            => Assert.Null(YaesuIfWidth.HzFor(model, mode, code));

        [Fact]
        public void ModelSetMatchesJavaScript()
        {
            var js = ParseJavaScriptTables();
            Assert.Equal(
                js.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray(),
                YaesuIfWidth.KnownModels.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray());
        }

        [Fact]
        public void EveryCodeMatchesJavaScript()
        {
            var js = ParseJavaScriptTables();
            var mismatches = new List<string>();

            foreach (var (model, groups) in js)
            {
                foreach (var (group, table) in groups)
                {
                    string mode = group == "cw" ? "CW-U" : "USB";

                    // Exhaustive over the code space either copy could use, so a
                    // code present in one and absent from the other fails
                    // whichever side it is missing from.
                    for (int code = 0; code <= 40; code++)
                    {
                        int? fromJs = table.TryGetValue(code, out int hz) ? hz : (int?)null;
                        int? fromCs = YaesuIfWidth.HzFor(model, mode, code);
                        if (fromJs != fromCs)
                            mismatches.Add($"{model}/{group} code {code}: js={Show(fromJs)} cs={Show(fromCs)}");
                    }
                }
            }

            Assert.True(mismatches.Count == 0,
                "C# and JavaScript IF width tables disagree:" + Environment.NewLine + "  " +
                string.Join(Environment.NewLine + "  ", mismatches));

            static string Show(int? v) => v?.ToString() ?? "none";
        }

        // ---- the JavaScript side -------------------------------------------

        /// <summary>model -> group ("ssb"/"cw") -> code -> Hz, read from the JS.</summary>
        private static Dictionary<string, Dictionary<string, Dictionary<int, int>>> ParseJavaScriptTables()
        {
            string text = File.ReadAllText(LocateJavaScript());

            // Strip line comments first: the tables are heavily annotated and
            // the comments contain digits and colons that would otherwise parse
            // as entries.
            text = Regex.Replace(text, @"//[^\n]*", "");

            string tables = BalancedBlock(text, text.IndexOf("const TABLES", StringComparison.Ordinal));
            var result = new Dictionary<string, Dictionary<string, Dictionary<int, int>>>(StringComparer.OrdinalIgnoreCase);

            foreach (Match m in Regex.Matches(tables, @"'(?<model>[^']+)'\s*:\s*\{"))
            {
                string body = BalancedBlock(tables, m.Index + m.Length - 1);
                var groups = new Dictionary<string, Dictionary<int, int>>();

                foreach (Match g in Regex.Matches(body, @"\b(?<group>ssb|cw)\s*:\s*\{"))
                {
                    string groupBody = BalancedBlock(body, g.Index + g.Length - 1);
                    var codes = new Dictionary<int, int>();
                    foreach (Match e in Regex.Matches(groupBody, @"(?<code>\d+)\s*:\s*(?<hz>\d+|'default')"))
                    {
                        // 'default' is code 0's placeholder: the radio decides
                        // and does not say what it decided, so it is the same as
                        // having no entry at all.
                        if (e.Groups["hz"].Value == "'default'") continue;
                        codes[int.Parse(e.Groups["code"].Value)] = int.Parse(e.Groups["hz"].Value);
                    }
                    groups[g.Groups["group"].Value] = codes;
                }

                if (groups.Count > 0) result[m.Groups["model"].Value] = groups;
            }

            // Aliases assigned after the literal, e.g.
            //   TABLES['FTdx101D'] = TABLES['FTdx101MP'];
            foreach (Match a in Regex.Matches(text,
                         @"TABLES\['(?<alias>[^']+)'\]\s*=\s*TABLES\['(?<target>[^']+)'\]"))
            {
                if (result.TryGetValue(a.Groups["target"].Value, out var target))
                    result[a.Groups["alias"].Value] = target;
            }

            Assert.NotEmpty(result);
            return result;
        }

        /// <summary>The { ... } block at or after <paramref name="from"/>, brace-matched.</summary>
        private static string BalancedBlock(string text, int from)
        {
            int open = text.IndexOf('{', from);
            Assert.True(open >= 0, "no opening brace found");

            int depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                if (text[i] == '{') depth++;
                else if (text[i] == '}' && --depth == 0)
                    return text.Substring(open + 1, i - open - 1);
            }

            throw new InvalidOperationException("unbalanced braces in if-width-tables.js");
        }

        /// <summary>
        /// Walk up from the test assembly to the repository root. The binary
        /// sits several levels below it and the depth differs between a local
        /// build and a published one, so search rather than assume.
        /// </summary>
        private static string LocateJavaScript()
        {
            const string relative = "wwwroot/js/ui/if-width-tables.js";
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir is not null)
            {
                string candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }

            throw new FileNotFoundException(
                $"Could not find {relative} above {AppContext.BaseDirectory}. This test " +
                "compares the C# IF width tables against the browser's copy and needs both.");
        }
    
        // ---- CodeForHz: the reverse lookup Reader Mode needs ----------------

        [Theory]
        [InlineData("FTdx101MP", 250, 5)]    // exactly on a step
        [InlineData("FTdx101MP", 260, 5)]    // nearer 250 than 300
        [InlineData("FTdx101MP", 280, 6)]    // nearer 300 than 250
        [InlineData("FTdx10",    250, 5)]
        [InlineData("FT-710",    250, 5)]
        [InlineData("FT-710",    200, 4)]
        [InlineData("FTDX3000",  250, 5)]    // in its Narrow column
        public void The_nearest_available_CW_width_is_chosen(string model, int wantedHz, int expectedCode)
        {
            Assert.Equal(expectedCode, YaesuIfWidth.CodeForHz(model, "CW-U", wantedHz));
        }

        [Fact]
        public void A_tie_resolves_to_the_wider_filter()
        {
            // 175 Hz is exactly between the 101's 150 (code 3) and 200 (code 4).
            // Wider wins, because a filter narrower than asked for can put the
            // CW pitch outside the passband and lose a signal the operator can
            // hear - which is the opposite of what Reader Mode is for.
            Assert.Equal(4, YaesuIfWidth.CodeForHz("FTdx101MP", "CW-U", 175));
        }

        [Fact]
        public void A_width_below_everything_the_radio_has_still_gets_the_narrowest()
        {
            // Refusing would leave the filter wide open, which helps nobody.
            Assert.Equal(1, YaesuIfWidth.CodeForHz("FTDX3000", "CW-U", 10));
        }

        [Fact]
        public void The_answer_is_mode_aware_because_the_codes_are()
        {
            // Code 5 is 250 Hz in CW and 1100 Hz in SSB on the 101. A reverse
            // lookup that ignored the mode would hand Reader Mode a code that
            // means something else entirely.
            Assert.Equal(5,  YaesuIfWidth.CodeForHz("FTdx101MP", "CW-U", 250));
            Assert.Equal(1,  YaesuIfWidth.CodeForHz("FTdx101MP", "USB",  250));
        }

        [Theory]
        [InlineData("FT-891", "CW-U")]    // a model with no table here
        [InlineData("FTdx101MP", "AM")]   // a mode with no IF width at all
        [InlineData("FTdx101MP", "FM")]
        public void No_table_means_no_answer_rather_than_a_guess(string model, string mode)
        {
            // Null is the instruction to leave the operator's filter alone. A
            // guessed SH code would set a bandwidth nobody chose on a rig
            // nobody here has tested against.
            Assert.Null(YaesuIfWidth.CodeForHz(model, mode, 250));
        }

        [Fact]
        public void Every_code_it_returns_maps_back_to_a_real_width()
        {
            // The round trip is the actual contract: whatever CodeForHz picks
            // has to be a code HzFor recognises, or Reader Mode would send the
            // radio an SH code the rest of the app cannot interpret.
            foreach (var model in YaesuIfWidth.KnownModels)
            {
                for (int wanted = 50; wanted <= 4000; wanted += 25)
                {
                    var code = YaesuIfWidth.CodeForHz(model, "CW-U", wanted);
                    Assert.NotNull(code);
                    Assert.NotNull(YaesuIfWidth.HzFor(model, "CW-U", code!.Value));
                }
            }
        }
}
}
