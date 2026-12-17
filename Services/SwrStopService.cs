using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services.VoiceKeyer;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Turns transmit off when the SWR goes over the user's limit, whichever
    /// program or switch keyed the radio (Colin, 2026-12-17). The rules are the
    /// core's <see cref="SwrStop"/>; this gives it the meters every 100 ms and,
    /// when it says so, sends TX0; first and then stops what might key the radio
    /// again: WSJT-X, and a voice message played from this PC. If the radio is
    /// still transmitting a second later it also stops the radio's own voice
    /// memory. It never keys the radio.
    ///
    /// IsTransmitting is left to the meter poller: if the radio carries on, the
    /// pages must go on saying so.
    /// </summary>
    public sealed class SwrStopService : BackgroundService
    {
        private const int TickMs = 100;

        private readonly SwrStop _stop;
        private readonly Func<SwrStopReading> _read;
        private readonly Func<SwrStopLimits> _limits;
        private readonly Func<CancellationToken, Task> _unkey;
        private readonly Func<bool, CancellationToken, Task> _stopSenders;
        private readonly ILogger<SwrStopService> _logger;

        public SwrStopService(SwrStop stop, TxAlertService meters, RadioStateService state, CatMultiplexerService cat,
            ISettingsService settings, WsjtxUdpService wsjtx, PcVoiceKeyerService voice, ILogger<SwrStopService> logger)
            : this(stop,
                () => new SwrStopReading(state.IsTransmitting, meters.CurrentSwr, state.Power, cat.TuneStartedMs),
                () => settings.GetCachedSettings() is var s ? new SwrStopLimits(s.SwrStopEnabled, s.SwrStopLimit) : default!,
                ct => cat.SendWithoutReplyAsync("TX0;", ct),
                async (again, ct) =>
                {
                    await wsjtx.SendHaltTxAsync(autoTxOnly: false);
                    if (state.PcVoiceKeyerSending) await voice.StopAsync();
                    if (again) await cat.SendWithoutReplyAsync(RadioWebControl.Core.Services.VoiceKeyer.VoiceKeyerCommands.YaesuStop, ct);
                }, logger)
        {
        }

        internal SwrStopService(SwrStop stop, Func<SwrStopReading> read, Func<SwrStopLimits> limits,
            Func<CancellationToken, Task> unkey, Func<bool, CancellationToken, Task> stopSenders, ILogger<SwrStopService> logger)
        {
            _stop = stop;
            _read = read;
            _limits = limits;
            _unkey = unkey;
            _stopSenders = stopSenders;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(TickMs));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try { await TickAsync(stoppingToken); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "[SwrStop] look failed"); }
                }
            }
            catch (OperationCanceledException) { }
        }

        /// <summary>One look. True if transmit off was due.</summary>
        internal async Task<bool> TickAsync(CancellationToken ct)
        {
            if (!_stop.Update(_read(), _limits())) return false;

            var e = _stop.Last!;
            if (e.StillTransmitting)
                _logger.LogWarning("[SwrStop] Still transmitting into a high SWR ({Swr:0.0}:1): sending transmit off again. Is a PTT or footswitch held down?", e.Swr);
            else
                _logger.LogWarning("[SwrStop] SWR {Swr:0.0}:1 is over the stop limit of {Limit:0.0}:1: transmit off", e.Swr, e.Limit);

            // Transmit off goes first, and the rest is tried even if it fails.
            // A failure is sent again in a second while the radio transmits.
            try { await _unkey(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "[SwrStop] Sending transmit off failed"); }
            try { await _stopSenders(e.StillTransmitting, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "[SwrStop] Stopping WSJT-X or the voice message failed"); }
            return true;
        }
    }
}
