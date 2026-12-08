using Microsoft.Extensions.Hosting;
using System.Threading;
using System.Threading.Tasks;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Background service that polls S-meters, power, and SWR independently of AI mode
    /// </summary>
    public class MeterPollingService : BackgroundService
    {
        private readonly CatMultiplexerService _multiplexer;
        private readonly RadioStateService _stateService;
        private readonly CatMessageDispatcher _dispatcher;
        private readonly ILogger<MeterPollingService> _logger;
        private readonly ISettingsService _settingsService;

        // TX debounce: require 2 consecutive TX0 readings before declaring not-transmitting
        // when we currently believe TX is on. A single TX0 mid-burst would otherwise clear
        // the SWR rolling-average and cause a momentary spike on the next reading.
        // Authoritative TX-off (web button / voice / etc. already cleared IsTransmitting)
        // is accepted on the first confirming TX0 — otherwise this poller would overwrite
        // that false back to true and the UI would stay on TX for several poll cycles.
        private int _txFalseCount = 0;
        private bool _stableIsTransmitting = false;
        private bool _prevStableIsTransmitting = false;
        private const int TxOffDebounceCount = 2;

        // Antenna sync: the radio doesn't broadcast AN auto-information messages when the
        // operator changes the antenna on the front panel, so we have to poll. Poll when
        // a wall-clock deadline elapses (~2 s) rather than counting cycles, so the interval
        // is independent of MeterPollIntervalMs.
        private DateTime _lastAntennaPollUtc = DateTime.MinValue;
        private static readonly TimeSpan AntennaPollInterval = TimeSpan.FromMilliseconds(2000);
        private DateTime _lastIfMenuPollUtc = DateTime.MinValue;
        // Unanswered initial menu reads back off (0.5 s, 1 s ... 32 s) so a radio that never
        // answers EX does not get two extra CAT commands every 500 ms on a shared bus.
        private int _ifMenuInitialAttempts;

        // Frequency backstop poll — single-receiver radios only. On the FTdx10 /
        // FT-710 / FTDX3000 the radio's unsolicited FA/FB auto-info pushes are
        // unreliable, especially over shared-CAT / VSPE setups (iu1teu #78), so
        // the frequency display can go stale with no way to recover. Poll FA;/FB;
        // ~once a second as a fallback — the same approach iu1teu's own bridge
        // uses on the same radio. The dual-receiver FTdx101, where auto-info
        // works, is deliberately left event-driven.
        // Suppressed briefly after a user web-UI write so the read-back can't
        // fight active tuning (see RadioStateService.LastUserFrequencyWriteUtc).
        private DateTime _lastFreqPollUtc = DateTime.MinValue;
        private static readonly TimeSpan FreqPollInterval = TimeSpan.FromMilliseconds(1000);
        private static readonly TimeSpan FreqPollWriteSuppress = TimeSpan.FromMilliseconds(1200);

        // Connection health: track wall-clock time of the first consecutive null poll response
        // to detect radio power-off. The serial port stays "open" on Windows when the radio
        // powers off; null responses (timeouts) are the only signal. After ~2.5 s of consecutive
        // nulls we broadcast disconnected — cadence-independent.
        private DateTime? _firstNullUtc = null;
        private static readonly TimeSpan DisconnectTimeout = TimeSpan.FromMilliseconds(2500);

        // S-meter zero-flash debounce. Yaesu radios occasionally respond to
        // SM0; with a transient zero — typically when the radio is busy
        // emitting FA auto-info during a frequency-dial turn — even though
        // the actual signal is unchanged. Without debouncing, the S-meter
        // needle briefly drops to S0 then snaps back, producing the visible
        // "flash" Jacek SP3L reported on #34 pre6.
        //
        // Record the timestamp of the first zero; only propagate zero after
        // the hold duration has elapsed. Non-zero readings propagate immediately
        // (so the meter remains snappy when signal is actually present).
        private DateTime? _sMeterZeroSinceUtc = null;
        private static readonly TimeSpan SMeterZeroHold = TimeSpan.FromMilliseconds(1000);

        // Same zero-flash debounce as SMeterA, applied independently to
        // SMeterB (SUB receiver) so a transient zero on one VFO's meter
        // doesn't hold the other's needle back.
        private DateTime? _sMeterBZeroSinceUtc = null;

        // --- FTdx101 meter borrowing ------------------------------------------
        //
        // Reading compression + SWR on the FTdx101 needs the radio's two front-
        // panel meter slots pinned to MS13 so RM0 returns the pair (see the long
        // comment at the RM0 branch below). Until now that MS13 went out on every
        // 500 ms cycle, which meant the operator could never change the meters on
        // the touchscreen — the poller stomped their choice twice a second, and it
        // was the only thing Fabio's video stream could ever show.
        //
        // Both borrowed values are TX-only: SWRMeter and CompressionMeter are
        // forced to 0 whenever the radio isn't transmitting, so during receive the
        // poller was pinning the display to harvest readings it then threw away.
        // So: borrow the meters when TX starts, hand them straight back once TX has
        // been quiet for MeterReturnDelay. During receive the radio shows whatever
        // the operator picked.
        //
        // The return delay is deliberately longer than a between-overs gap. Handing
        // the meters back the instant TX drops would make the display flap once per
        // over on SSB and strobe on QSK CW break-in, which is worse than leaving it
        // pinned. 10 s means a normal QSO keeps the meters borrowed for its
        // duration and they come back during genuine idle/listening time — which is
        // when a video stream of the front panel is worth watching anyway.
        private DateTime _lastTxSeenUtc = DateTime.MinValue;
        private bool _metersBorrowed = false;
        // The MS digits currently borrowed (see TxMeterBorrow): COMP+SWR in
        // voice modes, POW+SWR in CW/RTTY/data.
        private string _borrowedSelection = TxMeterBorrow.CompAndSwr;
        private static readonly TimeSpan MeterReturnDelay = TimeSpan.FromSeconds(10);

        // Wall-clock settle window after MS13. The radio needs a moment to settle
        // onto the newly-selected meters, so the first RM0 read after an MS13 write
        // can carry a value belonging to the previous selection. Discard readings
        // until this deadline passes. If bench testing shows SWR coming up a beat
        // late, this is the knob.
        private DateTime _borrowSettleUntilUtc = DateTime.MinValue;

        // The operator's own meters, once they have picked some in YWC (see
        // RadioStateService.MetersPinnedByOperator). Tracked so a pick made
        // mid-over gets the same settle window as the borrow does.
        private string? _pinnedSelectionSeen;
        private static readonly TimeSpan BorrowSettleWindow = TimeSpan.FromMilliseconds(500);

        // Poll-loop watchdog (ported from IWC Discussion #51): each step of the
        // cycle beats; a thread of its own logs when the beats stop, and which
        // step they stopped in, then again when the loop moves on.
        private long _loopBeatMs = Environment.TickCount64;
        private volatile string _loopStage = "starting";
        private const int LoopStallWarnMs = 20000;
        private readonly StarvationMonitor? _load;

        public MeterPollingService(
            CatMultiplexerService multiplexer,
            RadioStateService stateService,
            CatMessageDispatcher dispatcher,
            ILogger<MeterPollingService> logger,
            ISettingsService settingsService,
            StarvationMonitor? load = null)
        {
            _load = load;
            _multiplexer = multiplexer;
            _stateService = stateService;
            _dispatcher = dispatcher;
            _logger = logger;
            _settingsService = settingsService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Meter polling service started (S-Meter, Power, SWR)");
            // Its own thread, not the pool, so it still reports when every pool
            // thread is stuck.
            new Thread(() => WatchLoop(stoppingToken)) { IsBackground = true, Name = "YWC meter-poll watchdog" }.Start();
            while (!stoppingToken.IsCancellationRequested)
            {
                Beat("reading the settings");
                int intervalMs = 200;
                try
                {
                    var settings = await _settingsService.GetSettingsAsync();
                    intervalMs = Math.Clamp(settings.MeterPollIntervalMs, 50, 1000);

                    var sw = System.Diagnostics.Stopwatch.StartNew();

                    // ── Fast tier: every cycle ─────────────────────────────────────────
                    Beat("reading TX state and meters");
                    _logger.LogDebug("[MeterPolling][DEBUG] Polling TX status...");
                    var txResponse = await _multiplexer.SendCommandAsync("TX;", "MeterPoll", stoppingToken);
                    _logger.LogDebug("[MeterPolling][DEBUG] TX response: {0}", txResponse);

                    // Connection health tracking: only applies once the radio has been successfully
                    // initialised (IsConnected = true). Null responses mean no reply from the radio.
                    // Don't count null responses toward disconnect while transmitting — the radio may
                    // be too busy handling TX to answer CAT queries (hardware PTT in particular).
                    if (txResponse == null)
                    {
                        if (_stateService.IsConnected && !_stableIsTransmitting)
                        {
                            if (_firstNullUtc == null)
                                _firstNullUtc = DateTime.UtcNow;
                            else if (DateTime.UtcNow - _firstNullUtc >= DisconnectTimeout)
                                _stateService.IsConnected = false;
                        }
                    }
                    else
                    {
                        _firstNullUtc = null;
                        if (!_stateService.IsConnected)
                            _stateService.IsConnected = true;
                    }

                    // TX1 = keyed; TX2 = keyed (mic) on some Yaesu models — treat both as TX.
                    bool rawIsTransmitting = !string.IsNullOrEmpty(txResponse)
                        && (txResponse.Contains("TX1") || txResponse.Contains("TX2"));
                    if (rawIsTransmitting)
                    {
                        _txFalseCount = 0;
                        _stableIsTransmitting = true;
                    }
                    else if (txResponse != null)
                    {
                        // Explicit TX0 only — null (radio busy) must not count as unkey.
                        _txFalseCount++;
                        if (_txFalseCount >= TxOffDebounceCount || !_stateService.IsTransmitting)
                            _stableIsTransmitting = false;
                    }
                    else if (!_stateService.IsTransmitting)
                    {
                        // Authoritative TX-off already applied; a null poll must not resurrect TX.
                        _stableIsTransmitting = false;
                    }
                    bool isTransmitting = _stableIsTransmitting;
                    _stateService.IsTransmitting = isTransmitting;
                    _logger.LogDebug("[MeterPolling] TX poll: raw='{Raw}', rawTX={RawTX}, stableTX={StableTX}", txResponse, rawIsTransmitting, isTransmitting);

                    // TX-off transition: zero all TX-only meters immediately so clients
                    // never see a stale peak from the last debounce cycle.
                    if (!isTransmitting && _prevStableIsTransmitting)
                    {
                        _stateService.CompressionMeter = 0;
                        _stateService.ALCMeter         = 0;
                        _stateService.IDDMeter         = 0;
                        _stateService.SWRMeter         = 0;
                        if (_stateService.PowerMeter != 0) _stateService.PowerMeter = 0;
                    }
                    _prevStableIsTransmitting = isTransmitting;

                    _logger.LogDebug("[MeterPolling][DEBUG] Polling S-Meter A...");
                    var smAResponse = await _multiplexer.SendCommandAsync(CatCommands.SMeterMain + ";", "MeterPoll", stoppingToken);
                    _logger.LogDebug("[MeterPolling][DEBUG] S-Meter A response: {0}", smAResponse);
                    int sMeterA = CatCommands.ParseSMeter(smAResponse ?? "");

                    // Zero-flash debounce (see _sMeterZeroSinceUtc comment). Apply
                    // a non-zero reading immediately, but only propagate a zero
                    // after the hold duration has elapsed.
                    if (sMeterA == 0)
                    {
                        if (_sMeterZeroSinceUtc == null)
                            _sMeterZeroSinceUtc = DateTime.UtcNow;
                        else if (DateTime.UtcNow - _sMeterZeroSinceUtc >= SMeterZeroHold)
                            _stateService.SMeterA = 0;
                        // else: hold the previous SMeterA value, don't overwrite.
                    }
                    else
                    {
                        _sMeterZeroSinceUtc = null;
                        _stateService.SMeterA = sMeterA;
                    }

                    if (_stateService.IsSingleReceiver)
                    {
                        // No SUB receiver to poll. Mirror SMeterA so any
                        // leftover consumer of SMeterB still reads something
                        // sane rather than a stale default.
                        _stateService.SMeterB = sMeterA;
                    }
                    else
                    {
                        _logger.LogDebug("[MeterPolling][DEBUG] Polling S-Meter B...");
                        var smBResponse = await _multiplexer.SendCommandAsync(CatCommands.SMeterSub + ";", "MeterPoll", stoppingToken);
                        _logger.LogDebug("[MeterPolling][DEBUG] S-Meter B response: {0}", smBResponse);
                        int sMeterB = CatCommands.ParseSMeter(smBResponse ?? "");

                        if (sMeterB == 0)
                        {
                            if (_sMeterBZeroSinceUtc == null)
                                _sMeterBZeroSinceUtc = DateTime.UtcNow;
                            else if (DateTime.UtcNow - _sMeterBZeroSinceUtc >= SMeterZeroHold)
                                _stateService.SMeterB = 0;
                            // else: hold the previous SMeterB value, don't overwrite.
                        }
                        else
                        {
                            _sMeterBZeroSinceUtc = null;
                            _stateService.SMeterB = sMeterB;
                        }
                    }

                    // ── TX tier: only while transmitting ──────────────────────────────
                    Beat("reading the TX meters");
                    if (isTransmitting)
                    {
                        _logger.LogDebug("[MeterPolling][DEBUG] Polling Power Meter...");
                        var powerResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterPower + ";", "MeterPoll", stoppingToken);
                        _logger.LogDebug("[MeterPolling][DEBUG] Power Meter response: {0}", powerResponse);
                        int power = CatCommands.ParseMeterReading(powerResponse ?? "");
                        _stateService.PowerMeter = power;
                        _logger.LogDebug("[MeterPolling] Power meter (TX): raw='{Raw}', value={Value}", powerResponse, power);

                        _logger.LogDebug("[MeterPolling][DEBUG] Polling ALC Meter...");
                        var alcResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterALC + ";", "MeterPoll", stoppingToken);
                        _logger.LogDebug("[MeterPolling][DEBUG] ALC Meter response: {0}", alcResponse);
                        int alc = CatCommands.ParseMeterReading(alcResponse ?? "");
                        _stateService.ALCMeter = alc;

                        _logger.LogDebug("[MeterPolling][DEBUG] Polling IDD Meter...");
                        var iddResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterIDD + ";", "MeterPoll", stoppingToken);
                        _logger.LogDebug("[MeterPolling][DEBUG] IDD Meter response: {0}", iddResponse);
                        int idd = CatCommands.ParseMeterReading(iddResponse ?? "");
                        _stateService.IDDMeter = idd;

                        // SWR and Compression meter polling differs by radio model.
                        //
                        //  - FTdx101MP / FTdx101D: RM6 (the documented SWR read) returns
                        //    stale/wrong values, so we have to set both meter slots via
                        //    MS13 (compression-left, SWR-right) and then read both at once
                        //    with RM0. Pre-existing workaround, do not regress. The MS13
                        //    is now issued only while transmitting and handed back
                        //    afterwards — see the meter-borrowing comment above.
                        //
                        //  - FTdx10 / FT-710 / FTDX3000: MS13+RM0 doesn't read SWR
                        //    correctly (reported by OE5HMR on FTdx10, 2026-06-01).
                        //    Reverting to the documented direct reads — RM3 for
                        //    compression, RM6 for SWR — which is what Yaesu's CAT
                        //    manual specifies for these radios. These models never touch
                        //    MS at all, so their front-panel meters were always free and
                        //    nothing in the borrowing logic applies to them.
                        bool useRm0Pair = settings.RadioModel is "FTdx101MP" or "FTdx101D";
                        int compression;
                        int swr;
                        bool discardThisRead = false;
                        if (useRm0Pair)
                        {
                            _lastTxSeenUtc = DateTime.UtcNow;
                            bool pinned = _stateService.MetersPinnedByOperator;
                            var pinnedSel = _stateService.RadioMeterSelection;
                            var txMode = _stateService.TxVfo == 1 ? _stateService.ModeB : _stateService.ModeA;
                            var wanted = TxMeterBorrow.SelectionFor(txMode, _stateService.PcVoiceKeyerSending);
                            if (pinned)
                            {
                                // The operator chose these meters to watch them
                                // on the radio, so no borrow. If one was already
                                // running (a pick made mid-over), the pop-up has
                                // just sent their MS; stand down without a restore.
                                if (_metersBorrowed)
                                {
                                    _metersBorrowed = false;
                                    _stateService.MetersBorrowed = false;
                                    _logger.LogInformation("[MeterPolling] Operator picked meters MS{Sel} - no longer borrowing them in TX", pinnedSel);
                                }
                                if (pinnedSel != _pinnedSelectionSeen)
                                {
                                    _pinnedSelectionSeen = pinnedSel;
                                    _borrowSettleUntilUtc = DateTime.UtcNow.Add(BorrowSettleWindow);
                                }
                            }
                            else if (!_metersBorrowed || wanted != _borrowedSelection)
                            {
                                // Flag before the write: the radio echoes MS via auto-
                                // information, and the dispatcher must not mistake our
                                // own MS write for an operator choice.
                                _stateService.MetersBorrowed = true;
                                _metersBorrowed = true;
                                _borrowedSelection = wanted;
                                _borrowSettleUntilUtc = DateTime.UtcNow.Add(BorrowSettleWindow);
                                _logger.LogDebug("[MeterPolling] TX in {Mode} — borrowing front-panel meters (MS{Sel})", txMode, wanted);
                                await _multiplexer.SendCommandAsync($"MS{wanted};", "MeterPoll", stoppingToken);
                            }

                            var compSwrResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterBoth + ";", "MeterPoll", stoppingToken);
                            _logger.LogDebug("[MeterPolling][DEBUG] RM0 response: '{Raw}'", compSwrResponse);
                            int? compRaw = CatCommands.ParseRm0LeftMeter(compSwrResponse ?? "");
                            int? swrRaw  = CatCommands.ParseRm0RightMeter(compSwrResponse ?? "");
                            // Under MS03 the left value is PO, already read by RM5;
                            // compression means nothing in CW/RTTY/data, so show 0.
                            compression = pinned || TxMeterBorrow.LeftIsCompression(_borrowedSelection) ? (compRaw ?? 0) : 0;
                            swr         = swrRaw  ?? 0;

                            // On the operator's meters RM0 only means COMP / SWR
                            // when those are what the panel shows; anything else
                            // is TEMP or VDD or ALC and must not reach those gauges.
                            if (pinned)
                            {
                                var (hasComp, hasSwr) = FrontPanelMeters.Rm0Carries(pinnedSel);
                                if (!hasComp) { compression = 0; compRaw ??= 0; }
                                if (!hasSwr)  { swr = 0;         swrRaw  ??= 0; }
                            }

                            // A dropped or malformed RM0 is not a reading of zero.
                            // Publishing it as one made the SWR needle dip to 1.0
                            // for a single poll cycle in the middle of a genuinely
                            // bad load (issue #124) -- so hold the last value and
                            // wait for the next poll instead.
                            if (compRaw is null || swrRaw is null)
                            {
                                _logger.LogDebug("[MeterPolling] RM0 read dropped ('{Raw}') — holding previous meter values", compSwrResponse);
                                discardThisRead = true;
                            }

                            if (DateTime.UtcNow < _borrowSettleUntilUtc)
                            {
                                // Meters have only just switched — this read may still
                                // describe the operator's previous selection. Drop it
                                // rather than publishing a zero: a fabricated zero is
                                // indistinguishable from a real reading downstream, and
                                // FTdx101Meters averages the last three SWR readings, so
                                // it dragged the needle to half scale on a genuine 10:1
                                // load for the rest of the over (issue #124). Skipping
                                // the write leaves the zero the RX branch already
                                // published, which looks the same and lies to no one.
                                discardThisRead = true;
                            }
                        }
                        else
                        {
                            _logger.LogDebug("[MeterPolling][DEBUG] Polling Compression (RM3) and SWR (RM6) directly...");
                            var compResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterComp + ";", "MeterPoll", stoppingToken);
                            _logger.LogDebug("[MeterPolling][DEBUG] RM3 response: '{Raw}'", compResponse);
                            compression = CatCommands.ParseMeterReading(compResponse ?? "");
                            var swrResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterSWR + ";", "MeterPoll", stoppingToken);
                            _logger.LogDebug("[MeterPolling][DEBUG] RM6 response: '{Raw}'", swrResponse);
                            swr = CatCommands.ParseMeterReading(swrResponse ?? "");

                            // Same reasoning as the RM0 branch above: a missing or
                            // malformed answer must not be published as a zero.
                            // ParseMeterReading is shared with seven other callers,
                            // so the check is here rather than in its return value.
                            if (string.IsNullOrEmpty(swrResponse) || !swrResponse.StartsWith("RM"))
                            {
                                _logger.LogDebug("[MeterPolling] RM6 read dropped ('{Raw}') — holding previous meter values", swrResponse);
                                discardThisRead = true;
                            }
                        }

                        if (!discardThisRead)
                        {
                            _stateService.SWRMeter = swr;
                            _stateService.CompressionMeter = compression;
                            _logger.LogDebug("[MeterPolling][DEBUG] TX Compression={Comp} SWR={SWR}", compression, swr);
                        }
                    }
                    else
                    {
                        // ── Software zeroing during RX ─────────────────────────────────
                        if (_stateService.PowerMeter != 0)
                            _stateService.PowerMeter = 0;
                        if (_stateService.ALCMeter != 0)
                            _stateService.ALCMeter = 0;
                        if (_stateService.CompressionMeter != 0)
                            _stateService.CompressionMeter = 0;
                        if (_stateService.SWRMeter != 0)
                            _stateService.SWRMeter = 0;

                        // Return borrowed meters once TX has been quiet for MeterReturnDelay.
                        bool useRm0Pair = settings.RadioModel is "FTdx101MP" or "FTdx101D";
                        if (useRm0Pair && _metersBorrowed && DateTime.UtcNow - _lastTxSeenUtc > MeterReturnDelay)
                        {
                            var restore = _stateService.RadioMeterSelection
                                          ?? CatCommands.DefaultFtdx101MeterSelection;
                            _logger.LogInformation("[MeterPolling] TX idle — returning front-panel meters to MS{Restore}", restore);
                            await _multiplexer.SendCommandAsync($"MS{restore};", "MeterPoll", stoppingToken);
                            _metersBorrowed = false;
                            // Cleared last: any MS echo of the restore carries the
                            // operator's own value, so recording it is harmless.
                            _stateService.MetersBorrowed = false;
                        }
                    }

                    // ── Slow tier: wall-clock deadlines ───────────────────────────────
                    Beat("reading AF/RF gain and frequency");
                    var now = DateTime.UtcNow;

                    if (now - _lastAntennaPollUtc >= AntennaPollInterval)
                    {
                        _lastAntennaPollUtc = now;
                        _logger.LogDebug("[MeterPolling][DEBUG] Polling VDD, Temperature, Antenna...");
                        var vddResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterVDD + ";", "MeterPoll", stoppingToken);
                        int vdd = CatCommands.ParseMeterReading(vddResponse ?? "");
                        _stateService.VDDMeter = vdd;

                        // The FT-991A has no RM9 - see RadioCapabilities.PollsTemperature.
                        if (RadioCapabilities.PollsTemperature(settings.RadioModel))
                        {
                            var tempResponse = await _multiplexer.SendCommandAsync(CatCommands.MeterTemp + ";", "MeterPoll", stoppingToken);
                            int temp = CatCommands.ParseMeterReading(tempResponse ?? "");
                            _stateService.Temperature = temp;
                        }

                        // Single-antenna radios have no AN command, so asking only
                        // earns a "?;" every two seconds.
                        if (RadioCapabilities.HasAntennaSelector(settings.RadioModel))
                        {
                            var an0 = await _multiplexer.SendCommandAsync("AN0;", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(an0)) _dispatcher.DispatchMessage(an0);
                            var an1 = await _multiplexer.SendCommandAsync("AN1;", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(an1)) _dispatcher.DispatchMessage(an1);
                        }

                        // CW BK-IN TYPE (Semi/Full) is a menu item, and a change
                        // made on the front panel is never pushed, so the app kept
                        // showing whatever it read at connect. Re-read it, with BI,
                        // while either receiver is in CW - the only time it matters.
                        if (CwBreakInCodes.BkInTypeExAddress(settings.RadioModel) is string bkTypeAddr
                            && (IsCw(_stateService.ModeA) || IsCw(_stateService.ModeB)))
                        {
                            var bkType = await _multiplexer.SendCommandAsync($"EX{bkTypeAddr};", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(bkType)) _dispatcher.DispatchMessage(bkType);
                            var bi = await _multiplexer.SendCommandAsync("BI;", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(bi)) _dispatcher.DispatchMessage(bi);
                        }

                        // DATA offset (FT-991A menu 062/064, FTdx101 menu 010405) and
                        // RTTY shift (menu 100 etc.) are never pushed by AI, so keep
                        // them current while either receiver is in DATA/RTTY without
                        // depending on a browser page calling CatController.
                        _lastIfMenuPollUtc = now;
                        await IfMenuStatePoller.PollAsync(
                            settings.RadioModel,
                            _stateService,
                            (cmd, token) => _multiplexer.SendCommandAsync(cmd, "MeterPoll", token),
                            stoppingToken);
                    }
                    else if (!IfMenuStatePoller.NeedsInitialPoll(settings.RadioModel, _stateService))
                    {
                        _ifMenuInitialAttempts = 0;
                    }
                    else if (now - _lastIfMenuPollUtc >= TimeSpan.FromMilliseconds(500L << Math.Min(_ifMenuInitialAttempts, 6)))
                    {
                        _lastIfMenuPollUtc = now;
                        _ifMenuInitialAttempts++;
                        await IfMenuStatePoller.PollAsync(
                            settings.RadioModel,
                            _stateService,
                            (cmd, token) => _multiplexer.SendCommandAsync(cmd, "MeterPoll", token),
                            stoppingToken);
                    }

                    // Frequency backstop poll — single-receiver radios only (see field comment).
                    if (_stateService.IsSingleReceiver && now - _lastFreqPollUtc >= FreqPollInterval)
                    {
                        _lastFreqPollUtc = now;
                        // Skip while the user is actively tuning from the web UI, so a
                        // read-back can't briefly show a stale value mid-write.
                        if (now - _stateService.LastUserFrequencyWriteUtc > FreqPollWriteSuppress)
                        {
                            var fa = await _multiplexer.SendCommandAsync("FA;", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(fa)) _dispatcher.DispatchMessage(fa);
                            var fb = await _multiplexer.SendCommandAsync("FB;", "MeterPoll", stoppingToken);
                            if (!string.IsNullOrEmpty(fb)) _dispatcher.DispatchMessage(fb);
                        }
                    }

                    sw.Stop();
                    var elapsed = (int)sw.ElapsedMilliseconds;
                    var delay = Math.Max(0, intervalMs - elapsed);
                    _logger.LogDebug("[MeterPolling] Cycle elapsed: {ElapsedMs} ms, delay: {DelayMs} ms", elapsed, delay);

                    Beat("pausing between polls");
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[MeterPolling][FATAL] Exception in polling loop: {Message}\nStackTrace: {StackTrace}", ex.Message, ex.StackTrace);
                    try { await Task.Delay(intervalMs, stoppingToken); } catch (OperationCanceledException) { break; }
                }
            }
        }

        private void Beat(string stage)
        {
            _loopStage = stage;
            Interlocked.Exchange(ref _loopBeatMs, Environment.TickCount64);
        }

        private void WatchLoop(CancellationToken stoppingToken)
        {
            long reportedBeat = -1;
            long lastTick = Environment.TickCount64;
            try
            {
                while (!stoppingToken.WaitHandle.WaitOne(5000))
                {
                    long now = Environment.TickCount64;
                    long gap = now - lastTick;
                    lastTick = now;
                    // This thread didn't run either: the PC was asleep. The
                    // starvation monitor logs that; give the loop a moment.
                    if (gap >= StarvationMonitor.AsleepGapMs) continue;

                    long beat = Interlocked.Read(ref _loopBeatMs);
                    long stalledMs = now - beat;
                    if (stalledMs >= LoopStallWarnMs && reportedBeat != beat)
                    {
                        reportedBeat = beat;
                        WatchdogLine(true, $"Meter poll has made no progress for {stalledMs / 1000} s; stuck while {_loopStage}. {ThreadPoolSnapshot.Describe()}");
                    }
                    else if (reportedBeat >= 0 && reportedBeat != beat)
                    {
                        reportedBeat = -1;
                        WatchdogLine(false, $"Meter poll moving again ({_loopStage})");
                    }
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "[MeterPolling] Watchdog stopped");
            }
        }

        private void WatchdogLine(bool warning, string text)
        {
            if (_load != null) { _load.Record(warning, "MeterPolling", text); return; }
            if (warning) _logger.LogWarning("[MeterPolling] {Text}", text);
            else _logger.LogInformation("[MeterPolling] {Text}", text);
        }

        private static bool IsCw(string? mode) => mode != null && mode.StartsWith("CW", StringComparison.OrdinalIgnoreCase);

        // FTdx101 power-meter restore on shutdown (discussion #6, F1ubw) lives
        // in RadioInitializationService.StopAsync, not here — the hosted-service
        // reverse-shutdown order means MeterPollingService stops AFTER
        // RadioInitializationService has already disconnected the multiplexer,
        // so sending the MS restore from this StopAsync would talk to a closed port (at
        // best a no-op, at worst a hang that stalls host shutdown).
    }
}
