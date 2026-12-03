using System.Text.Json;

namespace RadioWebControl.Core.Services.Callsign;

/// <summary>Which online callbook to ask, and the login for it.</summary>
public sealed record CallsignLookupSettings(string Provider, string User, string Password)
{
    public const string None = "none";
    public const string HamQth = "hamqth";
    public const string Qrz = "qrz";

    public static readonly CallsignLookupSettings Empty = new(None, "", "");

    public bool IsSetUp => Provider is HamQth or Qrz && User.Length > 0 && Password.Length > 0;

    public static string NormaliseProvider(string? p) => (p ?? "").Trim().ToLowerInvariant() switch
    {
        HamQth => HamQth,
        Qrz => Qrz,
        _ => None,
    };
}

/// <summary>
/// Keeps <see cref="CallsignLookupSettings"/> in a small JSON file of its own
/// beside the app's other files, so both apps share the code without touching
/// their main settings. The password is never sent back to a browser: the API
/// says only whether one is saved.
/// </summary>
public sealed class CallsignLookupSettingsStore
{
    private readonly string _path;
    private readonly object _lock = new();
    private CallsignLookupSettings? _cached;

    public CallsignLookupSettingsStore(string path) => _path = path;

    public CallsignLookupSettings Load()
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
                        return _cached = new(CallsignLookupSettings.NormaliseProvider(f.Provider), (f.User ?? "").Trim(), f.Password ?? "");
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
            }
            return _cached = CallsignLookupSettings.Empty;
        }
    }

    /// <summary>
    /// Saves new settings. A blank password keeps the saved one, so the page
    /// needn't hold it; choosing no callbook forgets the login.
    /// </summary>
    public CallsignLookupSettings Save(string? provider, string? user, string? password)
    {
        lock (_lock)
        {
            var old = Load();
            var p = CallsignLookupSettings.NormaliseProvider(provider);
            var u = (user ?? "").Trim();
            var pw = string.IsNullOrEmpty(password) ? (p == old.Provider && u == old.User ? old.Password : "") : password;
            var next = p == CallsignLookupSettings.None ? CallsignLookupSettings.Empty : new CallsignLookupSettings(p, u, pw);
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(new FileShape { Provider = next.Provider, User = next.User, Password = next.Password }));
            File.Move(tmp, _path, overwrite: true);
            return _cached = next;
        }
    }

    private sealed class FileShape
    {
        public string? Provider { get; set; }
        public string? User { get; set; }
        public string? Password { get; set; }
    }
}
