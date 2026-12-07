using System.Net;
using System.Net.Sockets;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public sealed class NetworkExposureTests
{
    [Fact]
    public void ApplicationSettings_DefaultsToLoopbackAndLocalOnly()
    {
        // Outside a container (the case on a desktop and in CI); containers are covered below.
        var s = new ApplicationSettings();
        bool container = HostRuntime.IsContainer;
        Assert.Equal(container ? "0.0.0.0" : "localhost", s.WebAddress);
        Assert.Equal(container, s.RigctldAllowNetwork);
        Assert.Equal(container, s.N1mmCatServerAllowNetwork);
        Assert.Equal(container, s.WsjtxAllowNetwork);
    }

    [Fact]
    public void WebBindAddress_DefaultFor_IsAnyInContainerAndLocalhostOtherwise()
    {
        Assert.Equal(WebBindMode.Any, WebBindAddress.DefaultFor(inContainer: true).Mode);
        Assert.Equal(WebBindMode.Localhost, WebBindAddress.DefaultFor(inContainer: false).Mode);
    }

    [Theory]
    [InlineData("localhost", true)]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("0.0.0.0", false)]
    [InlineData("*", false)]
    [InlineData("192.168.1.50", false)]
    public void WebBindAddress_IsLoopback_ClassifiesCorrectly(string raw, bool expectedLoopback)
    {
        Assert.True(WebBindAddress.TryParse(raw, out var addr, out _));
        Assert.NotNull(addr);
        Assert.Equal(expectedLoopback, addr!.IsLoopback);
    }

    [Fact]
    public void RigctldServer_ResolveBindAddress_DefaultsToLoopback()
    {
        Assert.Equal(IPAddress.Loopback, RigctldServer.ResolveBindAddress(allowNetwork: false));
        Assert.Equal(IPAddress.Any, RigctldServer.ResolveBindAddress(allowNetwork: true));
    }

    [Fact]
    public void WsjtxUdpService_ResolveUnicastBindAddress_DefaultsToLoopback()
    {
        Assert.Equal(IPAddress.Loopback, WsjtxUdpService.ResolveUnicastBindAddress(allowNetwork: false));
        Assert.Equal(IPAddress.Any, WsjtxUdpService.ResolveUnicastBindAddress(allowNetwork: true));
    }

    [Fact]
    public void WsjtxUdpService_IsAllowedSender_BlocksRemoteWhenAllowNetworkIsFalse()
    {
        var localSet = new HashSet<IPAddress>
        {
            IPAddress.Loopback,
            IPAddress.IPv6Loopback,
            IPAddress.Parse("192.168.1.10"),
        };

        // Localhost and own NIC are allowed when allowNetwork=false
        Assert.True(WsjtxUdpService.IsAllowedSender(IPAddress.Loopback, false, localSet));
        Assert.True(WsjtxUdpService.IsAllowedSender(IPAddress.IPv6Loopback, false, localSet));
        Assert.True(WsjtxUdpService.IsAllowedSender(IPAddress.Parse("::ffff:127.0.0.1"), false, localSet));
        Assert.True(WsjtxUdpService.IsAllowedSender(IPAddress.Parse("192.168.1.10"), false, localSet));

        // Remote LAN host is blocked when allowNetwork=false
        Assert.False(WsjtxUdpService.IsAllowedSender(IPAddress.Parse("192.168.1.99"), false, localSet));
        Assert.False(WsjtxUdpService.IsAllowedSender(IPAddress.Parse("::ffff:192.168.1.99"), false, localSet));

        // Remote LAN host is allowed when allowNetwork=true
        Assert.True(WsjtxUdpService.IsAllowedSender(IPAddress.Parse("192.168.1.99"), true, localSet));
    }

    [Fact]
    public void LiveOsSocket_RigctldLoopbackBind_AcceptsLoopbackOnly()
    {
        var bindIp = RigctldServer.ResolveBindAddress(allowNetwork: false);
        using var listener = new TcpListener(bindIp, 0);
        listener.Start();
        var ep = (IPEndPoint)listener.LocalEndpoint;
        Assert.Equal(IPAddress.Loopback, ep.Address);

        using var client = new TcpClient();
        client.Connect(IPAddress.Loopback, ep.Port);
        using var accepted = listener.AcceptTcpClient();
        Assert.True(IPAddress.IsLoopback(((IPEndPoint)accepted.Client.RemoteEndPoint!).Address));
    }

    [Fact]
    public void LiveOsSocket_WsjtxUnicastLoopbackBind_BindsLoopback()
    {
        var bindIp = WsjtxUdpService.ResolveUnicastBindAddress(allowNetwork: false);
        using var udp = new UdpClient(new IPEndPoint(bindIp, 0));
        var ep = (IPEndPoint)udp.Client.LocalEndPoint!;
        Assert.Equal(IPAddress.Loopback, ep.Address);
    }
}
