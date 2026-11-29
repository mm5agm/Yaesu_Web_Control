using System.Net;
using System.Net.Sockets;
using System.Text;
using RadioWebControl.Core.Services.Spots;

namespace RadioWebControl.Core.Tests.Spots;

// The spot feed a logger's telnet window connects to (N1MM Logger+, as for
// CW Skimmer). These pin the line layout loggers read and the login, replay
// and publish a real telnet client sees, over loopback TCP.
public sealed class SpotFeedServerTests
{
    private static readonly DateTime At = new(2026, 11, 29, 12, 34, 0, DateTimeKind.Utc);

    [Fact]
    public void Format_LaysOutAClusterLine()
    {
        var line = ClusterSpotLine.Format("mm5agm-#", 14_025_000, "dl1abc", "CW clicked in YWC", At);
        Assert.StartsWith("DX de MM5AGM-#:  14025.0  DL1ABC       CW clicked in YWC", line);
        Assert.EndsWith(" 1234Z", line);
    }

    [Fact]
    public void Format_RoundsToTenthsOfAKilohertz()
    {
        Assert.Contains(" 7012.3  ", ClusterSpotLine.Format("A1B", 7_012_340, "K1ABC", "", At));
        Assert.Contains(" 1830.0  ", ClusterSpotLine.Format("A1B", 1_830_000, "K1ABC", "", At));
    }

    [Fact]
    public void Format_CannotCarryASecondLine()
    {
        var line = ClusterSpotLine.Format("A1B\r\n", 14_025_000, "K1\nABC", "hi\r\nDX de FAKE: 1 X", At);
        Assert.DoesNotContain('\r', line);
        Assert.DoesNotContain('\n', line);
    }

    [Fact]
    public void Format_CutsALongCommentAndUsesAPlaceholderSpotter()
    {
        var line = ClusterSpotLine.Format("", 14_025_000, "K1ABC", new string('x', 80), At);
        Assert.StartsWith("DX de SPOTTER:", line);
        Assert.Contains(new string('x', ClusterSpotLine.CommentWidth) + " 1234Z", line);
        Assert.DoesNotContain(new string('x', ClusterSpotLine.CommentWidth + 1), line);
    }

    [Fact]
    public async Task Logger_LogsIn_GetsRecentSpots_ThenLiveOnes()
    {
        using var server = new SpotFeedServer("TEST");
        var port = FreePort();
        server.Start(port, allowNetwork: false);
        server.Publish("DX de A1B-#:  14025.0  OLD1ABC      CW 1200Z");

        using var tcp = new TcpClient();
        await tcp.ConnectAsync(IPAddress.Loopback, port);
        var stream = tcp.GetStream();
        var reader = new StreamReader(stream, Encoding.ASCII);

        Assert.Contains("Please enter your call", await ReadUntil(reader, "call: "));
        await stream.WriteAsync(Encoding.ASCII.GetBytes("n1mm\r\n"));
        var hello = await ReadUntil(reader, "N1MM de TEST >");
        Assert.Contains("Hello N1MM", hello);
        Assert.Contains("OLD1ABC", hello);

        await WaitFor(() => server.Clients == 1);
        server.Publish("DX de A1B-#:  14030.0  NEW1ABC      CW 1201Z");
        Assert.Contains("NEW1ABC", await ReadUntil(reader, "NEW1ABC"));

        // Whatever the logger sends (set/ commands, sh/dx) gets the prompt and nothing else.
        await stream.WriteAsync(Encoding.ASCII.GetBytes("set/skimmer\r\n"));
        Assert.Contains("N1MM de TEST >", await ReadUntil(reader, "N1MM de TEST >"));

        await stream.WriteAsync(Encoding.ASCII.GetBytes("bye\r\n"));
        await WaitFor(() => server.Clients == 0);
    }

    [Fact]
    public void Start_OnATakenPort_Throws()
    {
        var holder = new TcpListener(IPAddress.Loopback, 0);
        holder.Start();
        try
        {
            using var server = new SpotFeedServer("TEST");
            Assert.ThrowsAny<SocketException>(() => server.Start(((IPEndPoint)holder.LocalEndpoint).Port, false));
            Assert.False(server.Listening);
        }
        finally { holder.Stop(); }
    }

    [Fact]
    public void Stop_StopsListening()
    {
        using var server = new SpotFeedServer("TEST");
        server.Start(FreePort(), false);
        Assert.True(server.Listening);
        server.Stop();
        Assert.False(server.Listening);
        Assert.Equal(0, server.Port);
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static async Task<string> ReadUntil(StreamReader reader, string marker)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var sb = new StringBuilder();
        var buf = new char[256];
        while (!sb.ToString().Contains(marker))
        {
            var n = await reader.ReadAsync(buf.AsMemory(), cts.Token);
            if (n == 0) break;
            sb.Append(buf, 0, n);
        }
        return sb.ToString();
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(20);
        Assert.True(condition());
    }
}
