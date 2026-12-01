namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// What the speech engine heard on each Voice Setup tile's last try, as a WAV,
    /// so the user can play it back (Colin, 2026-12-01). Held in memory only:
    /// nothing is written to disk, and it's gone when the program closes.
    /// Kept per language and microphone, like the results.
    /// </summary>
    public sealed class VoiceSetupClipStore
    {
        /// <summary>The most clips kept in all. The oldest goes first.</summary>
        public const int MaxClips = 100;

        private readonly object _lock = new();
        private readonly Dictionary<string, Dictionary<string, byte[]>> _runs = new(StringComparer.Ordinal);
        private readonly LinkedList<(string Run, string Word)> _order = new();

        /// <summary>Keeps this try's clip. No clip (nothing heard) removes the old one.</summary>
        public void Put(string culture, string? mic, string group, string word, byte[]? wav)
        {
            var run = VoiceSetupProgressStore.RunKey(culture, mic);
            var key = VoiceSetupProgressStore.WordKey(group, word);
            lock (_lock)
            {
                Remove(run, key);
                if (wav == null || wav.Length == 0) return;
                if (!_runs.TryGetValue(run, out var clips)) _runs[run] = clips = new(StringComparer.Ordinal);
                clips[key] = wav;
                _order.AddLast((run, key));
                while (_order.Count > MaxClips)
                {
                    var (oldRun, oldKey) = _order.First!.Value;
                    Remove(oldRun, oldKey);
                }
            }
        }

        public byte[]? Get(string culture, string? mic, string group, string word)
        {
            lock (_lock)
            {
                return _runs.TryGetValue(VoiceSetupProgressStore.RunKey(culture, mic), out var clips)
                    && clips.TryGetValue(VoiceSetupProgressStore.WordKey(group, word), out var wav) ? wav : null;
            }
        }

        /// <summary>The "group|word" keys that have a clip for this language and mic.</summary>
        public IReadOnlyList<string> Words(string culture, string? mic)
        {
            lock (_lock)
            {
                return _runs.TryGetValue(VoiceSetupProgressStore.RunKey(culture, mic), out var clips)
                    ? clips.Keys.ToList() : new List<string>();
            }
        }

        public void Clear(string culture, string? mic)
        {
            var run = VoiceSetupProgressStore.RunKey(culture, mic);
            lock (_lock)
            {
                if (!_runs.Remove(run)) return;
                for (var n = _order.First; n != null;)
                {
                    var next = n.Next;
                    if (n.Value.Run == run) _order.Remove(n);
                    n = next;
                }
            }
        }

        /// <summary>Must be called with _lock held.</summary>
        private void Remove(string run, string key)
        {
            if (_runs.TryGetValue(run, out var clips) && clips.Remove(key))
            {
                for (var n = _order.First; n != null; n = n.Next)
                    if (n.Value.Run == run && n.Value.Word == key) { _order.Remove(n); break; }
                if (clips.Count == 0) _runs.Remove(run);
            }
        }
    }
}
