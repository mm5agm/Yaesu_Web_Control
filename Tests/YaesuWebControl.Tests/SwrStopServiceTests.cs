using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The high SWR stop: transmit off goes first, then WSJT-X and the voice message.
public sealed class SwrStopServiceTests
{
    private long _now = 100_000;
    private bool _tx = true;
    private double? _swr = 6;
    private bool _unkeyFails;
    private readonly List<string> _sent = [];

    private SwrStopService New() => new(new SwrStop(() => _now),
        () => new SwrStopReading(_tx, _swr, 100, null), () => new SwrStopLimits(true, 3),
        _ => { _sent.Add("TX0"); return _unkeyFails ? Task.FromException(new IOException("port")) : Task.CompletedTask; },
        (again, _) => { _sent.Add(again ? "senders+memory" : "senders"); return Task.CompletedTask; },
        NullLogger<SwrStopService>.Instance);

    private async Task Run(SwrStopService s, int ms)
    {
        for (int t = 0; t < ms; t += 100) { await s.TickAsync(default); _now += 100; }
    }

    [Fact]
    public async Task Transmit_off_goes_first_and_once()
    {
        var s = New();
        await Run(s, 600);
        _tx = false;
        await Run(s, 5000);
        Assert.Equal(["TX0", "senders"], _sent);
    }

    [Fact]
    public async Task A_failed_send_still_stops_the_senders_and_is_tried_again()
    {
        _unkeyFails = true;
        await Run(New(), 1700);
        Assert.Equal(["TX0", "senders", "TX0", "senders+memory"], _sent);
    }

    [Fact]
    public async Task A_good_SWR_sends_nothing()
    {
        _swr = 1.4;
        await Run(New(), 20_000);
        Assert.Empty(_sent);
    }

    [Theory]
    [InlineData("AC002;", true)]
    [InlineData("AC003;", true)]
    [InlineData("FA014200000;AC002;", true)]
    [InlineData("AC001;", false)]
    [InlineData("AC000;", false)]
    [InlineData("AC;", false)]
    [InlineData("MC003;", false)]
    public void A_tuner_cycle_is_recognised(string command, bool starts) =>
        Assert.Equal(starts, CatMultiplexerService.StartsTuner(command));
}
