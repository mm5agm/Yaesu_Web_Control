using System;
using System.Buffers.Binary;
using System.Net.Sockets;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>
    /// Makes a network connection that can key the radio notice when the other
    /// end has gone without saying so: a cable pulled out, Wi-Fi lost, a PC
    /// asleep. Without this the read simply waits, for minutes or for ever, and
    /// "release transmit when the program disconnects" never runs. The other
    /// end's system answers the checks itself, so a program that is connected
    /// but quiet is never dropped. Seen in Martin Bradford's ShackCat, 2026-12-29.
    /// </summary>
    public static class DeadLink
    {
        /// <summary>A lost connection is closed after about this long.</summary>
        public const int Seconds = 10;

        private const int IdleSeconds = 5;
        private const int IntervalSeconds = 1;
        private const int Checks = Seconds - IdleSeconds;
        private const int Tcp = 6; // IPPROTO_TCP

        /// <summary>
        /// Turns the checks on. Never throws: a connection without them still
        /// works. False if the system refused any part.
        /// </summary>
        public static bool Watch(Socket socket)
        {
            // A quiet line: ask the other end now and then.
            bool ok = Try(() =>
            {
                socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, IdleSeconds);
                socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, IntervalSeconds);
                socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, Checks);
                socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            });
            // The checks above don't run while something we sent is still
            // unanswered, which has a limit of its own on each system.
            if (UnansweredLimit is var (option, value))
                ok &= Try(() =>
                {
                    var bytes = new byte[4];
                    BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
                    socket.SetRawSocketOption(Tcp, option, bytes);
                });
            return ok;
        }

        /// <summary>The option's number on this system, and its value.</summary>
        internal static (int Option, int Value)? UnansweredLimit =>
            OperatingSystem.IsWindows() ? (5, Seconds)            // TCP_MAXRT, seconds
            : OperatingSystem.IsLinux() ? (18, Seconds * 1000)    // TCP_USER_TIMEOUT, ms
            : OperatingSystem.IsMacOS() ? (0x80, Seconds)         // TCP_RXT_CONNDROPTIME, seconds
            : null;

        private static bool Try(Action set)
        {
            try { set(); return true; }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException or PlatformNotSupportedException or NotSupportedException)
            {
                return false;
            }
        }
    }
}
