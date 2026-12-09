using System.Net;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// rigctld can key the transmitter, so by default only programs on this PC may
// connect (critique 2026-12-09, item 1.1).
public sealed class RigctldNetworkTests
{
    [Fact]
    public void AllowNetwork_IsOffByDefault() =>
        Assert.False(new ApplicationSettings().RigctldAllowNetwork);

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    public void Loopback_MayConnect(string address) =>
        Assert.True(RigctldServer.MayConnect(IPAddress.Parse(address), allowNetwork: false, inContainer: false));

    [Fact]
    public void AnotherPc_IsRefused_WhenNotAllowed() =>
        // TEST-NET-1: never one of this PC's own addresses.
        Assert.False(RigctldServer.MayConnect(IPAddress.Parse("192.0.2.55"), allowNetwork: false, inContainer: false));

    [Fact]
    public void AnotherPc_MayConnect_WhenAllowed() =>
        Assert.True(RigctldServer.MayConnect(IPAddress.Parse("192.0.2.55"), allowNetwork: true, inContainer: false));

    [Fact]
    public void AnotherPc_MayConnect_InDocker() =>
        Assert.True(RigctldServer.MayConnect(IPAddress.Parse("172.17.0.1"), allowNetwork: false, inContainer: true));

    [Fact]
    public void UnknownAddress_IsRefused() =>
        Assert.False(RigctldServer.MayConnect(null, allowNetwork: false, inContainer: false));
}

public sealed class ThisPcTests
{
    [Fact]
    public void Loopback_IsThisPc() => Assert.True(ThisPc.Is(IPAddress.Loopback));

    [Fact]
    public void OwnLanAddress_IsThisPc()
    {
        var own = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(u => u.Address)
            .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
        if (own is null) return; // no network adapter on this runner
        Assert.True(ThisPc.Is(own));
        Assert.True(ThisPc.Is(own.MapToIPv6()));
    }

    [Fact]
    public void OtherAddress_IsNotThisPc() => Assert.False(ThisPc.Is(IPAddress.Parse("192.0.2.55")));

    [Fact]
    public void BrowseFolder_HasTopmostOwner_AndAcceptsThisPcsLanAddress()
    {
        var src = File.ReadAllText(Path.Combine(FindRepoRoot(), "Controllers", "SdrController.cs"));
        Assert.Contains("TopMost         = true", src);
        Assert.Contains("dlg.ShowDialog(owner)", src);
        Assert.Contains("!ThisPc.Is(remote)", src);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
