using System.Text.Json;
using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// Named snapshots of the whole memory list, kept in one JSON file beside
    /// memories.json. Radio-agnostic, like <see cref="MemoryService"/>; the
    /// app passes the file path in.
    /// </summary>
    public class MemoryBankService
    {
        private static readonly JsonSerializerOptions _opts = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private readonly SemaphoreSlim _lock = new(1, 1);
        private readonly MemoryService _memoryService;
        private readonly string _path;
        private Dictionary<string, List<AppMemory>> _banks = new();

        /// <param name="path">Full path of memory-banks.json. The app passes its
        /// user-data location; tests pass a scratch file.</param>
        public MemoryBankService(MemoryService memoryService, string path)
        {
            _memoryService = memoryService;
            _path = path;
            LoadFromDisk();
        }

        private void LoadFromDisk()
        {
            try
            {
                if (!File.Exists(_path)) return;
                var json = File.ReadAllText(_path);
                _banks = JsonSerializer.Deserialize<Dictionary<string, List<AppMemory>>>(json, _opts)
                    ?? new Dictionary<string, List<AppMemory>>();
            }
            catch
            {
                _banks = new Dictionary<string, List<AppMemory>>();
            }
        }

        private void SaveToDisk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(_banks, _opts));
        }

        /// <summary>
        /// The bank last loaded into, or saved from, the working list, while
        /// the two still match by name. Not kept across a restart.
        /// </summary>
        public string? LoadedBank { get; private set; }

        /// <summary>The working list was replaced by something that is not a bank.</summary>
        public void ForgetLoadedBank() => LoadedBank = null;

        public IReadOnlyList<string> GetBankNames() =>
            _banks.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>
        /// Copies of one bank's entries in list order, without loading it, or
        /// null when there is no such bank. The list scan reads a bank this way
        /// (Bruce VK2RT's scan banks), and the Memories page shows its entries.
        /// </summary>
        public IReadOnlyList<AppMemory>? GetBank(string name)
        {
            _lock.Wait();
            try
            {
                return _banks.TryGetValue(name, out var bank)
                    ? bank.OrderBy(m => m.SortOrder).ThenBy(m => m.Id).Select(m => m.Clone()).ToList()
                    : null;
            }
            finally { _lock.Release(); }
        }

        /// <summary>
        /// Takes one entry out of a bank, by its id in the bank, without loading
        /// it. When that bank is the one in the working list, the matching
        /// working memory (same frequency, mode and label) goes too, so a later
        /// save of the working list over the bank doesn't put it back. Returns
        /// false, changing nothing, when there is no such bank or entry.
        /// </summary>
        public async Task<bool> RemoveFromBankAsync(string name, int id)
        {
            AppMemory removed;
            bool alsoWorking;
            await _lock.WaitAsync();
            try
            {
                if (!_banks.TryGetValue(name, out var bank)) return false;
                var entry = bank.FirstOrDefault(m => m.Id == id);
                if (entry == null) return false;
                bank.Remove(entry);
                SaveToDisk();
                removed = entry;
                alsoWorking = LoadedBank == name;
            }
            finally { _lock.Release(); }

            if (alsoWorking)
            {
                var match = _memoryService.GetAll().FirstOrDefault(m =>
                    m.FrequencyHz == removed.FrequencyHz && m.Mode == removed.Mode && m.Label == removed.Label);
                if (match != null) await _memoryService.DeleteAsync(match.Id);
            }
            return true;
        }

        public async Task SaveBankAsync(string name)
        {
            // Copies, not the live objects: a bank is a snapshot, and must
            // not change when the working list is edited afterwards.
            var memories = _memoryService.GetAll().Select(m => m.Clone()).ToList();
            await _lock.WaitAsync();
            try
            {
                _banks[name] = memories;
                SaveToDisk();
                LoadedBank = name;
            }
            finally { _lock.Release(); }
        }

        /// <summary>
        /// Adds one memory to the end of a bank, without loading the bank.
        /// When that bank is the one in the working list (<see cref="LoadedBank"/>)
        /// it goes on the end of the working list too, so a later save of
        /// the working list over the bank does not drop it. Returns false,
        /// changing nothing, when there is no such bank.
        /// </summary>
        public async Task<bool> AddToBankAsync(string name, AppMemory memory)
        {
            bool alsoWorking;
            await _lock.WaitAsync();
            try
            {
                if (!_banks.TryGetValue(name, out var bank)) return false;
                var copy = memory.Clone();
                copy.Id = bank.Count > 0 ? bank.Max(m => m.Id) + 1 : 1;
                copy.SortOrder = bank.Count > 0 ? bank.Max(m => m.SortOrder) + 1 : 1;
                bank.Add(copy);
                SaveToDisk();
                alsoWorking = LoadedBank == name;
            }
            finally { _lock.Release(); }

            if (alsoWorking)
            {
                var working = memory.Clone();
                working.Id = 0;
                var all = _memoryService.GetAll();
                working.SortOrder = all.Count > 0 ? all.Max(m => m.SortOrder) + 1 : 1;
                await _memoryService.AddAsync(working);
            }
            return true;
        }

        /// <summary>
        /// Create a bank from an arbitrary entry list, bypassing the
        /// "snapshot current memories" pattern of <see cref="SaveBankAsync"/>.
        /// Used for the themed-starter-bank flow where each themed bank is
        /// derived from the bundled region JSON, not from whatever the user
        /// currently has loaded. Returns true if the bank was written,
        /// false if it already existed and overwrite was false.
        /// </summary>
        public async Task<bool> CreateBankWithEntriesAsync(string name, List<AppMemory> entries, bool overwriteIfExists)
        {
            await _lock.WaitAsync();
            try
            {
                if (!overwriteIfExists && _banks.ContainsKey(name)) return false;
                _banks[name] = entries;
                SaveToDisk();
                return true;
            }
            finally { _lock.Release(); }
        }

        /// <summary>What <see cref="PickAsync"/> did.</summary>
        public enum PickResult { Saved, AlreadyExists, NoSuchBank, NoSuchMemory, NameTaken }

        /// <summary>
        /// Makes or changes a bank from a tick-list, without loading it and
        /// without touching the working list. Create: the bank is copies of
        /// the memories in <paramref name="add"/>. Otherwise the entries in
        /// <paramref name="remove"/> (ids in the bank) go and the memories in
        /// <paramref name="add"/> are put on the end; an entry in neither list
        /// stays, so one added elsewhere meanwhile isn't lost. Anything but
        /// Saved changes nothing.
        /// <para><paramref name="newName"/> renames an existing bank, never over
        /// another one (NameTaken). <paramref name="byFrequency"/> puts the whole
        /// bank in frequency order, which is the order it is scanned in.</para>
        /// <para>A bank with other channels in it no longer matches the working list, so it
        /// stops being <see cref="LoadedBank"/>. Otherwise taking an entry out
        /// later would delete the user's own memory as well. A new name or
        /// order alone leaves it the loaded bank.</para>
        /// </summary>
        public async Task<PickResult> PickAsync(string name, IReadOnlyCollection<int> add,
            IReadOnlyCollection<int> remove, bool create, bool overwrite,
            string? newName = null, bool byFrequency = false)
        {
            var wanted = add.ToHashSet();
            var added = _memoryService.GetAll().Where(m => wanted.Contains(m.Id))
                .OrderBy(m => m.SortOrder).ThenBy(m => m.Id).Select(m => m.Clone()).ToList();
            await _lock.WaitAsync();
            try
            {
                var exists = _banks.TryGetValue(name, out var bank);
                if (create && exists && !overwrite) return PickResult.AlreadyExists;
                if (!create && !exists) return PickResult.NoSuchBank;
                if (added.Count != wanted.Count) return PickResult.NoSuchMemory;
                var saveAs = create || string.IsNullOrWhiteSpace(newName) ? name : newName.Trim();
                // Another bank whose name differs only in capitals counts as taken.
                if (saveAs != name && _banks.Keys.Any(k => k != name && string.Equals(k, saveAs, StringComparison.OrdinalIgnoreCase)))
                    return PickResult.NameTaken;

                var entries = create
                    ? new List<AppMemory>()
                    : bank!.Where(m => !remove.Contains(m.Id)).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();
                // Kept entries keep their ids: another window may be showing them.
                var nextId = !create && bank!.Count > 0 ? bank.Max(m => m.Id) + 1 : 1;
                foreach (var m in added) { m.Id = nextId++; entries.Add(m); }
                if (byFrequency) entries = entries.OrderBy(m => m.FrequencyHz).ToList();   // a stable sort
                for (var i = 0; i < entries.Count; i++) entries[i].SortOrder = i + 1;

                if (saveAs != name) _banks.Remove(name);
                _banks[saveAs] = entries;
                SaveToDisk();
                if (LoadedBank == name) LoadedBank = create || added.Count > 0 || remove.Count > 0 ? null : saveAs;
                return PickResult.Saved;
            }
            finally { _lock.Release(); }
        }

        public async Task<bool> LoadBankAsync(string name)
        {
            await _lock.WaitAsync();
            List<AppMemory>? bank;
            try
            {
                if (!_banks.TryGetValue(name, out bank)) return false;
            }
            finally { _lock.Release(); }

            // Clone entries so bank contents are not mutated by MemoryService.
            // Every field, including the advanced ones (antenna, IF width and
            // shift, roofing, NB, NR, AGC, power, notes) -- listing six of them
            // here is what lost the rest on every bank load before 2026-09-20.
            var copies = bank.Select(m => m.Clone()).ToList();

            await _memoryService.ReplaceAllAsync(copies);
            LoadedBank = name;
            return true;
        }

        public async Task<bool> DeleteBankAsync(string name)
        {
            await _lock.WaitAsync();
            try
            {
                if (!_banks.ContainsKey(name)) return false;
                _banks.Remove(name);
                SaveToDisk();
                if (LoadedBank == name) LoadedBank = null;
                return true;
            }
            finally { _lock.Release(); }
        }
    }
}
