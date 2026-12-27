using RadioWebControl.Core.Services.TxSafety;
using RadioWebControl.Core.Services.VoiceKeyer;
using Yaesu_Web_Control.Services.Cw;
using Yaesu_Web_Control.Services.VoiceKeyer;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The second line of defence: <see cref="OneCopy"/> lets only one copy run at all.
    /// Any number of radios may listen, but none may transmit while more than one
    /// is connected (Colin, 2026-12-27). This tells the other copies of YWC and IWC
    /// on this PC when our radio is connected (<see cref="ConnectedRadios"/>), and
    /// if another is connected while ours is transmitting, turns ours off.
    /// Starting to transmit is refused elsewhere: <see cref="TransmitGateTransport"/>
    /// for every CAT command and <see cref="CwKeyingService"/> for the key line.
    ///
    /// Connected means the radio is answering, not that its port is open: a radio
    /// that is switched off can't transmit, and mustn't stop another one. A paddle's
    /// key port counts too: it can key the radio with no CAT link.
    /// </summary>
    public sealed class OneRadioTransmitService : BackgroundService
    {
        private const int TickMs = 250;

        private readonly ConnectedRadios _radios;
        private readonly Func<bool> _connected;
        private readonly Func<bool> _transmitting;
        private readonly Func<CancellationToken, Task> _stopTransmit;
        private readonly ILogger<OneRadioTransmitService> _logger;
        private readonly SecondRadioStop _stop = new();
        private string _others = "";

        public OneRadioTransmitService(ConnectedRadios radios, RadioStateService state, CatMultiplexerService cat,
            WsjtxUdpService wsjtx, PcVoiceKeyerService voice, CwKeyingService cw, ILogger<OneRadioTransmitService> logger)
            : this(radios, () => (cat.IsConnected && state.IsConnected) || cw.Live, () => state.IsTransmitting,
                async ct =>
                {
                    // Transmit off first, and the rest even if one of them fails.
                    await Try(() => cat.SendWithoutReplyAsync("TX0;", ct));
                    await Try(() => { cw.SetKeyPort(null); return Task.CompletedTask; });
                    await Try(() => wsjtx.SendHaltTxAsync(autoTxOnly: false));
                    if (state.PcVoiceKeyerSending) await Try(() => voice.StopAsync());
                    if (!RadioCapabilities.UsesFiveByteCat(state.RadioModel))
                        await Try(() => cat.SendWithoutReplyAsync(VoiceKeyerCommands.YaesuStop, ct));

                    async Task Try(Func<Task> step)
                    {
                        try { await step(); }
                        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError(ex, "[OneRadio] Stopping transmit: a step failed"); }
                    }
                }, logger)
        {
        }

        internal OneRadioTransmitService(ConnectedRadios radios, Func<bool> connected, Func<bool> transmitting,
            Func<CancellationToken, Task> stopTransmit, ILogger<OneRadioTransmitService> logger)
        {
            _radios = radios;
            _connected = connected;
            _transmitting = transmitting;
            _stopTransmit = stopTransmit;
            _logger = logger;
        }

        /// <summary>The other radios connected while ours is; empty while ours isn't.</summary>
        public IReadOnlyList<string> Others() => _connected() ? _radios.Others() : [];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(TickMs));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try { await TickAsync(Environment.TickCount64, stoppingToken); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "[OneRadio] look failed"); }
                }
            }
            catch (OperationCanceledException) { }
            finally { _radios.SetConnected(false); }
        }

        /// <summary>
        /// Transmit off if the radio is transmitting, before this copy closes for
        /// another one. Waits up to two seconds for the radio to say it has stopped.
        /// </summary>
        public async Task StopTransmitAsync(CancellationToken ct)
        {
            if (!_transmitting()) return;
            _logger.LogWarning("[OneRadio] Transmitting while closing for another copy: transmit off");
            await _stopTransmit(ct);
            for (int i = 0; i < 20 && _transmitting(); i++) await Task.Delay(100, ct);
        }

        /// <summary>One look. True if transmit off was sent.</summary>
        internal async Task<bool> TickAsync(long nowMs, CancellationToken ct)
        {
            bool transmitting = _transmitting();
            // A radio last seen transmitting still counts, even if it has stopped answering.
            bool connected = _connected() || transmitting;
            _radios.SetConnected(connected);

            var others = connected ? _radios.Others() : [];
            var names = string.Join(", ", others);
            if (names != _others)
            {
                if (names.Length > 0) _logger.LogWarning("[OneRadio] Receive only: also connected: {Others}", names);
                else _logger.LogInformation("[OneRadio] No other radio is connected now");
                _others = names;
            }

            if (!_stop.Due(transmitting, others.Count > 0, nowMs)) return false;
            _logger.LogWarning("[OneRadio] Transmitting while another radio is connected ({Others}): transmit off", names);
            await _stopTransmit(ct);
            return true;
        }
    }
}
