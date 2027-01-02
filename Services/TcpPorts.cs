using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// Finds TCP ports this app can open. Windows sets blocks of ports aside (WSL and
    /// Hyper-V do it, usually 100 at a time, and the blocks can move at each restart).
    /// Nothing listens on them, so they look free, but opening one is refused.
    /// `netsh interface ipv4 show excludedportrange protocol=tcp` lists them.
    /// </summary>
    public static class TcpPorts
    {
        /// <summary>
        /// The system won't let this app open the port. A port that another program is
        /// using is not counted here: ask <see cref="InUse"/> for that, because a second
        /// bind to a busy port can succeed on Windows.
        /// </summary>
        public static bool Refused(int port)
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                socket.Bind(new IPEndPoint(IPAddress.Loopback, port));
                return false;
            }
            catch (SocketException ex) { return ex.SocketErrorCode == SocketError.AccessDenied; }
        }

        /// <summary>Every port something is listening on now.</summary>
        public static HashSet<int> InUse()
            => IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(e => e.Port).ToHashSet();

        /// <summary>
        /// <paramref name="wanted"/>, or the first free port after it, giving up after ten
        /// that are in use. Refused ports are passed over without being counted, as a
        /// reserved block is far longer than ten. Null if there is none.
        /// </summary>
        /// <param name="tried">Gets each port that was in use, or free.</param>
        public static int? FirstFree(int wanted, Func<int, bool> isFree, ICollection<int>? tried = null, Func<int, bool>? refused = null)
        {
            refused ??= Refused;
            for (int port = wanted, count = 0; count < 10 && port <= 65535; port++)
            {
                if (refused(port)) continue;
                count++;
                tried?.Add(port);
                if (isFree(port)) return port;
            }
            return null;
        }
    }
}
