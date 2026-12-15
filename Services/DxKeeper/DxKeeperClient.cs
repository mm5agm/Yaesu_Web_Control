using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using Yaesu_Web_Control.Services.AcLog;
using Yaesu_Web_Control.Services.Wsjtx;

namespace Yaesu_Web_Control.Services.DxKeeper
{
    /// <summary>
    /// Logs each QSO WSJT-X logs in DXLab's DXKeeper. YWC holds WSJT-X's UDP
    /// port, so DXLab can't hear WSJT-X itself; this sends the QSO to
    /// DXKeeper's TCP port instead ("externallog", DXKeeper TCP/IP
    /// Directives). Asked for by Rick W2JAZ, 2026-12-08.
    ///
    /// Only logging. DXKeeper and SpotCollector get the radio's frequency
    /// from DXLab Commander over Windows DDE; YWC answers as Commander in
    /// Services/DxLab/DxLabCommanderService.
    ///
    /// DXKeeper closes its port after each directive, so YWC connects once
    /// per QSO. A QSO logged while DXKeeper is closed waits (up to 50) and
    /// goes when DXKeeper answers; YWC tries every few seconds. Off by
    /// default. Settings are read each time, so turning it on takes effect
    /// without a restart.
    /// </summary>
    public sealed class DxKeeperClient : BackgroundService
    {
        public const int DefaultPort = 52001;
        public const string DefaultHost = "127.0.0.1";
        private const int QsosWaiting = 50;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
        // How long to wait for DXKeeper to close the connection after a QSO.
        private static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(2);

        private readonly ISettingsService _settings;
        private readonly ILogger<DxKeeperClient> _logger;
        private readonly ConcurrentQueue<string> _qsos = new();
        private readonly SemaphoreSlim _wake = new(0);
        private readonly TimeSpan _retryDelay;

        private volatile string? _lastSent;
        private volatile string? _lastFailure;

        public DxKeeperClient(ISettingsService settings, ILogger<DxKeeperClient> logger, WsjtxLoggedQsoFeed loggedQsos)
            : this(settings, logger, loggedQsos, RetryDelay) { }

        internal DxKeeperClient(ISettingsService settings, ILogger<DxKeeperClient> logger, WsjtxLoggedQsoFeed? loggedQsos, TimeSpan retryDelay)
        {
            _settings = settings;
            _logger = logger;
            _retryDelay = retryDelay;
            if (loggedQsos is not null) loggedQsos.Logged += OnWsjtxQso;
        }

        /// <summary>For the Settings page: the last QSO sent ("K1ABC at 14:02 UTC"), and why the last try failed, if it did.</summary>
        public (string? LastSent, string? LastFailure, int Waiting) Status => (_lastSent, _lastFailure, _qsos.Count);

        public static int ClampPort(int port) => port is >= 1 and <= 65535 ? port : DefaultPort;
        public static string CleanHost(string? host) => string.IsNullOrWhiteSpace(host) ? DefaultHost : host.Trim();

        // On WSJT-X's UDP thread: queue it for the send loop.
        private void OnWsjtxQso(string adif)
        {
            if (Wanted() is null) return;
            var call = AcLogProtocol.AdifCall(adif);
            if (_qsos.Count >= QsosWaiting)
            {
                _logger.LogWarning("DXKeeper link: {Waiting} WSJT-X QSOs already waiting for DXKeeper; {Call} not passed on. Log it in DXKeeper by hand.", QsosWaiting, call);
                return;
            }
            _qsos.Enqueue(adif);
            _wake.Release();
        }

        private (string Host, int Port)? Wanted()
        {
            try
            {
                var s = _settings.GetCachedSettings();
                return s.DxKeeperEnabled ? (CleanHost(s.DxKeeperHost), ClampPort(s.DxKeeperPort)) : null;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "DXKeeper link: settings not readable yet");
                return null;
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    if (_qsos.IsEmpty) await _wake.WaitAsync(stoppingToken);
                    if (!_qsos.TryPeek(out var adif)) continue;

                    if (Wanted() is not { } target)
                    {
                        // Turned off while QSOs were waiting: they're dropped, as one logged while off would be.
                        var dropped = 0;
                        while (_qsos.TryDequeue(out _)) dropped++;
                        _logger.LogInformation("DXKeeper link: turned off; {Count} waiting WSJT-X QSO(s) not passed on", dropped);
                        continue;
                    }

                    var call = AcLogProtocol.AdifCall(adif);
                    var message = DxKeeperProtocol.ExternalLog(adif);
                    if (message is null)
                    {
                        _logger.LogWarning("DXKeeper link: WSJT-X sent a QSO with no ADIF record; not passed on");
                        _qsos.TryDequeue(out _);
                        continue;
                    }

                    var why = await SendAsync(target, message, stoppingToken);
                    if (why is null)
                    {
                        _qsos.TryDequeue(out _);
                        _lastFailure = null;
                        _lastSent = $"{call} at {DateTime.UtcNow:HH:mm} UTC";
                        _logger.LogInformation("DXKeeper link: logged the WSJT-X QSO with {Call} in DXKeeper ({Host}:{Port})", call, target.Host, target.Port);
                        continue;
                    }

                    // Once per reason, not every five seconds while DXKeeper is closed.
                    if (why != _lastFailure)
                        _logger.LogInformation("DXKeeper link: can't reach DXKeeper at {Host}:{Port} ({Why}); {Count} QSO(s) waiting. Trying again every few seconds.",
                            target.Host, target.Port, why, _qsos.Count);
                    _lastFailure = why;
                    await Task.Delay(_retryDelay, stoppingToken);
                }
            }
            catch (OperationCanceledException) { }
        }

        /// <summary>Sends one directive; null when DXKeeper took it, else why not.</summary>
        private static async Task<string?> SendAsync((string Host, int Port) target, string message, CancellationToken stoppingToken)
        {
            using var client = new TcpClient();
            try
            {
                using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken))
                {
                    connectCts.CancelAfter(ConnectTimeout);
                    await client.ConnectAsync(target.Host, target.Port, connectCts.Token);
                }
                var stream = client.GetStream();
                await stream.WriteAsync(Encoding.ASCII.GetBytes(message), stoppingToken);
                await stream.FlushAsync(stoppingToken);
                client.Client.Shutdown(SocketShutdown.Send);

                // DXKeeper closes the connection once it has the directive.
                // Waiting for that keeps the next QSO from arriving while it
                // reopens its port. No reply is expected.
                using var closeCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                closeCts.CancelAfter(CloseWait);
                var buffer = new byte[256];
                try { while (await stream.ReadAsync(buffer, closeCts.Token) > 0) { } }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested) { }
                catch (IOException) { }
                return null;
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                return "no answer";
            }
            catch (SocketException ex)
            {
                return ex.SocketErrorCode == SocketError.ConnectionRefused
                    ? "DXKeeper not running, or its Network Service is off"
                    : ex.Message;
            }
            catch (IOException ex)
            {
                return ex.Message;
            }
        }
    }
}
