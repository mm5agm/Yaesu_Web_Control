using System.Text.Json;

namespace Yaesu_Web_Control.Services.VoiceKeyer
{
    /// <summary>
    /// The PC voice keyer's messages: .wav files in a folder of their own, with
    /// a messages.json beside them for the names and order. The radio's own
    /// voice memories hold 5; this holds <see cref="MaxMessages"/>.
    /// </summary>
    public sealed class PcVoiceMessageStore
    {
        public const int MaxMessages = 50;
        public const int MaxNameLength = 15;   // fits a message tile

        public sealed record Message(string Id, string Name, double Seconds, double PeakDb);

        private readonly string _folder;
        private readonly object _lock = new();
        private List<Message>? _messages;

        public PcVoiceMessageStore() : this(DefaultFolder) { }
        public PcVoiceMessageStore(string folder) => _folder = folder;

        public static string DefaultFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "voice-messages");

        public string Folder => _folder;
        private string IndexPath => Path.Combine(_folder, "messages.json");

        public IReadOnlyList<Message> List()
        {
            lock (_lock) return Load().ToList();
        }

        public Message? Find(string? id)
        {
            if (!IsId(id)) return null;
            lock (_lock) return Load().FirstOrDefault(m => m.Id == id);
        }

        /// <summary>Where a message's sound lives. Only for an id this store made.</summary>
        public string PathFor(string id) =>
            IsId(id) ? Path.Combine(_folder, $"{id}.wav") : throw new ArgumentException("Not a message id.", nameof(id));

        /// <summary>A fresh id and its file path, for a recording about to be made.</summary>
        public (string Id, string Path) NewFile()
        {
            Directory.CreateDirectory(_folder);
            var id = "m" + Guid.NewGuid().ToString("N")[..12];
            return (id, PathFor(id));
        }

        public bool IsFull
        {
            get { lock (_lock) return Load().Count >= MaxMessages; }
        }

        /// <summary>Adds a recorded file to the end of the list.</summary>
        public Message Add(string id, string? name, double seconds, double peakDb)
        {
            lock (_lock)
            {
                var list = Load();
                if (list.Count >= MaxMessages) throw new InvalidOperationException($"There are already {MaxMessages} messages.");
                var m = new Message(id, CleanName(name, list.Count + 1), Math.Round(seconds, 1), Math.Round(peakDb, 1));
                list.Add(m);
                Save(list);
                return m;
            }
        }

        public bool Rename(string id, string? name)
        {
            lock (_lock)
            {
                var list = Load();
                int i = list.FindIndex(m => m.Id == id);
                if (i < 0) return false;
                list[i] = list[i] with { Name = CleanName(name, i + 1) };
                Save(list);
                return true;
            }
        }

        public bool Delete(string id)
        {
            lock (_lock)
            {
                var list = Load();
                int i = list.FindIndex(m => m.Id == id);
                if (i < 0) return false;
                list.RemoveAt(i);
                Save(list);
                try { File.Delete(PathFor(id)); } catch { /* a locked file goes next time */ }
                return true;
            }
        }

        /// <summary>One line, at most <see cref="MaxNameLength"/> characters; blank becomes "Message n".</summary>
        public static string CleanName(string? name, int n)
        {
            var s = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (s.Length > MaxNameLength) s = s[..MaxNameLength].TrimEnd();
            return s.Length == 0 ? $"Message {n}" : s;
        }

        private static bool IsId(string? id) =>
            id is { Length: 13 } && id[0] == 'm' && id.Skip(1).All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

        private List<Message> Load()
        {
            if (_messages is not null) return _messages;
            try
            {
                var saved = File.Exists(IndexPath)
                    ? JsonSerializer.Deserialize<List<Message>>(File.ReadAllText(IndexPath)) ?? new()
                    : new();
                // A message whose file has gone is dropped, so Play never finds nothing.
                _messages = saved.Where(m => IsId(m.Id) && File.Exists(PathFor(m.Id))).Take(MaxMessages).ToList();
            }
            catch (Exception) { _messages = new(); }
            return _messages;
        }

        private void Save(List<Message> list)
        {
            Directory.CreateDirectory(_folder);
            var tmp = IndexPath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, IndexPath, overwrite: true);
            _messages = list;
        }
    }
}
