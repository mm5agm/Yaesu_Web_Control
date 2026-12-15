using System.Text.Json;
using System.Text.Json.Serialization;

namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>A tile the user marked "Not for me", and what that took out of the voice pack.</summary>
    public sealed class VoiceSetupHiddenTile
    {
        [JsonPropertyName("group")] public string Group { get; set; } = "";
        [JsonPropertyName("word")] public string Word { get; set; } = "";
        [JsonPropertyName("removed")] public List<VoiceSetupRemoved> Removed { get; set; } = new();
        [JsonPropertyName("hiddenUtc")] public DateTime HiddenUtc { get; set; }
    }

    public sealed class VoiceSetupHiddenFile
    {
        [JsonPropertyName("version")] public int Version { get; set; } = 1;

        /// <summary>Key: language. The newest tile is last.</summary>
        [JsonPropertyName("cultures")]
        public Dictionary<string, List<VoiceSetupHiddenTile>> Cultures { get; set; } = new();
    }

    /// <summary>
    /// The "Not for me" tiles, per language (a choice of words, so not per
    /// microphone), in %APPDATA%\MM5AGM\Yaesu Web Control\Voice\setup-hidden.json.
    /// Plain file I/O, so the tests reach it.
    /// </summary>
    public sealed class VoiceSetupHiddenStore
    {
        public static readonly string DefaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "Voice", "setup-hidden.json");

        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
        private readonly string _path;
        private readonly object _lock = new();

        public VoiceSetupHiddenStore() : this(DefaultPath) { }
        public VoiceSetupHiddenStore(string path) => _path = path;

        public List<VoiceSetupHiddenTile> Get(string culture)
        {
            lock (_lock)
                return Read().Cultures.TryGetValue(culture, out var list) ? list : new();
        }

        /// <summary>True if this group's word is hidden.</summary>
        public static bool IsHidden(IEnumerable<VoiceSetupHiddenTile> hidden, string group, string word) =>
            hidden.Any(h => Same(h.Group, group) && Same(h.Word, word));

        public void Add(string culture, string group, string word, IEnumerable<VoiceSetupRemoved> removed, DateTime? whenUtc = null)
        {
            lock (_lock)
            {
                var file = Read();
                if (!file.Cultures.TryGetValue(culture, out var list)) file.Cultures[culture] = list = new();
                // Hidden twice (two tabs): keep both lots of removed phrases, so Undo puts them all back.
                var had = list.FirstOrDefault(h => Same(h.Group, group) && Same(h.Word, word));
                if (had != null) list.Remove(had);
                list.Add(new VoiceSetupHiddenTile
                {
                    Group = group.Trim().ToLowerInvariant(),
                    Word = word.Trim(),
                    Removed = (had?.Removed ?? new()).Concat(removed).ToList(),
                    HiddenUtc = whenUtc ?? DateTime.UtcNow,
                });
                Write(file);
            }
        }

        /// <summary>
        /// Takes tiles off the hidden list and returns them: one tile, the
        /// newest (group and word null, for Undo) when <paramref name="newestOnly"/>,
        /// or all of them.
        /// </summary>
        public List<VoiceSetupHiddenTile> Take(string culture, string? group, string? word, bool newestOnly = false)
        {
            lock (_lock)
            {
                var file = Read();
                if (!file.Cultures.TryGetValue(culture, out var list) || list.Count == 0) return new();
                List<VoiceSetupHiddenTile> taken =
                    !string.IsNullOrWhiteSpace(group) && !string.IsNullOrWhiteSpace(word)
                        ? list.Where(h => Same(h.Group, group) && Same(h.Word, word)).ToList()
                    : newestOnly ? new() { list[^1] }
                    : list.ToList();
                if (taken.Count == 0) return taken;
                foreach (var t in taken) list.Remove(t);
                if (list.Count == 0) file.Cultures.Remove(culture);
                Write(file);
                return taken;
            }
        }

        private static bool Same(string? a, string? b) =>
            string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

        private VoiceSetupHiddenFile Read()
        {
            try
            {
                if (File.Exists(_path))
                    return JsonSerializer.Deserialize<VoiceSetupHiddenFile>(File.ReadAllText(_path)) ?? new();
            }
            catch (Exception) { /* a damaged file shows every tile again rather than breaking the page */ }
            return new();
        }

        private void Write(VoiceSetupHiddenFile file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(file, Json));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
