using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RadioWebControl.Core.Services.WebAccess;

/// <summary>What the Settings page may know about the web page password. Never the password or key themselves.</summary>
public sealed record WebAccessState(bool PasswordSet, bool ApiKeySet, string ApiKeyHint, bool ThisPcNeedsPassword);

/// <summary>
/// Keeps the web page password (#552) in a small JSON file of its own beside
/// the app's other files (<c>web-access.json</c>), like the callsign lookup
/// login. The file is not in the backup list, so a backup never carries the
/// hash, and importing a backup never changes or removes the password.
/// <para>
/// Holds: the password hash, the hash of an optional key for scripts and
/// Stream Deck style tools, the secret that signs sign-in cookies, and whether
/// a browser on this PC also has to sign in. Deleting the file turns the
/// password off; that is the documented way back in if it's forgotten.
/// </para>
/// </summary>
public sealed class WebAccessStore
{
    public const string FileName = "web-access.json";

    private readonly string _path;
    private readonly object _lock = new();
    private FileShape? _cached;

    public WebAccessStore(string path) => _path = path;

    public string FilePath => _path;

    public WebAccessState State()
    {
        var f = Load();
        return new(!string.IsNullOrEmpty(f.PasswordHash), !string.IsNullOrEmpty(f.ApiKeyHash), f.ApiKeyHint ?? "", f.ThisPcNeedsPassword);
    }

    /// <summary>True when a password is set, so the page needs signing in to.</summary>
    public bool IsEnabled => !string.IsNullOrEmpty(Load().PasswordHash);

    public bool VerifyPassword(string? password) => WebPasswordHasher.Verify(password, Load().PasswordHash);

    /// <summary>
    /// Sets a new password. A new cookie secret goes with it, so every browser
    /// signed in with the old password has to sign in again.
    /// </summary>
    public void SetPassword(string password)
    {
        if (string.IsNullOrEmpty(password)) throw new ArgumentException("A password is required.", nameof(password));
        Update(f =>
        {
            f.PasswordHash = WebPasswordHasher.Hash(password);
            f.CookieSecret = NewSecret();
        });
    }

    /// <summary>Turns the password off. The key for scripts goes too: with no password it would protect nothing.</summary>
    public void ClearPassword() => Update(f =>
    {
        f.PasswordHash = null;
        f.ApiKeyHash = null;
        f.ApiKeyHint = null;
        f.CookieSecret = NewSecret();
    });

    /// <summary>Makes a new key for scripts and returns it. Only its hash is kept, so it can be shown once only.</summary>
    public string CreateApiKey()
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        Update(f =>
        {
            f.ApiKeyHash = HashKey(key);
            f.ApiKeyHint = key[^4..];
        });
        return key;
    }

    public void ClearApiKey() => Update(f =>
    {
        f.ApiKeyHash = null;
        f.ApiKeyHint = null;
    });

    public bool VerifyApiKey(string? key)
    {
        var stored = Load().ApiKeyHash;
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(stored)) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(HashKey(key.Trim())), Encoding.ASCII.GetBytes(stored));
    }

    public void SetThisPcNeedsPassword(bool value) => Update(f => f.ThisPcNeedsPassword = value);

    /// <summary>The secret that signs sign-in cookies; made on first use.</summary>
    public byte[] CookieSecret()
    {
        var f = Load();
        if (string.IsNullOrEmpty(f.CookieSecret))
        {
            Update(x => x.CookieSecret ??= NewSecret());
            f = Load();
        }
        return Convert.FromBase64String(f.CookieSecret!);
    }

    private static string NewSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static string HashKey(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    private FileShape Load()
    {
        lock (_lock)
        {
            if (_cached is not null) return _cached;
            try
            {
                if (File.Exists(_path))
                {
                    var f = JsonSerializer.Deserialize<FileShape>(File.ReadAllText(_path));
                    if (f is not null) return _cached = f;
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
            }
            return _cached = new FileShape();
        }
    }

    private void Update(Action<FileShape> change)
    {
        lock (_lock)
        {
            var current = Load();
            var next = new FileShape
            {
                PasswordHash = current.PasswordHash,
                ApiKeyHash = current.ApiKeyHash,
                ApiKeyHint = current.ApiKeyHint,
                CookieSecret = current.CookieSecret,
                ThisPcNeedsPassword = current.ThisPcNeedsPassword,
            };
            change(next);
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(next));
            File.Move(tmp, _path, overwrite: true);
            _cached = next;
        }
    }

    private sealed class FileShape
    {
        public string? PasswordHash { get; set; }
        public string? ApiKeyHash { get; set; }
        public string? ApiKeyHint { get; set; }
        public string? CookieSecret { get; set; }
        public bool ThisPcNeedsPassword { get; set; }
    }
}
