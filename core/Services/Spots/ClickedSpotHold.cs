namespace RadioWebControl.Core.Services.Spots
{
    /// <summary>
    /// Keeps a call clicked in the CW Reader on top in the logger (YWC #394,
    /// Rick W2JAZ, 2026-11-29). N1MM Logger+ shows the spot nearest the radio
    /// above its entry field, and the cluster and skimmer spots relayed
    /// through the same feed keep arriving: a newer spot of another station a
    /// few hundred hertz away could take the clicked call's place.
    ///
    /// So while the radio stays on the clicked frequency, relayed spots of
    /// other calls near it are held back. They go to the logger as soon as
    /// the radio is tuned away, after <see cref="MaxHold"/>, or at the next
    /// click, so the band map still gets every spot, only later. Spots of the
    /// clicked call itself are never held: they agree with it.
    ///
    /// Pure and thread-safe; the caller publishes what it returns.
    /// </summary>
    public sealed class ClickedSpotHold
    {
        /// <summary>Relayed spots this close to the clicked frequency are held.</summary>
        public const long NearHz = 500;

        /// <summary>The radio counts as tuned away once it is this far from the clicked frequency.</summary>
        public const long TunedAwayHz = 150;

        public static readonly TimeSpan MaxHold = TimeSpan.FromMinutes(10);

        private const int HeldMax = 200;

        private readonly object _lock = new();
        private readonly List<string> _held = new();
        private string? _call;
        private long _hz;
        private DateTime _at;

        public bool Holding { get { lock (_lock) return _call is not null; } }

        /// <summary>
        /// A call was clicked and spotted on <paramref name="hz"/>. Returns
        /// the spots an earlier click was holding back, to send first.
        /// </summary>
        public IReadOnlyList<string> Clicked(string call, long hz, DateTime utcNow)
        {
            lock (_lock)
            {
                var out_ = TakeHeld();
                _call = (call ?? "").Trim().ToUpperInvariant();
                _hz = hz;
                _at = utcNow;
                return out_;
            }
        }

        /// <summary>
        /// Ends the hold if the radio has moved off the clicked frequency or
        /// the hold is old. Returns the spots to send now (often none).
        /// </summary>
        public IReadOnlyList<string> Release(long radioHz, DateTime utcNow)
        {
            lock (_lock)
            {
                if (_call is null || !Over(radioHz, utcNow)) return Array.Empty<string>();
                _call = null;
                return TakeHeld();
            }
        }

        /// <summary>
        /// True if this relayed spot is held back (the caller must not send
        /// it). Call <see cref="Release"/> first so a finished hold lets it through.
        /// </summary>
        public bool TryHold(string call, long spotHz, string line)
        {
            lock (_lock)
            {
                if (_call is null) return false;
                if (string.Equals((call ?? "").Trim(), _call, StringComparison.OrdinalIgnoreCase)) return false;
                if (Math.Abs(spotHz - _hz) > NearHz) return false;
                if (_held.Count >= HeldMax) _held.RemoveAt(0);
                _held.Add(line);
                return true;
            }
        }

        private bool Over(long radioHz, DateTime utcNow)
            => radioHz <= 0 || Math.Abs(radioHz - _hz) > TunedAwayHz || utcNow - _at > MaxHold;

        private List<string> TakeHeld()
        {
            var lines = new List<string>(_held);
            _held.Clear();
            return lines;
        }
    }
}
