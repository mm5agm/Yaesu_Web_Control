using System.Threading.Channels;

namespace RadioWebControl.Core.Services.Recording;

/// <summary>What the recorder is doing, for the page.</summary>
/// <param name="LevelDb">The loudest sample since the last status, in dBFS (-90 when silent).</param>
/// <param name="Error">Why the last recording stopped early, or why it couldn't start; "" if all is well.</param>
public sealed record RecorderStatus(bool Recording, string Name, DateTime? StartedUtc, double Seconds, double LevelDb, string Error);

/// <summary>
/// Records received audio to .wav files in a <see cref="RecordingLibrary"/>.
/// The app feeds it the radio's RX audio with <see cref="Push"/> (from the
/// audio callback thread, so Push only copies and queues); a background task
/// does the disk writes. Stops by itself at <see cref="MaxLength"/>, so a
/// recording left running can't fill the disk, and keeps the folder under
/// <see cref="MaxFolderBytes"/> by deleting the oldest recordings first.
/// Receive only: nothing here can key the radio.
/// </summary>
public sealed class QsoRecorder : IDisposable
{
    public const double SilentDb = -90;
    public static readonly TimeSpan DefaultMaxLength = TimeSpan.FromHours(2);
    public const long DefaultMaxFolderBytes = 5L * 1024 * 1024 * 1024;   // 5 GB, about 15 hours

    private readonly RecordingLibrary _library;
    private readonly int _sampleRate;
    private readonly Func<DateTime> _utcNow;
    private readonly object _gate = new();

    private Channel<float[]>? _queue;
    private Task? _writer;
    private string _path = "";
    private DateTime _startedUtc;
    private long _pushed;
    private float _peak;
    private string _error = "";

    public TimeSpan MaxLength { get; }
    public long MaxFolderBytes { get; }

    /// <summary>Raised (on a pool thread) when a recording stops by itself: too long, or the disk failed.</summary>
    public event Action<string>? StoppedByItself;

    public QsoRecorder(RecordingLibrary library, int sampleRate, TimeSpan? maxLength = null,
        long maxFolderBytes = DefaultMaxFolderBytes, Func<DateTime>? utcNow = null)
    {
        _library = library;
        _sampleRate = sampleRate;
        MaxLength = maxLength ?? DefaultMaxLength;
        MaxFolderBytes = maxFolderBytes;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public bool IsRecording
    {
        get { lock (_gate) return _queue is not null; }
    }

    public RecorderStatus Status()
    {
        lock (_gate)
        {
            var peak = _peak;
            _peak = 0;
            var db = peak <= 0 ? SilentDb : Math.Max(SilentDb, Math.Round(20 * Math.Log10(peak), 1));
            return _queue is null
                ? new(false, "", null, 0, SilentDb, _error)
                : new(true, Path.GetFileName(_path), _startedUtc, Math.Round((double)_pushed / _sampleRate, 1), db, _error);
        }
    }

    /// <summary>
    /// Starts a new file named from the time, frequency, mode and call. Returns
    /// its name; if a recording is already running, returns that one's name.
    /// Throws IOException if the folder can't be written.
    /// </summary>
    public string Start(long frequencyHz, string? mode, string? call = null)
    {
        lock (_gate)
        {
            if (_queue is not null) return Path.GetFileName(_path);
            _error = "";
            var started = _utcNow();
            // Make room for one recording of the longest length first.
            var room = (long)(MaxLength.TotalSeconds * _sampleRate * 2);
            _library.Prune(Math.Max(0, MaxFolderBytes - room));
            var path = _library.NewPath(started, frequencyHz, mode, call);
            var wav = new WavFileWriter(path, _sampleRate);
            var queue = Channel.CreateUnbounded<float[]>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
            _queue = queue;
            _path = path;
            _startedUtc = started;
            _pushed = 0;
            _peak = 0;
            _writer = Task.Run(() => WriteAsync(queue, wav));
            return Path.GetFileName(path);
        }
    }

    private async Task WriteAsync(Channel<float[]> queue, WavFileWriter wav)
    {
        try
        {
            await foreach (var block in queue.Reader.ReadAllAsync().ConfigureAwait(false))
                wav.Write(block);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            lock (_gate) _error = "The recording stopped: " + ex.Message;
            _ = Task.Run(() => { Stop(); StoppedByItself?.Invoke("disk"); });
            // Drain so Push never blocks on a dead writer.
            while (queue.Reader.TryRead(out _)) { }
        }
        finally
        {
            try { wav.Dispose(); } catch (IOException) { }
        }
    }

    /// <summary>Received audio, -1 to +1. Does nothing when not recording.</summary>
    public void Push(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty) return;
        var tooLong = false;
        lock (_gate)
        {
            if (_queue is null) return;
            var room = (long)(MaxLength.TotalSeconds * _sampleRate) - _pushed;
            if (room <= 0) return;
            if (samples.Length > room) samples = samples[..(int)room];
            var copy = samples.ToArray();
            if (!_queue.Writer.TryWrite(copy)) return;
            _pushed += copy.Length;
            foreach (var v in copy)
            {
                var a = Math.Abs(v);
                if (a > _peak) _peak = a;
            }
            tooLong = _pushed >= (long)(MaxLength.TotalSeconds * _sampleRate);
        }
        if (tooLong)
            _ = Task.Run(() =>
            {
                if (Stop() is not null) StoppedByItself?.Invoke("max-length");
            });
    }

    /// <summary>Stops and closes the file. Returns it, or null if nothing was recording.</summary>
    public RecordingFile? Stop()
    {
        Channel<float[]>? queue;
        Task? writer;
        string path;
        DateTime started;
        lock (_gate)
        {
            if (_queue is null) return null;
            queue = _queue;
            writer = _writer;
            path = _path;
            started = _startedUtc;
            _queue = null;
            _writer = null;
        }
        queue.Writer.TryComplete();
        try { writer?.Wait(TimeSpan.FromSeconds(10)); } catch (AggregateException) { }
        var bytes = File.Exists(path) ? new FileInfo(path).Length : 0;
        return new RecordingFile(Path.GetFileName(path), bytes,
            Math.Round(WavFileWriter.DurationOf(bytes, _sampleRate).TotalSeconds, 1), started);
    }

    /// <summary>The file being written now, so it is never deleted from under the writer.</summary>
    public string? CurrentPath
    {
        get { lock (_gate) return _queue is null ? null : _path; }
    }

    public void Dispose() => Stop();
}
