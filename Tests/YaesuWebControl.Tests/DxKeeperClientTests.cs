using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.DxKeeper;
using Yaesu_Web_Control.Services.Wsjtx;

namespace YaesuWebControl.Tests;

// 2026-12-08: Rick W2JAZ uses DXLab. YWC listens to WSJT-X, so DXKeeper
// can't hear it; each QSO WSJT-X logs goes to DXKeeper's TCP port as an
// externallog directive (https://www.dxlabsuite.com/Interoperation.htm).
// DXKeeper closes the connection after each directive, so YWC connects
// once per QSO. These pin the message and the round trip.
public sealed class DxKeeperClientTests
{
    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    private const string WsjtxAdif =
        "WSJT-X ADIF Export<eoh>\n<call:6>KA3SEQ <gridsquare:4>FN20 <mode:3>FT8 <rst_sent:3>-10 " +
        "<rst_rcvd:3>-12 <qso_date:8>20261208 <time_on:6>153015 <band:3>20m <freq:9>14.075512 <eor>\n";

    [Fact]
    public void Externallog_lengths_match_what_follows_each_tag()
    {
        var msg = DxKeeperProtocol.ExternalLog(WsjtxAdif)!;
        Assert.StartsWith("<command:11>externallog<parameters:", msg);

        int open = msg.IndexOf("<parameters:", StringComparison.Ordinal) + "<parameters:".Length;
        int close = msg.IndexOf('>', open);
        int declared = int.Parse(msg[open..close]);
        Assert.Equal(msg.Length - close - 1, declared);

        var record = "<call:6>KA3SEQ <gridsquare:4>FN20 <mode:3>FT8 <rst_sent:3>-10 <rst_rcvd:3>-12 " +
                     "<qso_date:8>20261208 <time_on:6>153015 <band:3>20m <freq:9>14.075512<EOR>";
        Assert.Contains("<ExternalLogADIF:" + record.Length + ">" + record, msg);
        Assert.Contains("<DeduceMissing:1>Y", msg);
        Assert.Contains("<QueryCallbook:1>Y", msg);
        Assert.DoesNotContain("WSJT-X ADIF Export", msg);
    }

    [Theory]
    [InlineData("")]
    [InlineData("WSJT-X ADIF Export<eoh>\n")]
    [InlineData("   ")]
    public void No_record_no_message(string adif) => Assert.Null(DxKeeperProtocol.ExternalLog(adif));

    [Fact]
    public void Off_by_default_on_DXLab_default_port()
    {
        var s = new ApplicationSettings();
        Assert.False(s.DxKeeperEnabled);
        Assert.Equal("127.0.0.1", s.DxKeeperHost);
        Assert.Equal(52001, s.DxKeeperPort);
        Assert.Equal(52001, DxKeeperClient.ClampPort(0));
        Assert.Equal("127.0.0.1", DxKeeperClient.CleanHost("  "));
    }

    [Fact]
    public async Task Logs_a_WSJT_X_QSO_one_connection_each_and_retries_until_DXKeeper_answers()
    {
        int port = FreePort();
        var feed = new WsjtxLoggedQsoFeed();
        var settings = new ApplicationSettings { DxKeeperEnabled = true, DxKeeperHost = "127.0.0.1", DxKeeperPort = port };
        using var client = new DxKeeperClient(new FakeSettings(settings), NullLogger<DxKeeperClient>.Instance, feed, TimeSpan.FromMilliseconds(200));
        await client.StartAsync(default);
        var dxkeeper = new TcpListener(IPAddress.Loopback, port);
        try
        {
            // DXKeeper not running yet: the QSO waits.
            feed.Publish(WsjtxAdif);
            await WaitFor(() => client.Status.LastFailure is not null, TimeSpan.FromSeconds(5));
            Assert.NotNull(client.Status.LastFailure);
            Assert.Equal(1, client.Status.Waiting);

            dxkeeper.Start();
            var first = await ReceiveOne(dxkeeper);
            Assert.Contains("<command:11>externallog", first);
            Assert.Contains("<call:6>KA3SEQ", first);
            await WaitFor(() => client.Status.Waiting == 0 && client.Status.LastSent is not null, TimeSpan.FromSeconds(5));
            Assert.StartsWith("KA3SEQ at ", client.Status.LastSent);
            Assert.Null(client.Status.LastFailure);

            // The next QSO is a new connection, as DXKeeper closes its port after each.
            feed.Publish(WsjtxAdif.Replace("KA3SEQ", "G4ABCD"));
            Assert.Contains("<call:6>G4ABCD", await ReceiveOne(dxkeeper));

            // Turned off: nothing goes.
            settings.DxKeeperEnabled = false;
            feed.Publish(WsjtxAdif.Replace("KA3SEQ", "DL1XYZ"));
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await dxkeeper.AcceptTcpClientAsync(cts.Token));
        }
        finally
        {
            await client.StopAsync(default);
            dxkeeper.Stop();
        }
    }

    // Reads one directive the way DXKeeper does: everything until YWC
    // shuts its side, then closes.
    private static async Task<string> ReceiveOne(TcpListener listener)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var conn = await listener.AcceptTcpClientAsync(cts.Token);
        var s = conn.GetStream();
        var seen = new StringBuilder();
        var buf = new byte[4096];
        int n;
        while ((n = await s.ReadAsync(buf, cts.Token)) > 0) seen.Append(Encoding.ASCII.GetString(buf, 0, n));
        return seen.ToString();
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static async Task WaitFor(Func<bool> condition, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        while (!condition() && DateTime.UtcNow < until) await Task.Delay(25);
    }
}
