using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using Yaesu_Web_Control.Services.Hrd;
using Yaesu_Web_Control.Services.Wsjtx;

namespace Yaesu_Web_Control.Services.AcLog
{
    /// <summary>What the N3FJP link needs from the radio.</summary>
    public interface IAcLogRadio
    {
        /// <summary>VFO A in Hz, 0 while unknown.</summary>
        long FrequencyA { get; }
        /// <summary>VFO A's mode as YWC names it (USB, CW-U, DATA-U ...), or "".</summary>
        string ModeA { get; }
        /// <summary>False when the radio can't tune there (nothing is sent).</summary>
        Task<bool> SetFrequencyAsync(long hz, CancellationToken ct);
    }

    /// <summary>
    /// Feeds the radio's frequency and mode to N3FJP's Amateur Contact Log
    /// (and N3FJP's contest loggers, which share the API) while Yaesu Web
    /// Control holds the COM port. N3FJP's own rig interface talks only to a
    /// COM port, so YWC instead connects to N3FJP's TCP API (Settings >
    /// Application Program Interface > TCP API Enabled, port 1100) and sends
    /// SENDRIGPOLL, which N3FJP treats as its own rig poll. A DX spot clicked
    /// in N3FJP comes back as CHANGEFREQ and tunes the radio.
    ///
    /// N3FJP is the server; YWC connects to it and tries again every few
    /// seconds while it isn't running.
    ///
    /// A QSO WSJT-X logs is passed on too (ADDADIFRECORD), when "Send WSJT-X
    /// QSOs" is ticked: YWC holds WSJT-X's UDP port, so N3FJP's own WSJT-X
    /// listener can't hear it (Rick W2JAZ, 2026-12-08). Logged while N3FJP
    /// is closed, a QSO waits (up to 50) and goes when it connects.
    ///
    /// The radio's frequency and mode go to N3FJP as SENDRIGPOLL and, unless
    /// N3FJP says it has its own rig interface, also as CHANGEBM (band and
    /// mode) and an UPDATE of the frequency box, as SENDRIGPOLL alone fills
    /// nothing then (Rick W2JAZ, 2026-12-11). Never ENTER, which would log.
    ///
    /// Frequency only from N3FJP: no mode
    /// setting, no transmit, nothing else. Off by default. Settings are read
    /// every two seconds, so turning it on takes effect without a restart.
    /// </summary>
    public sealed class AcLogClient : BackgroundService
    {
        public const int DefaultPort = 1100;
        public const string DefaultHost = "127.0.0.1";
        private const int TunesLogged = 200;
        private const int OthersLogged = 50;
        private static readonly TimeSpan SettingsPoll = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(250);
        // Sent again now and then, in case N3FJP missed one or was restarted.
        private static readonly TimeSpan Refresh = TimeSpan.FromSeconds(10);
        // A CHANGEFREQ this close to one YWC sent this recently is N3FJP
        // repeating YWC's own poll, not a click, and is ignored, so it can't
        // pull the VFO back while it's being turned.
        private static readonly TimeSpan EchoWindow = TimeSpan.FromSeconds(3);
        private const long EchoToleranceHz = 10;
        private const int QsosWaiting = 50;

        private readonly IAcLogRadio _radio;
        private readonly ISettingsService _settings;
        private readonly ILogger<AcLogClient> _logger;
        private readonly CatClientPresence? _presence;
        private readonly ConcurrentQueue<string> _qsos = new();

        private volatile string? _connectedTo;
        private string? _lastFailure;

        public AcLogClient(CatMultiplexerService mux, RadioStateService state, FrequencyRejectionNotifier rejection,
            ISettingsService settings, ILogger<AcLogClient> logger, CatClientPresence? presence = null,
            WsjtxLoggedQsoFeed? loggedQsos = null)
            : this(new YwcAcLogRadio(state, new YwcHrdRadio(mux, state, rejection, "ACL", "N3FJP")), settings, logger, presence, loggedQsos) { }

        internal AcLogClient(IAcLogRadio radio, ISettingsService settings, ILogger<AcLogClient> logger, CatClientPresence? presence,
            WsjtxLoggedQsoFeed? loggedQsos = null)
        {
            _radio = radio;
            _settings = settings;
            _logger = logger;
            _presence = presence;
            if (loggedQsos is not null) loggedQsos.Logged += OnWsjtxQso;
        }

        // On WSJT-X's UDP thread: queue it for the session loop to send.
        private void OnWsjtxQso(string adif)
        {
            try
            {
                var s = _settings.GetCachedSettings();
                if (!s.AcLogEnabled || !s.AcLogSendWsjtxQsos) return;
            }
            catch { return; }
            var call = AcLogProtocol.AdifCall(adif);
            if (_qsos.Count >= QsosWaiting)
            {
                _logger.LogWarning("N3FJP link: {Waiting} WSJT-X QSOs already waiting for N3FJP; {Call} not passed on. Log it in N3FJP by hand.", QsosWaiting, call);
                return;
            }
            _qsos.Enqueue(adif);
            if (_connectedTo is null)
                _logger.LogInformation("N3FJP link: WSJT-X logged {Call}; it goes to N3FJP when YWC connects", call);
        }

        // A clicked spot's call, waiting for the session loop. Only the latest
        // counts: two quick clicks put the second call in N3FJP.
        private sealed record SpotCall(string Call, DateTime At);
        private SpotCall? _spotCall;
        // The click tunes the radio too; wait for that to reach N3FJP first,
        // so its band and frequency boxes are right before the lookup.
        internal static readonly TimeSpan SpotCallDelay = TimeSpan.FromMilliseconds(400);
        private static readonly TimeSpan SpotCallStale = TimeSpan.FromSeconds(5);

        /// <summary>Is sending clicked spot calls to N3FJP switched on?</summary>
        public bool SpotCallsWanted
        {
            get
            {
                try
                {
                    var s = _settings.GetCachedSettings();
                    return s.AcLogEnabled && s.AcLogSendSpotCalls;
                }
                catch { return false; }
            }
        }

        /// <summary>
        /// Puts a clicked spot's call (already cleaned) in N3FJP's Call box.
        /// Null when it's switched off, else whether N3FJP is connected now.
        /// </summary>
        public bool? SendSpotCall(string call)
        {
            if (!SpotCallsWanted) return null;
            Volatile.Write(ref _spotCall, new SpotCall(call, DateTime.UtcNow));
            return _connectedTo is not null;
        }

        /// <summary>For the Settings page: connected to "127.0.0.1:1100", or null and why not.</summary>
        public (string? ConnectedTo, string? LastFailure) Status => (_connectedTo, _lastFailure);

        public static int ClampPort(int port) => port is >= 1 and <= 65535 ? port : DefaultPort;
        public static string CleanHost(string? host) => string.IsNullOrWhiteSpace(host) ? DefaultHost : host.Trim();

        private (string Host, int Port)? Wanted()
        {
            try
            {
                var s = _settings.GetCachedSettings();
                return s.AcLogEnabled ? (CleanHost(s.AcLogHost), ClampPort(s.AcLogPort)) : null;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "N3FJP link: settings not readable yet");
                return null;
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    if (Wanted() is not { } target)
                    {
                        _lastFailure = null;
                        await Task.Delay(SettingsPoll, stoppingToken);
                        continue;
                    }

                    var client = new TcpClient();
                    try
                    {
                        using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        connectCts.CancelAfter(ConnectTimeout);
                        await client.ConnectAsync(target.Host, target.Port, connectCts.Token);
                    }
                    catch (Exception ex) when (ex is SocketException or OperationCanceledException && !stoppingToken.IsCancellationRequested)
                    {
                        client.Dispose();
                        var why = ex is OperationCanceledException ? "no answer" : ((SocketException)ex).SocketErrorCode == SocketError.ConnectionRefused ? "N3FJP not running, or its TCP API is off" : ex.Message;
                        // Once per reason, not every five seconds while N3FJP is closed.
                        if (why != _lastFailure)
                            _logger.LogInformation("N3FJP link: can't connect to {Host}:{Port} ({Why}). Trying again every few seconds.", target.Host, target.Port, why);
                        _lastFailure = why;
                        await Task.Delay(RetryDelay, stoppingToken);
                        continue;
                    }

                    _lastFailure = null;
                    await RunSessionAsync(client, target, stoppingToken);
                    if (!stoppingToken.IsCancellationRequested) await Task.Delay(SettingsPoll, stoppingToken);
                }
            }
            catch (OperationCanceledException) { }
        }

        private async Task RunSessionAsync(TcpClient client, (string Host, int Port) target, CancellationToken stoppingToken)
        {
            var who = $"{target.Host}:{target.Port}";
            _connectedTo = who;
            _presence?.AcLogConnected();
            _logger.LogInformation("N3FJP link: connected to {Who}", who);
            int polls = 0, tunes = 0, qsos = 0, calls = 0;
            var recent = new List<(long Hz, DateTime At)>();
            // N3FJP's RIGRESPONSE: null until it answers, "None" with no rig interface.
            var rig = new RigState();
            var sendLock = new SemaphoreSlim(1, 1);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            try
            {
                using (client)
                {
                    client.NoDelay = true;
                    var stream = client.GetStream();

                    async Task Send(string text)
                    {
                        var bytes = Encoding.ASCII.GetBytes(text);
                        await sendLock.WaitAsync(cts.Token);
                        try { await stream.WriteAsync(bytes, cts.Token); }
                        finally { sendLock.Release(); }
                    }

                    var reading = ReadLoopAsync(stream, who, recent, rig, () => tunes++, cts.Token);
                    await Send(AcLogProtocol.RigEnabled);

                    (long Hz, string Mode) last = (0, "");
                    var lastAt = DateTime.MinValue;
                    while (!cts.IsCancellationRequested && !reading.IsCompleted)
                    {
                        if (Wanted() != target) break;
                        while (_qsos.TryPeek(out var adif))
                        {
                            var add = AcLogProtocol.AddAdifRecord(adif);
                            if (add is not null)
                            {
                                await Send(add);
                                qsos++;
                                _logger.LogInformation("N3FJP link: sent the WSJT-X QSO with {Call} to N3FJP", AcLogProtocol.AdifCall(adif));
                            }
                            else
                                _logger.LogWarning("N3FJP link: WSJT-X sent a QSO with no ADIF record; not passed on");
                            _qsos.TryDequeue(out _);
                        }
                        long hz = _radio.FrequencyA;
                        string mode = _radio.ModeA ?? "";
                        var now = DateTime.UtcNow;
                        if (hz > 0 && ((hz, mode) != last || now - lastAt >= Refresh))
                        {
                            bool changed = (hz, mode) != last;
                            await Send(AcLogProtocol.SendRigPoll(hz, mode));
                            // No rig interface in N3FJP (or no answer yet): fill its boxes directly.
                            if (changed && AcLogProtocol.IsNoRig(rig.Name))
                            {
                                var bm = AcLogProtocol.ChangeBandMode(hz, mode);
                                if (bm is not null) await Send(bm);
                                await Send(AcLogProtocol.UpdateFrequency(hz));
                            }
                            polls++;
                            lock (recent)
                            {
                                recent.Add((hz, now));
                                recent.RemoveAll(r => now - r.At > EchoWindow);
                            }
                            last = (hz, mode);
                            lastAt = now;
                        }
                        if (Volatile.Read(ref _spotCall) is { } spot && now - spot.At >= SpotCallDelay
                            && ReferenceEquals(Interlocked.CompareExchange(ref _spotCall, null, spot), spot))
                        {
                            // One clicked while N3FJP was closed is dropped, not sent minutes later.
                            if (now - spot.At <= SpotCallStale)
                            {
                                await Send(AcLogProtocol.UpdateCall(spot.Call));
                                await Send(AcLogProtocol.CallTab);
                                calls++;
                                _logger.LogInformation("N3FJP link: put the spot's call {Call} in N3FJP's Call box", spot.Call);
                                await Task.Delay(10, cts.Token);
                            }
                        }
                        await Task.WhenAny(reading, Task.Delay(Tick, cts.Token));
                    }

                    cts.Cancel();
                    try { await reading; } catch { }
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (SocketException) { }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "N3FJP link: error with {Who}", who);
            }
            finally
            {
                _connectedTo = null;
                _presence?.AcLogDisconnected();
                _logger.LogInformation("N3FJP link: disconnected from {Who} ({Polls} updates sent, {Tunes} tunes from N3FJP, {Qsos} WSJT-X QSOs passed on, {Calls} spot calls)", who, polls, tunes, qsos, calls);
            }
        }

        private sealed class RigState { public volatile string? Name; }

        private async Task ReadLoopAsync(NetworkStream stream, string who, List<(long Hz, DateTime At)> recent, RigState rig, Action countTune, CancellationToken token)
        {
            var reader = new AcLogMessageReader();
            var buffer = new byte[4096];
            var othersSeen = new HashSet<string>(StringComparer.Ordinal);
            int tunesLogged = 0;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    int n = await stream.ReadAsync(buffer, token);
                    if (n == 0) return;
                    reader.Append(Encoding.ASCII.GetString(buffer, 0, n));
                    while (reader.TryTake(out var message))
                    {
                        if (AcLogProtocol.TryParseChangeFreq(message, out var hz))
                        {
                            if (IsEcho(recent, hz) || Math.Abs(hz - _radio.FrequencyA) <= EchoToleranceHz) continue;
                            countTune();
                            if (++tunesLogged <= TunesLogged)
                                _logger.LogInformation("N3FJP link: {Who} asked for {Mhz} MHz", who, AcLogProtocol.FormatMhz(hz));
                            await _radio.SetFrequencyAsync(hz, token);
                            continue;
                        }
                        if (AcLogProtocol.TryParseRigResponse(message, out var rigName))
                        {
                            if (rig.Name != rigName)
                                _logger.LogInformation("N3FJP link: {Who} rig interface is {Rig}{Note}", who, rigName.Length == 0 ? "(blank)" : rigName,
                                    AcLogProtocol.IsNoRig(rigName) ? "; YWC fills its band, mode and frequency boxes" : "; YWC sends rig polls only");
                            rig.Name = rigName;
                            continue;
                        }
                        // Anything else, once per kind, so a tester's log shows what N3FJP sends.
                        var id = AcLogProtocol.MessageId(message);
                        if (othersSeen.Count < OthersLogged && othersSeen.Add(id))
                            _logger.LogInformation("N3FJP link: {Who} sent {Message}", who, message.Length > 300 ? message[..300] : message);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }

        private static bool IsEcho(List<(long Hz, DateTime At)> recent, long hz)
        {
            var now = DateTime.UtcNow;
            lock (recent)
                return recent.Any(r => now - r.At <= EchoWindow && Math.Abs(r.Hz - hz) <= EchoToleranceHz);
        }
    }

    /// <summary>The N3FJP link's view of the radio: YWC's polled state, and tuning through the CAT link.</summary>
    internal sealed class YwcAcLogRadio : IAcLogRadio
    {
        private readonly RadioStateService _state;
        private readonly IHrdRadio _tuner;

        public YwcAcLogRadio(RadioStateService state, IHrdRadio tuner)
        {
            _state = state;
            _tuner = tuner;
        }

        public long FrequencyA => _state.FrequencyA;
        public string ModeA => _state.ModeA ?? "";
        public Task<bool> SetFrequencyAsync(long hz, CancellationToken ct) => _tuner.SetFrequencyAsync(hz, false, ct);
    }
}
