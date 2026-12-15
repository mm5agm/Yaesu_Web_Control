namespace Yaesu_Web_Control.Services.Wsjtx;

/// <summary>
/// Decides whether WSJT-X's dial frequency (from its UDP Status message)
/// should be copied to the radio.
///
/// It used to be copied whenever it differed from the radio by more than
/// 100 Hz. But WSJT-X learns the radio's frequency by polling rigctld, so
/// for a second or so after the operator tunes the radio (a spot click, a
/// band button, the knob) WSJT-X still reports the old dial, and YWC dragged
/// the radio straight back. Rick W2JAZ, 2026-12-08: chasing CW spots with
/// WSJT-X open, the radio kept jumping back.
///
/// Now the dial is copied only when WSJT-X itself moved: its dial changed
/// since its previous Status, and the new dial is not a frequency the radio
/// was on a moment ago (WSJT-X catching up with a radio that has since
/// moved again).
/// </summary>
public sealed class WsjtxDialFollower
{
    /// <summary>How long a radio frequency counts as "a moment ago".</summary>
    public static readonly TimeSpan RecentWindow = TimeSpan.FromSeconds(10);

    private const long Tolerance = 100;
    private readonly object _lock = new();
    private readonly List<(long Hz, DateTime At)> _recent = new();
    private long _lastDial;

    /// <summary>Records a frequency the radio was on.</summary>
    public void NoteRadioFrequency(long hz, DateTime now)
    {
        if (hz <= 0) return;
        lock (_lock)
        {
            _recent.RemoveAll(r => now - r.At > RecentWindow);
            _recent.Add((hz, now));
        }
    }

    /// <summary>
    /// True when the radio should be moved to <paramref name="dial"/>.
    /// Call once per Status message; it remembers the dial for next time.
    /// </summary>
    public bool ShouldMoveRadio(long dial, long radio, DateTime now)
    {
        lock (_lock)
        {
            var previous = _lastDial;
            _lastDial = dial;

            if (dial <= 0 || Math.Abs(dial - radio) <= Tolerance) return false;
            // First Status after WSJT-X starts: WSJT-X has just read the radio
            // (or is about to), so trust the radio.
            if (previous == 0) return false;
            // WSJT-X did not move; the radio did.
            if (Math.Abs(dial - previous) <= Tolerance) return false;
            // WSJT-X caught up with where the radio was, but the radio has
            // moved on since.
            _recent.RemoveAll(r => now - r.At > RecentWindow);
            if (_recent.Any(r => Math.Abs(r.Hz - dial) <= Tolerance)) return false;
            return true;
        }
    }
}
