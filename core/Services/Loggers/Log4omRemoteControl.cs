using System.Net;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Xml.Linq;

namespace RadioWebControl.Core.Services.Loggers
{
    /// <summary>
    /// Log4OM 2's Remote Control interface (v1.1): XML over UDP. In Log4OM it
    /// is a UDP inbound connection of the Remote Control type, port 2241 by
    /// default. Used so a spot clicked in the app puts its call in Log4OM's
    /// callsign box (Rick W2JAZ, 2026-12-06); Log4OM already follows the
    /// radio's frequency and mode through rigctld.
    ///
    /// Two messages are used: Alive, to check the connection, and
    /// SetCallsign. Log4OM discards SetCallsign when the operator has typed a
    /// callsign into the box by hand. Nothing here touches a radio.
    /// </summary>
    public static class Log4omRemoteControl
    {
        public const int DefaultPort = 2241;
        public const string DefaultHost = "127.0.0.1";

        public static int ClampPort(int port) => port is >= 1 and <= 65535 ? port : DefaultPort;

        public static string CleanHost(string? host)
        {
            var h = (host ?? "").Trim();
            return h.Length is > 0 and <= 253 && h.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or ':')
                ? h : DefaultHost;
        }

        /// <summary>
        /// The call as Log4OM should get it: upper case, letters, digits and
        /// '/' only. Null when it doesn't look like a callsign.
        /// </summary>
        public static string? CleanCallsign(string? call)
        {
            var clean = new string((call ?? "").Trim().ToUpperInvariant()
                .Where(c => char.IsAsciiLetterOrDigit(c) || c == '/').ToArray());
            if (clean.Length is < 3 or > 15 || !clean.Any(char.IsAsciiDigit) || !clean.Any(char.IsAsciiLetter))
                return null;
            return clean;
        }

        public static string BuildAlive(Guid id) => Build(id, "Alive", null);

        public static string BuildSetCallsign(Guid id, string callsign) =>
            Build(id, "SetCallsign", $"<Callsign>{SecurityElement.Escape(callsign)}</Callsign>");

        private static string Build(Guid id, string message, string? payload) =>
            "<RemoteControlRequest>"
            + $"<MessageId>{id.ToString().ToUpperInvariant()}</MessageId>"
            + $"<RemoteControlMessage>{message}</RemoteControlMessage>"
            + payload
            + "</RemoteControlRequest>";

        /// <summary>
        /// True when the text is Log4OM's answer to this message: a
        /// RemoteControlResponse with the same MessageId and Done True.
        /// </summary>
        public static bool IsDone(string? response, Guid id)
        {
            if (string.IsNullOrWhiteSpace(response)) return false;
            try
            {
                var root = XElement.Parse(response.Trim());
                if (root.Name.LocalName != "RemoteControlResponse") return false;
                var msgId = root.Elements().FirstOrDefault(e => e.Name.LocalName == "MessageId")?.Value.Trim();
                var done = root.Elements().FirstOrDefault(e => e.Name.LocalName == "Done")?.Value.Trim();
                return Guid.TryParse(msgId, out var got) && got == id
                    && string.Equals(done, "True", StringComparison.OrdinalIgnoreCase);
            }
            catch (System.Xml.XmlException)
            {
                return false;
            }
        }
    }

    public enum Log4omOutcome
    {
        /// <summary>Log4OM answered Done True.</summary>
        Done,
        /// <summary>Sent, but no answer came back in time. Log4OM may still have taken it.</summary>
        NoAnswer,
        /// <summary>Nothing is listening on that port on this PC.</summary>
        NotListening,
        /// <summary>The host couldn't be found or the send failed.</summary>
        Failed
    }

    /// <summary>Sends Remote Control messages to Log4OM and waits briefly for its answer.</summary>
    public sealed class Log4omClient
    {
        public static readonly TimeSpan DefaultWait = TimeSpan.FromMilliseconds(1500);

        public Task<Log4omOutcome> AliveAsync(string host, int port, TimeSpan wait, CancellationToken ct = default)
        {
            var id = Guid.NewGuid();
            return SendAsync(host, port, Log4omRemoteControl.BuildAlive(id), id, wait, ct);
        }

        public Task<Log4omOutcome> SetCallsignAsync(string host, int port, string callsign, TimeSpan wait, CancellationToken ct = default)
        {
            var id = Guid.NewGuid();
            return SendAsync(host, port, Log4omRemoteControl.BuildSetCallsign(id, callsign), id, wait, ct);
        }

        private static async Task<Log4omOutcome> SendAsync(string host, int port, string xml, Guid id, TimeSpan wait, CancellationToken ct)
        {
            IPAddress? address;
            if (!IPAddress.TryParse(host, out address))
            {
                try
                {
                    var found = await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(false);
                    address = found.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? found.FirstOrDefault();
                }
                catch (SocketException)
                {
                    return Log4omOutcome.Failed;
                }
                if (address is null) return Log4omOutcome.Failed;
            }

            using var udp = new UdpClient(address.AddressFamily);
            try
            {
                udp.Connect(address, port);
                var bytes = Encoding.UTF8.GetBytes(xml);
                await udp.SendAsync(bytes, ct).ConfigureAwait(false);

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(wait);
                while (true)
                {
                    var got = await udp.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                    if (Log4omRemoteControl.IsDone(Encoding.UTF8.GetString(got.Buffer), id))
                        return Log4omOutcome.Done;
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Log4omOutcome.NoAnswer;
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset
                                            || e.SocketErrorCode == SocketError.ConnectionRefused)
            {
                // Windows reports an ICMP port-unreachable on the next receive.
                return Log4omOutcome.NotListening;
            }
            catch (SocketException)
            {
                return Log4omOutcome.Failed;
            }
        }
    }
}
