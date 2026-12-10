using RadioWebControl.Core.Services.TxSafety;

namespace RadioWebControl.Core.Tests;

// Review 2026-12-10 item 1: transmit keyed from a web page turns off when the
// page goes away. Fake clock; nothing here touches a radio.
public class TxWatchdogTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static DateTimeOffset At(double seconds) => T0.AddSeconds(seconds);

    [Fact]
    public void Idle_never_trips()
    {
        var w = new TxWatchdog();
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(3600), radioTransmitting: true));
        Assert.False(w.KeepAlive(At(1)));
    }

    [Fact]
    public void Page_keyed_trips_8s_after_the_last_keep_alive()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.WebPage, At(0));
        for (int s = 2; s <= 20; s += 2)
        {
            Assert.True(w.KeepAlive(At(s)));
            Assert.Equal(TxWatchdogTrip.None, w.Check(At(s + 0.5), true));
        }
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(27.9), true));
        Assert.Equal(TxWatchdogTrip.NoKeepAlive, w.Check(At(28), true));
        Assert.False(w.Armed);
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(29), true));     // trips once
    }

    [Fact]
    public void Unkeyed_disarms()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.WebPage, At(0));
        w.Unkeyed();
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(60), true));
        Assert.False(w.KeepAlive(At(61)));
    }

    [Fact]
    public void Long_stop_after_10_minutes_even_with_keep_alives()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.WebPage, At(0));
        TxWatchdogTrip trip = TxWatchdogTrip.None;
        for (int s = 2; s <= 700 && trip == TxWatchdogTrip.None; s += 2)
        {
            w.KeepAlive(At(s));
            trip = w.Check(At(s), true);
            if (trip != TxWatchdogTrip.None) Assert.Equal(600, s);
        }
        Assert.Equal(TxWatchdogTrip.TooLong, trip);
    }

    [Fact]
    public void Pressing_TX_again_does_not_restart_the_long_stop()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.WebPage, At(0));
        w.Keyed(TxKeySource.WebPage, At(300));
        w.KeepAlive(At(598));
        Assert.Equal(TxWatchdogTrip.TooLong, w.Check(At(600), true));
    }

    [Fact]
    public void Voice_needs_no_keep_alive_but_has_the_long_stop()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.Voice, At(0));
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(300), true));
        Assert.Equal(TxWatchdogTrip.TooLong, w.Check(At(600), true));
    }

    [Fact]
    public void A_page_keying_over_voice_needs_keep_alives()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.Voice, At(0));
        w.Keyed(TxKeySource.WebPage, At(10));
        Assert.Equal(TxWatchdogTrip.NoKeepAlive, w.Check(At(18), true));
    }

    [Fact]
    public void Last_browser_closing_trips_at_once()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.BrowserConnected();
        w.Keyed(TxKeySource.Voice, At(0));
        w.BrowserDisconnected();
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(1), true));
        w.BrowserDisconnected();
        Assert.Equal(TxWatchdogTrip.LastBrowserClosed, w.Check(At(1.5), true));
    }

    [Fact]
    public void A_browser_reconnecting_before_the_check_cancels_the_browsers_gone_trip()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.Keyed(TxKeySource.WebPage, At(0));
        w.BrowserDisconnected();
        w.BrowserConnected();
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(1), true));
    }

    [Fact]
    public void Browsers_closing_while_not_keyed_do_not_arm_a_later_trip()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.BrowserDisconnected();
        w.Keyed(TxKeySource.WebPage, At(0));
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(1), true));
    }

    [Fact]
    public void Radio_back_on_receive_for_5s_stands_down_without_a_trip()
    {
        var w = new TxWatchdog();
        w.Keyed(TxKeySource.WebPage, At(0));
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(1), false));
        Assert.True(w.Armed);
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(2), true));   // a TX reading resets the grace
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(3), false));
        w.KeepAlive(At(6));                                          // the page is still there
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(7.9), false));
        Assert.True(w.Armed);
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(8), false));
        Assert.False(w.Armed);
        Assert.Equal(TxWatchdogTrip.None, w.Check(At(30), false));  // no late TX off
    }

    [Theory]
    [InlineData(TxWatchdogTrip.NoKeepAlive)]
    [InlineData(TxWatchdogTrip.TooLong)]
    [InlineData(TxWatchdogTrip.LastBrowserClosed)]
    public void Every_trip_has_a_message(TxWatchdogTrip trip)
        => Assert.StartsWith("Transmit turned off", TxWatchdog.Describe(trip));
}
