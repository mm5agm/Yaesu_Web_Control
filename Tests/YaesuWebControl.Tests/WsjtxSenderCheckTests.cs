using System.Net;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services.Wsjtx;

namespace YaesuWebControl.Tests;

/// <summary>
/// WSJT-X UDP packets are only believed from this PC unless "WSJT-X runs on
/// another PC" is ticked, and 127.0.0.1 binds loopback only (review 2026-12-10
/// item 3). A Status packet moves the radio's frequency, so a stranger on the
/// network mustn't be able to send one.
/// </summary>
public class WsjtxSenderCheckTests
{
    private static readonly IPAddress Lan = IPAddress.Parse("192.168.1.20");
    private static readonly IPAddress Neighbour = IPAddress.Parse("192.168.1.99");

    private sealed class Clock { public DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc); }

    private static (WsjtxSenderCheck check, List<IPAddress> own, Clock clock, Func<int> loads) Make(params IPAddress[] own)
    {
        var list = own.ToList();
        var clock = new Clock();
        int loads = 0;
        var check = new WsjtxSenderCheck(() => { loads++; return list.ToArray(); }, () => clock.Now);
        return (check, list, clock, () => loads);
    }

    private static string Repo(params string[] parts)
    {
        var dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "Yaesu_Web_Control.csproj")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(new[] { dir! }.Concat(parts).ToArray());
    }

    [Fact]
    public void Loopback_is_always_allowed()
    {
        var (c, _, _, _) = Make();
        Assert.True(c.IsAllowed(IPAddress.Loopback, false));
        Assert.True(c.IsAllowed(IPAddress.Parse("127.0.0.5"), false));
        Assert.True(c.IsAllowed(IPAddress.IPv6Loopback, false));
    }

    [Fact]
    public void This_pcs_own_lan_address_is_allowed()
    {
        // WSJT-X multicasting on the LAN adapter arrives from the PC's own LAN address.
        var (c, _, _, _) = Make(Lan);
        Assert.True(c.IsAllowed(Lan, false));
        Assert.True(c.IsAllowed(Lan.MapToIPv6(), false));
    }

    [Fact]
    public void Another_pc_is_refused_unless_ticked()
    {
        var (c, _, _, _) = Make(Lan);
        Assert.False(c.IsAllowed(Neighbour, false));
        Assert.True(c.IsAllowed(Neighbour, true));
    }

    [Fact]
    public void New_address_is_picked_up_but_strays_dont_reload_every_packet()
    {
        var (c, own, clock, loads) = Make(Lan);
        Assert.True(c.IsAllowed(Lan, false));
        Assert.Equal(1, loads());

        // A stray packet straight after a load doesn't re-read the adapters.
        Assert.False(c.IsAllowed(Neighbour, false));
        Assert.Equal(1, loads());

        // New DHCP lease: seen once the miss refresh has passed.
        var newLease = IPAddress.Parse("192.168.1.42");
        own.Add(newLease);
        clock.Now = clock.Now.AddSeconds(6);
        Assert.True(c.IsAllowed(newLease, false));
        Assert.Equal(2, loads());
    }

    [Fact]
    public void Address_lookup_failure_still_allows_loopback()
    {
        var c = new WsjtxSenderCheck(() => throw new InvalidOperationException("no adapters"), () => DateTime.UtcNow);
        Assert.False(c.IsAllowed(Neighbour, false));
        Assert.True(c.IsAllowed(IPAddress.Loopback, false));
    }

    [Theory]
    [InlineData("127.0.0.1", false, false, true)]
    [InlineData("127.0.0.1", true, false, false)]   // WSJT-X on another PC
    [InlineData("127.0.0.1", false, true, false)]   // container: host packets arrive on eth0
    [InlineData("239.255.0.1", false, false, false)] // multicast needs all adapters
    [InlineData("192.168.1.20", false, false, false)]
    [InlineData("not an address", false, false, false)]
    public void Binds_loopback_only_for_127_on_this_pc(string address, bool anotherPc, bool container, bool loopback)
    {
        var ip = WsjtxSenderCheck.BindAddress(address, anotherPc, container);
        Assert.Equal(loopback ? IPAddress.Loopback : IPAddress.Any, ip);
    }

    [Fact]
    public void Setting_defaults_off()
    {
        Assert.False(new ApplicationSettings().WsjtxOnAnotherPc);
    }

    [Fact]
    public void Service_checks_the_sender_before_reading_a_packet_and_binds_by_the_rule()
    {
        var src = File.ReadAllText(Repo("Services", "WsjtxUdpService.cs"));
        int check = src.IndexOf("_senderCheck.IsAllowed(sender.Address, _wsjtxOnAnotherPc)", StringComparison.Ordinal);
        int parse = src.IndexOf("WsjtxProtocol.TryReadHeader(data, out var header)", StringComparison.Ordinal);
        Assert.True(check > 0 && parse > check, "the sender check must come before the packet is parsed");
        Assert.Contains("WsjtxSenderCheck.BindAddress(udpAddress, _wsjtxOnAnotherPc, HostRuntime.IsContainer)", src);
        Assert.DoesNotContain("new IPEndPoint(IPAddress.Any, udpPort)", src);
    }

    [Fact]
    public void Application_setup_saves_the_tick_box()
    {
        var page = File.ReadAllText(Repo("Pages", "ApplicationSetup.cshtml"));
        Assert.Contains("asp-for=\"WsjtxOnAnotherPc\"", page);
        var model = File.ReadAllText(Repo("Pages", "ApplicationSetup.cshtml.cs"));
        Assert.Contains("settings.WsjtxOnAnotherPc = WsjtxOnAnotherPc;", model);
        Assert.Contains("WsjtxOnAnotherPc = settings.WsjtxOnAnotherPc;", model);
    }
}
