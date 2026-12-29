using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using RadioWebControl.Core.Services.TxSafety;
using Xunit;

namespace RadioWebControl.Core.Tests;

public class DeadLinkTests
{
    [Fact]
    public void Watch_sets_the_checks_and_the_unanswered_limit()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var client = new TcpClient();
            client.Connect((IPEndPoint)listener.LocalEndpoint);
            using var server = listener.AcceptTcpClient();
            var socket = server.Client;

            Assert.True(DeadLink.Watch(socket));

            Assert.NotEqual(0, (int)socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive)!);
            int idle = (int)socket.GetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime)!;
            int every = (int)socket.GetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval)!;
            int tries = (int)socket.GetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount)!;
            Assert.Equal(DeadLink.Seconds, idle + every * tries);

            if (DeadLink.UnansweredLimit is var (option, value))
            {
                var bytes = new byte[4];
                socket.GetRawSocketOption(6, option, bytes);
                Assert.Equal(value, BinaryPrimitives.ReadInt32LittleEndian(bytes));
            }
        }
        finally { listener.Stop(); }
    }

    [Fact]
    public void Watch_never_throws_on_a_closed_socket()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Dispose();
        Assert.False(DeadLink.Watch(socket));
    }
}
