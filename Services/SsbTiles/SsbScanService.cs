using System.Diagnostics;

namespace Yaesu_Web_Control.Services.SsbTiles
{
    // Moves receiver A's dial for the SSB Tiles page (/ssb-tiles, #332): Scan
    // (fast or slow) and Fine (a slow glide). The steps are sent from here,
    // not from the browser, so they stay even over a slow tablet link, and
    // Stop's "go back N seconds" is measured from when the click arrives.
    //
    // A scan never runs on by itself. It stops at the edge, when the radio
    // transmits, when the dial is moved by someone else, when a CAT write
    // fails, and when no SSB Tiles page has asked for the status for a few
    // seconds (the tablet slept or the page was closed).
    public sealed class SsbScanService : IDisposable
    {
        public const int StepMs = 100;
        public const double LeaseSeconds = 5;
        // A dial reading this far from the last step means someone turned it.
        public const long DialMovedHz = 3000;
        public const int MinRate = 20, MaxRate = 5000;

        private readonly ICatClient _cat;
        private readonly RadioStateService _state;
        private readonly ILogger<SsbScanService> _logger;
        private readonly ScanTrack _track = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly object _lock = new();
        private CancellationTokenSource? _cts;
        private double _lease;
        private long _lastSentHz;

        public SsbScanService(ICatClient cat, RadioStateService state, ILogger<SsbScanService> logger)
        {
            _cat = cat;
            _state = state;
            _logger = logger;
        }

        private double Now => _clock.Elapsed.TotalSeconds;

        // "scan" or "fine" while moving, else "".
        public string Kind { get; private set; } = "";
        public int Direction => _track.Direction;
        public int RateHzPerSecond => _track.RateHzPerSecond;
        public bool CanGoBack { get { lock (_lock) return _track.CanGoBack; } }
        // Why the last scan stopped on its own: "edge", "transmit", "dial",
        // "page", "radio", or "" after a Stop click.
        public string StoppedBy { get; private set; } = "";

        public void Renew() { lock (_lock) _lease = Now; }

        public string? Start(string kind, int direction, int rateHzPerSecond, long loHz, long hiHz)
        {
            if (kind != "scan" && kind != "fine") return "Kind must be scan or fine";
            if (direction != 1 && direction != -1) return "Direction must be 1 or -1";
            if (rateHzPerSecond < MinRate || rateHzPerSecond > MaxRate) return $"Rate must be {MinRate} to {MaxRate} Hz a second";
            var model = _state.RadioModel;
            if (hiHz - loHz < 1000 || hiHz - loHz > 2_000_000
                || !RadioCapabilities.IsTunableFrequency(model, loHz) || !RadioCapabilities.IsTunableFrequency(model, hiHz))
                return "Scan range is not usable";
            if (!_state.IsConnected) return "The radio is not connected";
            if (_state.IsTransmitting) return "The radio is transmitting";

            CancellationTokenSource cts;
            lock (_lock)
            {
                _cts?.Cancel();
                cts = _cts = new CancellationTokenSource();
                long from = _state.FrequencyA;
                if (from < loHz || from > hiHz) from = direction > 0 ? loHz : hiHz;
                _track.Start(Now, from, direction, rateHzPerSecond, loHz, hiHz);
                _lastSentHz = from;
                _lease = Now;
                Kind = kind;
                StoppedBy = "";
            }
            _ = Task.Run(() => RunAsync(cts.Token));
            _logger.LogInformation("[SsbTiles] {Kind} {Dir} at {Rate} Hz/s, {Lo}-{Hi}", kind, direction > 0 ? "up" : "down", rateHzPerSecond, loHz, hiHz);
            return null;
        }

        private async Task RunAsync(CancellationToken ct)
        {
            double last = Now;
            while (!ct.IsCancellationRequested)
            {
                try { await Task.Delay(StepMs, ct); } catch (OperationCanceledException) { return; }
                long hz;
                bool atEdge;
                lock (_lock)
                {
                    if (ct.IsCancellationRequested) return;
                    string? why = _state.IsTransmitting ? "transmit"
                        : Now - _lease > LeaseSeconds ? "page"
                        : Math.Abs(_state.FrequencyA - _lastSentHz) > DialMovedHz ? "dial"
                        : null;
                    if (why != null) { Halt(why); return; }
                    double now = Now;
                    var next = _track.Step(now, now - last, out atEdge);
                    last = now;
                    if (next is null) return;
                    hz = next.Value;
                    _lastSentHz = hz;
                    if (atEdge) Halt("edge");
                }
                if (!await SendAsync(hz))
                {
                    lock (_lock) { if (!ct.IsCancellationRequested) Halt("radio"); }
                    return;
                }
                if (atEdge) return;
            }
        }

        // Under _lock.
        private void Halt(string why)
        {
            _cts?.Cancel();
            _cts = null;
            if (_track.Running) _track.Stop(Now, 0);
            Kind = "";
            StoppedBy = why;
            _logger.LogInformation("[SsbTiles] scan stopped: {Why}", why);
        }

        // Stop click. After a scan it goes back backSeconds; a fine glide stops
        // where it is, since the user stops it when the voice sounds right.
        // Returns the frequency it went to, or null if it was not moving.
        public async Task<long?> StopAsync(double backSeconds)
        {
            long hz;
            lock (_lock)
            {
                if (!_track.Running) { _cts?.Cancel(); _cts = null; Kind = ""; return null; }
                _cts?.Cancel();
                _cts = null;
                hz = _track.Stop(Now, Kind == "fine" ? 0 : Math.Clamp(backSeconds, 0, 30));
                Kind = "";
                StoppedBy = "";
                _lastSentHz = hz;
            }
            await SendAsync(hz);
            return hz;
        }

        // Back click: 2 s further back from the Stop. Null if there was no scan.
        public async Task<(long? Hz, bool AtStart)> BackAsync()
        {
            long? hz;
            bool atStart;
            lock (_lock)
            {
                hz = _track.Back(out atStart);
                if (hz is long h) _lastSentHz = h;
            }
            if (hz is long send) await SendAsync(send);
            return (hz, atStart);
        }

        // Band change or a spot click: the old scan's history no longer applies.
        public void Forget()
        {
            lock (_lock)
            {
                _cts?.Cancel();
                _cts = null;
                _track.Forget();
                Kind = "";
                StoppedBy = "";
            }
        }

        public double BackSecondsFromStop(double stopDelay) { lock (_lock) return _track.BackSeconds(stopDelay); }

        private async Task<bool> SendAsync(long hz)
        {
            try
            {
                await _cat.SendSetAsync($"FA{hz:D9};", "SsbTiles", CancellationToken.None);
                _state.FrequencyA = hz;
                _state.MarkUserFrequencyWrite();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[SsbTiles] frequency write failed at {Hz}", hz);
                return false;
            }
        }

        public void Dispose() { lock (_lock) { _cts?.Cancel(); _cts = null; } }
    }
}
