using System.Text.Json;
using System.Text.Json.Nodes;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Stores the DX cluster password in its own JSON file (<c>dxcluster-credentials.json</c>)
    /// beside the app's other data files, separate from <c>appsettings.user.json</c>.
    /// Follows the same design as <c>CallsignLookupSettingsStore</c>: the saved password is
    /// never sent back to the browser, excluded from settings exports, full backups and
    /// diagnostic logs, and preserved when importing a backup that omits it.
    /// </summary>
    public sealed class DxClusterCredentialsStore
    {
        public const string FileName = "dxcluster-credentials.json";

        private readonly string _path;
        private readonly object _lock = new();
        private string? _cached;

        public DxClusterCredentialsStore(string path) => _path = path;

        public static string DefaultPath() => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", FileName);

        /// <summary>Returns the saved DX cluster password, or <c>""</c> when none is stored.</summary>
        public string LoadPassword()
        {
            lock (_lock)
            {
                if (_cached is not null) return _cached;
                try
                {
                    if (File.Exists(_path))
                    {
                        var f = JsonSerializer.Deserialize<FileShape>(File.ReadAllText(_path));
                        if (f is not null)
                            return _cached = (f.Password ?? "").Trim();
                    }
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
                {
                }
                return _cached = "";
            }
        }

        /// <summary>True when a non-empty password is stored.</summary>
        public bool HasPassword() => LoadPassword().Length > 0;

        /// <summary>
        /// Saves a new password, or clears the stored password when <paramref name="password"/>
        /// is null or whitespace.
        /// </summary>
        public void SavePassword(string? password)
        {
            lock (_lock)
            {
                var trimmed = (password ?? "").Trim();
                if (trimmed.Length == 0)
                {
                    if (File.Exists(_path))
                        File.Delete(_path);
                    _cached = "";
                    return;
                }

                var dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                var tmp = _path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(new FileShape { Password = trimmed }));
                File.Move(tmp, _path, overwrite: true);
                _cached = trimmed;
            }
        }

        /// <summary>Clears any saved password.</summary>
        public void ClearPassword() => SavePassword("");

        /// <summary>
        /// One-time migration: if <paramref name="settingsFilePath"/> contains a legacy
        /// <c>DxClusterPassword</c> property, moves any non-empty value into this store
        /// (without overwriting a password already stored here) and removes the property
        /// from <paramref name="settingsFilePath"/> while preserving all other keys.
        /// Does nothing when the settings file does not exist (preserving <c>IsFirstRun</c>).
        /// </summary>
        /// <returns><c>true</c> if the legacy property was found and removed from the settings file.</returns>
        public bool MigrateFromSettingsFile(string settingsFilePath, out string? error)
        {
            error = null;
            if (!File.Exists(settingsFilePath))
                return false;

            JsonObject? obj;
            try
            {
                var node = JsonNode.Parse(File.ReadAllText(settingsFilePath));
                obj = node as JsonObject;
                if (obj is null) return false;
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                error = $"Could not read {settingsFilePath} for DX cluster password migration: {ex.Message}";
                return false;
            }

            if (!obj.TryGetPropertyValue("DxClusterPassword", out var legacyNode))
                return false;

            try
            {
                // Persist to the credential store BEFORE stripping from appsettings.user.json
                // so a failure halfway cannot lose an existing user's password.
                if (legacyNode is JsonValue val && val.TryGetValue<string>(out var raw))
                {
                    var trimmed = raw.Trim();
                    if (trimmed.Length > 0 && !HasPassword())
                        SavePassword(trimmed);
                }

                obj.Remove("DxClusterPassword");

                var tmp = settingsFilePath + ".tmp";
                var json = obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(tmp, json);
                File.Move(tmp, settingsFilePath, overwrite: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                try { if (File.Exists(settingsFilePath + ".tmp")) File.Delete(settingsFilePath + ".tmp"); } catch { }
                error = $"Could not complete DX cluster password migration on {settingsFilePath}: {ex.Message}";
                return false;
            }
        }

        private sealed class FileShape
        {
            public string? Password { get; set; }
        }
    }
}
