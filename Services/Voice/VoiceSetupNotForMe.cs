using System.Text.Json.Serialization;
using Yaesu_Web_Control.Models;

namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>One phrase taken out of the voice pack by "Not for me", kept so it can be put back.</summary>
    public sealed class VoiceSetupRemoved
    {
        public const string Mode = "mode", ModeTrigger = "mode-trigger", Band = "band", BandTrigger = "band-trigger",
            Mhz = "mhz", FrequencyTrigger = "freq-trigger";

        /// <summary>Which list it came from (the constants above).</summary>
        [JsonPropertyName("where")] public string Where { get; set; } = "";
        /// <summary>The vocabulary key ("17", "USB", "144"); empty for a trigger.</summary>
        [JsonPropertyName("key")] public string Key { get; set; } = "";
        [JsonPropertyName("phrase")] public string Phrase { get; set; } = "";
        /// <summary>Where it sat in its list, so Undo puts it back in the same place.</summary>
        [JsonPropertyName("index")] public int Index { get; set; }
    }

    /// <summary>What "Not for me" did to the pack for one tile.</summary>
    /// <param name="Note">Set when some or all of the word had to stay in the
    /// pack (it's the only word for something), so the tile is only hidden.</param>
    public sealed record VoiceSetupNotForMeResult(List<VoiceSetupRemoved> Removed, string? Note);

    /// <summary>
    /// "Not for me" (Colin, 2026-12-02: "I'd never say one seven metres"): the
    /// user won't say a tile's word, so it leaves the voice pack, and the speech
    /// engine stops listening for it. A word is only taken out where something
    /// else still says the same thing, so every mode, band and frequency can
    /// still be said. Words every frequency needs (the digits after the
    /// decimal word, the decimal word, the unit) and whole frequencies are
    /// never taken out: those tiles are only hidden. Pure, so the tests reach it.
    /// </summary>
    public static class VoiceSetupNotForMe
    {
        public static VoiceSetupNotForMeResult Remove(VoicePhrasesConfig config, string group, string word)
        {
            word = word.Trim();
            var removed = new List<VoiceSetupRemoved>();
            var kept = new List<string>();
            switch (group.ToLowerInvariant())
            {
                case VoiceSetupCatalog.Modes:
                    RemoveVocabulary(config.SetMode ??= new(), word, VoiceSetupRemoved.Mode, VoiceSetupRemoved.ModeTrigger,
                        VoiceModeWords.Label, removed, kept);
                    break;
                case VoiceSetupCatalog.Bands:
                    RemoveVocabulary(config.SetBand ??= new(), word, VoiceSetupRemoved.Band, VoiceSetupRemoved.BandTrigger,
                        VoiceBandWords.Name, removed, kept);
                    break;
                case VoiceSetupCatalog.Numbers:
                    RemoveNumber(config.SetFrequency ??= new(), word, removed, kept);
                    break;
                default:
                    return new(removed, "A whole frequency is made of number words, so it's only hidden here.");
            }
            string? note = kept.Count == 0 ? null
                : (removed.Count == 0 ? "It stays in your voice words, only hidden here: " : "Some of it stays in your voice words: ")
                  + string.Join("; ", kept.Distinct()) + ".";
            return new(removed, note);
        }

        /// <summary>Puts removed phrases back. A phrase that's there already isn't added twice.</summary>
        public static void Restore(VoicePhrasesConfig config, IEnumerable<VoiceSetupRemoved> removed)
        {
            // Last removed goes back first, so each lands where it was.
            foreach (var r in removed.Reverse())
            {
                var list = r.Where switch
                {
                    VoiceSetupRemoved.Mode => Entry((config.SetMode ??= new()).Vocabulary ??= new(), r.Key),
                    VoiceSetupRemoved.Band => Entry((config.SetBand ??= new()).Vocabulary ??= new(), r.Key),
                    VoiceSetupRemoved.Mhz => Entry((config.SetFrequency ??= new()).Mhz ??= new(), r.Key),
                    VoiceSetupRemoved.ModeTrigger => (config.SetMode ??= new()).Triggers ??= new(),
                    VoiceSetupRemoved.BandTrigger => (config.SetBand ??= new()).Triggers ??= new(),
                    VoiceSetupRemoved.FrequencyTrigger => (config.SetFrequency ??= new()).Triggers ??= new(),
                    _ => null,
                };
                if (list != null && !string.IsNullOrWhiteSpace(r.Phrase) && !list.Any(p => Same(p, r.Phrase)))
                    list.Insert(Math.Clamp(r.Index, 0, list.Count), r.Phrase);
            }
        }

        private static List<string> Entry(Dictionary<string, List<string>> vocab, string key)
        {
            if (!vocab.TryGetValue(key, out var list) || list == null) vocab[key] = list = new();
            return list;
        }

        private static void RemoveVocabulary(DecomposedCommand cmd, string word, string where, string triggerWhere,
            Func<string, string> name, List<VoiceSetupRemoved> removed, List<string> kept)
        {
            foreach (var (key, phrases) in cmd.Vocabulary ?? new())
            {
                if (phrases == null || !phrases.Any(p => Same(p, word))) continue;
                if (phrases.Count(p => !Same(p, word) && !string.IsNullOrWhiteSpace(p)) == 0)
                {
                    kept.Add($"it's the only word for {name(key)}");
                    continue;
                }
                foreach (var p in phrases.Where(p => Same(p, word)).ToList())
                {
                    removed.Add(new VoiceSetupRemoved { Where = where, Key = key, Phrase = p, Index = phrases.IndexOf(p) });
                    phrases.Remove(p);
                }
            }
            RemoveTrigger(cmd.Triggers ??= new(), word, triggerWhere, removed, kept);
        }

        private static void RemoveTrigger(List<string> triggers, string word, string where,
            List<VoiceSetupRemoved> removed, List<string> kept)
        {
            if (!triggers.Any(t => Same(t, word))) return;
            if (triggers.Count(t => !Same(t, word) && !string.IsNullOrWhiteSpace(t)) == 0)
            {
                kept.Add("it's the only word that starts the command");
                return;
            }
            foreach (var t in triggers.Where(t => Same(t, word)).ToList())
            {
                removed.Add(new VoiceSetupRemoved { Where = where, Phrase = t, Index = triggers.IndexOf(t) });
                triggers.Remove(t);
            }
        }

        private static void RemoveNumber(SetFrequencyPhrases f, string word, List<VoiceSetupRemoved> removed, List<string> kept)
        {
            bool needed = new[] { f.FracDigits, f.Point, f.Megahertz }.Any(l => l != null && l.Any(w => Same(w, word)));
            if (needed) kept.Add("every frequency needs it");

            // Only whole-MHz names that hold the word, and only where the
            // number keeps a name without it ("one hundred and forty four"
            // goes, "one forty four" stays).
            foreach (var (key, phrases) in f.Mhz ?? new())
            {
                if (phrases == null) continue;
                bool Holds(string p) => (p ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(w => Same(w, word));
                var with = phrases.Where(Holds).ToList();
                if (with.Count == 0) continue;
                if (with.Count == phrases.Count(p => !string.IsNullOrWhiteSpace(p)))
                {
                    if (!needed) kept.Add($"it's in every name for {key} MHz");
                    continue;
                }
                if (needed) continue;   // "one" stays everywhere if the digits need it anyway
                foreach (var p in with)
                {
                    removed.Add(new VoiceSetupRemoved { Where = VoiceSetupRemoved.Mhz, Key = key, Phrase = p, Index = phrases.IndexOf(p) });
                    phrases.Remove(p);
                }
            }
            RemoveTrigger(f.Triggers ??= new(), word, VoiceSetupRemoved.FrequencyTrigger, removed, kept);
        }

        private static bool Same(string? a, string? b) =>
            string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
