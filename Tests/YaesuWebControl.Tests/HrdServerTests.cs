using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Hrd;

namespace YaesuWebControl.Tests;

// Rick W2JAZ, 2026-12-08: HRD Logbook gets the radio from HRD Rig Control's
// IP server (port 7809), so YWC answers in its place. These pin the two
// message formats, the commands answered, and that nothing ever transmits.
public sealed class HrdServerTests
{
    private sealed class FakeRadio : IHrdRadio
    {
        public string RadioName { get; set; } = "FTdx101MP";
        public long A { get; set; } = 14_074_000;
        public long B { get; set; } = 7_074_000;
        public string Mode { get; set; } = "DATA-U";
        public List<string> Calls { get; } = new();
        /// <summary>How far a change of mode moves VFO A, as some radios do.</summary>
        public long ModeMovesBy { get; set; }

        public Task<long> GetFrequencyAsync(bool vfoB, CancellationToken ct) => Task.FromResult(vfoB ? B : A);
        public Task<string> GetModeAsync(CancellationToken ct) => Task.FromResult(Mode);

        public Task<bool> SetFrequencyAsync(long hz, bool vfoB, CancellationToken ct)
        {
            Calls.Add($"{(vfoB ? "B" : "A")}={hz}");
            if (hz > 60_000_000) return Task.FromResult(false);
            if (vfoB) B = hz; else A = hz;
            return Task.FromResult(true);
        }

        public Task SetModeAsync(string yaesuMode, CancellationToken ct)
        {
            Calls.Add("mode=" + yaesuMode);
            if (yaesuMode != Mode) A += ModeMovesBy;
            Mode = yaesuMode;
            return Task.CompletedTask;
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

    private static Task<string> Ask(HrdCommandHandler h, string command) => h.HandleAsync(command, default);

    // ---- framing ----

    [Fact]
    public void Binary_message_has_the_header_and_round_trips()
    {
        var bytes = HrdFraming.EncodeBinary("get frequency");
        Assert.Equal(bytes.Length, (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes));
        Assert.Equal(HrdFraming.Magic1, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4)));
        Assert.Equal(HrdFraming.Magic2, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(8)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12)));
        Assert.Equal(16 + 13 * 2 + 2, bytes.Length);

        var r = new HrdFrameReader();
        r.Append(bytes);
        Assert.True(r.TryTake(out var cmd, out var binary));
        Assert.Equal("get frequency", cmd);
        Assert.True(binary);
        Assert.False(r.TryTake(out _, out _));
    }

    [Fact]
    public void Binary_messages_split_and_joined_come_out_whole()
    {
        var one = HrdFraming.EncodeBinary("[1] get radio");
        var two = HrdFraming.EncodeBinary("get frequency");
        var all = one.Concat(two).ToArray();
        var r = new HrdFrameReader();
        var got = new List<string>();
        foreach (var b in all)
        {
            r.Append(new[] { b });
            while (r.TryTake(out var c, out var bin)) { Assert.True(bin); got.Add(c); }
        }
        Assert.Equal(new[] { "[1] get radio", "get frequency" }, got);
    }

    [Fact]
    public void V4_text_lines_end_at_CR_or_CRLF()
    {
        var r = new HrdFrameReader();
        r.Append(Encoding.ASCII.GetBytes("get freq"));
        Assert.False(r.TryTake(out _, out _));
        r.Append(Encoding.ASCII.GetBytes("uency\r\nget radio\r"));
        Assert.True(r.TryTake(out var a, out var binA));
        Assert.Equal("get frequency", a);
        Assert.False(binA);
        Assert.True(r.TryTake(out var b, out _));
        Assert.Equal("get radio", b);
        Assert.False(r.TryTake(out _, out _));
    }

    [Fact]
    public void A_short_text_command_is_not_held_back()
    {
        var r = new HrdFrameReader();
        r.Append(Encoding.ASCII.GetBytes("get id\r"));
        Assert.True(r.TryTake(out var c, out var bin));
        Assert.Equal("get id", c);
        Assert.False(bin);
    }

    [Fact]
    public void A_nonsense_size_is_thrown_away()
    {
        var bytes = HrdFraming.EncodeBinary("get id");
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, 5);
        var r = new HrdFrameReader();
        r.Append(bytes);
        Assert.False(r.TryTake(out _, out _));
        Assert.True(r.Discarded);
    }

    // ---- commands ----

    [Fact]
    public async Task Identity_answers()
    {
        var h = new HrdCommandHandler(new FakeRadio());
        Assert.Equal("Ham Radio Deluxe", await Ask(h, "get id"));
        Assert.Equal("1:FTdx101MP", await Ask(h, "get radios"));
        Assert.Equal("FTdx101MP", await Ask(h, "get radio"));
        Assert.Equal("1", await Ask(h, "get context"));
        Assert.Equal("", await Ask(h, "get buttons"));
        Assert.Equal("Mode", await Ask(h, "get dropdowns"));
    }

    [Fact]
    public async Task A_missing_radio_name_says_Yaesu() =>
        Assert.Equal("Yaesu", await Ask(new HrdCommandHandler(new FakeRadio { RadioName = "" }), "get radio"));

    [Fact]
    public async Task Frequency_and_mode_reads()
    {
        var h = new HrdCommandHandler(new FakeRadio());
        Assert.Equal("14074000", await Ask(h, "get frequency"));
        Assert.Equal("14074000-7074000", await Ask(h, "[1] get frequencies"));
        Assert.Equal("Mode:DATA-U", await Ask(h, "get dropdown-text {Mode}"));
        Assert.Equal("Mode:DATA-U", await Ask(h, "get dropdown-text {Main~Mode}"));
        Assert.Contains("CW-U", (await Ask(h, "get dropdown-list {Mode}")).Split(','));
    }

    [Fact]
    public async Task Set_frequency_tunes_A()
    {
        var radio = new FakeRadio();
        string? logged = null;
        var h = new HrdCommandHandler(radio) { OnSet = c => logged = c };
        Assert.Equal("OK", await Ask(h, "[1] set frequency-hz 7012500"));
        Assert.Equal(7_012_500, radio.A);
        Assert.Equal("set frequency-hz 7012500", logged);
    }

    // A user's log, 2026-12-30: HRD Logbook v6 sends this for a clicked spot.
    [Theory]
    [InlineData("[1] set spot-hz 7155000 0 LSB normal", new[] { "A=7155000", "mode=LSB", "A=7155000" })]
    [InlineData("set spot-hz 14025000 0 CW normal", new[] { "A=14025000", "mode=CW-U", "A=14025000" })]
    [InlineData("set spot-hz 14025000 0 C4FM normal", new[] { "A=14025000" })]   // a mode it doesn't know
    [InlineData("set spot-hz 14025000", new[] { "A=14025000" })]
    public async Task A_clicked_spot_sets_frequency_then_mode_then_frequency_again(string command, string[] expected)
    {
        var radio = new FakeRadio();
        var unknown = new List<string>();
        Assert.Equal("OK", await Ask(new HrdCommandHandler(radio) { OnUnknown = unknown.Add }, command));
        Assert.Equal(expected, radio.Calls);
        Assert.Empty(unknown);
    }

    // A user's FTDX10, 2026-12-31: 1.4 kHz off the spot when the sideband changed.
    [Fact]
    public async Task A_clicked_spot_ends_on_its_frequency_when_the_mode_change_moves_the_radio()
    {
        var radio = new FakeRadio { A = 7_155_000, Mode = "LSB", ModeMovesBy = -1_400 };
        Assert.Equal("OK", await Ask(new HrdCommandHandler(radio), "set spot-hz 14250000 0 USB normal"));
        Assert.Equal(14_250_000, radio.A);
        Assert.Equal("USB", radio.Mode);
    }

    [Fact]
    public async Task A_spot_the_radio_cannot_tune_leaves_the_mode_alone()
    {
        var radio = new FakeRadio();
        Assert.Equal("ERROR", await Ask(new HrdCommandHandler(radio), "set spot-hz 145500000 0 USB normal"));
        Assert.Equal("DATA-U", radio.Mode);
    }

    [Fact]
    public async Task A_frequency_the_radio_cannot_tune_is_an_error()
    {
        var radio = new FakeRadio();
        Assert.Equal("ERROR", await Ask(new HrdCommandHandler(radio), "set frequency-hz 145500000"));
        Assert.Equal(14_074_000, radio.A);
    }

    [Fact]
    public async Task Set_frequencies_only_touches_B_when_it_changes()
    {
        var radio = new FakeRadio();
        var h = new HrdCommandHandler(radio);
        Assert.Equal("OK", await Ask(h, "set frequencies-hz 21074000 7074000"));
        Assert.Equal(new[] { "A=21074000" }, radio.Calls);
        Assert.Equal("OK", await Ask(h, "set frequencies-hz 21074000 21075000"));
        Assert.Equal(21_075_000, radio.B);
    }

    [Theory]
    [InlineData("set dropdown Mode CW 2", "CW-U")]
    [InlineData("set dropdown {Mode} {USB} 1", "USB")]
    [InlineData("set dropdown Main~Mode PKT-U 11", "DATA-U")]
    [InlineData("set dropdown Mode RTTY-R 9", "RTTY-U")]
    [InlineData("set dropdown Mode cw-r 3", "CW-L")]
    public async Task Set_mode_takes_HRD_and_logger_names(string command, string expected)
    {
        var radio = new FakeRadio();
        Assert.Equal("OK", await Ask(new HrdCommandHandler(radio), command));
        Assert.Equal(expected, radio.Mode);
    }

    [Fact]
    public async Task An_unknown_mode_is_an_error_and_changes_nothing()
    {
        var radio = new FakeRadio();
        Assert.Equal("ERROR", await Ask(new HrdCommandHandler(radio), "set dropdown Mode WFM 5"));
        Assert.Empty(radio.Calls);
    }

    [Theory]
    [InlineData("set button-select TX 1")]
    [InlineData("[1] set button-select {Tune} 1")]
    [InlineData("set button-select MOX 1")]
    public async Task Buttons_are_always_refused(string command)
    {
        var radio = new FakeRadio();
        string? refused = null;
        var h = new HrdCommandHandler(radio) { OnButtonRefused = c => refused = c };
        Assert.Equal("ERROR", await Ask(h, command));
        Assert.NotNull(refused);
        Assert.Empty(radio.Calls);
    }

    [Fact]
    public async Task Unknown_commands_are_reported_and_answered_empty()
    {
        var seen = new List<string>();
        var h = new HrdCommandHandler(new FakeRadio()) { OnUnknown = seen.Add };
        Assert.Equal("", await Ask(h, "get slider-pos Volume"));
        Assert.Equal("", await Ask(h, "nonsense"));
        Assert.Equal(new[] { "get slider-pos Volume", "nonsense" }, seen);
    }

    // Bruce VK2RT, 2026-12-17: HRD Logbook v6 sends tab-joined commands and
    // then polls "get freqt" / "get freqx". The formats are from HRD Rig
    // Control v6.10's own answers on his FTDX-101D.

    [Fact]
    public async Task Tab_joined_commands_get_tab_joined_answers()
    {
        var seen = new List<string>();
        var h = new HrdCommandHandler(new FakeRadio()) { OnUnknown = seen.Add };
        Assert.Equal("Mode\t\t", await Ask(h, "[511] get dropdowns\t[511] get buttons\t[511] get sliders"));
        Assert.Empty(seen);
    }

    [Fact]
    public async Task Freqx_gives_both_VFOs_and_the_mode_in_HRD_names()
    {
        var h = new HrdCommandHandler(new FakeRadio { A = 7_057_190, B = 7_165_000, Mode = "CW-U" });
        var parts = (await Ask(h, "[511] get freqx")).Split('$');
        Assert.Equal(8, parts.Length);
        Assert.Equal("7057190", parts[0]);
        Assert.Equal("7165000", parts[1]);
        Assert.Equal("0", parts[2]);
        Assert.Equal("CW", parts[3]);
        Assert.Contains("CW", parts[4].Split(','));
        Assert.Contains("RTTY-LSB", parts[4].Split(','));
        Assert.DoesNotContain("CW-U", parts[4].Split(','));
        Assert.Equal("CW", parts[5]);
        Assert.Equal(parts[4], parts[6]);
        Assert.Equal("0", parts[7]);
    }

    [Fact]
    public async Task Freqt_is_freqx_plus_XML_ordered()
    {
        var h = new HrdCommandHandler(new FakeRadio { Mode = "LSB" });
        var x = await Ask(h, "get freqx");
        Assert.StartsWith("14074000$7074000$0$LSB$", x);
        Assert.Equal(x + "$XML-ordered", await Ask(h, "get freqt"));
    }

    [Theory]
    [InlineData("CW-U", "CW")]
    [InlineData("RTTY-L", "RTTY-LSB")]
    [InlineData("RTTY-U", "RTTY-USB")]
    [InlineData("DATA-U", "DATA-U")]
    [InlineData("CW-L", "CW-L")]
    public void HRD_mode_names_read_back_as_the_same_mode(string ywc, string hrd)
    {
        Assert.Equal(hrd, HrdCommandHandler.ToHrdModeName(ywc));
        Assert.Equal(ywc, HrdCommandHandler.ToYaesuMode(hrd));
    }

    [Fact]
    public void Port_is_kept_in_range()
    {
        Assert.Equal(7809, HrdServer.ClampPort(80));
        Assert.Equal(7809, HrdServer.ClampPort(70000));
        Assert.Equal(7810, HrdServer.ClampPort(7810));
    }

    [Fact]
    public void Presence_counts_HRD()
    {
        var p = new CatClientPresence();
        p.HrdConnected();
        Assert.True(p.Any);
        Assert.Contains("HRD", p.Describe());
        p.HrdDisconnected();
        p.HrdDisconnected();
        Assert.False(p.Any);
        Assert.Equal(0, p.Hrd);
    }

    // ---- over TCP ----

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static async Task<byte[]> ReadSome(NetworkStream s, int atLeast)
    {
        var got = new List<byte>();
        var buf = new byte[1024];
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (got.Count < atLeast)
        {
            int n = await s.ReadAsync(buf, cts.Token);
            if (n == 0) break;
            got.AddRange(buf.Take(n));
        }
        return got.ToArray();
    }

    private static async Task<TcpClient> Connect(int port)
    {
        for (int i = 0; ; i++)
        {
            var c = new TcpClient();
            try { await c.ConnectAsync(IPAddress.Loopback, port); return c; }
            catch (SocketException) when (i < 50) { c.Dispose(); await Task.Delay(100); }
        }
    }

    [Fact]
    public async Task Answers_each_client_in_the_format_it_used()
    {
        int port = FreePort();
        var settings = new ApplicationSettings { HrdServerEnabled = true, HrdServerPort = port };
        var presence = new CatClientPresence();
        using var server = new HrdServer(new FakeRadio(), new FakeSettings(settings), NullLogger<HrdServer>.Instance, presence);
        await server.StartAsync(default);
        try
        {
            using (var v5 = await Connect(port))
            {
                var s = v5.GetStream();
                await s.WriteAsync(HrdFraming.EncodeBinary("[1] get frequency"));
                var expected = HrdFraming.EncodeBinary("14074000");
                Assert.Equal(expected, await ReadSome(s, expected.Length));
                Assert.Equal(1, presence.Hrd);
            }

            using (var v4 = await Connect(port))
            {
                var s = v4.GetStream();
                await s.WriteAsync(Encoding.ASCII.GetBytes("get radio\r"));
                Assert.Equal("FTdx101MP", Encoding.ASCII.GetString(await ReadSome(s, "FTdx101MP".Length)));
            }
        }
        finally
        {
            await server.StopAsync(default);
        }
    }

    [Fact]
    public async Task Off_by_default_means_nothing_listens()
    {
        Assert.False(new ApplicationSettings().HrdServerEnabled);
        Assert.Equal(7809, new ApplicationSettings().HrdServerPort);
        Assert.False(new ApplicationSettings().HrdServerAllowNetwork);

        var settings = new ApplicationSettings { HrdServerPort = FreePort() };
        using var server = new HrdServer(new FakeRadio(), new FakeSettings(settings), NullLogger<HrdServer>.Instance, null);
        await server.StartAsync(default);
        await Task.Delay(200);
        Assert.False(server.Status.Listening);
        await server.StopAsync(default);
    }
}
