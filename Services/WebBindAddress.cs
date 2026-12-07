using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Yaesu_Web_Control.Services
{
    public enum WebBindMode
    {
        Any,
        Localhost,
        SpecificIp,
    }

    /// <summary>
    /// Parsed representation of <see cref="Models.ApplicationSettings.WebAddress"/>
    /// used to configure Kestrel HTTP/HTTPS listeners and URL generation.
    /// Rejects invalid values rather than silently falling back to 0.0.0.0.
    /// </summary>
    public sealed record WebBindAddress(WebBindMode Mode, IPAddress? Address, string ConfiguredValue)
    {
        public static readonly WebBindAddress Any = new(WebBindMode.Any, null, "0.0.0.0");
        public static readonly WebBindAddress Localhost = new(WebBindMode.Localhost, null, "localhost");

        /// <summary>Host portion suitable for constructing a local browser URL.</summary>
        public string UrlHost => Mode switch
        {
            WebBindMode.Any => "localhost",
            WebBindMode.Localhost => "localhost",
            WebBindMode.SpecificIp when Address is not null && IPAddress.IsLoopback(Address) => "localhost",
            WebBindMode.SpecificIp when Address is { AddressFamily: AddressFamily.InterNetworkV6 } => $"[{Address}]",
            WebBindMode.SpecificIp when Address is not null => Address.ToString(),
            _ => "localhost",
        };

        /// <summary>
        /// Address used when <c>WebAddress</c> is not configured: loopback on a desktop install, all
        /// interfaces in a container (a loopback-only listener is unreachable through a published port).
        /// </summary>
        public static WebBindAddress DefaultFor(bool inContainer) => inContainer ? Any : Localhost;

        /// <summary>True when this bind address is restricted to the local loopback interface.</summary>
        public bool IsLoopback => Mode == WebBindMode.Localhost
            || (Mode == WebBindMode.SpecificIp && Address is not null && IPAddress.IsLoopback(Address));

        /// <summary>Human-readable bind target for logs and diagnostics.</summary>
        public string DisplayLabel => Mode switch
        {
            WebBindMode.Any => "0.0.0.0",
            WebBindMode.Localhost => "localhost",
            WebBindMode.SpecificIp when Address is not null => Address.ToString(),
            _ => ConfiguredValue,
        };

        /// <summary>
        /// Parses a configured <c>WebAddress</c> value.
        /// Accepts <c>"0.0.0.0"</c>, <c>"*"</c>, <c>"localhost"</c> (case-insensitive),
        /// or a valid IPv4/IPv6 literal (optional <c>[...]</c> brackets for IPv6).
        /// </summary>
        public static bool TryParse(string? raw, out WebBindAddress? result, out string? error)
        {
            result = null;
            error = null;

            if (string.IsNullOrWhiteSpace(raw))
            {
                error = "WebAddress cannot be empty. Use \"localhost\", \"0.0.0.0\", or a valid IPv4/IPv6 address.";
                return false;
            }

            var trimmed = raw.Trim();
            if (string.Equals(trimmed, "0.0.0.0", StringComparison.Ordinal) ||
                string.Equals(trimmed, "*", StringComparison.Ordinal))
            {
                result = Any;
                return true;
            }

            if (string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                result = Localhost;
                return true;
            }

            // Strip optional RFC 3986 brackets around IPv6 literals, e.g. "[::1]".
            var candidate = trimmed;
            if (candidate.Length >= 2 && candidate[0] == '[' && candidate[^1] == ']')
            {
                candidate = candidate[1..^1];
            }

            if (IPAddress.TryParse(candidate, out var ip))
            {
                // Reject ambiguous shorthand IPv4 strings that lack three dots (e.g. "127.1")
                // unless IPv6, so typos like "192" are not silently accepted as 0.0.0.192.
                if (ip.AddressFamily == AddressFamily.InterNetwork &&
                    candidate.Count(c => c == '.') != 3)
                {
                    error = $"Invalid WebAddress \"{trimmed}\". Use \"localhost\", \"0.0.0.0\", or a full IPv4/IPv6 address.";
                    return false;
                }

                if (ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
                {
                    result = Any;
                    return true;
                }

                result = new WebBindAddress(WebBindMode.SpecificIp, ip, trimmed);
                return true;
            }

            error = $"Invalid WebAddress \"{trimmed}\". Use \"localhost\", \"0.0.0.0\", or a valid IPv4/IPv6 address.";
            return false;
        }

        /// <summary>
        /// Reads and validates <c>WebAddress</c> from <c>appsettings.user.json</c>.
        /// If the file does not exist or omits <c>WebAddress</c>, returns the default
        /// (<see cref="DefaultFor"/>: localhost, or all interfaces in a container). If the file is unreadable/invalid JSON or contains an
        /// invalid <c>WebAddress</c>, returns <c>false</c> rather than falling back to 0.0.0.0.
        /// </summary>
        public static bool TryLoadFromFile(string path, out WebBindAddress? result, out string? error)
        {
            result = null;
            error = null;

            if (!File.Exists(path))
            {
                result = DefaultFor(HostRuntime.IsContainer);
                return true;
            }

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    error = $"Settings file {path} does not contain a JSON object.";
                    return false;
                }

                if (!doc.RootElement.TryGetProperty("WebAddress", out var prop))
                {
                    result = DefaultFor(HostRuntime.IsContainer);
                    return true;
                }

                if (prop.ValueKind != JsonValueKind.String)
                {
                    error = $"WebAddress in {path} must be a string.";
                    return false;
                }

                return TryParse(prop.GetString(), out result, out error);
            }
            catch (Exception ex)
            {
                error = $"Could not read WebAddress from {path}: {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// Resolves the address actually used at startup. A specific IP that no interface on this
        /// machine holds (DHCP lease changed, adapter removed, VPN down) would make Kestrel fail and
        /// leave the tray app unreachable, with no way to open Settings; it falls back to loopback
        /// for this run and returns a warning. The saved setting is not changed.
        /// </summary>
        public WebBindAddress ResolveForStartup(out string? warning, IEnumerable<IPAddress>? localAddresses = null)
        {
            warning = null;
            if (Mode != WebBindMode.SpecificIp || Address is null || IPAddress.IsLoopback(Address))
                return this;

            IEnumerable<IPAddress> local;
            try { local = localAddresses ?? LocalInterfaceAddresses(); }
            catch { return this; } // cannot enumerate: let Kestrel report the real error

            var target = Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address;
            if (local.Any(a => (a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a).Equals(target)))
                return this;

            warning = $"WebAddress {ConfiguredValue} is not assigned to any network interface on this PC; " +
                      "listening on localhost only for this run. Open Settings and choose a current address.";
            return Localhost;
        }

        private static List<IPAddress> LocalInterfaceAddresses() =>
            NetworkInterface.GetAllNetworkInterfaces()
                .SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
                .Select(ua => ua.Address)
                .ToList();

        /// <summary>Configures a Kestrel listener for this bind address.</summary>
        public void ConfigureListener(KestrelServerOptions options, int port, Action<ListenOptions>? configure = null)
        {
            switch (Mode)
            {
                case WebBindMode.Any:
                    if (configure is null) options.ListenAnyIP(port);
                    else options.ListenAnyIP(port, configure);
                    break;

                case WebBindMode.Localhost:
                    if (configure is null) options.ListenLocalhost(port);
                    else options.ListenLocalhost(port, configure);
                    break;

                case WebBindMode.SpecificIp:
                    if (Address is null)
                        throw new InvalidOperationException("SpecificIp bind mode requires a non-null IPAddress.");
                    if (configure is null) options.Listen(Address, port);
                    else options.Listen(Address, port, configure);
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported WebBindMode: {Mode}");
            }
        }

        /// <summary>
        /// Returns true if an existing active TCP listener on <paramref name="existing"/>
        /// conflicts with binding this address on <paramref name="port"/>.
        /// </summary>
        public bool ConflictsWith(IPEndPoint existing, int port)
        {
            if (existing.Port != port) return false;

            if (Mode == WebBindMode.Any) return true;

            var a = existing.Address;
            if (a.Equals(IPAddress.Any) || a.Equals(IPAddress.IPv6Any)) return true;

            if (Mode == WebBindMode.Localhost)
                return IPAddress.IsLoopback(a);

            return Address is not null && a.Equals(Address);
        }

        /// <summary>Checks active OS TCP listeners for a conflict on this bind address and port.</summary>
        public bool IsPortFree(int port)
        {
            var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
            foreach (var endpoint in listeners)
            {
                if (ConflictsWith(endpoint, port))
                    return false;
            }
            return true;
        }
    }
}
