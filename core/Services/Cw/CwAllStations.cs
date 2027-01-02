namespace RadioWebControl.Core.Services.Cw
{
    /// <summary>What <see cref="CwAllStations"/> needs of an app's radio and CW reader.</summary>
    public interface ICwAllStationsRadio
    {
        /// <summary>Why the radio cannot be used now, or null. Not connected, mostly.</summary>
        string? NotReady { get; }

        string? Mode { get; }

        /// <summary>
        /// The dial goes down to bring a high tone down. Not to be told from the
        /// mode's name: "CW-U" is the lower side on an Icom and the upper on a Yaesu.
        /// </summary>
        bool LowerSideband { get; }

        bool Transmitting { get; }
        bool ReaderRunning { get; }
        double PitchHz { get; }

        /// <summary>The last frequency the radio reported. Cheap: read on every poll.</summary>
        long DialHz { get; }

        /// <summary>Something to know before sending, such as transmit being on the other VFO, or null.</summary>
        string? Warning { get; }

        Task StartReaderAsync(CancellationToken ct);

        /// <summary>Ask the radio, not the cache. Zero or less if it did not say.</summary>
        Task<long> ReadDialAsync(CancellationToken ct);
        Task SetDialAsync(long hz, CancellationToken ct);

        /// <summary>A wide filter and no APF, remembering what the operator had.</summary>
        Task OpenFilterAsync(int widthHz, CancellationToken ct);

        /// <summary>A filter for one station at this speed. Returns the width the radio reports.</summary>
        Task<int?> NarrowFilterAsync(int? wpm, CancellationToken ct);

        /// <summary>Put back what the operator had.</summary>
        Task RestoreFilterAsync(CancellationToken ct);
    }

    /// <summary>
    /// DEEP's list of every station in the passband, and the way from the list
    /// to one station and back. Both apps use it; what differs is the radio.
    ///
    /// The state is kept here on the server, so a reloaded page, the pop-out
    /// and a second browser all agree on it. Nothing here transmits.
    /// </summary>
    public sealed class CwAllStations
    {
        /// <summary>The filter asked for while the list is open.</summary>
        public const int OpenWidthHz = 3000;

        /// <summary>A dial move the decoder follows by itself. Beyond it the list begins again.</summary>
        private const long SameDialHz = 20;

        /// <summary>Tuned further away than this, the operator has moved on: do not take them back.</summary>
        private const long NearbyHz = 5000;

        private enum State { Off, List, One }

        private readonly ICwAllStationsRadio _radio;
        private readonly ICwDeepDecoder? _deep;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private volatile State _state;
        private long _listDial;        // where the radio was for the lines there are
        private string? _listMode;
        private double _listPitch;

        public CwAllStations(ICwAllStationsRadio radio, ICwDeepDecoder? deep)
        {
            _radio = radio;
            _deep  = deep;
        }

        public Task<CwAllStationsResult> OnAsync(CancellationToken ct = default) => Locked(async () =>
        {
            if (_state == State.List) return new(true, "Already showing all stations.");
            if (Refusal() is { } no) return new(false, no);

            if (!_radio.ReaderRunning) await _radio.StartReaderAsync(ct);

            // From one station: back to where the list was, unless the
            // operator has since tuned somewhere else altogether.
            long dial = await _radio.ReadDialAsync(ct);
            if (_state == State.One && dial > 0 && dial != _listDial && Math.Abs(dial - _listDial) <= NearbyHz)
                await _radio.SetDialAsync(dial = _listDial, ct);

            await _radio.OpenFilterAsync(OpenWidthHz, ct);

            // Stations heard before the list was open are on it, if they were
            // heard from here.
            if (dial <= 0) dial = _radio.DialHz;
            if (Elsewhere(dial)) BeginAgain(dial);
            _deep!.SetAllStations(true);
            _state = State.List;
            return new(true, "Listening for all stations. Click one to tune to it.");
        }, ct);

        /// <summary>Close the list and put the filter back. With one station chosen, leave that station as it is.</summary>
        public Task<CwAllStationsResult> OffAsync(CancellationToken ct = default) => Locked(async () =>
        {
            var was = _state;
            _state = State.Off;
            _deep?.SetAllStations(false);
            if (was == State.One) BeginAgain(_radio.DialHz);     // the list is not wanted back
            if (was != State.List) return new(true, "");
            await _radio.RestoreFilterAsync(ct);
            return new(true, "Your filter is back.");
        }, ct);

        public Task<CwAllStationsResult> SelectAsync(int id, CancellationToken ct = default) => Locked(async () =>
        {
            if (_state != State.List) return new(false, "The list of stations is not open.");
            if (Refusal() is { } no) return new(false, no);
            if (_deep!.Stations.Stations.FirstOrDefault(s => s.Id == id) is not { } station)
                return new(false, "That station has gone from the list.");

            long dial = await _radio.ReadDialAsync(ct);
            if (dial <= 0) return new(false, "The radio did not report its frequency, so nothing was changed.");
            if (Moved(dial))
            {
                BeginAgain(dial);
                return new(false, "The radio had been tuned, so the list has begun again.");
            }

            // The dial before the filter: narrowing first would shut out the
            // station that was clicked.
            long to = dial + Offset(station.ToneHz);
            if (Math.Abs(to - dial) >= CwAutoTune.DeadbandHz) await _radio.SetDialAsync(to, ct);
            else to = dial;

            _listDial = dial;
            _state = State.One;
            _deep.SetAllStations(false, station.Text);
            int? width = await _radio.NarrowFilterAsync(station.Wpm, ct);

            string message = $"Tuned to {to / 1e6:F5} MHz" + (width is { } w ? $", filter {w} Hz." : ".");
            return new(true, _radio.Warning is { } warning ? $"{message} {warning}" : message, _radio.Warning != null);
        }, ct);

        /// <summary>The reader has been stopped, which closes the list. Its caller puts the filter back.</summary>
        public void Stopped() => _state = State.Off;

        /// <summary>Clear was pressed: begin an open list again.</summary>
        public void Clear() { if (_state == State.List) _deep!.RestartStations(); }

        /// <summary>For each poll. Also where a dial or mode changed on the radio itself is noticed.</summary>
        public CwAllStationsView View()
        {
            if (_deep != null && _gate.Wait(0))
            {
                try { Follow(); }
                finally { _gate.Release(); }
            }

            if (_state != State.List) return new(_state == State.One ? "one" : "off", false, []);
            var list = _deep!.Stations;
            long dial = _radio.DialHz;
            return new("list", list.Limited, list.Stations
                .Select(s => new CwAllStationsLine(s.Id, dial + Offset(s.ToneHz), (int)Math.Round(s.ToneHz),
                                                   (int)Math.Round(s.SnrDb), s.Wpm, s.Text, s.Quiet, s.Sending))
                .OrderBy(s => s.FreqHz).ToArray());
        }

        private void Follow()
        {
            if (!_radio.ReaderRunning) { _state = State.Off; return; }
            if (_state != State.Off && !IsCw(_radio.Mode))
            {
                // The operator has left CW. Their filter is Reader Mode's to
                // put back, on Stop: doing it here would fight the knob.
                _state = State.Off;
                _deep!.SetAllStations(false);
                return;
            }
            // With the list closed too: the decoder may be listening for it.
            if (_state != State.One && Elsewhere(_radio.DialHz)) BeginAgain(_radio.DialHz);
        }

        /// <summary>The tones heard so far would now stand for other frequencies.</summary>
        private bool Elsewhere(long dial)
            => Moved(dial) || _radio.Mode != _listMode || Math.Abs(_radio.PitchHz - _listPitch) > 5;

        private bool Moved(long dial) => Math.Abs(dial - _listDial) > SameDialHz;

        private void BeginAgain(long dial)
        {
            _listDial = dial;
            _listMode = _radio.Mode;
            _listPitch = _radio.PitchHz;
            _deep?.RestartStations();
        }

        private string? Refusal()
            => _deep is null ? "All stations needs the DEEP decoder, which is not in this app."
             : _deep.Status.Problem is { } problem ? problem
             : _radio.NotReady is { } not ? not
             : !IsCw(_radio.Mode) ? $"All stations works in CW, and the radio is in {_radio.Mode ?? "an unknown mode"}."
             : _radio.Transmitting ? "Not while transmitting."
             : null;

        /// <summary>How far the dial must move to put this tone on the pitch.</summary>
        private long Offset(double toneHz)
            => CwZeroIn.ComputeOffsetWholeHz(toneHz, _radio.PitchHz, _radio.LowerSideband, maxOffsetHz: 5000) ?? 0;

        private static bool IsCw(string? mode) => mode is "CW-U" or "CW-L";

        private async Task<CwAllStationsResult> Locked(Func<Task<CwAllStationsResult>> work, CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            try { return await work(); }
            finally { _gate.Release(); }
        }
    }

    /// <param name="Problem">Show the message as something the operator has to act on.</param>
    public sealed record CwAllStationsResult(bool Ok, string Message, bool Problem = false);

    /// <param name="State">off, list, or one: a station from the list has been chosen.</param>
    /// <param name="Limited">This computer cannot follow every station, so the weakest are left out.</param>
    public sealed record CwAllStationsView(string State, bool Limited, IReadOnlyList<CwAllStationsLine> Stations);

    /// <param name="FreqHz">Where the dial would be with this station on the pitch.</param>
    /// <param name="ToneHz">Where it is in the audio now.</param>
    public sealed record CwAllStationsLine(int Id, long FreqHz, int ToneHz, int SnrDb, int? Wpm, string Text, bool Quiet,
                                           bool Sending = false);
}
