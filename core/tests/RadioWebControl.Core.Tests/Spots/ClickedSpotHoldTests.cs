using RadioWebControl.Core.Services.Spots;

namespace RadioWebControl.Core.Tests.Spots;

// A call clicked in the CW Reader must stay the spot N1MM shows while the
// radio sits on it: relayed spots of other calls near it wait until the
// radio is tuned away (YWC #394, Rick W2JAZ).
public sealed class ClickedSpotHoldTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Nothing_is_held_before_a_click()
    {
        var h = new ClickedSpotHold();
        Assert.False(h.TryHold("K1ABC", 14_025_100, "line"));
    }

    [Fact]
    public void A_nearby_spot_of_another_call_waits_until_the_radio_tunes_away()
    {
        var h = new ClickedSpotHold();
        Assert.Empty(h.Clicked("DL1ABC", 14_025_000, T0));
        Assert.True(h.TryHold("K1ABC", 14_025_300, "K1ABC line"));
        Assert.Empty(h.Release(14_025_050, T0.AddSeconds(30)));   // still on it
        Assert.Equal(new[] { "K1ABC line" }, h.Release(14_026_000, T0.AddSeconds(40)));
        Assert.False(h.Holding);
        Assert.False(h.TryHold("K1ABC", 14_025_300, "again"));
    }

    [Fact]
    public void The_clicked_call_and_distant_spots_go_straight_through()
    {
        var h = new ClickedSpotHold();
        h.Clicked("DL1ABC", 14_025_000, T0);
        Assert.False(h.TryHold("dl1abc", 14_025_100, "same call"));
        Assert.False(h.TryHold("K1ABC", 14_025_000 + ClickedSpotHold.NearHz + 100, "far"));
    }

    [Fact]
    public void The_hold_ends_after_its_time_limit()
    {
        var h = new ClickedSpotHold();
        h.Clicked("DL1ABC", 14_025_000, T0);
        h.TryHold("K1ABC", 14_025_200, "held");
        Assert.Equal(new[] { "held" }, h.Release(14_025_000, T0 + ClickedSpotHold.MaxHold + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void A_new_click_hands_back_what_the_last_one_held()
    {
        var h = new ClickedSpotHold();
        h.Clicked("DL1ABC", 14_025_000, T0);
        h.TryHold("K1ABC", 14_025_200, "held");
        Assert.Equal(new[] { "held" }, h.Clicked("G4XYZ", 14_025_000, T0.AddMinutes(1)));
        Assert.True(h.TryHold("DL1ABC", 14_025_000, "the old click is just another call now"));
    }

    [Fact]
    public void An_unknown_radio_frequency_ends_the_hold()
    {
        var h = new ClickedSpotHold();
        h.Clicked("DL1ABC", 14_025_000, T0);
        h.TryHold("K1ABC", 14_025_200, "held");
        Assert.Single(h.Release(0, T0.AddSeconds(5)));
    }
}
