namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// The mode words of the shipped English voice pack, one entry for each
    /// mode in the main page's mode dropdown, in the dropdown's order. Kept
    /// apart from <c>VoicePhraseStore</c> because it needs no Windows speech
    /// code, so the tests (plain net10.0) can reach it.
    /// Colin, 2026-12-02: Voice Setup's mode tiles should match the dropdown
    /// (DATA-U, DATA-L and so on), "ritty" is how RTTY is said, and "see
    /// double you" isn't needed.
    /// </summary>
    public static class VoiceModeWords
    {
        /// <summary>Every mode, in the order of the mode dropdown (Pages/Index.cshtml).</summary>
        public static readonly IReadOnlyList<string> Order =
        [
            "LSB", "USB", "CW-U", "CW-L", "FM", "FM-N", "AM", "AM-N", "RTTY-L", "RTTY-U",
            "DATA-L", "DATA-U", "DATA-FM", "DATA-FM-N", "PSK", "C4FM",
        ];

        /// <summary>The mode as the dropdown shows it.</summary>
        public static string Label(string mode) => mode == "DATA-FM-N" ? "D-FM-N" : mode;

        /// <summary>
        /// Whether the radio's dropdown has the mode. MD code E is C4FM on the
        /// FT-991A and PSK on every other model. Null model: show both.
        /// </summary>
        public static bool OnRadio(string mode, string? radioModel) => mode switch
        {
            "C4FM" => radioModel == null || radioModel == "FT-991A",
            "PSK"  => radioModel == null || radioModel != "FT-991A",
            _      => true,
        };

        public static Dictionary<string, List<string>> Defaults() => new()
        {
            ["LSB"]       = ["l s b", "lower sideband"],
            ["USB"]       = ["u s b", "upper sideband"],
            ["CW-U"]      = ["c w", "c w upper"],
            ["CW-L"]      = ["c w lower"],
            ["FM"]        = ["f m"],
            ["FM-N"]      = ["f m narrow"],
            ["AM"]        = ["a m"],
            ["AM-N"]      = ["a m narrow"],
            ["RTTY-L"]    = ["ritty", "r t t y"],
            ["RTTY-U"]    = ["ritty upper", "r t t y upper"],
            ["DATA-L"]    = ["data lower", "data l"],
            ["DATA-U"]    = ["data", "data upper", "digital"],
            ["DATA-FM"]   = ["data f m"],
            ["DATA-FM-N"] = ["data f m narrow"],
            ["PSK"]       = ["p s k"],
            ["C4FM"]      = ["c four f m"],
        };

        /// <summary>
        /// Brings an English pack up to the full mode list: adds the missing
        /// modes and words, and takes "see double you" out of CW-U when "c w"
        /// is there. A pack whose USB words aren't the English ones is left
        /// alone, so a translated pack keeps its own words.
        /// </summary>
        public static void AddToEnglishPack(Dictionary<string, List<string>> vocab)
        {
            if (!vocab.TryGetValue("USB", out var usb) || usb == null ||
                !usb.Any(w => string.Equals(w?.Trim(), "u s b", StringComparison.OrdinalIgnoreCase)))
                return;

            if (vocab.TryGetValue("CW-U", out var cw) && cw != null &&
                cw.Any(w => string.Equals(w?.Trim(), "c w", StringComparison.OrdinalIgnoreCase)))
                cw.RemoveAll(w => string.Equals(w?.Trim(), "see double you", StringComparison.OrdinalIgnoreCase));

            foreach (var (key, words) in Defaults())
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
