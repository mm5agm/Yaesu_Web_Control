using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace RadioWebControl.Core.Services.WebAccess;

/// <summary>
/// The facts about one request that the gate needs, gathered by the app's own
/// middleware. Plain values, so core stays free of ASP.NET.
/// </summary>
/// <param name="Path">Request path, e.g. <c>/api/cat/frequency</c>.</param>
/// <param name="FromThisPc">
/// The connection itself is from loopback AND carries no reverse-proxy or
/// tunnel header. A tunnel such as cloudflared or Tailscale Funnel running on
/// this PC also connects from loopback, but it adds forwarding headers, so its
/// visitors are not treated as "this PC".
/// </param>
/// <param name="Cookie">The app's sign-in cookie, if sent.</param>
/// <param name="ApiKey">A key from <c>Authorization: Bearer</c> or <c>X-Api-Key</c>, if sent.</param>
/// <param name="InternalKey">The app's own in-process key header (tray Exit and the like), if sent.</param>
/// <param name="WantsPage">A browser asking for a page (GET, accepts HTML, not a WebSocket or API call).</param>
public readonly record struct WebAccessRequest(
    string Path,
    bool FromThisPc,
    string? Cookie,
    string? ApiKey,
    string? InternalKey,
    bool WantsPage);

public enum WebAccessDecision
{
    Allow,
    /// <summary>Send the browser to the sign-in page.</summary>
    SignIn,
    /// <summary>401: an API call, WebSocket or script without a valid cookie or key.</summary>
    Unauthorized,
}

public enum SignInOutcome { Ok, WrongPassword, TooManyTries, NotEnabled }

public readonly record struct SignInResult(SignInOutcome Outcome, string? Cookie, TimeSpan? CookieLifetime, TimeSpan RetryAfter);

/// <summary>
/// Optional password for the web page (#552). Off until a password is set; a
/// browser on this PC is let in without it unless the operator says otherwise,
/// so upgrading never locks anyone out of their own PC. One level only: signed
/// in means full control, as before.
/// </summary>
public sealed class WebAccessGate
{
    public const string SignInPath = "/login";
    public const string SignInPostPath = "/api/access/login";
    public const string SignOutPath = "/api/access/logout";
    public const string InternalKeyHeader = "X-RWC-Internal";

    /// <summary>"Keep me signed in on this device".</summary>
    public static readonly TimeSpan RememberLifetime = TimeSpan.FromDays(30);

    /// <summary>A cookie without "keep me signed in" still has a limit, for a browser left running for weeks.</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

    private static readonly string[] PublicPaths =
    {
        SignInPath, SignInPostPath, SignOutPath, "/favicon.ico",
    };

    private readonly WebAccessStore _store;
    private readonly LoginThrottle _throttle = new();

    public WebAccessGate(WebAccessStore store, string cookieName)
    {
        _store = store;
        CookieName = cookieName;
        InternalKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    }

    public WebAccessStore Store => _store;

    /// <summary>
    /// Per app (ywc_access / iwc_access): cookies ignore the port, so both apps
    /// on one PC would otherwise overwrite each other's sign-in.
    /// </summary>
    public string CookieName { get; }

    /// <summary>A random key made at start-up for the app's own calls to itself. Never stored or sent off the PC.</summary>
    public string InternalKey { get; }

    public static bool IsPublicPath(string path) =>
        PublicPaths.Any(p => string.Equals(path, p, StringComparison.OrdinalIgnoreCase));

    public WebAccessDecision Check(WebAccessRequest r, DateTimeOffset now)
    {
        if (!_store.IsEnabled) return WebAccessDecision.Allow;
        if (IsPublicPath(r.Path)) return WebAccessDecision.Allow;
        if (r.FromThisPc && !_store.State().ThisPcNeedsPassword) return WebAccessDecision.Allow;
        if (r.InternalKey is { Length: > 0 } ik
            && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(ik), Encoding.ASCII.GetBytes(InternalKey)))
            return WebAccessDecision.Allow;
        if (WebAccessTokens.Validate(_store.CookieSecret(), r.Cookie, now)) return WebAccessDecision.Allow;
        if (_store.VerifyApiKey(r.ApiKey)) return WebAccessDecision.Allow;
        return r.WantsPage ? WebAccessDecision.SignIn : WebAccessDecision.Unauthorized;
    }

    /// <summary>True when this request is signed in (or needs no sign-in), for the Settings page to decide what to show.</summary>
    public bool IsSignedIn(WebAccessRequest r, DateTimeOffset now) =>
        Check(r with { Path = "/__check", WantsPage = false }, now) == WebAccessDecision.Allow;

    /// <param name="client">Who is trying: the remote address. Five wrong passwords and that address waits.</param>
    public SignInResult SignIn(string client, string? password, bool remember, DateTimeOffset now)
    {
        if (!_store.IsEnabled) return new(SignInOutcome.NotEnabled, null, null, TimeSpan.Zero);
        var wait = _throttle.RetryAfter(client, now);
        if (wait > TimeSpan.Zero) return new(SignInOutcome.TooManyTries, null, null, wait);
        if (!_store.VerifyPassword(password))
        {
            _throttle.Failed(client, now);
            return new(SignInOutcome.WrongPassword, null, null, _throttle.RetryAfter(client, now));
        }
        _throttle.Succeeded(client);
        var lifetime = remember ? RememberLifetime : SessionLifetime;
        var cookie = WebAccessTokens.Issue(_store.CookieSecret(), now + lifetime);
        return new(SignInOutcome.Ok, cookie, remember ? lifetime : null, TimeSpan.Zero);
    }

    /// <summary>
    /// The page to go back to after signing in: a path on this site only, so the
    /// sign-in page can't be used to send someone to another site.
    /// </summary>
    public static string SafeReturnPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || path[0] != '/' || path.StartsWith("//") || path.StartsWith("/\\")
            || path.Any(char.IsControl))
            return "/";
        if (path.StartsWith(SignInPath, StringComparison.OrdinalIgnoreCase)) return "/";
        return path;
    }
}

/// <summary>
/// Sign-in cookie: <c>v1.&lt;expiry unix seconds&gt;.&lt;HMAC-SHA256&gt;</c>, signed with the
/// store's secret. No server-side session list, so a restart keeps everyone
/// signed in, and changing the password (new secret) signs everyone out.
/// </summary>
public static class WebAccessTokens
{
    public static string Issue(byte[] secret, DateTimeOffset expires)
    {
        var payload = "v1." + expires.ToUnixTimeSeconds();
        return payload + "." + Sign(secret, payload);
    }

    public static bool Validate(byte[] secret, string? token, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 200) return false;
        var lastDot = token.LastIndexOf('.');
        if (lastDot <= 0) return false;
        var payload = token[..lastDot];
        var parts = payload.Split('.');
        if (parts.Length != 2 || parts[0] != "v1" || !long.TryParse(parts[1], out var exp)) return false;
        var expected = Encoding.ASCII.GetBytes(Sign(secret, payload));
        var actual = Encoding.ASCII.GetBytes(token[(lastDot + 1)..]);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return false;
        return now.ToUnixTimeSeconds() < exp;
    }

    private static string Sign(byte[] secret, string payload) =>
        Convert.ToBase64String(HMACSHA256.HashData(secret, Encoding.ASCII.GetBytes(payload)))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>Five wrong passwords from one address, then 30 seconds between tries, until a right one.</summary>
public sealed class LoginThrottle
{
    public const int FreeTries = 5;
    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Forget = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, (int Count, DateTimeOffset Last)> _fails = new();

    public TimeSpan RetryAfter(string client, DateTimeOffset now)
    {
        if (!_fails.TryGetValue(client, out var f)) return TimeSpan.Zero;
        if (now - f.Last > Forget) { _fails.TryRemove(client, out _); return TimeSpan.Zero; }
        if (f.Count < FreeTries) return TimeSpan.Zero;
        var left = f.Last + Wait - now;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public void Failed(string client, DateTimeOffset now)
    {
        if (_fails.Count > 10_000) _fails.Clear();   // a flood of addresses: don't grow without limit
        _fails.AddOrUpdate(client, (1, now), (_, f) => (now - f.Last > Forget ? 1 : f.Count + 1, now));
    }

    public void Succeeded(string client) => _fails.TryRemove(client, out _);
}
