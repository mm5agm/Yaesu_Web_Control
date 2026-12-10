using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Yaesu_Web_Control.Services.Wsjtx
{
    /// <summary>
    /// Which WSJT-X UDP packets YWC believes (review 2026-12-10 item 3). A Status
    /// packet moves the radio's frequency and a Logged ADIF goes to the loggers, so
    /// by default only packets from this PC count: loopback or one of its own
    /// addresses (WSJT-X multicasting on the LAN adapter arrives from the PC's LAN
    /// address). "WSJT-X runs on another PC" in Application Setup lifts the check.
    /// In a container, the network gateway is the host, where WSJT-X runs.
    /// </summary>
    public sealed class WsjtxSenderCheck
    {
        private static readonly TimeSpan Refresh = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan MissRefresh = TimeSpan.FromSeconds(5);

        private readonly Func<IReadOnlyCollection<IPAddress>> _ownAddresses;
        private readonly Func<DateTime> _clock;
        private readonly object _lock = new();
        private HashSet<IPAddress> _own = new();
        private DateTime _loadedAt = DateTime.MinValue;

        public WsjtxSenderCheck(bool inContainer)
            : this(() => ReadOwnAddresses(inContainer), () => DateTime.UtcNow) { }

        internal WsjtxSenderCheck(Func<IReadOnlyCollection<IPAddress>> ownAddresses, Func<DateTime> clock)
        {
            _ownAddresses = ownAddresses;
            _clock = clock;
        }

        /// <summary>True when the packet should be believed.</summary>
        public bool IsAllowed(IPAddress sender, bool wsjtxOnAnotherPc)
        {
            if (wsjtxOnAnotherPc) return true;
            if (sender.IsIPv4MappedToIPv6) sender = sender.MapToIPv4();
            if (IPAddress.IsLoopback(sender)) return true;

            lock (_lock)
            {
                var now = _clock();
                if (now - _loadedAt > Refresh) Load(now);
                if (_own.Contains(sender)) return true;
                // A new DHCP lease or adapter: look again, but not on every stray packet.
                if (now - _loadedAt > MissRefresh)
                {
                    Load(now);
                    return _own.Contains(sender);
                }
                return false;
            }
        }

        private void Load(DateTime now)
        {
            try
            {
                _own = new HashSet<IPAddress>(_ownAddresses().Select(a => a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a));
            }
            catch
            {
                // Keep what we had; loopback still works.
            }
            _loadedAt = now;
        }

        /// <summary>
        /// The address to bind: loopback when WSJT-X is set to send to 127.0.0.1 and
        /// runs on this PC, so nothing on the network can reach the port at all.
        /// In a container the host's packets arrive on the container's network
        /// adapter, so it binds every adapter and relies on the sender check.
        /// </summary>
        public static IPAddress BindAddress(string udpAddress, bool wsjtxOnAnotherPc, bool inContainer)
        {
            if (!wsjtxOnAnotherPc && !inContainer &&
                IPAddress.TryParse(udpAddress, out var ip) && IPAddress.IsLoopback(ip) &&
                ip.AddressFamily == AddressFamily.InterNetwork)
                return IPAddress.Loopback;
            return IPAddress.Any;
        }

        internal static IReadOnlyCollection<IPAddress> ReadOwnAddresses(bool inContainer)
        {
            var list = new List<IPAddress>();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                var props = nic.GetIPProperties();
                list.AddRange(props.UnicastAddresses.Select(u => u.Address));
                if (inContainer)
                    list.AddRange(props.GatewayAddresses.Select(g => g.Address));
            }
            return list;
        }
    }
}
