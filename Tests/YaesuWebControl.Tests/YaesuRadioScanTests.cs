using Yaesu_Web_Control.Services;
using Xunit;

namespace YaesuWebControl.Tests;

public class YaesuRadioScanTests
{
    /// <summary>A pretend FTdx101: MIC SCAN, memory mode, channel and scan state.</summary>
    private sealed class FakeRadio : IRadioScanLink
    {
        public string MicScan = "0";
        public bool Memory;
        public string Channel = "001";
        public string Sc = "0";
        public string Resume = "0";
        public bool IgnoreScanWhenMicScanOff = true;
        public bool Connected = true;
        public bool Tx;
        // The scan goes on in the background, so the tests read a copy.
        private readonly List<string> _sent = new();
        public List<string> Sent { get { lock (_sent) return _sent.ToList(); } }

        public bool PmsFallsToMemories;
        public bool IsConnected => Connected;
        public bool IsTransmitting => Tx;

        public Task<string?> ReadAsync(string command, CancellationToken ct)
        {
            lock (_sent) _sent.Add(command);
            return Task.FromResult<string?>(command switch
            {
                "EX030119;" => $"EX030119{MicScan};",
                "IF;" => $"IF{Channel}007000000+0000002{(Memory ? '1' : '0')}0000;",
                "SC;" => $"SC{Sc};",
                "EX030120;" => $"EX030120{Resume};",
                _ => "?",
            });
        }

        public Task SetAsync(string command, CancellationToken ct)
        {
            lock (_sent) _sent.Add(command);
            switch (command)
            {
                case "EX0301191;": MicScan = "1"; break;
                case "EX0301190;": MicScan = "0"; break;
                case "VM;": Memory = !Memory; break;
                case "MC001;": Channel = "001"; break;
                case "MCP1L;": Channel = "P1L"; break;
                case "EX0301200;": Resume = "0"; break;
                case "EX0301201;": Resume = "1"; break;
                case "SC1;": if (!(IgnoreScanWhenMicScanOff && MicScan == "0")) { Sc = "1"; if (PmsFallsToMemories) Channel = "012"; } break;
                case "SC2;": if (!(IgnoreScanWhenMicScanOff && MicScan == "0")) Sc = "2"; break;
                case "SC0;": Sc = "0"; break;
            }
            return Task.CompletedTask;
        }
    }

    private static YaesuRadioScan Make(FakeRadio r, string model = "FTdx101MP") =>
        new(r, () => model) { Delay = (_, ct) => Task.Delay(1, ct) };

    [Fact]
    public void MicScanAddressComesFromTheMenuTables()
    {
        Assert.Equal("030119", YaesuRadioScan.MicScanAddress("FTdx101MP"));
        Assert.Equal("030119", YaesuRadioScan.MicScanAddress("FTdx101D"));
        Assert.Equal("037", YaesuRadioScan.MicScanAddress("FT-991A"));
        Assert.NotNull(YaesuRadioScan.MicScanAddress("FTdx10"));
        Assert.NotNull(YaesuRadioScan.MicScanAddress("FT-710"));
        Assert.False(YaesuRadioScan.Supported("FTX-1"));
        Assert.False(YaesuRadioScan.Supported("FTDX3000"));
    }

    [Fact]
    public async Task TurnsMicScanOnForTheScanAndPutsItBack()
    {
        var r = new FakeRadio { Memory = true };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        Assert.True(scan.Status.Scanning);
        Assert.Equal("1", r.MicScan);
        Assert.Equal("1", r.Sc);

        await scan.StopAsync();
        Assert.False(scan.Status.Scanning);
        Assert.Equal(RadioScanStop.Operator, scan.Status.StoppedBy);
        Assert.Equal("0", r.Sc);
        Assert.Equal("0", r.MicScan);
    }

    [Fact]
    public async Task LeavesMicScanAloneWhenItWasAlreadyOn()
    {
        var r = new FakeRadio { Memory = true, MicScan = "1" };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        await scan.StopAsync();
        Assert.Equal("1", r.MicScan);
        Assert.DoesNotContain(r.Sent, c => c.StartsWith("EX030119") && c.Length > "EX030119;".Length);
    }

    [Fact]
    public async Task GoesToMemoryModeFromTheVfo()
    {
        var r = new FakeRadio { Memory = false };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        Assert.True(r.Memory);
        Assert.Contains("VM;", r.Sent);
        await scan.StopAsync();
    }

    [Fact]
    public async Task MovesOffAPmsChannelToChannelOne()
    {
        var r = new FakeRadio { Memory = true, Channel = "P1L" };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        Assert.Contains("MC001;", r.Sent);
        await scan.StopAsync();
    }

    [Fact]
    public async Task ScanStoppedAtTheRadioEndsAndPutsMicScanBack()
    {
        var r = new FakeRadio { Memory = true };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        r.Sc = "0";   // a key pressed on the radio
        await scan.Loop.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(RadioScanStop.Radio, scan.Status.StoppedBy);
        Assert.Equal("0", r.MicScan);
    }

    [Fact]
    public async Task TransmitStopsTheScan()
    {
        var r = new FakeRadio { Memory = true };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync());
        r.Tx = true;
        await scan.Loop.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(RadioScanStop.Transmit, scan.Status.StoppedBy);
        Assert.Equal("0", r.Sc);
        Assert.Equal("0", r.MicScan);
    }

    [Fact]
    public async Task RadioThatWontScanGivesAReasonAndPutsMicScanBack()
    {
        var r = new FakeRadio { Memory = true, IgnoreScanWhenMicScanOff = false, MicScan = "0" };
        // Make SC1 do nothing at all.
        var scan = new YaesuRadioScan(new NoScan(r), () => "FTdx101MP") { Delay = (_, ct) => Task.Delay(1, ct) };
        Assert.NotNull(await scan.StartAsync());
        Assert.False(scan.Status.Scanning);
        Assert.Equal("0", r.MicScan);
    }

    [Fact]
    public async Task UnsupportedModelIsRefused()
    {
        var r = new FakeRadio { Memory = true };
        Assert.NotNull(await Make(r, "FTX-1").StartAsync());
        Assert.Empty(r.Sent);
    }

    [Fact]
    public void ParsesIf()
    {
        var p = YaesuRadioScan.Parse("IF001007000000+000000210000;");
        Assert.Equal(("001", 7000000L, true), p);
        Assert.False(YaesuRadioScan.Parse("IF001003703870+000000C01000;")!.Value.Memory);
        Assert.Null(YaesuRadioScan.Parse("?;"));
        // Eight digits: FTDX5000, FTDX3000, FTDX1200 (from their CAT manuals, not a real radio).
        Assert.Equal(("014", 7000000L, true), YaesuRadioScan.Parse("IF01407000000+000000210000;"));
        Assert.False(YaesuRadioScan.Parse("IF01407000000-001000201000;")!.Value.Memory);
    }

    private sealed class NoScan(FakeRadio inner) : IRadioScanLink
    {
        public bool IsConnected => true;
        public bool IsTransmitting => false;
        public Task<string?> ReadAsync(string c, CancellationToken ct) => inner.ReadAsync(c, ct);
        public Task SetAsync(string c, CancellationToken ct) => c == "SC1;" ? Task.CompletedTask : inner.SetAsync(c, ct);
    }

    [Fact]
    public void KindsDependOnTheModel()
    {
        Assert.Equal(new[] { "memory", "vfo-up", "vfo-down", "pms" }, YaesuRadioScan.Kinds("FTdx101MP"));
        Assert.Contains("pms", YaesuRadioScan.Kinds("FT-991A"));
        Assert.Empty(YaesuRadioScan.Kinds("FTX-1"));
        Assert.Equal("030120", YaesuRadioScan.ResumeAddress("FTdx101MP"));
    }

    [Fact]
    public async Task VfoScanDownLeavesMemoryModeAndSendsSc2()
    {
        var r = new FakeRadio { Memory = true };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync("vfo-down"));
        Assert.False(r.Memory);
        Assert.Equal("2", r.Sc);
        await scan.StopAsync();
        Assert.Equal("0", r.Sc);
        Assert.Equal("0", r.MicScan);
    }

    [Fact]
    public async Task PmsScanRecallsP1LThenScans()
    {
        var r = new FakeRadio { Memory = false };
        var scan = Make(r);
        Assert.Null(await scan.StartAsync("pms"));
        Assert.True(r.Memory);
        Assert.Contains("MCP1L;", r.Sent);
        Assert.Equal("1", r.Sc);
        await scan.StopAsync();
    }

    [Fact]
    public async Task PmsScanThatRunsThroughTheMemoriesIsStopped()
    {
        // Colin's FTdx101MP with P-1U empty: P-1L recalls, then SC1 scans M-01 to M-99.
        var r = new FakeRadio { Memory = false, PmsFallsToMemories = true };
        var scan = Make(r);
        var why = await scan.StartAsync("pms");
        Assert.Contains("P-1U", why);
        Assert.Equal("0", r.Sc);
        Assert.False(scan.Status.Scanning);
    }

    [Fact]
    public async Task UnknownKindIsRefused()
    {
        var scan = Make(new FakeRadio());
        Assert.NotNull(await scan.StartAsync("df-10k"));
        Assert.False(scan.Status.Scanning);
    }

    [Fact]
    public async Task ResumeReadsAndSetsMicScanResume()
    {
        var r = new FakeRadio();
        var scan = Make(r);
        Assert.Equal("pause", await scan.ReadResumeAsync());
        Assert.Null(await scan.SetResumeAsync("time"));
        Assert.Equal("1", r.Resume);
        Assert.Equal("time", await scan.ReadResumeAsync());
        Assert.NotNull(await scan.SetResumeAsync("on"));
    }
}
