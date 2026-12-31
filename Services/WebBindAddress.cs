using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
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
        /// (<see cref="Any"/>). If the file is unreadable/invalid JSON or contains an
        /// invalid <c>WebAddress</c>, returns <c>false</c> rather than falling back to 0.0.0.0.
        /// </summary>
        public static bool TryLoadFromFile(string path, out WebBindAddress? result, out string? error)
        {
            result = null;
            error = null;

            if (!File.Exists(path))
            {
                result = Any;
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
                    result = Any;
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
        /// Loads <c>WebAddress</c> for startup, running a one-time migration on existing
        /// <c>appsettings.user.json</c> files created before <c>WebAddress</c> took effect.
        /// <list type="bullet">
        ///   <item>If the file does not exist, returns <see cref="Any"/> without creating it
        ///     (preserving <see cref="SettingsService.IsFirstRun"/>).</item>
        ///   <item>If <c>WebAddressMigrated</c> is absent or false, resets any value other than
        ///     <c>"0.0.0.0"</c> to <c>"0.0.0.0"</c>, sets <c>WebAddressMigrated: true</c>, saves
        ///     the file while preserving all other keys, and returns <see cref="Any"/>.</item>
        ///   <item>If already migrated and the value cannot be parsed (or the JSON is malformed),
        ///     logs via <paramref name="warning"/> and returns <see cref="Any"/> for this run
        ///     without modifying the file or aborting startup.</item>
        /// </list>
        /// </summary>
        public static WebBindAddress LoadForStartup(string path, out string? notice, out string? warning)
        {
            notice = null;
            warning = null;

            if (!File.Exists(path))
                return Any;

            JsonObject? obj;
            try
            {
                var node = JsonNode.Parse(File.ReadAllText(path));
                obj = node as JsonObject;
                if (obj is null)
                {
                    warning = $"Settings file {path} does not contain a JSON object; listening on 0.0.0.0 for this run.";
                    return Any;
                }
            }
            catch (Exception ex)
            {
                warning = $"Could not read WebAddress from {path}: {ex.Message}; listening on 0.0.0.0 for this run.";
                return Any;
            }

            bool migrated = obj.TryGetPropertyValue("WebAddressMigrated", out var migNode)
                && migNode is JsonValue migVal
                && migVal.TryGetValue<bool>(out var migBool)
                && migBool;

            if (!migrated)
            {
                if (obj.TryGetPropertyValue("WebAddress", out var prevNode))
                {
                    bool alreadyAny = prevNode is JsonValue pv
                        && pv.TryGetValue<string>(out var prevStr)
                        && string.Equals(prevStr, "0.0.0.0", StringComparison.Ordinal);

                    if (!alreadyAny)
                    {
                        var prevDesc = prevNode is null ? "null" : prevNode.ToJsonString();
                        obj["WebAddress"] = "0.0.0.0";
                        notice = $"One-time WebAddress migration: reset saved WebAddress ({prevDesc}) to \"0.0.0.0\" " +
                                 "so existing network access is preserved. Choose another address in Settings if you want to restrict listening.";
                    }
                }

                obj["WebAddressMigrated"] = true;

                var tmpPath = path + ".tmp";
                try
                {
                    var json = obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(tmpPath, json);
                    File.Move(tmpPath, path, overwrite: true);
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                    warning = $"Could not save WebAddress migration to {path}: {ex.Message}; listening on 0.0.0.0 for this run.";
                }

                return Any;
            }

            if (!obj.TryGetPropertyValue("WebAddress", out var propNode))
                return Any;

            if (propNode is not JsonValue propVal || !propVal.TryGetValue<string>(out var raw))
            {
                warning = $"WebAddress in {path} is not a string; listening on 0.0.0.0 for this run.";
                return Any;
            }

            if (!TryParse(raw, out var parsed, out var parseError) || parsed is null)
            {
                warning = $"{parseError} Listening on 0.0.0.0 for this run.";
                return Any;
            }

            return parsed;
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

        /// <summary>False if a program is listening on this address and port, or the system won't let the port be opened.</summary>
        public bool IsPortFree(int port)
        {
            var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
            foreach (var endpoint in listeners)
            {
                if (ConflictsWith(endpoint, port))
                    return false;
            }
            return !RadioWebControl.Core.Services.TcpPorts.Refused(port);
        }
    }
}
