using System.Net;
using System.Net.Sockets;

namespace Yaesu_Web_Control.Services.Hrd
{
    /// <summary>
    /// Stands in for Ham Radio Deluxe's Rig Control IP server, so HRD
    /// Logbook follows the radio's frequency and mode while Yaesu Web Control
    /// holds the COM port, and a spot clicked in Logbook tunes the radio.
    /// HRD Rig Control itself isn't needed (and can't share the COM port).
    /// In HRD Logbook: the Radio pane's connection to Rig Control, address
    /// localhost and the port set here (7809, Rig Control's own).
    ///
    /// Receive only: frequency and mode, read and set. No transmit, no
    /// buttons (<see cref="HrdCommandHandler"/>). Off by default.
    ///
    /// Settings are read every two seconds, so turning it on or changing the
    /// port takes effect without a restart.
    /// </summary>
    public sealed class HrdServer : BackgroundService
    {
        public const int DefaultPort = 7809;
        // How much goes in the log for each connection, so a tester's log
        // shows what HRD Logbook sent.
        private const int SetsLogged = 200;
        private const int UnknownLogged = 50;
        private static readonly TimeSpan SettingsPoll = TimeSpan.FromSeconds(2);

        private readonly IHrdRadio _radio;
        private readonly ISettingsService _settings;
        private readonly ILogger<HrdServer> _logger;
        private readonly CatClientPresence? _presence;

        private (int Port, bool Network)? _running;
        private TcpListener? _listener;
        private CancellationTokenSource? _listenerCts;
        private int _clientCount;

        public HrdServer(CatMultiplexerService mux, RadioStateService state, FrequencyRejectionNotifier rejection,
            ISettingsService settings, ILogger<HrdServer> logger, CatClientPresence? presence = null)
            : this(new YwcHrdRadio(mux, state, rejection), settings, logger, presence) { }

        internal HrdServer(IHrdRadio radio, ISettingsService settings, ILogger<HrdServer> logger, CatClientPresence? presence)
        {
            _radio = radio;
            _settings = settings;
            _logger = logger;
            _presence = presence;
        }

        /// <summary>For the Settings page: listening, on which port, and how many connections.</summary>
        public (bool Listening, int Port, int Clients) Status =>
            (_running is not null, _running?.Port ?? 0, Volatile.Read(ref _clientCount));

        public static int ClampPort(int port) => port is >= 1024 and <= 65535 ? port : DefaultPort;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    Reconcile(stoppingToken);
                    await Task.Delay(SettingsPoll, stoppingToken);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                StopListener();
            }
        }

        private void Reconcile(CancellationToken stoppingToken)
        {
            (int, bool)? wanted = null;
            try
            {
                var s = _settings.GetCachedSettings();
                if (s.HrdServerEnabled)
                    wanted = (ClampPort(s.HrdServerPort), s.HrdServerAllowNetwork);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "HRD server: settings not readable yet");
                return;
            }

            if (wanted == _running) return;
            StopListener();
            if (wanted is { } w) StartListener(w.Item1, w.Item2, stoppingToken);
        }

        private void StartListener(int port, bool network, CancellationToken stoppingToken)
        {
            var address = network ? IPAddress.Any : IPAddress.Loopback;
            try
            {
                var listener = new TcpListener(address, port);
                listener.Start();
                _listener = listener;
                _listenerCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                _running = (port, network);
                _logger.LogInformation("HRD Logbook server listening on {Address}:{Port}", address, port);
                _ = AcceptLoopAsync(listener, _listenerCts.Token);
            }
            catch (SocketException ex)
            {
                // Port in use (HRD Rig Control running?): try again on the next settings poll, quietly.
                if (_running is null && _listener is null && !_warnedPort)
                {
                    _warnedPort = true;
                    _logger.LogWarning("HRD Logbook server couldn't listen on port {Port}: {Message}. Close HRD Rig Control, or choose another port in Settings and the same one in HRD Logbook.", port, ex.Message);
                }
                _running = null;
                _listener = null;
            }
        }
        private bool _warnedPort;

        private void StopListener()
        {
            if (_running is null && _listener is null) return;
            try { _listenerCts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            _listenerCts?.Dispose();
            _listenerCts = null;
            _listener = null;
            if (_running is not null) _logger.LogInformation("HRD Logbook server stopped");
            _running = null;
            _warnedPort = false;
        }

        private async Task AcceptLoopAsync(TcpListener listener, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await listener.AcceptTcpClientAsync(token);
                    _ = Task.Run(() => HandleClientAsync(client, token), token);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            var who = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
            Interlocked.Increment(ref _clientCount);
            _presence?.HrdConnected();
            _logger.LogInformation("HRD Logbook client connected: {Who}", who);

            int commands = 0, sets = 0, unknown = 0;
            var unknownSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool? binary = null;
            var handler = new HrdCommandHandler(_radio)
            {
                OnSet = c =>
                {
                    if (++sets <= SetsLogged) _logger.LogInformation("HRD client {Who} sent {Command}", who, c);
                },
                // Each new command once, so the log shows what Logbook asks for.
                OnUnknown = c =>
                {
                    unknown++;
                    if (unknownSeen.Count < UnknownLogged && unknownSeen.Add(c))
                        _logger.LogWarning("HRD client {Who} sent a command YWC doesn't know: {Command}", who, c);
                },
                OnButtonRefused = c =>
                    _logger.LogWarning("HRD client {Who} asked to press a button ({Command}). YWC's HRD port never presses buttons or transmits, so it was refused.", who, c),
            };
            var reader = new HrdFrameReader();
            try
            {
                using (client)
                {
                    client.NoDelay = true;
                    var stream = client.GetStream();
                    var buffer = new byte[4096];
                    while (!token.IsCancellationRequested)
                    {
                        int n = await stream.ReadAsync(buffer, token);
                        if (n == 0) break;
                        reader.Append(buffer.AsSpan(0, n));
                        while (reader.TryTake(out var command, out var isBinary))
                        {
                            if (binary is null)
                            {
                                binary = isBinary;
                                _logger.LogInformation("HRD client {Who} uses the {Format} format", who, isBinary ? "HRD v5/v6" : "HRD v4 text");
                            }
                            commands++;
                            string answer;
                            try { answer = await handler.HandleAsync(command, token); }
                            catch (Exception ex) when (ex is not OperationCanceledException)
                            {
                                _logger.LogWarning(ex, "HRD client {Who}: {Command} failed", who, command);
                                answer = HrdCommandHandler.Error;
                            }
                            var bytes = isBinary ? HrdFraming.EncodeBinary(answer) : HrdFraming.EncodeText(answer);
                            await stream.WriteAsync(bytes, token);
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (SocketException) { }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "HRD client {Who} error", who);
            }
            finally
            {
                Interlocked.Decrement(ref _clientCount);
                _presence?.HrdDisconnected();
                _logger.LogInformation("HRD Logbook client disconnected: {Who} ({Commands} commands, {Sets} sets, {Unknown} not known)",
                    who, commands, sets, unknown);
            }
        }
    }

    /// <summary>
    /// The radio through YWC's CAT link, for the HRD server (and the N3FJP
    /// link, which tunes through it). The client id names the program in
    /// the CAT multiplexer; the program name goes in the "can't tune there"
    /// notice.
    /// </summary>
    internal sealed class YwcHrdRadio : IHrdRadio
    {
        private readonly string ClientId;
        private readonly string _programName;
        private readonly CatMultiplexerService _mux;
        private readonly RadioStateService _state;
        private readonly FrequencyRejectionNotifier _rejection;

        public YwcHrdRadio(CatMultiplexerService mux, RadioStateService state, FrequencyRejectionNotifier rejection,
            string clientId = "HRD", string programName = "HRD Logbook")
        {
            _mux = mux;
            _state = state;
            _rejection = rejection;
            ClientId = clientId;
            _programName = programName;
        }

        public string RadioName => _state.RadioModel ?? "";

        public async Task<long> GetFrequencyAsync(bool vfoB, CancellationToken ct)
        {
            var known = vfoB ? _state.FrequencyB : _state.FrequencyA;
            if (known > 0) return known;
            var answer = await _mux.SendCommandAsync(vfoB ? "FB" : "FA", ClientId);
            return Math.Max(0, CatCommands.ParseFrequency(answer ?? ""));
        }

        public async Task<string> GetModeAsync(CancellationToken ct)
        {
            if (!string.IsNullOrEmpty(_state.ModeA)) return _state.ModeA;
            var answer = await _mux.SendCommandAsync("MD0", ClientId);
            var mode = RigctldServer.StateMode(CatCommands.ParseMode(answer ?? "", _state.RadioModel));
            if (mode is not null) _state.ModeA = mode;
            return mode ?? "";
        }

        public async Task<bool> SetFrequencyAsync(long hz, bool vfoB, CancellationToken ct)
        {
            if (!RadioCapabilities.IsTunableFrequency(_state.RadioModel, hz))
            {
                await _rejection.NotifyAsync(hz, _programName);
                return false;
            }
            await _mux.SendCommandAsync(vfoB ? CatCommands.FormatFrequencyB(hz) : CatCommands.FormatFrequencyA(hz), ClientId);
            // As rigctld does: YWC's copy follows at once, so the page and the
            // next "get frequency" show the new value without waiting for the poll.
            if (vfoB) _state.FrequencyB = hz; else _state.FrequencyA = hz;
            return true;
        }

        public async Task SetModeAsync(string yaesuMode, CancellationToken ct)
        {
            var command = CatCommands.FormatMode(yaesuMode, false);
            await _mux.SendCommandAsync(command, ClientId);
            if (RigctldServer.StateMode(CatCommands.ParseMode(command, _state.RadioModel)) is { } known)
                _state.ModeA = known;
        }
    }
}
