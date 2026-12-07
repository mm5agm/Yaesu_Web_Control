using System.Net;
using System.Net.NetworkInformation;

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
        private readonly HashSet<IPAddress> _localIps;
        private readonly HashSet<string> _extraAllowedHosts;
        private readonly bool _allowAnyHost;

        public BrowserRequestGuard(
            IEnumerable<string>? extraAllowedHosts = null,
            IEnumerable<string>? localHostNames = null,
            IEnumerable<IPAddress>? localIps = null)
        {
            _localHostNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "localhost",
            };
            if (localHostNames is not null)
            {
                foreach (var h in localHostNames)
                    if (!string.IsNullOrWhiteSpace(h)) _localHostNames.Add(h.Trim().TrimEnd('.'));
            }
            else
            {
                AddSystemHostNames(_localHostNames);
            }

            _localIps = new HashSet<IPAddress> { IPAddress.Loopback, IPAddress.IPv6Loopback };
            if (localIps is not null)
            {
                foreach (var ip in localIps)
                    _localIps.Add(NormalizeIp(ip));
            }
            else
            {
                AddSystemIps(_localIps);
            }

            _extraAllowedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (extraAllowedHosts is not null)
            {
                foreach (var raw in extraAllowedHosts)
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    var t = raw.Trim();
                    if (t == "*") { _allowAnyHost = true; continue; }
                    // Strip optional scheme or port if user supplied one
                    if (Uri.TryCreate(t, UriKind.Absolute, out var u))
                        t = u.Host;
                    else if (t.Contains(':') && !t.StartsWith('['))
                        t = t[..t.IndexOf(':')];
                    t = t.Trim('[', ']').TrimEnd('.');
                    if (t.Length > 0) _extraAllowedHosts.Add(t);
                }
            }
        }

        public readonly record struct GuardVerdict(bool Allowed, int StatusCode, string? Reason)
        {
            public static readonly GuardVerdict Ok = new(true, StatusCodes.Status200OK, null);
            public static GuardVerdict Reject(int statusCode, string reason) => new(false, statusCode, reason);
        }

        /// <summary>Evaluates Host (DNS rebinding), Origin, and Sec-Fetch-Site headers for a request.</summary>
        public GuardVerdict Evaluate(HttpContext context)
        {
            var req = context.Request;

            // 1. Host header check (DNS rebinding defense).
            if (!IsAllowedHost(req.Host))
                return GuardVerdict.Reject(StatusCodes.Status400BadRequest, $"Disallowed Host header: {req.Host.Value}");

            bool isWs = context.WebSockets.IsWebSocketRequest
                || string.Equals(req.Headers.Upgrade.ToString(), "websocket", StringComparison.OrdinalIgnoreCase);
            bool isStateChanging = !HttpMethods.IsGet(req.Method)
                && !HttpMethods.IsHead(req.Method)
                && !HttpMethods.IsOptions(req.Method)
                && !HttpMethods.IsTrace(req.Method);

            if (!isWs && !isStateChanging)
                return GuardVerdict.Ok;

            // 2. Origin header check (browsers send Origin on WebSocket upgrades and cross-origin/state-changing requests).
            if (req.Headers.TryGetValue("Origin", out var originValues) && originValues.Count > 0)
            {
                string origin = originValues.ToString().Trim();
                if (!IsSameOrigin(origin, req.Scheme, req.Host))
                    return GuardVerdict.Reject(StatusCodes.Status403Forbidden, "Cross-origin request rejected.");
            }

            // 3. Sec-Fetch-Site check (modern browsers set this forbidden header on every request).
            if (req.Headers.TryGetValue("Sec-Fetch-Site", out var sfsValues) && sfsValues.Count > 0)
            {
                string sfs = sfsValues.ToString().Trim();
                if (!string.Equals(sfs, "same-origin", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(sfs, "none", StringComparison.OrdinalIgnoreCase))
                {
                    return GuardVerdict.Reject(StatusCodes.Status403Forbidden, $"Cross-site request rejected (Sec-Fetch-Site: {sfs}).");
                }
            }

            return GuardVerdict.Ok;
        }

        public bool IsAllowedHost(HostString host)
        {
            if (_allowAnyHost) return true;
            if (!host.HasValue || string.IsNullOrWhiteSpace(host.Host)) return false;

            string h = host.Host.Trim('[', ']').TrimEnd('.');
            if (h.Length == 0) return false;

            if (_localHostNames.Contains(h) || h.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
                return true;

            if (_extraAllowedHosts.Contains(h))
                return true;

            if (IPAddress.TryParse(h, out var ip))
            {
                var norm = NormalizeIp(ip);
                return IPAddress.IsLoopback(norm) || _localIps.Contains(norm);
            }

            return false;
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

        private static IPAddress NormalizeIp(IPAddress ip) =>
            ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;

        private static void AddSystemHostNames(HashSet<string> set)
        {
            void AddName(string? name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var clean = name.Trim().TrimEnd('.');
                set.Add(clean);
                if (!clean.Contains('.')) set.Add(clean + ".local");
            }
            try { AddName(Environment.MachineName); } catch { }
            try { AddName(Dns.GetHostName()); } catch { }
        }

        private static void AddSystemIps(HashSet<IPAddress> set)
        {
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        set.Add(NormalizeIp(ua.Address));
                }
            }
            catch { }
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
