using RadioWebControl.Core.Services.TxSafety;
using Xunit;

namespace RadioWebControl.Core.Tests;

public class SwrStopTests
{
    private static readonly SwrStopLimits On = new(true, 3.0);

    private sealed class Rig
    {
        public long Now = 100_000;
        public readonly SwrStop S;
        public Rig() => S = new SwrStop(() => Now);

        /// <summary>Looks every 100 ms for ms, and counts the times transmit off was asked for.</summary>
        public int Run(int ms, SwrStopReading r, SwrStopLimits? l = null)
        {
            int sends = 0;
            for (int t = 0; t < ms; t += 100)
            {
                if (S.Update(r, l ?? On)) sends++;
                Now += 100;
            }
            return sends;
        }
    }

    private static SwrStopReading Tx(double? swr, double? watts = 100, long? tune = null) => new(true, swr, watts, tune);
    private static readonly SwrStopReading Rx = new(false, 1.0, 100, null);

    [Fact]
    public void A_held_high_SWR_stops_transmit_once()
    {
        var r = new Rig();
        Assert.Equal(0, r.Run(SwrStop.HoldMs, Tx(4.2)));
        Assert.Equal(1, r.Run(100, Tx(4.2)));
        Assert.Equal(0, r.Run(5000, Rx));
        var e = r.S.Last!;
        Assert.Equal(4.2, e.Swr);
        Assert.Equal(3.0, e.Limit);
        Assert.False(e.StillTransmitting);
    }

    [Fact]
    public void A_jump_as_the_radio_keys_up_does_not_stop_it()
    {
        var r = new Rig();
        Assert.Equal(0, r.Run(400, Tx(9.9)));
        Assert.Equal(0, r.Run(5000, Tx(1.2)));
        Assert.Null(r.S.Last);
    }

    [Fact]
    public void Speech_and_Morse_that_drop_the_meter_between_words_still_stop()
    {
        var r = new Rig();
        int sends = 0;
        for (int i = 0; i < 10 && sends == 0; i++) sends += r.Run(200, Tx(6)) + r.Run(200, Tx(1.0));
        Assert.Equal(1, sends);
    }

    [Fact]
    public void Odd_single_jumps_through_a_long_over_do_not_stop_it()
    {
        var r = new Rig();
        for (int i = 0; i < 100; i++) Assert.Equal(0, r.Run(100, Tx(6)) + r.Run(900, Tx(1.5)));
    }

    [Theory]
    [InlineData(3.0)]
    [InlineData(1.0)]
    [InlineData(null)]
    public void At_or_under_the_limit_or_with_no_reading_nothing_happens(double? swr) =>
        Assert.Equal(0, new Rig().Run(5000, Tx(swr)));

    [Fact]
    public void Switched_off_it_never_stops() =>
        Assert.Equal(0, new Rig().Run(5000, Tx(9.9), new SwrStopLimits(false, 3.0)));

    [Fact]
    public void Receiving_never_stops_whatever_the_meter_holds() =>
        Assert.Equal(0, new Rig().Run(5000, new SwrStopReading(false, 9.9, 100, null)));

    [Fact]
    public void Still_transmitting_is_sent_again_each_second_and_says_so()
    {
        var r = new Rig();
        Assert.Equal(4, r.Run(SwrStop.HoldMs + 3100, Tx(5)));
        Assert.True(r.S.Last!.StillTransmitting);
        Assert.Equal(1, r.S.Last.Id);
        r.Run(2500, Rx);
        Assert.False(r.S.Last!.StillTransmitting);
    }

    [Fact]
    public void A_held_PTT_that_reads_receive_for_a_moment_is_the_same_stop()
    {
        var r = new Rig();
        Assert.Equal(1, r.Run(SwrStop.HoldMs + 100, Tx(5)));
        r.Run(500, Rx);
        r.Run(1500, Tx(5));
        Assert.Equal(1, r.S.Last!.Id);
        Assert.True(r.S.Last.StillTransmitting);
    }

    [Fact]
    public void Transmitting_again_later_is_a_new_stop()
    {
        var r = new Rig();
        r.Run(SwrStop.HoldMs + 100, Tx(5));
        r.Run(5000, Rx);
        Assert.Equal(1, r.Run(SwrStop.HoldMs + 100, Tx(5)));
        Assert.Equal(2, r.S.Last!.Id);
    }

    [Fact]
    public void The_antenna_tuner_is_left_alone_but_not_for_ever()
    {
        var r = new Rig();
        long start = r.Now;
        Assert.Equal(0, r.Run(SwrStop.TuneGraceMs, Tx(9.9, tune: start)));
        Assert.Equal(1, r.Run(SwrStop.HoldMs + 100, Tx(9.9, tune: start)));
    }

    [Fact]
    public void Once_the_tuner_has_finished_the_next_over_is_watched()
    {
        var r = new Rig();
        long start = r.Now;
        Assert.Equal(0, r.Run(3000, Tx(9.9, tune: start)));
        r.Run(300, new SwrStopReading(false, 1, 100, start));
        Assert.Equal(1, r.Run(SwrStop.HoldMs + 200, Tx(9.9, tune: start)));
    }

    [Theory]
    [InlineData(5.0, 0)]
    [InlineData(10.0, 0)]
    [InlineData(11.0, 1)]
    [InlineData(0.0, 1)]      // not read yet
    [InlineData(null, 1)]
    public void Tuning_up_at_low_power_is_left_alone(double? watts, int sends) =>
        Assert.Equal(sends, new Rig().Run(SwrStop.HoldMs + 100, Tx(6, watts)));

    [Fact]
    public void The_notice_goes_after_five_minutes()
    {
        var r = new Rig();
        r.Run(SwrStop.HoldMs + 100, Tx(5));
        r.Run(3000, Rx);
        Assert.NotNull(r.S.Last);
        r.Now += SwrStop.KeepMs;
        Assert.Null(r.S.Last);
    }

    [Theory]
    [InlineData(0, 1.5)]
    [InlineData(2.54, 2.5)]
    [InlineData(99, 5.0)]
    [InlineData(double.NaN, 3.0)]
    public void Limits_are_clamped(double given, double used) => Assert.Equal(used, SwrStopLimits.Clamp(given));
}
