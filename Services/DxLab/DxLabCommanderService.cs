using RadioWebControl.Core.Services.Loggers.DxLab;
using Yaesu_Web_Control.Services.Hrd;

namespace Yaesu_Web_Control.Services.DxLab
{
    /// <summary>
    /// Stands in for DXLab Commander, so DXKeeper and SpotCollector follow
    /// the radio's frequency and mode while YWC holds the COM port. Commander
    /// itself can't open the port then, and DXKeeper takes frequency and mode
    /// from nowhere else (Rick W2JAZ, 2026-12-08: a 20 m CW QSO logged as
    /// 40 m). YWC answers to Commander's DDE name (core CommanderDdeServer);
    /// DXKeeper and SpotCollector connect to it as if it were Commander, and
    /// a spot clicked in YWC goes into DXKeeper's Capture window.
    ///
    /// Receive only. DXLab may change frequency and mode (a spot clicked in
    /// SpotCollector) when Settings allows it, through the same checks as
    /// rigctld and the HRD server; transmit requests are refused. Windows
    /// only, off by default. Settings are read every two seconds, so turning
    /// it on or off takes effect without a restart.
    /// </summary>
    public sealed class DxLabCommanderService : BackgroundService
    {
        private static readonly TimeSpan SettingsPoll = TimeSpan.FromSeconds(2);

        private readonly ISettingsService _settings;
        private readonly ILogger<DxLabCommanderService> _logger;
        private readonly ICommanderRadio _radio;
        private CommanderDdeServer? _server;
        private string? _lastError;
        private bool _warned;

        public DxLabCommanderService(CatMultiplexerService mux, RadioStateService state, FrequencyRejectionNotifier rejection,
            ISettingsService settings, ILogger<DxLabCommanderService> logger)
            : this(new YwcCommanderRadio(state, new YwcHrdRadio(mux, state, rejection, "DXLab", "DXLab"), logger), settings, logger) { }

        internal DxLabCommanderService(ICommanderRadio radio, ISettingsService settings, ILogger<DxLabCommanderService> logger)
        {
            _radio = radio;
            _settings = settings;
            _logger = logger;
        }

        /// <summary>For the Settings page: answering as Commander, DXLab
        /// programs connected, and why it couldn't start.</summary>
        public (bool Running, int Clients, string? Error) Status =>
            (_server?.Running ?? false, _server?.ClientCount ?? 0, _lastError);

        /// <summary>
        /// A clicked spot's call for DXKeeper's Capture window. Null when not
        /// wanted (stand-in or the option off), false when the stand-in isn't
        /// running. The radio's frequency and mode go with the call: on the
        /// bench (2026-12-11) DXKeeper filled no mode from Commander when it got
        /// the call alone.
        /// </summary>
        public bool? SendSpotCall(string call)
        {
            var s = _settings.GetCachedSettings();
            if (!s.DxLabCommanderEnabled || !s.DxKeeperSendSpotCalls) return null;
            var server = _server;
            if (server is null || !server.Running) return false;
            var radio = SafeSnapshot();
            server.SendNewEntry(call, radio.RxHz, radio.Mode);
            return true;
        }

        internal CommanderSnapshot SafeSnapshot()
        {
            try { return _radio.Snapshot() ?? CommanderSnapshot.Empty; }
            catch { return CommanderSnapshot.Empty; }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    Reconcile();
                    await Task.Delay(SettingsPoll, stoppingToken);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                StopServer();
            }
        }

        private void Reconcile()
        {
            bool wanted;
            try { wanted = _settings.GetCachedSettings().DxLabCommanderEnabled; }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "DXLab Commander stand-in: settings not readable yet");
                return;
            }

            if (!wanted)
            {
                StopServer();
                _lastError = null;
                _warned = false;
                return;
            }
            if (_server is { Running: true }) return;

            // Not running: start it, or try again (real Commander may have closed).
            StopServer();
            var server = new CommanderDdeServer(_radio, m => _logger.LogInformation("{Message}", m),
                () => _settings.GetCachedSettings().DxLabCommanderAllowTune);
            if (server.Start())
            {
                _server = server;
                _lastError = null;
                _warned = false;
                return;
            }
            _lastError = server.StartError;
            server.Dispose();
            if (!_warned)
            {
                _logger.LogWarning("DXLab Commander stand-in not started: {Error} YWC keeps trying.", _lastError);
                _warned = true;
            }
        }

        private void StopServer()
        {
            var s = _server;
            _server = null;
            s?.Dispose();
        }

        public override void Dispose()
        {
            StopServer();
            base.Dispose();
        }
    }

    /// <summary>YWC's radio state for the Commander stand-in; tune requests
    /// go through the HRD server's adapter (tunable check, rejection notice).</summary>
    internal sealed class YwcCommanderRadio : ICommanderRadio
    {
        // Modes YWC can set (CatCommands.FormatMode); anything else is ignored
        // rather than falling back to USB.
        private static readonly HashSet<string> SettableModes = new(StringComparer.OrdinalIgnoreCase)
            { "LSB", "USB", "CW-U", "CW-L", "FM", "AM", "RTTY-L", "RTTY-U", "DATA-L", "DATA-U" };

        private readonly RadioStateService _state;
        private readonly IHrdRadio _radio;
        private readonly ILogger _logger;
        private (long, long, int, string?) _last;
        private DateTime _lastChange = DateTime.MinValue;

        public YwcCommanderRadio(RadioStateService state, IHrdRadio radio, ILogger logger)
        {
            _state = state;
            _radio = radio;
            _logger = logger;
        }

        /// <summary>The mode to set, or null for one YWC can't set.</summary>
        internal static string? SettableMode(string? appMode) =>
            appMode is not null && SettableModes.Contains(appMode) ? appMode.ToUpperInvariant() : null;

        public CommanderSnapshot Snapshot()
        {
            var a = _state.FrequencyA;
            var b = _state.FrequencyB;
            var split = _state.SplitMode != 0;
            var mode = _state.ModeA;
            var now = (a, b, _state.SplitMode, mode);
            if (now != _last)
            {
                _last = now;
                _lastChange = DateTime.UtcNow;
            }
            return new CommanderSnapshot(a, b, split, mode, _state.RadioModel ?? "", _state.IsTransmitting, _lastChange);
        }

        public void RequestTune(long hz, string? appMode)
        {
            var mode = SettableMode(appMode);
            _ = Task.Run(async () =>
            {
                try
                {
                    // Mode first: the FTdx101 moves the dial by the CW pitch
                    // when it changes between CW and SSB, so a frequency set
                    // before the mode ends up 600-odd Hz off (seen on the bench
                    // 2026-12-11: 14200.000 USB from CW landed on 14199.370).
                    if (mode is not null) await _radio.SetModeAsync(mode, CancellationToken.None);
                    if (hz > 0) await _radio.SetFrequencyAsync(hz, false, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "DXLab: couldn't tune to {Hz} Hz {Mode}", hz, mode);
                }
            });
        }
    }
}
