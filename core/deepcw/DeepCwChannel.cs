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
        private readonly Action<Exception, string>? _log;
        private readonly object _lock = new();
        private readonly CwTextLog _text = new(MaxTextLength);

        private DeepCwReader? _reader;
        private string? _problem;
        private CwTranscriptWriter? _transcript;
        private string _directory = "", _header = "";
        private long _runFrom;
        private bool _transcriptFailed;

        /// <param name="log">Told of anything that goes wrong, for the app's log.</param>
        public DeepCwChannel(Action<Exception, string>? log = null)
            : this((source, pitch) => new DeepCwReader(source, pitch, log), log) { }

        internal DeepCwChannel(Func<ICwAudioSource, double, DeepCwReader> make, Action<Exception, string>? log)
        {
            _make = make;
            _log  = log;
        }

        public void Start(ICwAudioSource source, double pitchHz, string transcriptDirectory, string transcriptHeader)
        {
            lock (_lock)
            {
                if (_reader != null) return;
                _directory = transcriptDirectory;
                _header    = transcriptHeader;
                _runFrom   = _text.Total;
                _problem   = null;
                _transcriptFailed = false;
                _reader    = _make(source, pitchHz);
                _reader.TextDecoded += OnText;
                _reader.Start();
            }
        }

        public void Reconfigure(double pitchHz, string transcriptHeader)
        {
            lock (_lock)
            {
                _header = transcriptHeader;
                _reader?.SetPitch(pitchHz);
                Write(() => { _transcript?.Break(); _transcript?.Note(transcriptHeader); });
            }
        }

        public void Stop()
        {
            DeepCwReader? reader;
            lock (_lock) reader = _reader;
            if (reader == null) return;
            reader.Stop();                            // its last letters arrive in here
            lock (_lock)
            {
                reader.TextDecoded -= OnText;
                _problem = reader.Problem;
                _reader  = null;
                Write(() => _transcript?.Dispose());
                _transcript = null;
            }
        }

        public void Clear() { lock (_lock) _text.Clear(); }

        public void NotePoll(bool deep)
        {
            lock (_lock)
            {
                _reader?.NotePoll(deep);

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
                    return new CwDeepStatus(_reader?.Problem ?? _problem,
                                            _reader?.KeepingUp ?? true,
                                            _reader?.OnlyWhenChosen ?? false);
            }
        }

        private void OnText(string text)
        {
            lock (_lock)
            {
                _text.Append(text);
                Write(() => _transcript?.Append(text));
            }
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
