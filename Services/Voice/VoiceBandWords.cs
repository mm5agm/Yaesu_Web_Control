namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// Band words added after the first pack: 2 m and 70 cm (pack v14, Colin
    /// 2026-12-02), for radios that have them (FT-991A). Radios without them
    /// don't show the tiles on Voice Setup, and the band command won't send
    /// a frequency the radio can't tune. Pure, so the tests reach it.
    /// </summary>
    public static class VoiceBandWords
    {
        /// <summary>The 2 m and 70 cm words. Key "70" is 70 cm, as in the band code everywhere else.</summary>
        public static Dictionary<string, List<string>> VhfUhf() => new()
        {
            ["2"] = ["two metres"],
            ["70"] = ["seventy centimetres"],
        };

        /// <summary>The band as written: "17 m", "70 cm".</summary>
        public static string Name(string key) => key == "70" ? "70 cm" : $"{key} m";

        /// <summary>The band as spoken back: "17 metres", "70 centimetres".</summary>
        public static string Spoken(long key) => key == 70 ? "70 centimetres" : $"{key} metres";

        /// <summary>
        /// The v14 pack upgrade: adds the 2 m and 70 cm words a pack is missing,
        /// and never removes or changes one. Only an English pack, recognised by
        /// "twenty metres" for 20 m: English words in a translated pack would be wrong.
        /// </summary>
        public static void AddToEnglishPack(Dictionary<string, List<string>> vocab)
        {
            if (!vocab.TryGetValue("20", out var twenty) || twenty == null ||
                !twenty.Any(w => string.Equals(w?.Trim(), "twenty metres", StringComparison.OrdinalIgnoreCase)))
                return;
            foreach (var (key, words) in VhfUhf())
            {
                if (!vocab.TryGetValue(key, out var have) || have == null)
                    vocab[key] = have = new List<string>();
                foreach (var w in words)
                    if (!have.Contains(w, StringComparer.OrdinalIgnoreCase))
                        have.Add(w);
            }
        }
    }
}
