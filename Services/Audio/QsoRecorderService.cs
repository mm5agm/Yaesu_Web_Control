using RadioWebControl.Core.Services.Recording;

namespace Yaesu_Web_Control.Services.Audio
{
    /// <summary>
    /// The QSO recorder: the radio's USB RX audio (the same audio WSJT-X and
    /// the Audio Waterfall use) to .wav files, named from the time, frequency
    /// and mode. Holds the bridge's RX-only capture only while recording, and
    /// lets it go when the recording stops, by hand or by itself.
    ///
    /// Receive only. Nothing here can key the radio.
    /// </summary>
    public sealed class QsoRecorderService : IDisposable
    {
        private readonly RadioAudioBridgeService _bridge;
        private readonly RadioStateService _state;
        private readonly ILogger<QsoRecorderService> _logger;
        private readonly object _gate = new();
        private bool _holding;

        public RecordingLibrary Library { get; }
        public QsoRecorder Recorder { get; }

        public QsoRecorderService(RadioAudioBridgeService bridge, RadioStateService state, ILogger<QsoRecorderService> logger)
            : this(bridge, state, logger, DefaultFolder) { }

        public QsoRecorderService(RadioAudioBridgeService bridge, RadioStateService state, ILogger<QsoRecorderService> logger, string folder)
        {
            _bridge = bridge;
            _state = state;
            _logger = logger;
            Library = new RecordingLibrary(folder, AudioConstants.SampleRate);
            Recorder = new QsoRecorder(Library, AudioConstants.SampleRate);
            Recorder.StoppedByItself += reason =>
            {
                _logger.LogInformation("QSO recording stopped by itself ({Reason})", reason);
                LetGo();
            };
        }

        /// <summary>Music\Yaesu Web Control Recordings, easy to find in Explorer.</summary>
        public static string DefaultFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Yaesu Web Control Recordings");

        /// <summary>Starts recording. Returns the file name, or an error in words.</summary>
        public async Task<(string? Name, string? Error)> StartAsync(string? call)
        {
            if (Recorder.IsRecording)
                return (Recorder.Status().Name, null);

            var error = await _bridge.AcquireCaptureAsync();
            if (error != null)
                return (null, error);

            try
            {
                string name;
                lock (_gate)
                {
                    name = Recorder.Start(_state.FrequencyA, _state.ModeA, call);
                    if (!_holding)
                    {
                        _bridge.RxFrameCaptured += OnFrame;
                        _holding = true;
                    }
                    else
                    {
                        _bridge.ReleaseCapture();   // already held: keep one hold only
                    }
                }
                _logger.LogInformation("QSO recording started: {Name}", name);
                return (name, null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _bridge.ReleaseCapture();
                _logger.LogWarning(ex, "QSO recording could not start");
                return (null, "Could not write to " + Library.Folder + ": " + ex.Message);
            }
        }

        public RecordingFile? Stop()
        {
            var file = Recorder.Stop();
            LetGo();
            if (file != null)
                _logger.LogInformation("QSO recording saved: {Name} ({Seconds} s)", file.Name, file.Seconds);
            return file;
        }

        private void LetGo()
        {
            lock (_gate)
            {
                if (!_holding)
                    return;
                _bridge.RxFrameCaptured -= OnFrame;
                _holding = false;
            }
            _bridge.ReleaseCapture();
        }

        // PortAudio callback thread: Push only copies and queues.
        private void OnFrame(ReadOnlyMemory<float> frame) => Recorder.Push(frame.Span);

        public void Dispose() => Stop();
    }
}
