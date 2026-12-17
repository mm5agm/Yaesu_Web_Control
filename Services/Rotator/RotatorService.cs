namespace RadioWebControl.Core.Services.Rotator;

/// <summary>An open line to a rotator controller: a COM port in the apps, a fake in tests.</summary>
public interface IRotatorPort : IDisposable
{
    void Write(string text);

    /// <summary>The next line (up to CR or LF) without its ending, or null if none came in time.</summary>
    string? ReadLine(int timeoutMs);
}

/// <summary>Opens a port, or throws if it can't.</summary>
public delegate IRotatorPort RotatorPortOpener(string port, int baud);

/// <summary>What the Rotator page shows.</summary>
public sealed record RotatorStatus(
    string Port,
    int Baud,
    bool Connected,
    int? Heading,
    int? Target,
    string? Error,
    bool TurnOnCall = false);

/// <summary>
/// Talks GS-232 to the rotator controller. Once a second it asks for the
/// heading ("C"), which never moves anything. It turns the rotator only when
/// <see cref="Turn"/> is called (the operator pressed Turn) and stops it on
/// <see cref="Stop"/>. When there is no port set it holds nothing open.
///
/// It holds the port only while something uses it: a page watching the
/// heading, a Turn, a Stop or a new setup. <see cref="IdleMs"/> after the
/// last of those (<see cref="ReleaseMs"/> after a watching page says it has
/// closed) it lets the port go, so another rotator program can have it, and
/// takes it back at the next use (Bruce VK2RT, 2026-12-16). Letting go sends
/// nothing to the controller.
///
/// A loop thread does the talking, so a slow or silent controller never
/// holds up a web request. Tests call <see cref="PollOnce"/> instead.
/// </summary>
public sealed class RotatorService : IDisposable
{
    public const int PollMs = 1000;
    public const int ReplyTimeoutMs = 600;
    public const int ReopenMs = 5000;
    /// <summary>
    /// How long the port is kept after the last use. Longer than a minute,
    /// because browsers slow a hidden page's timers to one a minute.
    /// </summary>
    public const int IdleMs = 75000;
    /// <summary>How long the port is kept once a watching page has closed, unless another page asks.</summary>
    public const int ReleaseMs = 5000;
    /// <summary>The heading is "there" when this close to the target.</summary>
    public const int ArrivedDegrees = 3;

    private readonly RotatorSettingsStore _store;
    private readonly RotatorPortOpener _open;
    private readonly Func<DateTime> _now;
    private readonly Action<string>? _log;
    private readonly object _lock = new();
    private readonly AutoResetEvent _wake = new(false);
    private Thread? _thread;
    private volatile bool _disposed;

    private IRotatorPort? _port;
    private string _openPort = "";
    private int _openBaud;
    private DateTime _nextOpen = DateTime.MinValue;
    private string? _pending;
    private int? _target;
    private int? _heading;
    private string? _error;
    private int _silentPolls;
    private DateTime _useUntil = DateTime.MinValue;

    /// <param name="log">
    /// Where a change of state goes in the app's log: an error, or the
    /// controller answering again. Once per change, not every poll, so a
    /// tester's log says why the rotator stopped (Rick W2JAZ, 2026-12-08).
    /// </param>
    public RotatorService(RotatorSettingsStore store, RotatorPortOpener open, Func<DateTime>? now = null, Action<string>? log = null)
    {
        _store = store;
        _open = open;
        _now = now ?? (() => DateTime.UtcNow);
        _log = log;
    }

    // What was last written to the log: an error, "ok" (answering) or null (nothing yet).
    private string? _logged;
    // The port just let go because nothing was using it, for the log.
    private string? _letGo;

    public RotatorSettings Settings => _store.Load();

    /// <summary>Starts the loop thread. The apps call this once; tests don't.</summary>
    public void Start()
    {
        lock (_lock)
        {
            if (_thread is not null || _disposed) return;
            _thread = new Thread(Loop) { IsBackground = true, Name = "Rotator" };
            _thread.Start();
        }
    }

    /// <summary>
    /// The status for a page that is showing the heading: it also keeps the
    /// port in use. <see cref="Status"/> alone never takes the port.
    /// </summary>
    public RotatorStatus Watch()
    {
        InUse();
        return Status;
    }

    /// <summary>
    /// A watching page has closed: let the port go in a few seconds, unless
    /// another page asks for the heading first.
    /// </summary>
    public void Release()
    {
        lock (_lock)
        {
            var soon = _now().AddMilliseconds(ReleaseMs);
            if (soon < _useUntil) _useUntil = soon;
        }
    }

    private void InUse()
    {
        bool wasIdle;
        lock (_lock)
        {
            var now = _now();
            wasIdle = now >= _useUntil;
            _useUntil = now.AddMilliseconds(IdleMs);
            if (wasIdle) _nextOpen = DateTime.MinValue;
        }
        if (wasIdle) _wake.Set();
    }

    public RotatorStatus Status
    {
        get
        {
            var s = _store.Load();
            lock (_lock)
                return new RotatorStatus(s.Port, s.Baud, _port is not null && _silentPolls == 0 && _heading is not null, _heading, _target, _error, s.TurnOnCall);
        }
    }

    /// <summary>
    /// Saves a new port and baud rate; the loop closes the old port and opens
    /// the new one. A null turnOnCall keeps the saved choice.
    /// </summary>
    public RotatorSettings Configure(string? port, int baud, bool? turnOnCall = null)
    {
        var s = _store.Save(port, baud, turnOnCall);
        lock (_lock)
        {
            _pending = null;
            _target = null;
            _heading = null;
            _error = null;
            _nextOpen = DateTime.MinValue;
        }
        InUse();
        _wake.Set();
        return s;
    }

    /// <summary>Turns the rotator to a bearing (wrapped into 0-359). Returns why not, or null.</summary>
    public string? Turn(int bearing)
    {
        if (!_store.Load().IsSetUp) return "Choose the rotator controller's COM port first.";
        var b = Gs232.Normalise(bearing);
        InUse();
        lock (_lock)
        {
            _pending = Gs232.Turn(b);
            _target = b;
        }
        _wake.Set();
        return null;
    }

    /// <summary>Stops the rotator. Returns why not, or null.</summary>
    public string? Stop()
    {
        if (!_store.Load().IsSetUp) return "No rotator controller is set up.";
        InUse();
        lock (_lock)
        {
            _pending = Gs232.Stop;
            _target = null;
        }
        _wake.Set();
        return null;
    }

    /// <summary>
    /// One round: open the port if needed, send a waiting Turn or Stop, then
    /// ask for the heading.
    /// </summary>
    public void PollOnce()
    {
        try { PollOnceCore(); }
        finally { LogChange(); }
    }

    private void LogChange()
    {
        if (_log is null) return;
        string? line = null;
        if (_letGo is { } port)
        {
            _letGo = null;
            _logged = null;
            line = $"Rotator: {port} let go, nothing is using the rotator";
        }
        else
        lock (_lock)
        {
            if (_error is { } e && e != _logged)
            {
                _logged = e;
                line = "Rotator: " + e;
            }
            else if (_error is null && _heading is int h && _logged != "ok")
            {
                _logged = "ok";
                line = $"Rotator: controller answering on {_openPort} at {_openBaud} baud, heading {h}°";
            }
        }
        if (line is not null)
        {
            try { _log(line); } catch { /* logging must never stop the rotator */ }
        }
    }

    private void PollOnceCore()
    {
        var s = _store.Load();
        IRotatorPort? port;
        string? command;
        lock (_lock)
        {
            if (_port is not null && (!s.IsSetUp || _openPort != s.Port || _openBaud != s.Baud))
                CloseLocked();
            if (!s.IsSetUp) { _pending = null; return; }
            if (_now() >= _useUntil)
            {
                // Nothing is using the rotator. A Turn that never got out
                // (the port was busy) is dropped, so it can't move the beam later.
                if (_port is not null) _letGo = _openPort;
                CloseLocked();
                _pending = null;
                _target = null;
                _heading = null;
                _error = null;
                _silentPolls = 0;
                return;
            }
            if (_port is null)
            {
                if (_now() < _nextOpen) return;
                try
                {
                    _port = _open(s.Port, s.Baud);
                    _openPort = s.Port;
                    _openBaud = s.Baud;
                    _error = null;
                    _silentPolls = 0;
                }
                catch (UnauthorizedAccessException)
                {
                    Fail($"{s.Port} is in use by another program (PSTRotator, HRD or a logger?). Close that, or choose another port.");
                    return;
                }
                catch (Exception ex)
                {
                    Fail($"{s.Port} could not be opened: {ex.Message}");
                    return;
                }
            }
            port = _port;
            command = _pending;
            _pending = null;
        }

        try
        {
            if (command is not null) port.Write(command);
            port.Write(Gs232.Query);
            int? heading = null;
            // A GS-232B may echo the command or answer the M with a blank
            // line first, so read a few lines for the heading.
            for (int i = 0; i < 4 && heading is null; i++)
            {
                var line = port.ReadLine(ReplyTimeoutMs);
                if (line is null) break;
                if (Gs232.TryParseHeading(line, out var h)) heading = h;
            }
            lock (_lock)
            {
                if (heading is int h2)
                {
                    _heading = h2;
                    _silentPolls = 0;
                    _error = null;
                    if (_target is int t && Distance(h2, t) <= ArrivedDegrees) _target = null;
                }
                else if (++_silentPolls >= 3)
                {
                    _heading = null;
                    _error = $"No answer from the rotator controller on {s.Port}. Check it is on, the cable, and the baud rate ({s.Baud}; GS-232 is usually 9600).";
                }
            }
        }
        catch (Exception ex)
        {
            lock (_lock) Fail($"Lost the rotator controller on {s.Port}: {ex.Message}");
        }
    }

    /// <summary>Degrees between two headings the short way round, 0-180.</summary>
    public static int Distance(int a, int b)
    {
        var d = Math.Abs(Gs232.Normalise(a) - Gs232.Normalise(b));
        return d > 180 ? 360 - d : d;
    }

    private void Fail(string error)
    {
        CloseLocked();
        _error = error;
        _heading = null;
        _nextOpen = _now().AddMilliseconds(ReopenMs);
    }

    private void CloseLocked()
    {
        try { _port?.Dispose(); } catch { /* already gone */ }
        _port = null;
        _openPort = "";
    }

    private void Loop()
    {
        while (!_disposed)
        {
            try { PollOnce(); } catch { /* PollOnce reports its own errors */ }
            _wake.WaitOne(PollMs);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _wake.Set();
        _thread?.Join(2000);
        lock (_lock) CloseLocked();
        _wake.Dispose();
    }
}
