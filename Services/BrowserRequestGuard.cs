using System.Net;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Browser-origin, Host-header (DNS rebinding), and cross-site request (CSRF / CSWSH) guard
    /// for HTTP APIs, Razor Pages, SignalR (<c>/radioHub</c>), and WebSockets (<c>/audio</c>, etc.).
    /// <para>
    /// This middleware protects against browser-mediated cross-site and DNS-rebinding attacks;
    /// it is NOT a substitute for authentication (Security Hardening Phase 3).
    /// </para>
    /// </summary>
    public sealed class BrowserRequestGuard
    {
        private readonly HashSet<string> _localHostNames;
        private readonly HashSet<string> _localFirstLabels;
        private readonly Func<string?>? _extraHostsSource;
        private readonly ExtraHosts _fixedExtra;
        private volatile ExtraHosts? _dynamicExtra;

        private sealed record ExtraHosts(string? Raw, HashSet<string> Names, bool AllowAny);

        /// <param name="extraAllowedHosts">Fixed extra host names (appsettings AllowedHosts).</param>
        /// <param name="extraHostsSource">Re-read on every request, so a Settings change applies without a restart.</param>
        public BrowserRequestGuard(
            IEnumerable<string>? extraAllowedHosts = null,
            IEnumerable<string>? localHostNames = null,
            Func<string?>? extraHostsSource = null)
        {
            _extraHostsSource = extraHostsSource;
            _localHostNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "localhost",
            };
            _localFirstLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (localHostNames is not null)
            {
                foreach (var h in localHostNames)
                {
                    if (string.IsNullOrWhiteSpace(h)) continue;
                    var clean = h.Trim().TrimEnd('.');
                    _localHostNames.Add(clean);
                    AddFirstLabel(_localFirstLabels, clean);
                }
            }
            else
            {
                AddSystemHostNames(_localHostNames, _localFirstLabels);
            }


            _fixedExtra = ParseExtra(extraAllowedHosts, null);
        }

        private static ExtraHosts ParseExtra(IEnumerable<string>? hosts, string? raw)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool any = false;
            if (hosts is not null)
            {
                foreach (var item in hosts)
                {
                    if (string.IsNullOrWhiteSpace(item)) continue;
                    var t = item.Trim();
                    if (t == "*") { any = true; continue; }
                    // Strip optional scheme or port if user supplied one
                    if (Uri.TryCreate(t, UriKind.Absolute, out var u))
                        t = u.Host;
                    else if (t.Contains(':') && !t.StartsWith('['))
                        t = t[..t.IndexOf(':')];
                    t = t.Trim('[', ']').TrimEnd('.');
                    if (t.Length > 0) names.Add(t);
                }
            }
            return new ExtraHosts(raw, names, any);
        }

        private ExtraHosts? CurrentDynamicExtra()
        {
            if (_extraHostsSource is null) return null;
            var raw = _extraHostsSource();
            var cur = _dynamicExtra;
            if (cur is null || !string.Equals(raw, cur.Raw, StringComparison.Ordinal))
                _dynamicExtra = cur = ParseExtra(ParseHostList(raw), raw);
            return cur;
        }

        public readonly record struct GuardVerdict(bool Allowed, int StatusCode, string? Reason)
        {
            public static readonly GuardVerdict Ok = new(true, StatusCodes.Status200OK, null);
            public static GuardVerdict Reject(int statusCode, string reason) => new(false, statusCode, reason);
        }

        /// <summary>Evaluates Host, then Origin and Sec-Fetch-Site (for use when no forwarded-header middleware runs in between).</summary>
        public GuardVerdict Evaluate(HttpContext context)
        {
            var host = EvaluateHost(context);
            return host.Allowed ? EvaluateOrigin(context) : host;
        }

        /// <summary>
        /// Host header check (DNS rebinding defense). Run it BEFORE any middleware that rewrites
        /// <c>Request.Host</c> from <c>X-Forwarded-Host</c>: a page can set that header, and a
        /// loopback peer (the user's own browser) counts as a trusted proxy.
        /// </summary>
        public GuardVerdict EvaluateHost(HttpContext context) =>
            IsAllowedHost(context.Request.Host)
                ? GuardVerdict.Ok
                : GuardVerdict.Reject(StatusCodes.Status400BadRequest, "Disallowed Host header.");

        /// <summary>Origin and Sec-Fetch-Site checks (CSRF / CSWSH) for WebSocket upgrades and state-changing methods.</summary>
        public GuardVerdict EvaluateOrigin(HttpContext context)
        {
            var req = context.Request;

            bool isWs = context.WebSockets.IsWebSocketRequest
                || string.Equals(req.Headers.Upgrade.ToString(), "websocket", StringComparison.OrdinalIgnoreCase);
            bool isStateChanging = !HttpMethods.IsGet(req.Method)
                && !HttpMethods.IsHead(req.Method)
                && !HttpMethods.IsOptions(req.Method)
                && !HttpMethods.IsTrace(req.Method);

            if (!isWs && !isStateChanging)
                return GuardVerdict.Ok;

            // Sec-Fetch-Site: a page cannot set it, and the browser has already compared the origins, so
            // it stays right behind a reverse proxy that is not a trusted proxy (another host or container)
            // and therefore cannot correct the scheme or host seen here.
            if (req.Headers.TryGetValue("Sec-Fetch-Site", out var sfsValues) && sfsValues.Count > 0)
            {
                string sfs = sfsValues.ToString().Trim();
                return string.Equals(sfs, "same-origin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(sfs, "none", StringComparison.OrdinalIgnoreCase)
                    ? GuardVerdict.Ok
                    : GuardVerdict.Reject(StatusCodes.Status403Forbidden, $"Cross-site request rejected (Sec-Fetch-Site: {sfs}).");
            }

            // Browsers without Sec-Fetch-Site: compare Origin (sent on WebSocket upgrades and state-changing requests).
            if (req.Headers.TryGetValue("Origin", out var originValues) && originValues.Count > 0)
            {
                string origin = originValues.ToString().Trim();
                if (!IsSameOrigin(origin, req.Scheme, req.Host))
                    return GuardVerdict.Reject(StatusCodes.Status403Forbidden, "Cross-origin request rejected.");
            }

            return GuardVerdict.Ok;
        }

        public bool IsAllowedHost(HostString host)
        {
            var dyn = CurrentDynamicExtra();
            if (_fixedExtra.AllowAny || dyn?.AllowAny == true) return true;
            if (!host.HasValue || string.IsNullOrWhiteSpace(host.Host)) return false;

            string h = host.Host.Trim('[', ']').TrimEnd('.');
            if (h.Length == 0) return false;

            if (_localHostNames.Contains(h) || h.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
                return true;

            // Accept any name whose first label is this PC's own name (e.g. shackpc.lan,
            // shackpc.home, shackpc.fritz.box, shackpc.tailXXXX.ts.net). "localhost" is
            // excluded from _localFirstLabels so localhost.evil.com is never accepted.
            int dot = h.IndexOf('.');
            if (dot > 0 && _localFirstLabels.Contains(h[..dot]))
                return true;

            if (_fixedExtra.Names.Contains(h) || dyn?.Names.Contains(h) == true)
                return true;

            // An IP literal cannot be a rebound name: DNS rebinding needs the attacker's domain in Host.
            // Any address is accepted, so Docker port mappings, NAT, VPN and DHCP changes keep working.
            return IPAddress.TryParse(h, out _);
        }

        public static bool IsSameOrigin(string originHeader, string requestScheme, HostString requestHost)
        {
            if (string.IsNullOrWhiteSpace(originHeader)
                || string.Equals(originHeader, "null", StringComparison.OrdinalIgnoreCase))
                return false;

            if (!Uri.TryCreate(originHeader, UriKind.Absolute, out var originUri))
                return false;

            if (!string.Equals(originUri.Scheme, requestScheme, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!requestHost.HasValue)
                return false;

            string reqHostName = requestHost.Host.Trim('[', ']');
            string oriHostName = originUri.Host.Trim('[', ']');
            if (!string.Equals(oriHostName, reqHostName, StringComparison.OrdinalIgnoreCase))
                return false;

            int reqPort = requestHost.Port ?? DefaultPortForScheme(requestScheme);
            int oriPort = originUri.IsDefaultPort ? DefaultPortForScheme(originUri.Scheme) : originUri.Port;
            return reqPort == oriPort;
        }

        private static int DefaultPortForScheme(string scheme) =>
            string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase) ? 443 : 80;


        private static void AddFirstLabel(HashSet<string> labels, string hostName)
        {
            if (string.IsNullOrWhiteSpace(hostName)) return;
            int dot = hostName.IndexOf('.');
            string first = dot > 0 ? hostName[..dot] : hostName;
            if (first.Length > 0 && !string.Equals(first, "localhost", StringComparison.OrdinalIgnoreCase))
                labels.Add(first);
        }

        private static void AddSystemHostNames(HashSet<string> set, HashSet<string> firstLabels)
        {
            void AddName(string? name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var clean = name.Trim().TrimEnd('.');
                set.Add(clean);
                AddFirstLabel(firstLabels, clean);
                if (!clean.Contains('.')) set.Add(clean + ".local");
            }
            try { AddName(Environment.MachineName); } catch { }
            try { AddName(Dns.GetHostName()); } catch { }
        }


        /// <summary>Parses comma/semicolon/whitespace-separated hostnames from settings (e.g. HttpsSanHosts).</summary>
        public static IEnumerable<string> ParseHostList(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) yield break;
            foreach (var part in raw.Split(new[] { ',', ';', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                yield return part;
        }
    }
}
