using System.Buffers.Binary;
using System.Text;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Wsjtx;

namespace YaesuWebControl.Tests;

// Rick W2JAZ, 2026-12-08: chasing CW spots with WSJT-X open, the radio kept
// jumping back to the FT8 frequency and into DATA-U. Two causes: YWC copied
// WSJT-X's lagging dial to the radio, and WSJT-X re-sends set_mode PKTUSB
// after following the radio. Neither may need WSJT-X closed or set to Mode None.
public sealed class CwChaseWithWsjtxTests
{
    private static readonly DateTime T0 = new(2026, 12, 8, 15, 54, 0, DateTimeKind.Utc);

    // ---- WSJT-X dial → radio ----

    [Fact]
    public void A_stale_dial_after_a_spot_click_does_not_drag_the_radio_back()
    {
        var f = new WsjtxDialFollower();
        f.NoteRadioFrequency(14_074_000, T0);
        Assert.False(f.ShouldMoveRadio(14_074_000, 14_074_000, T0));

        // Spot click: the radio moves; WSJT-X still says 14.074.
        f.NoteRadioFrequency(14_039_000, T0.AddSeconds(1));
        Assert.False(f.ShouldMoveRadio(14_074_000, 14_039_000, T0.AddSeconds(1.5)));
    }

    [Fact]
    public void WSJT_X_catching_up_with_an_old_spot_does_not_drag_the_radio_back()
    {
        // The 15:54:41 line in Rick's log: radio on 14.039, WSJT-X says 14.047.
        var f = new WsjtxDialFollower();
        f.NoteRadioFrequency(14_074_000, T0);
        f.ShouldMoveRadio(14_074_000, 14_074_000, T0);
        f.NoteRadioFrequency(14_047_000, T0.AddSeconds(2));  // first spot
        f.NoteRadioFrequency(14_039_000, T0.AddSeconds(3));  // second spot
        // WSJT-X polled during the first spot and reports it now.
        Assert.False(f.ShouldMoveRadio(14_047_000, 14_039_000, T0.AddSeconds(4)));
    }

    [Fact]
    public void A_band_change_in_WSJT_X_still_moves_the_radio()
    {
        var f = new WsjtxDialFollower();
        f.NoteRadioFrequency(14_074_000, T0);
        f.ShouldMoveRadio(14_074_000, 14_074_000, T0);
        Assert.True(f.ShouldMoveRadio(7_074_000, 14_074_000, T0.AddSeconds(30)));
    }

    [Fact]
    public void The_first_status_trusts_the_radio()
    {
        var f = new WsjtxDialFollower();
        Assert.False(f.ShouldMoveRadio(14_074_000, 14_039_000, T0));
    }

    [Fact]
    public void An_old_frequency_counts_again_once_the_window_has_passed()
    {
        var f = new WsjtxDialFollower();
        f.NoteRadioFrequency(7_074_000, T0);
        f.ShouldMoveRadio(14_074_000, 14_074_000, T0);
        var later = T0 + WsjtxDialFollower.RecentWindow + TimeSpan.FromSeconds(1);
        f.NoteRadioFrequency(14_074_000, later);
        Assert.True(f.ShouldMoveRadio(7_074_000, 14_074_000, later));
    }

    // ---- rigctld set_mode PKTUSB ----

    [Fact]
    public void Data_mode_is_ignored_once_the_operator_has_tuned_away()
    {
        var g = new RigctldDataModeGuard();
        g.NoteSetFrequency("wsjtx", 14_074_000, 14_074_000);           // first: home
        Assert.False(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 14_074_000));

        // Operator clicks a CW spot; WSJT-X follows and re-sends its mode.
        g.NoteSetFrequency("wsjtx", 14_039_000, 14_039_000);           // following
        Assert.Equal(14_074_000, g.HomeOf("wsjtx"));
        Assert.True(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 14_039_000));
        Assert.True(g.ShouldIgnoreMode("wsjtx", "pktlsb", 14_039_000));
        // A non-data mode is never held back.
        Assert.False(g.ShouldIgnoreMode("wsjtx", "CW", 14_039_000));
    }

    [Fact]
    public void Back_near_home_the_data_mode_goes_through()
    {
        var g = new RigctldDataModeGuard();
        g.NoteSetFrequency("wsjtx", 14_074_000, 14_074_000);
        Assert.False(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 14_076_500));
    }

    [Fact]
    public void A_band_change_by_the_client_moves_its_home()
    {
        var g = new RigctldDataModeGuard();
        g.NoteSetFrequency("wsjtx", 14_074_000, 14_074_000);
        g.NoteSetFrequency("wsjtx", 7_074_000, 14_074_000);            // moves the radio
        Assert.Equal(7_074_000, g.HomeOf("wsjtx"));
        Assert.False(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 7_074_000));
    }

    [Fact]
    public void Clients_have_their_own_homes_and_are_forgotten_on_disconnect()
    {
        var g = new RigctldDataModeGuard();
        g.NoteSetFrequency("wsjtx", 14_074_000, 14_074_000);
        // A logger's FT8 spot click: its own set_freq, then PKTUSB.
        g.NoteSetFrequency("log4om", 7_074_000, 14_074_000);
        Assert.False(g.ShouldIgnoreMode("log4om", "PKTUSB", 7_074_000));
        Assert.True(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 7_074_000));

        g.Forget("wsjtx");
        Assert.Null(g.HomeOf("wsjtx"));
        Assert.False(g.ShouldIgnoreMode("wsjtx", "PKTUSB", 7_074_000));
    }

    // ---- WSJT-X Logged ADIF (type 12), the QSOs passed to N3FJP ----

    private static byte[] LoggedAdif(string adif)
    {
        var b = new List<byte>();
        void U32(uint v) { var x = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(x, v); b.AddRange(x); }
        void S(string s) { var x = Encoding.UTF8.GetBytes(s); U32((uint)x.Length); b.AddRange(x); }
        U32(0xADBCCBDA); U32(2); U32(12); S("WSJT-X"); S(adif);
        return b.ToArray();
    }

    [Fact]
    public void Logged_ADIF_is_read_from_type_12()
    {
        const string adif = "<adif_ver:5>3.1.0<EOH><call:6>KA3SEQ <mode:3>FT8 <EOR>";
        Assert.Equal(adif, WsjtxProtocol.TryParseLoggedAdif(LoggedAdif(adif)));
        Assert.Null(WsjtxProtocol.TryParseLoggedAdif(LoggedAdif("")));
    }
}
