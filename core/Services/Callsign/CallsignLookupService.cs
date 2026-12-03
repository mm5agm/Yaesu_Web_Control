namespace RadioWebControl.Core.Services.Callsign;

/// <summary>The outcome of a lookup. Error is a short code the page turns into words.</summary>
public sealed record LookupResult(CallsignInfo? Info, string Error, string Message)
{
    public const string NotSetUp = "not-set-up";
    public const string NotFound = "not-found";
    public const string LoginFailed = "login-failed";
    public const string Offline = "offline";
    public const string BadCall = "bad-call";
}

/// <summary>
/// Looks callsigns up in HamQTH or QRZ.com, whichever the operator chose.
/// Logs in once and reuses the session key until the callbook says it has
/// expired; keeps each answer for a day, so a station clicked twice costs one
/// query. One query at a time, so a burst of clicks can't hammer the callbook.
/// </summary>
public sealed class CallsignLookupService
{
    public const string Agent = "RadioWebControl";
    public static readonly TimeSpan Keep = TimeSpan.FromHours(24);
    public static readonly TimeSpan KeepNotFound = TimeSpan.FromHours(1);
    private const int MaxCached = 500;

    private readonly Func<Uri, CancellationToken, Task<string>> _get;
    private readonly CallsignLookupSettingsStore _store;
    private readonly Func<DateTime> _utcNow;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, (LookupResult Result, DateTime Until)> _cache = new(StringComparer.Ordinal);
    private string? _sessionKey;
    private CallsignLookupSettings? _sessionFor;

    public CallsignLookupService(HttpClient http, CallsignLookupSettingsStore store)
        : this((u, ct) => http.GetStringAsync(u, ct), store, () => DateTime.UtcNow) { }

    /// <summary>For tests: a GET that needs no network, and a clock.</summary>
    public CallsignLookupService(Func<Uri, CancellationToken, Task<string>> get, CallsignLookupSettingsStore store, Func<DateTime> utcNow)
    {
        _get = get;
        _store = store;
        _utcNow = utcNow;
    }

    public CallsignLookupSettings Settings => _store.Load();

    /// <summary>Saves new settings, forgets the session and the cache, and tries the login.</summary>
    public async Task<LookupResult> SaveAndTestAsync(string? provider, string? user, string? password, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var s = _store.Save(provider, user, password);
            _sessionKey = null;
            _sessionFor = null;
            _cache.Clear();
            if (s.Provider == CallsignLookupSettings.None) return new(null, "", "");
            if (!s.IsSetUp) return new(null, LookupResult.NotSetUp, "");
            var (key, error, message) = await LoginAsync(s, ct).ConfigureAwait(false);
            return key is null ? new(null, error, message) : new(null, "", message);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<LookupResult> LookupAsync(string? call, CancellationToken ct = default)
    {
        var c = CallsignText.Normalise(call);
        if (c is null) return new(null, LookupResult.BadCall, "");
        var s = _store.Load();
        if (!s.IsSetUp) return new(null, LookupResult.NotSetUp, "");

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var now = _utcNow();
            if (_cache.TryGetValue(c, out var hit) && now < hit.Until) return hit.Result;

            // A session from other settings is no good.
            if (_sessionFor != s) { _sessionKey = null; _sessionFor = s; }

            for (var attempt = 0; attempt < 2; attempt++)
            {
                if (_sessionKey is null)
                {
                    var (key, error, message) = await LoginAsync(s, ct).ConfigureAwait(false);
                    if (key is null) return new(null, error, message);
                    _sessionKey = key;
                }

                CallbookReply reply;
                try
                {
                    reply = Parse(s, await _get(SearchUri(s, _sessionKey, c), ct).ConfigureAwait(false));
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
                {
                    return new(null, LookupResult.Offline, "");
                }

                if (reply.Info is not null)
                {
                    if (reply.SessionKey is not null) _sessionKey = reply.SessionKey;
                    return Remember(c, new(reply.Info, "", reply.Message), now + Keep);
                }
                if (IsNotFound(reply.Error))
                    return Remember(c, new(null, LookupResult.NotFound, reply.Error), now + KeepNotFound);
                if (IsExpired(reply.Error))
                {
                    _sessionKey = null;   // log in again, once
                    continue;
                }
                return new(null, LookupResult.LoginFailed, reply.Error);
            }
            return new(null, LookupResult.LoginFailed, "The callbook keeps refusing the session");
        }
        finally
        {
            _gate.Release();
        }
    }

    private LookupResult Remember(string call, LookupResult r, DateTime until)
    {
        if (_cache.Count >= MaxCached)
        {
            var now = _utcNow();
            foreach (var k in _cache.Where(kv => kv.Value.Until <= now).Select(kv => kv.Key).ToList()) _cache.Remove(k);
            if (_cache.Count >= MaxCached) _cache.Clear();
        }
        _cache[call] = (r, until);
        return r;
    }

    private async Task<(string? Key, string Error, string Message)> LoginAsync(CallsignLookupSettings s, CancellationToken ct)
    {
        try
        {
            var reply = Parse(s, await _get(LoginUri(s), ct).ConfigureAwait(false));
            if (reply.SessionKey is not null && reply.Error.Length == 0)
            {
                _sessionKey = reply.SessionKey;
                _sessionFor = s;
                return (reply.SessionKey, "", reply.Message);
            }
            return (null, LookupResult.LoginFailed, reply.Error.Length > 0 ? reply.Error : "No session key");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return (null, LookupResult.Offline, "");
        }
    }

    private static CallbookReply Parse(CallsignLookupSettings s, string xml) =>
        s.Provider == CallsignLookupSettings.Qrz ? CallbookXml.ParseQrz(xml) : CallbookXml.ParseHamQth(xml);

    public static Uri LoginUri(CallsignLookupSettings s) => s.Provider == CallsignLookupSettings.Qrz
        ? new($"https://xmldata.qrz.com/xml/current/?username={E(s.User)};password={E(s.Password)};agent={Agent}")
        : new($"https://www.hamqth.com/xml.php?u={E(s.User)}&p={E(s.Password)}");

    public static Uri SearchUri(CallsignLookupSettings s, string key, string call) => s.Provider == CallsignLookupSettings.Qrz
        ? new($"https://xmldata.qrz.com/xml/current/?s={E(key)};callsign={E(call)}")
        : new($"https://www.hamqth.com/xml.php?id={E(key)}&callsign={E(call)}&prg={Agent}");

    private static string E(string s) => Uri.EscapeDataString(s);

    // HamQTH: "Session does not exist or expired". QRZ: "Session Timeout", "Invalid session key".
    private static bool IsExpired(string e) =>
        e.Contains("expired", StringComparison.OrdinalIgnoreCase)
        || e.Contains("timeout", StringComparison.OrdinalIgnoreCase)
        || e.Contains("invalid session", StringComparison.OrdinalIgnoreCase)
        || e.Contains("does not exist", StringComparison.OrdinalIgnoreCase);

    // HamQTH: "Callsign not found". QRZ: "Not found: XX1XX".
    private static bool IsNotFound(string e) => e.Contains("not found", StringComparison.OrdinalIgnoreCase);
}
