using System;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>The operator's choice: stop transmitting above this SWR (3.0 means 3.0 : 1), or not at all.</summary>
    public sealed record SwrStopLimits(bool Enabled, double Limit)
    {
        public const double DefaultLimit = 3.0;
        public const double MinLimit = 1.5;
        public const double MaxLimit = 5.0;

        public static double Clamp(double v) =>
            double.IsFinite(v) ? Math.Round(Math.Clamp(v, MinLimit, MaxLimit), 1) : DefaultLimit;
    }

    /// <summary>
    /// One look at the radio. <paramref name="Swr"/> is the calibrated ratio,
    /// null when the radio gives none. <paramref name="SetWatts"/> is the power
    /// the radio is set to, null when unknown: not the meter, which drops as a
    /// radio protects itself from the very load this is looking for.
    /// <paramref name="TuneStartedMs"/> is when an antenna tuner cycle last
    /// started, on the same clock as <see cref="SwrStop"/>, or null.
    /// </summary>
    public sealed record SwrStopReading(bool Transmitting, double? Swr, double? SetWatts, long? TuneStartedMs);

    /// <summary>
    /// The last stop. <see cref="StillTransmitting"/> when the radio carried on
    /// after transmit off was sent, as it may with a microphone PTT or
    /// footswitch held down. <see cref="Id"/> is new for each stop, so a page
    /// that dismissed one still shows the next.
    /// </summary>
    public sealed record SwrStopEvent(long Id, double Swr, double Limit, DateTimeOffset At, bool StillTransmitting);

    /// <summary>
    /// Decides when the SWR is bad enough to turn transmit off, whichever
    /// program or switch keyed the radio. No radio or settings in here: the app
    /// calls <see cref="Update"/> about every 100 ms and sends transmit off
    /// each time it returns true.
    ///
    /// It needs <see cref="HoldMs"/> of readings over the limit, because the
    /// SWR can jump for one meter reading as the radio keys up. They needn't be
    /// together: in SSB and CW the meter falls back between words and dots, so
    /// time under the limit takes off only a quarter of itself. Two cases are left
    /// alone, because both need a bad match to work: the radio's own antenna
    /// tuner (until it stops transmitting, or <see cref="TuneGraceMs"/> after it
    /// starts), and tuning up by
    /// hand with the power set to <see cref="TuneUpWatts"/> or less.
    /// </summary>
    public sealed class SwrStop
    {
        public const int HoldMs = 500;
        private const int MaxGapMs = 250;   // a late look counts as no more than this
        public const int ResendMs = 1000;
        public const int SameOverMs = 2000;
        public const int TuneGraceMs = 20_000;
        public const double TuneUpWatts = 10;
        public const int KeepMs = 5 * 60 * 1000;

        private readonly Func<long> _nowMs;
        private readonly Func<DateTimeOffset> _utcNow;
        private readonly object _lock = new();
        private SwrStopEvent? _event;
        private long _nextId;
        private double _overMs;      // time over the limit, less a quarter of the time under it
        private long? _lastLook;
        private long? _tuneSeenTx;   // the tuner cycle that has been seen transmitting
        private long? _tuneOver;     // and the one that has finished
        private long? _lastSent;     // transmit off sent in this over
        private long? _quietSince;   // not transmitting since

        public SwrStop(Func<long>? nowMs = null, Func<DateTimeOffset>? utcNow = null)
        {
            _nowMs = nowMs ?? (() => Environment.TickCount64);
            _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        }

        /// <summary>The last stop, for five minutes after it, or null.</summary>
        public SwrStopEvent? Last
        {
            get
            {
                lock (_lock)
                {
                    if (_event is { StillTransmitting: false } && _lastSent is null
                        && _quietSince is long q && _nowMs() - q >= KeepMs) _event = null;
                    return _event;
                }
            }
        }

        /// <summary>Take one reading. True: send transmit off now.</summary>
        public bool Update(SwrStopReading reading, SwrStopLimits limits)
        {
            lock (_lock)
            {
                long now = _nowMs();
                double dt = _lastLook is long l ? Math.Clamp(now - l, 0, MaxGapMs) : 0;
                _lastLook = now;
                if (!reading.Transmitting)
                {
                    _overMs = 0;
                    if (_tuneSeenTx is not null) { _tuneOver = _tuneSeenTx; _tuneSeenTx = null; }
                    _quietSince ??= now;
                    // A held PTT can read as receive for a moment after
                    // transmit off, so the over isn't finished straight away.
                    if (_lastSent is long s && now - s >= SameOverMs) _lastSent = null;
                    if (_lastSent is null && _event is { StillTransmitting: true } e)
                        _event = e with { StillTransmitting = false };
                    return false;
                }
                _quietSince = null;

                double limit = SwrStopLimits.Clamp(limits.Limit);
                bool tuning = reading.TuneStartedMs is long t && t != _tuneOver && now - t < TuneGraceMs;
                if (tuning) _tuneSeenTx = reading.TuneStartedMs;
                bool tuningUp = reading.SetWatts is double w && w > 0 && w <= TuneUpWatts;
                if (!limits.Enabled || tuning || tuningUp)
                {
                    _overMs = 0;
                    return false;
                }
                if (reading.Swr is not double swr || swr <= limit)
                {
                    _overMs = Math.Max(0, _overMs - dt / 4);
                    return false;
                }

                _overMs += dt;
                if (_lastSent is long sent)
                {
                    // Already stopped once in this over and it's still going.
                    if (now - sent < ResendMs) return false;
                    _lastSent = now;
                    _event = _event! with { StillTransmitting = true, Swr = Math.Max(_event.Swr, swr) };
                    return true;
                }
                if (_overMs < HoldMs) return false;

                _lastSent = now;
                _event = new SwrStopEvent(++_nextId, swr, limit, _utcNow(), false);
                return true;
            }
        }
    }
}
