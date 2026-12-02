using Yaesu_Web_Control.Models;

namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>One word tile on the Voice Setup page: what to say, and what it's used for.</summary>
    /// <param name="Label">A heading shown above the word: the mode as the
    /// mode dropdown names it ("DATA-U"), so the tiles match the dropdown.</param>
    public sealed record VoiceSetupTile(string Word, IReadOnlyList<string> Uses, string? Label = null);

    /// <summary>
    /// A page group of tiles. Every try of a tile in the group is heard against
    /// a grammar of all the group's words, so a near miss ("fourteen" heard as
    /// "forty") shows up as the other word instead of a quiet pass.
    /// </summary>
    public sealed record VoiceSetupGroup(string Id, string Title, string Hint, IReadOnlyList<VoiceSetupTile> Tiles)
    {
        public IReadOnlyList<string> Words => Tiles.Select(t => t.Word).ToList();
    }

    /// <summary>
    /// Builds the Voice Setup tile groups from the active voice pack (see
    /// docs/design/voice-setup-tiles.md §7). Everything comes from the pack, so
    /// a translated pack gets its own words and a new pack word gets a tile
    /// with no page change. Nothing here talks to a radio or to the speech
    /// engine: it needs no Windows code, so the tests (plain net10.0) reach it.
    /// </summary>
    public static class VoiceSetupCatalog
    {
        public const string Numbers = "numbers";
        public const string Frequencies = "frequencies";
        public const string Modes = "modes";
        public const string Bands = "bands";

        // "and" only joins "one hundred and forty four", which also works
        // without it. Said alone it is too short to test fairly.
        private static readonly HashSet<string> NotATile = new(StringComparer.OrdinalIgnoreCase) { "and" };

        // A frequency inside each band, to ask the radio whether it has the band.
        private static readonly Dictionary<string, long> BandHz = new()
        {
            ["160"] = 1_900_000, ["80"] = 3_600_000, ["60"] = 5_357_000, ["40"] = 7_100_000,
            ["30"] = 10_120_000, ["20"] = 14_100_000, ["17"] = 18_100_000, ["15"] = 21_100_000,
            ["12"] = 24_940_000, ["10"] = 28_500_000, ["6"] = 50_200_000, ["4"] = 70_200_000,
            ["2"] = 144_300_000, ["70"] = 432_200_000,
        };

        /// <param name="canTune">Whether the radio can tune a frequency in Hz.
        /// Null means every band and example is shown.</param>
        /// <param name="radioModel">Picks PSK or C4FM (the same MD code). Null shows both.</param>
        public static IReadOnlyList<VoiceSetupGroup> Build(VoicePhrasesConfig config, Func<long, bool>? canTune = null,
            string? radioModel = null)
        {
            var groups = new List<VoiceSetupGroup>();
            void Add(VoiceSetupGroup g) { if (g.Tiles.Count > 0) groups.Add(g); }

            Add(NumberGroup(config.SetFrequency ?? new(), canTune));
            Add(FrequencyGroup(config.SetFrequency ?? new(), canTune));
            Add(ModeGroup(config.SetMode, radioModel));
            Add(VocabularyGroup(Bands, "Bands", "Say each band as it's written.",
                config.SetBand, VoiceBandWords.Name,
                key => canTune == null || !BandHz.TryGetValue(key, out var hz) || canTune(hz)));
            return groups;
        }

        /// <summary>The groups less the "Not for me" tiles. A group left with no tiles goes.</summary>
        public static IReadOnlyList<VoiceSetupGroup> WithoutHidden(IReadOnlyList<VoiceSetupGroup> groups,
            IReadOnlyCollection<VoiceSetupHiddenTile> hidden)
        {
            if (hidden.Count == 0) return groups;
            return groups
                .Select(g => g with { Tiles = g.Tiles.Where(t => !VoiceSetupHiddenStore.IsHidden(hidden, g.Id, t.Word)).ToList() })
                .Where(g => g.Tiles.Count > 0)
                .ToList();
        }

        public static VoiceSetupGroup? Find(IReadOnlyList<VoiceSetupGroup> groups, string? id) =>
            groups.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// One try's result. <paramref name="clear"/> is whether the engine was
        /// sure enough (the live listening bar). Heard = the tile's own word,
        /// clearly. A different word heard clearly is a near miss (WrongWord);
        /// a different word heard unsure is most likely noise, so just not heard.
        /// The tile's own word heard unsure is Nearly: the engine's best guess was
        /// right but below the live bar (Colin's "six", 2026-12-02: 23% and 35%),
        /// so it needs saying more clearly, not a different word.
        /// </summary>
        public static VoiceSetupTry Judge(string word, bool clear, string? heardText, float? confidence)
        {
            bool sameWord = string.Equals(heardText?.Trim(), word.Trim(), StringComparison.OrdinalIgnoreCase);
            return new VoiceSetupTry
            {
                Heard = clear && sameWord,
                HeardText = heardText,
                Confidence = confidence,
                WrongWord = clear && !sameWord && !string.IsNullOrWhiteSpace(heardText) ? heardText.Trim() : null,
                Nearly = !clear && sameWord,
            };
        }

        /// <summary>
        /// The number words, each once: whole-MHz words split into single words
        /// (once "twenty" and "one" work, "twenty one" does too), then the digit
        /// words after the decimal word, the decimal word, the unit word and the
        /// words that start a frequency command. Only the whole MHz the radio
        /// can tune: no 144 or 430 MHz words on a radio that stops at 4 m.
        /// </summary>
        private static VoiceSetupGroup NumberGroup(SetFrequencyPhrases f, Func<long, bool>? canTune)
        {
            var tiles = new TileList();
            foreach (var (key, phrases) in (f.Mhz ?? new()).Where(kv => VoiceHamMhz.IsAllowed(kv.Key) && TunesMhz(kv.Key, canTune)).OrderBy(kv => KeyOrder(kv.Key)))
                foreach (var phrase in phrases ?? new())
                    foreach (var word in SplitWords(phrase))
                        if (!NotATile.Contains(word))
                            tiles.Add(word, $"{key} MHz");
            foreach (var word in f.FracDigits ?? new())
                tiles.Add(word, "after the decimal word");
            foreach (var word in f.Point ?? new())
                tiles.Add(word, "the decimal word");
            foreach (var word in f.Megahertz ?? new())
                tiles.Add(word, "the unit");
            foreach (var word in f.Triggers ?? new())
                tiles.Add(word, "starts a frequency");
            tiles.SortBy(w => NumberValue(f, w));
            return new VoiceSetupGroup(Numbers, "Numbers",
                "Say each word on its own. These are the words every frequency is made of.", tiles.ToList());
        }

        /// <summary>True when the radio tunes some of this whole MHz (its start or its end).</summary>
        private static bool TunesMhz(string key, Func<long, bool>? canTune) =>
            canTune == null || !long.TryParse(key, out var mhz) || canTune(mhz * 1_000_000) || canTune(mhz * 1_000_000 + 999_999);

        /// <summary>
        /// Whole frequencies as a last check: words that work alone can still
        /// fail in a run. Built from the pack's own words; the 2 m and 70 cm
        /// ones only for a radio that tunes them.
        /// </summary>
        private static VoiceSetupGroup FrequencyGroup(SetFrequencyPhrases f, Func<long, bool>? canTune)
        {
            var tiles = new TileList();
            foreach (var (mhz, frac) in new[] { (7, "074"), (14, "074"), (21, "074"), (28, "074"), (144, "174"), (432, "174") })
            {
                long hz = mhz * 1_000_000L + long.Parse(frac) * 1_000L;
                if (canTune != null && !canTune(hz)) continue;
                var phrase = FrequencyPhrase(f, mhz, frac);
                if (phrase != null) tiles.Add(phrase, $"{mhz}.{frac} MHz");
            }
            return new VoiceSetupGroup(Frequencies, "Whole frequencies",
                "Say the whole frequency in one go. If one fails, check the red number tiles first.", tiles.ToList());
        }

        /// <summary>The spoken form of a frequency from the pack, or null if the pack lacks a word for it.</summary>
        public static string? FrequencyPhrase(SetFrequencyPhrases f, int mhz, string fracDigits)
        {
            string? First(List<string>? list) => list?.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p))?.Trim();
            var trigger = First(f.Triggers);
            var point = First(f.Point);
            var whole = f.Mhz != null && f.Mhz.TryGetValue(mhz.ToString(), out var w) ? First(w) : null;
            if (trigger == null || point == null || whole == null) return null;

            var digits = new List<string>();
            foreach (var c in fracDigits)
            {
                var word = DigitWord(f, c - '0');
                if (word == null) return null;
                digits.Add(word);
            }
            var unit = First(f.Megahertz);
            return string.Join(" ", new[] { trigger, whole, point }.Concat(digits).Concat(unit == null ? [] : [unit]));
        }

        // 1 to 9: the pack's single-word whole-MHz name, if it is also a digit
        // word. 0: the first digit word that names no whole MHz ("zero", not "oh").
        private static string? DigitWord(SetFrequencyPhrases f, int d)
        {
            var frac = (f.FracDigits ?? new()).Where(w => !string.IsNullOrWhiteSpace(w)).Select(w => w.Trim()).ToList();
            if (d == 0)
            {
                var named = (f.Mhz ?? new()).Values.Where(v => v != null).SelectMany(v => v!)
                    .Select(p => p.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
                return frac.FirstOrDefault(w => !named.Contains(w));
            }
            if (f.Mhz == null || !f.Mhz.TryGetValue(d.ToString(), out var names) || names == null) return null;
            return names.Select(n => n.Trim()).FirstOrDefault(n => frac.Contains(n, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The number a word stands for, worked out from the pack so it suits any
        /// language: the zero digit word is 0; a word that alone names a whole MHz
        /// is that number ("fourteen" = 14); a word that only appears inside a
        /// longer name takes its value from where it sits ("one forty four" = 144,
        /// so "forty" = 40; "four forty" = 440, so again 40). Null when it can't
        /// be told ("hundred", "point", "tune to"): those keep their place after
        /// the numbered words. Colin, 2026-12-01: zero before one, forty after thirty.
        /// </summary>
        internal static int? NumberValue(SetFrequencyPhrases f, string word)
        {
            if (string.Equals(DigitWord(f, 0), word, StringComparison.OrdinalIgnoreCase)) return 0;
            var names = (f.Mhz ?? new())
                .Where(kv => int.TryParse(kv.Key, out _) && kv.Value != null)
                .SelectMany(kv => kv.Value!.Select(p => (Mhz: int.Parse(kv.Key), Words: SplitWords(p).ToList())))
                .OrderBy(n => n.Mhz)
                .ToList();
            foreach (var n in names)
                if (n.Words.Count == 1 && string.Equals(n.Words[0], word, StringComparison.OrdinalIgnoreCase))
                    return n.Mhz;
            int? Single(string w) => names.FirstOrDefault(n => n.Words.Count == 1 &&
                string.Equals(n.Words[0], w, StringComparison.OrdinalIgnoreCase)).Mhz is var m && m > 0 ? m : null;
            foreach (var n in names)
            {
                var i = n.Words.FindIndex(w => string.Equals(w, word, StringComparison.OrdinalIgnoreCase));
                if (i < 1) continue;   // needs a word before it, so "forty" in "forty four" alone isn't guessed
                int rest = n.Mhz % 100;
                if (i == n.Words.Count - 1) { if (rest >= 10 && rest % 10 == 0) return rest; continue; }
                if (i == n.Words.Count - 2 && Single(n.Words[i + 1]) is int d && d < 10 && rest - d >= 10 && (rest - d) % 10 == 0)
                    return rest - d;
            }
            return null;
        }

        private static VoiceSetupGroup VocabularyGroup(string id, string title, string hint, DecomposedCommand? cmd,
            Func<string, string> useOf, Func<string, bool> include)
        {
            var tiles = new TileList();
            if (cmd != null)
            {
                foreach (var (key, phrases) in cmd.Vocabulary ?? new())
                    if (include(key))
                        foreach (var phrase in phrases ?? new())
                            tiles.Add(phrase, useOf(key));
                foreach (var trigger in cmd.Triggers ?? new())
                    tiles.Add(trigger, "starts the command");
            }
            return new VoiceSetupGroup(id, title, hint, tiles.ToList());
        }

        /// <summary>
        /// The mode tiles, in the mode dropdown's order, each headed with the
        /// mode as the dropdown shows it (Colin, 2026-12-02). Modes the radio's
        /// dropdown doesn't have are left out; a mode the user added that isn't
        /// in the dropdown comes after, under its own name.
        /// </summary>
        private static VoiceSetupGroup ModeGroup(DecomposedCommand? cmd, string? radioModel)
        {
            var tiles = new TileList();
            if (cmd != null)
            {
                var vocab = cmd.Vocabulary ?? new();
                var keys = VoiceModeWords.Order.Where(k => vocab.ContainsKey(k) && VoiceModeWords.OnRadio(k, radioModel))
                    .Concat(vocab.Keys.Where(k => !VoiceModeWords.Order.Contains(k)));
                foreach (var key in keys)
                    foreach (var phrase in vocab[key] ?? new())
                        tiles.Add(phrase, VoiceModeWords.Label(key), VoiceModeWords.Label(key));
                foreach (var trigger in cmd.Triggers ?? new())
                    tiles.Add(trigger, "starts the command");
            }
            return new VoiceSetupGroup(Modes, "Modes",
                "Each tile shows the mode as the mode list names it, and the word to say for it. Say the word on its own.",
                tiles.ToList());
        }

        private static IEnumerable<string> SplitWords(string? phrase) =>
            (phrase ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static double KeyOrder(string key) => double.TryParse(key, out var n) ? n : double.MaxValue;

        /// <summary>Tiles in first-seen order, one per word (case ignored), each listing every use.</summary>
        private sealed class TileList
        {
            private readonly List<(string Word, List<string> Uses, string? Label)> _tiles = new();

            public void Add(string? word, string use, string? label = null)
            {
                word = word?.Trim();
                if (string.IsNullOrEmpty(word)) return;
                var have = _tiles.FindIndex(t => string.Equals(t.Word, word, StringComparison.OrdinalIgnoreCase));
                if (have < 0) _tiles.Add((word, new List<string> { use }, label));
                else if (!_tiles[have].Uses.Contains(use)) _tiles[have].Uses.Add(use);
            }

            /// <summary>Numbered words first, smallest first; the rest after, in the order they came.</summary>
            public void SortBy(Func<string, int?> value)
            {
                var sorted = _tiles.Select((t, i) => (t, i, v: value(t.Word)))
                    .OrderBy(x => x.v.HasValue ? 0 : 1).ThenBy(x => x.v ?? 0).ThenBy(x => x.i)
                    .Select(x => x.t).ToList();
                _tiles.Clear();
                _tiles.AddRange(sorted);
            }

            public List<VoiceSetupTile> ToList() => _tiles.Select(t => new VoiceSetupTile(t.Word, t.Uses, t.Label)).ToList();
        }
    }
}
