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
        public bool IgnoreScanWhenMicScanOff = true;
        public bool Connected = true;
        public bool Tx;
        public readonly List<string> Sent = new();

        public bool IsConnected => Connected;
        public bool IsTransmitting => Tx;

        public Task<string?> ReadAsync(string command, CancellationToken ct)
        {
            Sent.Add(command);
            return Task.FromResult<string?>(command switch
            {
                "EX030119;" => $"EX030119{MicScan};",
                "IF;" => $"IF{Channel}007000000+0000002{(Memory ? '1' : '0')}0000;",
                "SC;" => $"SC{Sc};",
                _ => "?",
            });
        }

        public Task SetAsync(string command, CancellationToken ct)
        {
            Sent.Add(command);
            switch (command)
            {
                case "EX0301191;": MicScan = "1"; break;
                case "EX0301190;": MicScan = "0"; break;
                case "VM;": Memory = !Memory; break;
                case "MC001;": Channel = "001"; break;
                case "SC1;": if (!(IgnoreScanWhenMicScanOff && MicScan == "0")) Sc = "1"; break;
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
    }

    private sealed class NoScan(FakeRadio inner) : IRadioScanLink
    {
        public bool IsConnected => true;
        public bool IsTransmitting => false;
        public Task<string?> ReadAsync(string c, CancellationToken ct) => inner.ReadAsync(c, ct);
        public Task SetAsync(string c, CancellationToken ct) => c == "SC1;" ? Task.CompletedTask : inner.SetAsync(c, ct);
    }
}
