using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// The DEEP decoder for one run of the CW Reader, beside the ordinary one:
    /// listens to the same audio, decodes on a thread of its own, and raises
    /// text. Make one when the reader starts and stop it when the reader stops.
    ///
    /// If it cannot run on this computer it says why in <see cref="Problem"/>
    /// and nothing else is affected.
    ///
    /// It decodes while somebody is reading, so that changing to DEEP can show
    /// the last half minute at once. On a computer where that costs too much it
    /// waits until DEEP is chosen.
    /// </summary>
    public sealed class DeepCwReader
    {
        private const double QueueSeconds    = 10.0;
        private const double ReadingMs       = 3 * 60_000;  // a window counts as open this long after a poll
        private const double TooMuch         = 0.5;         // of one core
        private const double ResetAfterHours = 24.0;        // well before the decoder's counters could fill

        private readonly ICwAudioSource _source;
        private readonly Func<double, IDeepCwDecoder> _open;
        private readonly Func<double> _clockMs;
        private readonly Action<Exception, string>? _log;
        private readonly Thread _thread;
        private readonly int _rate;

        private readonly object _lock = new();
        private readonly Queue<float[]> _queue = new();
        private long _queued;            // samples waiting
        private bool _stopping;
        private double _pitch;
        private bool _pitchChanged;
        private double _lastPoll, _lastDeepPoll = double.NegativeInfinity, _lastDrop = double.NegativeInfinity;

        private volatile string? _problem;
        private volatile bool _heavy, _settled;

        /// <summary>Settled text, on the decoder's own thread.</summary>
        public event Action<string>? TextDecoded;

        /// <summary>Why DEEP cannot be used, in words for the page, or null.</summary>
        public string? Problem => _problem;

        /// <summary>
        /// True when this computer is too slow to run it unless it is chosen.
        /// </summary>
        public bool OnlyWhenChosen => _heavy;

        /// <summary>It has run long enough for <see cref="OnlyWhenChosen"/> to be known.</summary>
        public bool Settled => _settled;

        /// <summary>False when it has recently had to skip audio.</summary>
        public bool KeepingUp { get { lock (_lock) return _clockMs() - _lastDrop > 30_000; } }

        /// <summary>Where the model is put by the build: deepcw/ beside the program.</summary>
        public static string DefaultModelPath => Path.Combine(AppContext.BaseDirectory, "deepcw", "model.onnx");

        /// <param name="log">Told of the exception behind any <see cref="Problem"/>.</param>
        public DeepCwReader(ICwAudioSource source, double pitchHz, Action<Exception, string>? log = null)
            : this(source, pitchHz, pitch => Open(source.SampleRate, pitch),
                   () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency, log) { }

        internal DeepCwReader(ICwAudioSource source, double pitchHz, Func<double, IDeepCwDecoder> open,
                              Func<double> clockMs, Action<Exception, string>? log = null)
        {
            _source  = source;
            _rate    = source.SampleRate;
            _pitch   = pitchHz;
            _open    = open;
            _clockMs = clockMs;
            _log     = log;
            _lastPoll = clockMs();
            _thread = new Thread(Run)
            {
                IsBackground = true,
                Name = "CW DEEP decoder",
                Priority = ThreadPriority.BelowNormal,
            };
        }

        /// <summary>Begin. Subscribe to <see cref="TextDecoded"/> first.</summary>
        public void Start()
        {
            _source.FrameAvailable += OnFrame;
            _thread.Start();
        }

        /// <summary>A page has asked for text; <paramref name="deep"/> if for this decoder's.</summary>
        public void NotePoll(bool deep)
        {
            lock (_lock)
            {
                _lastPoll = _clockMs();
                if (deep) _lastDeepPoll = _lastPoll;
                // Back to FAST is as clear as never having chosen DEEP.
                else if (_lastPoll - _lastDeepPoll > 5_000) _lastDeepPoll = double.NegativeInfinity;
            }
        }

        public void SetPitch(double pitchHz)
        {
            lock (_lock)
            {
                if (pitchHz == _pitch) return;
                _pitch = pitchHz;
                _pitchChanged = true;
            }
        }

        /// <summary>
        /// Decode what is waiting, raise the last letters and stop. It waits for
        /// the decoder's thread, which raises <see cref="TextDecoded"/>, so never
        /// call it holding a lock that handler takes.
        /// </summary>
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
            IDeepCwDecoder? decoder = null;
            try
            {
                double pitch;
                lock (_lock) { pitch = _pitch; _pitchChanged = false; }
                decoder = _open(pitch);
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

        private void Decode(IDeepCwDecoder decoder)
        {
            var guard = new DeepCwGuard();
            bool resting = false, newStretch = true;
            double load = 0, busyMs = 0, second = 0, hours = 0;
            int looks = 0;

            while (true)
            {
                float[]? samples = null;
                double? newPitch = null;
                bool wanted;
                lock (_lock)
                {
                    while (_queue.Count == 0 && !_stopping) Monitor.Wait(_lock);
                    if (_queue.Count > 0)
                    {
                        samples = _queue.Dequeue();
                        _queued -= samples.Length;
                    }
                    if (_pitchChanged) { newPitch = _pitch; _pitchChanged = false; }
                    double now = _clockMs();
                    wanted = now - _lastDeepPoll < ReadingMs || (!_heavy && now - _lastPoll < ReadingMs);
                }

                if (newPitch is double hz) { Show(decoder.Flush(hz)); StartStretch(); }
                if (samples == null)
                {
                    if (!resting) Show(decoder.Flush(null));
                    return;
                }
                if (!wanted)
                {
                    if (!resting) { Show(decoder.Flush(null)); StartStretch(); }
                    resting = true;
                    continue;
                }
                resting = false;

                double before = _clockMs();
                var letters = decoder.Process(samples);
                busyMs += _clockMs() - before;
                Show(letters);

                // How much of one core it takes. The first few looks are left
                // out: starting up is slower than running.
                second += (double)samples.Length / _rate;
                if (second >= 1.0)
                {
                    hours += second / 3600.0;
                    if (++looks > 5)
                    {
                        load += 0.2 * (busyMs / (second * 1000.0) - load);
                        if (looks > 15 && load > TooMuch) _heavy = true;
                        if (looks > 15) _settled = true;
                    }
                    busyMs = second = 0;
                }
                if (hours > ResetAfterHours) { Show(decoder.Flush(null)); StartStretch(); hours = 0; }
            }

            void StartStretch() { guard.Reset(); newStretch = true; }

            void Show(IReadOnlyList<DeepCwCharacter> letters)
            {
                var text = new StringBuilder();
                foreach (var c in guard.Push(letters))
                {
                    if (c.SpaceBefore || newStretch) text.Append(' ');
                    newStretch = false;
                    text.Append(c.Character);
                }
                if (text.Length > 0) TextDecoded?.Invoke(text.ToString());
            }
        }

        private static IDeepCwDecoder Open(int rate, double pitch)
            => new DeepCwDecoder(CheckedModelPath(), rate, pitch);

        /// <summary>The model's path, or a <see cref="DeepCwUnavailableException"/> saying what is missing.</summary>
        internal static string CheckedModelPath()
        {
            string model = DefaultModelPath;
            if (!File.Exists(model) || !File.Exists(model + ".json"))
                throw new DeepCwUnavailableException("DEEP is not available: its model file is missing. Installing the program again should put it back.");

            // ONNX Runtime needs Microsoft's Visual C++ files, which a PC may not
            // have. Try our own copy by its full path first: left to itself
            // Windows would go on to an older one in its own folder.
            if (OperatingSystem.IsWindows())
            {
                string arch = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
                foreach (string folder in new[] { "", Path.Combine("runtimes", "win-" + arch, "native") })
                {
                    string dll = Path.Combine(AppContext.BaseDirectory, folder, "onnxruntime.dll");
                    if (!File.Exists(dll)) continue;
                    if (NativeLibrary.TryLoad(dll, out _)) break;
                    throw new DeepCwUnavailableException("DEEP needs the Microsoft Visual C++ Redistributable (2015-2022, "
                        + arch + "), which is not on this PC. Install it from Microsoft, then start this program again.");
                }
            }
            return model;
        }
    }

    internal sealed class DeepCwUnavailableException(string message) : Exception(message);

    /// <summary>The part of the decoder the reader uses, so tests can stand in for it.</summary>
    internal interface IDeepCwDecoder : IDisposable
    {
        IReadOnlyList<DeepCwCharacter> Process(ReadOnlySpan<float> samples);
        IReadOnlyList<DeepCwCharacter> Flush(double? newPitchHz);
    }
}
