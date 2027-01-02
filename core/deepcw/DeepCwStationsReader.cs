using System.Diagnostics;
using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.DeepCw
{
    /// <summary>What <see cref="DeepCwStationsReader"/> is to do.</summary>
    internal enum StationsWork
    {
        Open,           // the operator has the list in front of them
        Background,     // listening for it, for less
        Held,           // doing nothing, and keeping the lines there are
    }

    /// <summary>
    /// Reads every station in the passband, on a thread of its own.
    /// <see cref="DeepCwReader"/> is the same for one station.
    ///
    /// On a computer that cannot keep up it follows fewer stations, the
    /// strongest, rather than falling behind on all of them.
    ///
    /// Before the list is opened it can listen in the background, so that the
    /// list does not open empty. That may cost much less, and if even a few
    /// stations cost more it stops until the list is opened.
    /// </summary>
    internal sealed class DeepCwStationsReader
    {
        private const double QueueSeconds    = 10.0;
        private const double ReadingMs       = 3 * 60_000;  // after the last poll, it rests
        private const double TooMuch         = 0.70, Plenty = 0.40;   // of one core
        private const double BackgroundTooMuch = 0.35, BackgroundPlenty = 0.20;
        private const int    FewestStations  = 2;
        private const double RestartAfterHours = 12.0;      // well before the decoder's counters could fill

        private readonly ICwAudioSource _source;
        private readonly Func<IDeepCwStations> _open;
        private readonly Func<double> _clockMs;
        private readonly Action<Exception, string>? _log;
        private readonly Thread _thread;
        private readonly int _rate;

        private readonly object _lock = new();
        private readonly Queue<float[]> _queue = new();
        private readonly CwStationLines _lines = new();     // under _lock
        private long _queued;
        private bool _stopping, _restart, _limited, _opened, _tooCostly;
        private StationsWork _work;
        private double _lastPoll, _lastDrop = double.NegativeInfinity;
        private volatile string? _problem;

        public DeepCwStationsReader(ICwAudioSource source, StationsWork work, Action<Exception, string>? log = null)
            : this(source, work, () => new DeepCwStations(DeepCwReader.CheckedModelPath(), source.SampleRate),
                   () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency, log) { }

        internal DeepCwStationsReader(ICwAudioSource source, StationsWork work, Func<IDeepCwStations> open, Func<double> clockMs,
                                      Action<Exception, string>? log = null)
        {
            _source = source;
            _work   = work;
            _rate   = source.SampleRate;
            _open   = open;
            _clockMs = clockMs;
            _log    = log;
            _lastPoll = clockMs();
            _thread = new Thread(Run) { IsBackground = true, Name = "CW all-stations decoder", Priority = ThreadPriority.BelowNormal };
        }

        public string? Problem => _problem;
        public bool KeepingUp { get { lock (_lock) return _clockMs() - _lastDrop > 30_000; } }
        public CwStationList List { get { lock (_lock) return new CwStationList(_lines.List(_clockMs()), _limited); } }

        public void Start()
        {
            _source.FrameAvailable += OnFrame;
            _thread.Start();
        }

        public void NotePoll() { lock (_lock) _lastPoll = _clockMs(); }

        /// <summary>Change what it does. The lines stay.</summary>
        public void Work(StationsWork work)
        {
            lock (_lock)
            {
                if (_work == work) return;
                _work = work;
                if (work != StationsWork.Open) return;
                _opened    = true;
                _tooCostly = false;
                _lastPoll  = _clockMs();
            }
        }

        /// <summary>The radio moved: what was heard, and is still waiting, was somewhere else.</summary>
        public void Restart()
        {
            lock (_lock)
            {
                _queue.Clear();
                _queued = 0;
                _lines.Clear();
                _restart = true;
            }
        }

        /// <summary>Stop at once; what is waiting is not read.</summary>
        public void Stop()
        {
            _source.FrameAvailable -= OnFrame;
            lock (_lock)
            {
                _stopping = true;
                Monitor.Pulse(_lock);
            }
            if (_thread.IsAlive) _thread.Join(5000);
        }

        // On the audio callback: copy and go.
        private void OnFrame(ReadOnlyMemory<float> frame)
        {
            if (_problem != null) return;
            var copy = frame.ToArray();
            lock (_lock)
            {
                if (_stopping) return;
                _queue.Enqueue(copy);
                _queued += copy.Length;
                while (_queued > QueueSeconds * _rate)
                {
                    _queued -= _queue.Dequeue().Length;
                    _lastDrop = _clockMs();
                }
                Monitor.Pulse(_lock);
            }
        }

        private void Run()
        {
            IDeepCwStations? decoder = null;
            try
            {
                decoder = _open();
                Decode(decoder);
            }
            catch (Exception ex)
            {
                _problem = ex is DeepCwUnavailableException ? ex.Message
                    : decoder == null ? "DEEP could not start on this computer: " + ex.Message
                    : "DEEP stopped with a fault: " + ex.Message;
                lock (_lock) { _queue.Clear(); _queued = 0; }
                _log?.Invoke(ex, _problem);
            }
            finally { decoder?.Dispose(); }
        }

        private void Decode(IDeepCwStations decoder)
        {
            int most = decoder.Max;
            double busyMs = 0, seconds = 0, hours = 0, sinceChange = 0;
            bool resting = false;

            while (true)
            {
                float[] samples;
                bool restart, wanted, background, opened;
                lock (_lock)
                {
                    while (_queue.Count == 0 && !_stopping) Monitor.Wait(_lock);
                    if (_stopping) return;
                    samples = _queue.Dequeue();
                    _queued -= samples.Length;
                    background = _work == StationsWork.Background;
                    opened  = _opened;
                    _opened = false;
                    wanted  = _work != StationsWork.Held && !(background && _tooCostly) && _clockMs() - _lastPoll < ReadingMs;
                    restart = _restart || (wanted && (resting || hours > RestartAfterHours));
                    if (wanted) _restart = false;
                    if (wanted && restart) _lines.AllQuiet();
                }
                resting = !wanted;
                if (opened)
                {
                    // As many as it can again, however few it made do with.
                    decoder.Max = most;
                    busyMs = seconds = sinceChange = 0;
                }
                if (!wanted) continue;
                if (restart) { decoder.Restart(); hours = 0; }

                double before = _clockMs();
                var letters = decoder.Process(samples);
                busyMs += _clockMs() - before;
                var heard = decoder.Stations;
                lock (_lock)
                    if (!_restart) _lines.Update(letters, heard, _clockMs());

                // Every few seconds: is it taking too much of one core?
                seconds += (double)samples.Length / _rate;
                if (seconds < 4.0) continue;
                double load = busyMs / (seconds * 1000.0);
                hours += seconds / 3600.0;
                sinceChange += seconds;
                busyMs = seconds = 0;
                if (load > (background ? BackgroundTooMuch : TooMuch) && sinceChange > 8)
                {
                    if (background && decoder.Max <= FewestStations) lock (_lock) _tooCostly = true;
                    decoder.Max = Math.Max(FewestStations, (int)(Math.Min(decoder.Max, Math.Max(heard.Count, FewestStations)) * 0.75));
                    sinceChange = 0;
                }
                else if (load < (background ? BackgroundPlenty : Plenty) && sinceChange > 30 && decoder.Max < most)
                {
                    decoder.Max++;
                    sinceChange = 0;
                }
                lock (_lock) _limited = decoder.Max < most && heard.Count >= decoder.Max;
            }
        }
    }
}
