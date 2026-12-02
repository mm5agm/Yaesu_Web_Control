using System.Text.Json;
using System.Text.Json.Serialization;

namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>One try at a tile: did the engine hear the word, and if not, what it heard.</summary>
    public sealed class VoiceSetupTry
    {
        [JsonPropertyName("heard")] public bool Heard { get; set; }
        [JsonPropertyName("heardText")] public string? HeardText { get; set; }
        [JsonPropertyName("confidence")] public float? Confidence { get; set; }
        /// <summary>Another word of the group, heard clearly: a near miss.</summary>
        [JsonPropertyName("wrongWord")] public string? WrongWord { get; set; }
        /// <summary>The tile's own word was the best guess, but too unsure to count.</summary>
        [JsonPropertyName("nearly")] public bool Nearly { get; set; }
    }

    public sealed class VoiceSetupWordResult
    {
        [JsonPropertyName("tries")] public List<VoiceSetupTry> Tries { get; set; } = new();
        [JsonPropertyName("testedUtc")] public DateTime TestedUtc { get; set; }
    }

    public sealed class VoiceSetupProgressFile
    {
        [JsonPropertyName("version")] public int Version { get; set; } = 1;

        /// <summary>Key "language|microphone", then "group|word" (lower case).</summary>
        [JsonPropertyName("runs")]
        public Dictionary<string, Dictionary<string, VoiceSetupWordResult>> Runs { get; set; } = new();
    }

    /// <summary>
    /// The Voice Setup tile results, kept per language and per microphone
    /// (a new mic deserves a new run), in %APPDATA%\MM5AGM\Yaesu Web Control\
    /// Voice\setup-progress.json. Holds the last three tries of each tile and
    /// when it was tested. No recordings. Plain file I/O, no Windows speech
    /// code, so the tests reach it.
    /// </summary>
    public sealed class VoiceSetupProgressStore
    {
        public const int TriesKept = 3;

        public static readonly string DefaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "Voice", "setup-progress.json");

        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
        private readonly string _path;
        private readonly object _lock = new();

        public VoiceSetupProgressStore() : this(DefaultPath) { }
        public VoiceSetupProgressStore(string path) => _path = path;

        public static string RunKey(string culture, string? mic) =>
            $"{culture}|{(string.IsNullOrWhiteSpace(mic) ? "Windows default" : mic.Trim())}";

        public static string WordKey(string group, string word) =>
            $"{group.Trim().ToLowerInvariant()}|{word.Trim().ToLowerInvariant()}";

        public Dictionary<string, VoiceSetupWordResult> Get(string culture, string? mic)
        {
            lock (_lock)
                return Read().Runs.TryGetValue(RunKey(culture, mic), out var run) ? run : new();
        }

        /// <summary>Saves a tile's tries, keeping the last three.</summary>
        public VoiceSetupWordResult Save(string culture, string? mic, string group, string word,
            IEnumerable<VoiceSetupTry> tries, DateTime? whenUtc = null)
        {
            lock (_lock)
            {
                var file = Read();
                var key = RunKey(culture, mic);
                if (!file.Runs.TryGetValue(key, out var run)) file.Runs[key] = run = new();
                var list = tries.ToList();
                var result = new VoiceSetupWordResult
                {
                    Tries = list.Skip(Math.Max(0, list.Count - TriesKept)).ToList(),
                    TestedUtc = whenUtc ?? DateTime.UtcNow,
                };
                run[WordKey(group, word)] = result;
                Write(file);
                return result;
            }
        }

        /// <summary>Start again: clears this language and mic's results. Words in the pack are not touched.</summary>
        public void Clear(string culture, string? mic)
        {
            lock (_lock)
            {
                var file = Read();
                if (file.Runs.Remove(RunKey(culture, mic))) Write(file);
            }
        }

        private VoiceSetupProgressFile Read()
        {
            try
            {
                if (File.Exists(_path))
                    return JsonSerializer.Deserialize<VoiceSetupProgressFile>(File.ReadAllText(_path)) ?? new();
            }
            catch (Exception) { /* a damaged file starts a fresh run rather than breaking the page */ }
            return new();
        }

        private void Write(VoiceSetupProgressFile file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(file, Json));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
