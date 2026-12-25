using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.AcLog;
using Yaesu_Web_Control.Services.Wsjtx;

namespace YaesuWebControl.Tests;

// 2026-12-08: N3FJP's Amateur Contact Log talks to a radio only through a
// COM port, which YWC holds, so YWC feeds it through N3FJP's TCP API
// (https://www.n3fjp.com/help/api.html): SENDRIGPOLL out, CHANGEFREQ back
// when a spot is clicked. These pin the messages and the round trip.
public sealed class AcLogClientTests
{
    private sealed class FakeRadio : IAcLogRadio
    {
        public long FrequencyA { get; set; } = 14_074_000;
        public string ModeA { get; set; } = "DATA-U";
        public List<long> Tuned { get; } = new();

        public Task<bool> SetFrequencyAsync(long hz, CancellationToken ct)
        {
            lock (Tuned) Tuned.Add(hz);
            FrequencyA = hz;
            return Task.FromResult(true);
        }
    }

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    private sealed class ListLogger : ILogger<AcLogClient>
    {
        private readonly List<string> _lines = new();
        public bool Has(string text) { lock (_lines) return _lines.Any(l => l.Contains(text)); }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> format)
        {
            lock (_lines) _lines.Add(format(state, ex));
        }
    }

    // ---- messages ----

    [Fact]
    public void Rig_poll_is_in_MHz_with_N3FJP_mode_and_CRLF()
    {
        Assert.Equal("<CMD><SENDRIGPOLL><FREQ>14.074000</FREQ><MODE>DIG</MODE></CMD>\r\n",
            AcLogProtocol.SendRigPoll(14_074_000, "DATA-U"));
        Assert.Equal("<CMD><SENDRIGPOLL><FREQ>7.022500</FREQ><MODE>CW</MODE></CMD>\r\n",
            AcLogProtocol.SendRigPoll(7_022_500, "CW-U"));
    }

    [Theory]
    [InlineData("USB", "USB")]
    [InlineData("LSB", "LSB")]
    [InlineData("CW-U", "CW")]
    [InlineData("CW-L", "CW")]
    [InlineData("RTTY-L", "RTTY")]
    [InlineData("DATA-L", "DIG")]
    [InlineData("DATA-FM-N", "DIG")]
    [InlineData("PSK", "DIG")]
    [InlineData("AM-N", "AM")]
    [InlineData("FM-N", "FM")]
    [InlineData("C4FM-DN", "FM")]
    [InlineData("", "USB")]
    public void Modes_map_to_N3FJP_names(string ywc, string n3fjp) => Assert.Equal(n3fjp, AcLogProtocol.MapMode(ywc));

    [Fact]
    public void With_no_rig_interface_band_mode_and_frequency_box_are_set()
    {
        Assert.Equal("<CMD><CHANGEBM><BAND>20</BAND><MODE>CW</MODE></CMD>\r\n", AcLogProtocol.ChangeBandMode(14_040_000, "CW-U"));
        Assert.Equal("<CMD><CHANGEBM><BAND>40</BAND><MODE>LSB</MODE></CMD>\r\n", AcLogProtocol.ChangeBandMode(7_150_000, "LSB"));
        Assert.Null(AcLogProtocol.ChangeBandMode(9_000_000, "AM"));
        Assert.Equal("<CMD><UPDATE><CONTROL>TXTENTRYFREQUENCY</CONTROL><VALUE>14.040000</VALUE></CMD>\r\n",
            AcLogProtocol.UpdateFrequency(14_040_000));
        Assert.Equal("<CMD><RIGENABLED></CMD>\r\n", AcLogProtocol.RigEnabled);
    }

    [Theory]
    [InlineData(1_840_000L, "160")]
    [InlineData(3_573_000L, "80")]
    [InlineData(5_357_000L, "60")]
    [InlineData(10_136_000L, "30")]
    [InlineData(18_100_000L, "17")]
    [InlineData(21_074_000L, "15")]
    [InlineData(24_915_000L, "12")]
    [InlineData(28_074_000L, "10")]
    [InlineData(50_313_000L, "6")]
    [InlineData(144_174_000L, "2")]
    [InlineData(432_100_000L, "70CM")]
    public void Bands_follow_the_frequency(long hz, string band) => Assert.Equal(band, AcLogProtocol.BandOf(hz));

    [Fact]
    public void Rig_response_says_whether_N3FJP_has_a_rig()
    {
        Assert.True(AcLogProtocol.TryParseRigResponse("<CMD><RIGRESPONSE><RIG>None</RIG></CMD>", out var none));
        Assert.True(AcLogProtocol.IsNoRig(none));
        Assert.True(AcLogProtocol.TryParseRigResponse("<CMD><RIGRESPONSE><RIG>Icom</RIG></CMD>", out var icom));
        Assert.False(AcLogProtocol.IsNoRig(icom));
        Assert.True(AcLogProtocol.IsNoRig(null));
        Assert.False(AcLogProtocol.TryParseRigResponse("<CMD><CHANGEFREQ><VALUE>7.0</VALUE></CMD>", out _));
    }

    [Fact]
    public void Change_freq_parses_to_hertz()
    {
        Assert.True(AcLogProtocol.TryParseChangeFreq("<CMD><CHANGEFREQ><VALUE>21.446</VALUE></CMD>", out var hz));
        Assert.Equal(21_446_000, hz);
        Assert.True(AcLogProtocol.TryParseChangeFreq("<CMD><CHANGEFREQ><VALUE>7.22802</VALUE><SUPPRESSMODEDEFAULT>TRUE</SUPPRESSMODEDEFAULT></CMD>", out hz));
        Assert.Equal(7_228_020, hz);
        Assert.False(AcLogProtocol.TryParseChangeFreq("<CMD><CHANGEFREQRESPONSE><VALUE>21.446</VALUE></CMD>", out _));
        Assert.False(AcLogProtocol.TryParseChangeFreq("<CMD><CHANGEFREQ><VALUE>abc</VALUE></CMD>", out _));
        Assert.False(AcLogProtocol.TryParseChangeFreq("<CMD><CHANGEFREQ><VALUE>-1</VALUE></CMD>", out _));
    }

    [Fact]
    public void Reader_splits_messages_across_reads_and_ignores_line_ends()
    {
        var r = new AcLogMessageReader();
        r.Append("<CMD><READBMFRESPONSE><BAND>40</BAND>");
        Assert.False(r.TryTake(out _));
        r.Append("<MODE>SSB</MODE></CMD>\r\n<CMD><CHANGEFREQ><VALUE>7.1</VALUE></CMD>\r\n<CMD><ENT");
        Assert.True(r.TryTake(out var first));
        Assert.Equal("READBMFRESPONSE", AcLogProtocol.MessageId(first));
        Assert.Equal("SSB", AcLogProtocol.Tag(first, "MODE"));
        Assert.True(r.TryTake(out var second));
        Assert.Equal("CHANGEFREQ", AcLogProtocol.MessageId(second));
        Assert.False(r.TryTake(out _));
    }

    [Fact]
    public void Off_by_default_with_N3FJP_defaults()
    {
        var s = new ApplicationSettings();
        Assert.False(s.AcLogEnabled);
        Assert.Equal("127.0.0.1", s.AcLogHost);
        Assert.Equal(1100, s.AcLogPort);
        Assert.Equal(1100, AcLogClient.ClampPort(0));
        Assert.Equal(1100, AcLogClient.ClampPort(70000));
        Assert.Equal("127.0.0.1", AcLogClient.CleanHost("  "));
        Assert.Equal("10.0.0.5", AcLogClient.CleanHost(" 10.0.0.5 "));
    }

    [Fact]
    public void Presence_counts_the_N3FJP_link()
    {
        var p = new CatClientPresence();
        Assert.False(p.Any);
        p.AcLogConnected();
        Assert.True(p.Any);
        Assert.Contains("N3FJP", p.Describe());
        p.AcLogDisconnected();
        p.AcLogDisconnected();
        Assert.Equal(0, p.AcLog);
    }

    // ---- against a pretend N3FJP ----

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static async Task<string> ReadUntil(NetworkStream s, string wanted, StringBuilder seen, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var buf = new byte[4096];
        while (!seen.ToString().Contains(wanted))
        {
            int n = await s.ReadAsync(buf, cts.Token);
            if (n == 0) break;
            seen.Append(Encoding.ASCII.GetString(buf, 0, n));
        }
        return seen.ToString();
    }

    private static async Task WaitFor(Func<bool> condition, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        while (!condition() && DateTime.UtcNow < until) await Task.Delay(25);
    }

    [Fact]
    public async Task Sends_the_radio_and_tunes_on_a_clicked_spot()
    {
        int port = FreePort();
        var n3fjp = new TcpListener(IPAddress.Loopback, port);
        n3fjp.Start();
        var radio = new FakeRadio();
        var presence = new CatClientPresence();
        var settings = new ApplicationSettings { AcLogEnabled = true, AcLogHost = "127.0.0.1", AcLogPort = port };
        var log = new ListLogger();
        using var client = new AcLogClient(radio, new FakeSettings(settings), log, presence);
        await client.StartAsync(default);
        try
        {
            using var conn = await n3fjp.AcceptTcpClientAsync(new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token);
            var s = conn.GetStream();
            var seen = new StringBuilder();

            // Asks about N3FJP's rig interface, then the radio as it is, straight away;
            // with no answer yet, N3FJP's band, mode and frequency boxes are filled too.
            var first = await ReadUntil(s, "TXTENTRYFREQUENCY</CONTROL><VALUE>14.074000</VALUE></CMD>", seen, TimeSpan.FromSeconds(5));
            Assert.StartsWith("<CMD><RIGENABLED></CMD>\r\n", first);
            Assert.Contains("<CMD><SENDRIGPOLL><FREQ>14.074000</FREQ><MODE>DIG</MODE></CMD>", first);
            Assert.Contains("<CMD><CHANGEBM><BAND>20</BAND><MODE>DIG</MODE></CMD>", first);
            Assert.DoesNotContain("ENTER", first.Replace("TXTENTRY", ""));
            await WaitFor(() => presence.AcLog == 1, TimeSpan.FromSeconds(2));
            Assert.Equal(1, presence.AcLog);
            Assert.StartsWith("127.0.0.1:", client.Status.ConnectedTo);

            // N3FJP repeating YWC's own frequency is not a click.
            await s.WriteAsync(Encoding.ASCII.GetBytes("<CMD><CHANGEFREQ><VALUE>14.074</VALUE></CMD>\r\n"));
            // A clicked spot.
            await s.WriteAsync(Encoding.ASCII.GetBytes("<CMD><CHANGEFREQ><VALUE>7.0225</VALUE></CMD>\r\n"));
            await WaitFor(() => { lock (radio.Tuned) return radio.Tuned.Count > 0; }, TimeSpan.FromSeconds(5));
            lock (radio.Tuned) Assert.Equal(new[] { 7_022_500L }, radio.Tuned);

            // The VFO moves: N3FJP hears about it.
            radio.FrequencyA = 3_573_000;
            radio.ModeA = "CW-U";
            Assert.Contains("<FREQ>3.573000</FREQ><MODE>CW</MODE>",
                await ReadUntil(s, "<FREQ>3.573000</FREQ>", seen, TimeSpan.FromSeconds(5)));
            Assert.Contains("<CMD><CHANGEBM><BAND>80</BAND><MODE>CW</MODE></CMD>",
                await ReadUntil(s, "<VALUE>3.573000</VALUE>", seen, TimeSpan.FromSeconds(5)));

            // N3FJP has its own rig interface: rig polls only.
            await s.WriteAsync(Encoding.ASCII.GetBytes("<CMD><RIGRESPONSE><RIG>Icom</RIG></CMD>\r\n"));
            // Messages are taken in order, so once the next one is logged this
            // one has been dealt with, however slow the machine.
            await s.WriteAsync(Encoding.ASCII.GetBytes("<CMD><TESTMARK></CMD>\r\n"));
            await WaitFor(() => log.Has("TESTMARK"), TimeSpan.FromSeconds(10));
            Assert.True(log.Has("TESTMARK"));
            // Only what comes after this counts: on a slow machine the clicked
            // 40 m spot may rightly have been sent to N3FJP before it.
            int from = seen.Length;
            radio.FrequencyA = 7_030_000;
            var after = await ReadUntil(s, "<FREQ>7.030000</FREQ>", seen, TimeSpan.FromSeconds(5));
            await Task.Delay(400);
            after = seen.ToString()[from..];
            Assert.DoesNotContain("<BAND>40</BAND>", after);
            Assert.DoesNotContain("<VALUE>7.030000</VALUE>", after);

            // Turned off: YWC hangs up.
            settings.AcLogEnabled = false;
            await WaitFor(() => presence.AcLog == 0, TimeSpan.FromSeconds(5));
            Assert.Equal(0, presence.AcLog);
            Assert.Null(client.Status.ConnectedTo);
        }
        finally
        {
            await client.StopAsync(default);
            n3fjp.Stop();
        }
    }

    [Fact]
    public async Task Keeps_trying_while_N3FJP_is_closed()
    {
        int port = FreePort();
        var settings = new ApplicationSettings { AcLogEnabled = true, AcLogPort = port };
        using var client = new AcLogClient(new FakeRadio(), new FakeSettings(settings), NullLogger<AcLogClient>.Instance, null);
        await client.StartAsync(default);
        try
        {
            await WaitFor(() => client.Status.LastFailure is not null, TimeSpan.FromSeconds(5));
            Assert.Null(client.Status.ConnectedTo);
            Assert.NotNull(client.Status.LastFailure);
        }
        finally
        {
            await client.StopAsync(default);
        }
    }

    // ---- WSJT-X QSOs into the N3FJP log (Rick W2JAZ, 2026-12-08) ----

    private const string WsjtxAdif =
        "WSJT-X ADIF Export<eoh>\n<call:6>KA3SEQ <gridsquare:4>FN20 <mode:3>FT8 <rst_sent:3>-10 " +
        "<rst_rcvd:3>-12 <qso_date:8>20261208 <time_on:6>153015 <band:3>20m <freq:9>14.075512 <eor>\n";

    [Fact]
    public void A_WSJT_X_QSO_becomes_one_ADDADIFRECORD_line()
    {
        var line = AcLogProtocol.AddAdifRecord(WsjtxAdif);
        Assert.Equal("<CMD><ADDADIFRECORD><VALUE><call:6>KA3SEQ <gridsquare:4>FN20 <mode:3>FT8 <rst_sent:3>-10 " +
            "<rst_rcvd:3>-12 <qso_date:8>20261208 <time_on:6>153015 <band:3>20m <freq:9>14.075512<EOR></VALUE></CMD>\r\n", line);
        Assert.Equal("KA3SEQ", AcLogProtocol.AdifCall(WsjtxAdif));
    }

    [Theory]
    [InlineData("")]
    [InlineData("WSJT-X ADIF Export<eoh>")]
    [InlineData("<call:6>KA3SEQ")]
    [InlineData("<EOH> <EOR>")]
    public void No_record_no_message(string adif) => Assert.Null(AcLogProtocol.AddAdifRecord(adif));

    [Fact]
    public void Sending_WSJT_X_QSOs_is_on_by_default() => Assert.True(new ApplicationSettings().AcLogSendWsjtxQsos);

    [Fact]
    public async Task Passes_a_WSJT_X_QSO_to_N3FJP_unless_turned_off()
    {
        int port = FreePort();
        var n3fjp = new TcpListener(IPAddress.Loopback, port);
        n3fjp.Start();
        var feed = new WsjtxLoggedQsoFeed();
        var settings = new ApplicationSettings { AcLogEnabled = true, AcLogHost = "127.0.0.1", AcLogPort = port };
        using var client = new AcLogClient(new FakeRadio(), new FakeSettings(settings), NullLogger<AcLogClient>.Instance, null, feed);
        await client.StartAsync(default);
        try
        {
            using var conn = await n3fjp.AcceptTcpClientAsync(new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token);
            var s = conn.GetStream();
            var seen = new StringBuilder();
            await ReadUntil(s, "</CMD>", seen, TimeSpan.FromSeconds(5));

            feed.Publish(WsjtxAdif);
            Assert.Contains("<CMD><ADDADIFRECORD><VALUE><call:6>KA3SEQ",
                await ReadUntil(s, "ADDADIFRECORD", seen, TimeSpan.FromSeconds(5)));

            // Ticked off (JTAlert logs them already): nothing goes.
            settings.AcLogSendWsjtxQsos = false;
            feed.Publish(WsjtxAdif.Replace("KA3SEQ", "G4ABCD"));
            await Task.Delay(1500);
            await WaitFor(() => conn.Available > 0, TimeSpan.FromMilliseconds(200));
            if (conn.Available > 0)
            {
                var buf = new byte[8192];
                seen.Append(Encoding.ASCII.GetString(buf, 0, await s.ReadAsync(buf)));
            }
            Assert.DoesNotContain("G4ABCD", seen.ToString());
        }
        finally
        {
            await client.StopAsync(default);
            n3fjp.Stop();
        }
    }

    // ---- A clicked spot's call into N3FJP's Call box (Rick W2JAZ, 2026-12-11) ----

    [Fact]
    public void A_spot_call_is_an_UPDATE_of_the_Call_box_then_CALLTAB()
    {
        Assert.Equal("<CMD><UPDATE><CONTROL>TXTENTRYCALL</CONTROL><VALUE>DL1ABC</VALUE></CMD>\r\n", AcLogProtocol.UpdateCall("DL1ABC"));
        Assert.Equal("<CMD><ACTION><VALUE>CALLTAB</VALUE></CMD>\r\n", AcLogProtocol.CallTab);
    }

    [Fact]
    public void Sending_spot_calls_is_on_by_default() => Assert.True(new ApplicationSettings().AcLogSendSpotCalls);

    [Fact]
    public void Spot_calls_go_nowhere_when_switched_off()
    {
        var settings = new ApplicationSettings { AcLogEnabled = true, AcLogSendSpotCalls = false };
        using var client = new AcLogClient(new FakeRadio(), new FakeSettings(settings), NullLogger<AcLogClient>.Instance, null);
        Assert.False(client.SpotCallsWanted);
        Assert.Null(client.SendSpotCall("DL1ABC"));
        settings.AcLogSendSpotCalls = true;
        settings.AcLogEnabled = false;
        Assert.Null(client.SendSpotCall("DL1ABC"));
        settings.AcLogEnabled = true;
        // On, but N3FJP isn't connected (the client isn't running).
        Assert.False(client.SendSpotCall("DL1ABC"));
    }

    [Fact]
    public async Task Puts_a_clicked_spot_call_in_N3FJP_and_never_logs_it()
    {
        int port = FreePort();
        var n3fjp = new TcpListener(IPAddress.Loopback, port);
        n3fjp.Start();
        var settings = new ApplicationSettings { AcLogEnabled = true, AcLogHost = "127.0.0.1", AcLogPort = port };
        using var client = new AcLogClient(new FakeRadio(), new FakeSettings(settings), NullLogger<AcLogClient>.Instance, null);
        await client.StartAsync(default);
        try
        {
            using var conn = await n3fjp.AcceptTcpClientAsync(new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token);
            var s = conn.GetStream();
            var seen = new StringBuilder();
            await ReadUntil(s, "TXTENTRYFREQUENCY", seen, TimeSpan.FromSeconds(5));
            await WaitFor(() => client.Status.ConnectedTo is not null, TimeSpan.FromSeconds(2));

            // Two quick clicks: only the second call goes in, after the radio's tune has had time to land.
            Assert.True(client.SendSpotCall("DL1ABC"));
            var clicked = DateTime.UtcNow;
            Assert.True(client.SendSpotCall("OH2XYZ"));
            var got = await ReadUntil(s, "CALLTAB</VALUE></CMD>", seen, TimeSpan.FromSeconds(5));
            Assert.True(DateTime.UtcNow - clicked >= AcLogClient.SpotCallDelay - TimeSpan.FromMilliseconds(50));
            Assert.Contains("<CMD><UPDATE><CONTROL>TXTENTRYCALL</CONTROL><VALUE>OH2XYZ</VALUE></CMD>\r\n<CMD><ACTION><VALUE>CALLTAB</VALUE></CMD>", got);
            Assert.DoesNotContain("DL1ABC", got);
            Assert.DoesNotContain("ENTER", got.Replace("TXTENTRY", ""));
        }
        finally
        {
            await client.StopAsync(default);
            n3fjp.Stop();
        }
    }
}
