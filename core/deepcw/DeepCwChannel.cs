using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// DEEP for an app's CW Reader: the decoder, the text it has produced, and
    /// a transcript of its own. One for the life of the app.
    /// </summary>
    public sealed class DeepCwChannel : ICwDeepDecoder
    {
        private const int MaxTextLength = 8000;      // as the ordinary reader keeps

        private readonly Func<ICwAudioSource, double, DeepCwReader> _make;
        private readonly Func<ICwAudioSource, StationsWork, DeepCwStationsReader> _makeStations;
        private readonly Action<Exception, string>? _log;
        private readonly object _lock = new();
        private readonly CwTextLog _text = new(MaxTextLength);

        private ICwAudioSource? _source;             // null when stopped
        private double _pitch;
        private DeepCwReader? _reader;               // null while the list is open
        private DeepCwStationsReader? _stations;     // null until it is wanted
        private bool _listOpen;
        private bool _fast;                          // the one station has been seen to cost little here
        private string? _problem;
        private CwTranscriptWriter? _transcript;
        private string _directory = "", _header = "";
        private long _runFrom;
        private bool _transcriptFailed;

        /// <param name="log">Told of anything that goes wrong, for the app's log.</param>
        public DeepCwChannel(Action<Exception, string>? log = null)
            : this((source, pitch) => new DeepCwReader(source, pitch, log),
                   (source, work) => new DeepCwStationsReader(source, work, log), log) { }

        internal DeepCwChannel(Func<ICwAudioSource, double, DeepCwReader> make,
                               Func<ICwAudioSource, StationsWork, DeepCwStationsReader> makeStations, Action<Exception, string>? log)
        {
            _make = make;
            _makeStations = makeStations;
            _log  = log;
        }

        public void Start(ICwAudioSource source, double pitchHz, string transcriptDirectory, string transcriptHeader)
        {
            lock (_lock)
            {
                if (_source != null) return;
                _source    = source;
                _pitch     = pitchHz;
                _directory = transcriptDirectory;
                _header    = transcriptHeader;
                _runFrom   = _text.Total;
                _problem   = null;
                _transcriptFailed = false;
                StartReader();
            }
        }

        // Caller holds _lock.
        private void StartReader()
        {
            _reader = _make(_source!, _pitch);
            _reader.TextDecoded += OnText;
            _reader.Start();
        }

        public void Reconfigure(double pitchHz, string transcriptHeader)
        {
            lock (_lock)
            {
                _header = transcriptHeader;
                _pitch  = pitchHz;
                _reader?.SetPitch(pitchHz);
                Write(() => { _transcript?.Break(); _transcript?.Note(transcriptHeader); });
            }
        }

        public void Stop()
        {
            DeepCwReader? reader;
            DeepCwStationsReader? stations;
            bool listOpen;
            lock (_lock)
            {
                if (_source == null) return;
                _source  = null;
                listOpen = _listOpen;
                reader   = _reader;
                stations = _stations;
            }
            stations?.Stop();
            reader?.Stop();                           // its last letters arrive in here
            lock (_lock)
            {
                if (reader != null) reader.TextDecoded -= OnText;
                _problem  = reader?.Problem ?? (listOpen ? stations?.Problem : null);
                if (_reader == reader) _reader = null;
                if (_stations == stations) { _stations = null; _listOpen = false; }
                if (_source != null) return;          // started again meanwhile
                Write(() => _transcript?.Dispose());
                _transcript = null;
            }
        }

        public bool AllStations { get { lock (_lock) return _listOpen; } }

        public CwStationList Stations
        {
            get
            {
                DeepCwStationsReader? stations;
                lock (_lock) stations = _listOpen ? _stations : null;
                return stations?.List ?? CwStationList.Empty;
            }
        }

        public void RestartStations()
        {
            lock (_lock)
            {
                _stations?.Restart();
                if (!_listOpen) _stations?.Work(_fast ? StationsWork.Background : StationsWork.Held);
            }
        }

        public void SetAllStations(bool on, string? earlier = null)
        {
            DeepCwReader? reader = null;
            DeepCwStationsReader? stations = null;
            lock (_lock)
            {
                if (_source == null || on == _listOpen) return;
                _listOpen = on;
                if (on)
                {
                    reader  = _reader;
                    _reader = null;
                    if (_stations?.Problem != null) { stations = _stations; _stations = null; }
                    if (_stations != null) _stations.Work(StationsWork.Open);
                    else StartStations(StationsWork.Open);
                }
                else
                {
                    bool one = !string.IsNullOrWhiteSpace(earlier);
                    if (one) _stations!.Work(StationsWork.Held);
                    else if (_fast) _stations!.Work(StationsWork.Background);
                    else { stations = _stations; _stations = null; }
                    if (one) Append("\n" + earlier!.Trim());
                    StartReader();
                }
            }
            stations?.Stop();
            if (reader == null) return;
            reader.Stop();
            reader.TextDecoded -= OnText;
        }

        // Caller holds _lock.
        private void StartStations(StationsWork work)
        {
            _stations = _makeStations(_source!, work);
            _stations.Start();
        }

        public void Clear() { lock (_lock) _text.Clear(); }

        public void NotePoll(bool deep)
        {
            lock (_lock)
            {
                _reader?.NotePoll(deep);
                if (deep || _listOpen) _stations?.NotePoll();
                if (deep) ListenAhead();

                // A transcript only for an operator who uses DEEP, but then from
                // everything it has read this time, not from the key press on.
                if (deep && _reader is { Problem: null } && _transcript == null && !_transcriptFailed)
                    Write(() =>
                    {
                        _transcript = new CwTranscriptWriter(_directory, prefix: "cw-deep-");
                        _transcript.Note("DEEP decoder, " + _header);
                        _transcript.Append(_text.Read(_runFrom, out _));
                    });
            }
        }

        // Listen for the stations before the list is asked for, where that costs
        // little. Caller holds _lock.
        private void ListenAhead()
        {
            if (_reader is not { Settled: true, Problem: null }) return;
            _fast = !_reader.OnlyWhenChosen;
            if (!_fast) _stations?.Work(StationsWork.Held);
            else if (_stations == null) StartStations(StationsWork.Background);
        }

        public string Read(long since, double? recentSeconds, out long cursor, out bool truncated)
        {
            lock (_lock)
            {
                cursor = _text.Total;
                truncated = false;
                return recentSeconds is double s ? _text.ReadRecent(s) : _text.Read(since, out truncated);
            }
        }

        public CwDeepStatus Status
        {
            get
            {
                lock (_lock)
                    return new CwDeepStatus(_reader?.Problem ?? (_listOpen ? _stations?.Problem : null) ?? _problem,
                                            _reader?.KeepingUp ?? _stations?.KeepingUp ?? true,
                                            _reader?.OnlyWhenChosen ?? false);
            }
        }

        private void OnText(string text)
        {
            lock (_lock) Append(text);
        }

        // Caller holds _lock.
        private void Append(string text)
        {
            _text.Append(text);
            Write(() => _transcript?.Append(text));
        }

        // Losing the file must not stop the operator reading the screen. Not
        // tried again until the reader is restarted. Caller holds _lock.
        private void Write(Action write)
        {
            if (_transcriptFailed) return;
            try { write(); }
            catch (Exception ex)
            {
                _transcriptFailed = true;
                _transcript = null;
                _log?.Invoke(ex, "The DEEP transcript could not be written");
            }
        }
    }
}
