using Yaesu_Web_Control.Services.VoiceKeyer;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// The PC voice keyer's sound on Windows (WinMM through NAudio). Messages
    /// are kept as 48 kHz, 16-bit mono .wav with the loudest peak at -3 dBFS,
    /// so every message drives the radio the same. Plays only to a named
    /// device; a device that has gone is an error, never the Windows default.
    /// </summary>
    public sealed class NAudioPcVoiceAudio : IPcVoiceAudio, IDisposable
    {
        public const int Rate = 48000;
        private const float TargetPeak = 0.708f;   // -3 dBFS
        private const float MaxGain = 10f;         // +20 dB: no more, or a quiet room becomes hiss

        private readonly object _lock = new();
        private readonly ILogger<NAudioPcVoiceAudio> _logger;
        private WaveInEvent? _in;
        private List<short>? _samples;
        private string? _path;
        private ManualResetEventSlim? _stopped;
        private double _level;
        private WaveOutEvent? _out;
        private WaveFileReader? _reader;

        public NAudioPcVoiceAudio(ILogger<NAudioPcVoiceAudio> logger) => _logger = logger;

        public string? Unavailable => null;

        public IReadOnlyList<string> InputDevices() => MicrophoneCapture.ListInputDevices().Select(d => d.Name).ToList();
        public IReadOnlyList<string> OutputDevices() => AudioOutput.ListOutputDevices().Select(d => d.Name).ToList();

        public double RecordLevel { get { lock (_lock) return _level; } }
        public bool Recording { get { lock (_lock) return _in is not null; } }

        public string? StartRecording(string? inputDevice, string path)
        {
            lock (_lock)
            {
                if (_in is not null) return "Already recording.";
                int index = MicrophoneCapture.FindDeviceIndex(inputDevice);
                if (!string.IsNullOrWhiteSpace(inputDevice) && index < 0)
                    return $"The microphone \"{inputDevice}\" isn't plugged in.";
                var wave = new WaveInEvent { DeviceNumber = index, WaveFormat = new WaveFormat(Rate, 16, 1), BufferMilliseconds = 50 };
                _samples = new List<short>(Rate * 10);
                _path = path;
                _level = 0;
                _stopped = new ManualResetEventSlim(false);
                wave.DataAvailable += (_, e) =>
                {
                    lock (_lock)
                    {
                        if (_samples is null) return;
                        int peak = 0;
                        for (int i = 0; i + 1 < e.BytesRecorded; i += 2)
                        {
                            short s = (short)(e.Buffer[i] | (e.Buffer[i + 1] << 8));
                            _samples.Add(s);
                            int a = s == short.MinValue ? short.MaxValue : Math.Abs(s);
                            if (a > peak) peak = a;
                        }
                        _level = peak / 32767.0;
                    }
                };
                var stopped = _stopped;
                wave.RecordingStopped += (_, _) => stopped.Set();
                try { wave.StartRecording(); }
                catch (Exception ex)
                {
                    wave.Dispose();
                    _samples = null;
                    _logger.LogWarning(ex, "PC voice keyer: couldn't open the microphone");
                    return "Couldn't open the microphone.";
                }
                _in = wave;
                return null;
            }
        }

        public RecordedSound? StopRecording()
        {
            WaveInEvent? wave;
            ManualResetEventSlim? stopped;
            lock (_lock) { wave = _in; stopped = _stopped; }
            if (wave is null) return null;
            try { wave.StopRecording(); } catch { }
            stopped?.Wait(1000);
            List<short>? samples;
            string? path;
            lock (_lock)
            {
                wave.Dispose();
                _in = null;
                samples = _samples;
                path = _path;
                _samples = null;
                _level = 0;
            }
            if (samples is null || path is null || samples.Count == 0) return null;
            var floats = samples.Select(s => s / 32768f).ToArray();
            return Save(floats, path);
        }

        public (RecordedSound? Sound, string? Error) Import(Stream wav, string path, double maxSeconds)
        {
            try
            {
                using var reader = new WaveFileReader(wav);
                if (reader.TotalTime.TotalSeconds > maxSeconds)
                    return (null, $"That recording is {reader.TotalTime.TotalSeconds:0} s long; the limit is {maxSeconds:0} s.");
                ISampleProvider src = reader.ToSampleProvider();
                if (src.WaveFormat.Channels == 2) src = new StereoToMonoSampleProvider(src);
                else if (src.WaveFormat.Channels != 1) return (null, "Only mono or stereo .wav files can be used.");
                if (src.WaveFormat.SampleRate != Rate) src = new WdlResamplingSampleProvider(src, Rate);
                var all = new List<float>();
                var buf = new float[Rate];
                int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0)
                {
                    all.AddRange(buf.Take(n));
                    if (all.Count > (maxSeconds + 1) * Rate) return (null, $"The limit is {maxSeconds:0} s.");
                }
                if (all.Count == 0) return (null, "That file has no sound in it.");
                return (Save(all.ToArray(), path), null);
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "PC voice keyer: import failed");
                return (null, "That isn't a .wav file YWC can read (PCM or float .wav only).");
            }
        }

        /// <summary>Levels the sound to -3 dBFS peak (at most +20 dB) and writes it.</summary>
        private static RecordedSound Save(float[] samples, string path)
        {
            float peak = 0;
            foreach (var s in samples) peak = Math.Max(peak, Math.Abs(s));
            double peakDb = peak > 0 ? 20 * Math.Log10(peak) : -120;
            float gain = peak > 0 ? Math.Min(TargetPeak / peak, MaxGain) : 1f;
            using (var writer = new WaveFileWriter(path, new WaveFormat(Rate, 16, 1)))
            {
                var bytes = new byte[samples.Length * 2];
                for (int i = 0; i < samples.Length; i++)
                {
                    short v = (short)Math.Clamp(samples[i] * gain * 32767f, short.MinValue, short.MaxValue);
                    bytes[2 * i] = (byte)v;
                    bytes[2 * i + 1] = (byte)(v >> 8);
                }
                writer.Write(bytes, 0, bytes.Length);
            }
            return new RecordedSound(samples.Length / (double)Rate, peakDb);
        }

        public string? Play(string path, string outputDevice, Action ended)
        {
            lock (_lock)
            {
                if (_out is not null) return "Already playing.";
                int index = AudioOutput.FindDeviceIndex(outputDevice);
                if (index < 0) return $"The sound device \"{outputDevice}\" isn't plugged in.";
                WaveFileReader? reader = null;
                WaveOutEvent? output = null;
                try
                {
                    reader = new WaveFileReader(path);
                    output = new WaveOutEvent { DeviceNumber = index, DesiredLatency = 120 };
                    output.Init(reader);
                    int once = 0;
                    var thisOut = output;
                    output.PlaybackStopped += (_, e) =>
                    {
                        if (e.Exception is not null) _logger.LogWarning(e.Exception, "PC voice keyer: playback stopped with an error");
                        // Disposed off this thread: a WaveOutEvent mustn't dispose itself inside its own event.
                        lock (_lock) { if (ReferenceEquals(_out, thisOut)) { var (o, r) = Detach(); Task.Run(() => { o?.Dispose(); r?.Dispose(); }); } }
                        if (Interlocked.Exchange(ref once, 1) == 0) ended();
                    };
                    _out = output;
                    _reader = reader;
                    output.Play();
                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "PC voice keyer: couldn't play {Path}", path);
                    _out = null;
                    _reader = null;
                    output?.Dispose();
                    reader?.Dispose();
                    return "Couldn't play the message on that sound device.";
                }
            }
        }

        public void StopPlaying()
        {
            WaveOutEvent? output;
            lock (_lock) output = _out;
            try { output?.Stop(); } catch { }
            (WaveOutEvent? o, WaveFileReader? r) gone = (null, null);
            lock (_lock) { if (ReferenceEquals(_out, output)) gone = Detach(); }
            try { gone.o?.Dispose(); } catch { }
            try { gone.r?.Dispose(); } catch { }
        }

        private (WaveOutEvent?, WaveFileReader?) Detach()
        {
            var pair = (_out, _reader);
            _out = null; _reader = null;
            return pair;
        }

        public void Dispose()
        {
            StopPlaying();
            lock (_lock) { _in?.Dispose(); _in = null; }
        }
    }
}
