// Yaesu Web Control — SdrManager
//
// Replaces SdrBackgroundService.
//
// Why this exists: the SDRplay API v3 service enforces one Selected device per
// host process. We can't open two RSPs from the main YWC process. So YWC main
// spawns a Yaesu_Sdr_Worker.exe per configured SDR; each worker holds exactly
// one device and streams FFT frames back to YWC over a localhost TCP
// connection. SdrManager supervises the workers and forwards their frames to
// SignalR using a per-VFO sdrId-tagged envelope so the frontend can route
// frames to the correct SpectrumPanel.
//
// See docs/decisions/0001-dual-sdr-architecture.md for the full reasoning.
//
// Envelope shape (v2.3.0+):
//   SpectrumUpdate value = { sdrId: "A"|"B", bins, centreHz, spanHz }
//   SdrStatus     value = { sdrId: "A"|"B", status: "..." }
//   SdrError      value = { sdrId: "A"|"B", error:  "..." }
//
// The FT-710's own scope (device key "yaesu-scope:ft710") runs through the
// same worker and envelope, with rfOrdered: true on each SpectrumUpdate: its
// bins are in RF order centred on the dial, not in the inverted order of the
// 9 MHz IF tap, and centreHz is the dial frequency rather than an IF.
//
// The FTdx101's own scope from its ACC socket ("acc-scope:main" and
// "acc-scope:sub") does NOT go through a worker: one ACC board feeds both
// panels, so AccScopeService reads it in this process and RunAccSessionAsync
// sends each panel its receiver's row, rfOrdered and placed from the frame.

using System.ComponentModel;
using System.Net.Sockets;
using Microsoft.AspNetCore.SignalR;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using YaesuAccScope;

namespace Yaesu_Web_Control.Services.Sdr;

public sealed class SdrManager : BackgroundService
{
    private readonly ISettingsService             _settings;
    private readonly IHubContext<RadioHub>        _hub;
    private readonly RadioStateService            _state;
    private readonly ICatClient                   _cat;
    private readonly ILogger<SdrManager>          _logger;
    private readonly BrowserPresence              _presence;
    private readonly AccScopeService              _acc;

    // An ACC scope panel with no frame for this long says why (no board, or
    // a board with nothing coming from the radio). The board sends 25 a second.
    private const int AccNoFrameMs = 2_000;

    private const int RetryDelayMs           = 5_000;
    private const int UnconfiguredPollMs     = 10_000;
    // The worker caps sends at 25/s (see WorkerHost), so this is ~3 s. It used
    // to read "~3 s at 10 fps", which no frame rate the worker ever produced
    // actually matched — the rate is set by the IQ rate over the FFT size.
    private const int StatusHeartbeatFrames  = 75;     // ~3 s at the 25/s send cap
    private const int WorkerConnectTimeoutMs = 10_000;

    // How often the FT-710's scope span and mode are read while its own scope
    // is streaming: two SS reads per cycle, on the port the meter poll uses.
    // A span changed on the radio can be drawn at the old width for up to
    // this long.
    private const int ScopePlacementPollMs    = 1_000;

    // Unanswered reads in a row before the last known span and mode stop
    // being trusted. An SS read comes back empty for a moment after the scope
    // settings change, so one miss is not news.
    private const int ScopePlacementMaxMisses = 5;

    // One restart token per VFO, so a span change that needs a new hardware
    // rate on one SDR respawns that worker alone; the other keeps streaming.
    // A settings save cycles both.
    private CancellationTokenSource _restartCtsA = new();
    private CancellationTokenSource _restartCtsB = new();

    // Device keys currently held by spawned workers, keyed by VFO id ("A"/"B").
    // Used by SdrController.GetDevices so the Settings page Scan can include
    // devices that workers have Selected (and which therefore disappear from
    // direct sdrplay_api_GetDevices enumeration). Updated under a lock so the
    // controller's read is consistent with concurrent session lifecycle.
    private readonly Dictionary<string, string> _activeDeviceKeys = new();

    // Frame writers for the currently-connected workers, keyed by VFO id.
    // Used by TrySendDspSettingsAsync to push live DSP-knob updates (gain,
    // dB clamp) into the worker that owns each VFO's spectrum. Populated
    // for the lifetime of one RunSessionAsync call; removed in its finally.
    //
    // Each entry pairs the writer with a SemaphoreSlim so that concurrent
    // slider POSTs serialise their writes on the same NetworkStream —
    // without the lock, two overlapping WriteDspSettingsAsync calls would
    // interleave bytes mid-frame and the worker's ControlReader would
    // read garbage (manifests as B going silent: corrupted length prefix
    // makes the reader block forever waiting for bytes that never come).
    private readonly Dictionary<string, WriterSlot> _writers = new();

    // Plan is what the session's worker was started with (see
    // SpectrumSpanPlan); a new span whose plan has the same hardware
    // settings can be applied to the running worker as one ViewWindow
    // message, anything else is a respawn. WideFftSize is the SdrFftSize
    // setting the plan was made from, needed to plan the next span.
    private sealed record WriterSlot(FrameWriter Writer, SemaphoreSlim Lock, SpectrumSpanPlan.Plan Plan, int WideFftSize, int ZoomFftSize);

    private readonly object _activeLock = new();

    // Each panel's Refine slider step for the ACC scope, set live by
    // /api/sdr/refine. A session seeds it from settings when it starts and
    // checks it each frame, so a move of the slider shows on the next frame.
    private readonly int[] _accRefineLevel = { AccScope.DefaultRefineLevel, AccScope.DefaultRefineLevel };

    // Whether each panel's ACC scope is being cut off by the radio's scope
    // LEVEL (AccLevelWatch), for /api/sdr/refine to tell the views.
    private readonly int[] _accLevelProblem = { (int)AccLevelProblem.None, (int)AccLevelProblem.None };

    /// <summary>
    /// The scope LEVEL warning for a panel showing the ACC scope, or null when
    /// there's nothing to say (or the panel isn't showing it).
    /// </summary>
    public (string Short, string Detail)? AccLevelWarning(string vfo) =>
        AccScope.LevelWarning((AccLevelProblem)Volatile.Read(ref _accLevelProblem[vfo == "B" ? 1 : 0]));

    // "Free the SDR when the last browser closes" (ReleaseSdrWhenBrowsersClose).
    // A page change drops the hub connection for well under a second, so the
    // workers are only stopped once nobody has been connected for this long;
    // otherwise every navigation would restart both SDRs. The host's own exit
    // (RadioHub.ShutdownGrace, 30 s) is separate and unchanged.
    private static readonly TimeSpan ReleaseDelay = TimeSpan.FromSeconds(3);
    private readonly object _parkLock = new();
    private bool _parked;
    private CancellationTokenSource? _releaseCts;
    private CancellationTokenSource _resumeCts = new();

    /// <summary>
    /// Snapshot of which device keys are currently being held by SDR workers.
    /// </summary>
    public IReadOnlyDictionary<string, string> GetActiveDeviceKeys()
    {
        lock (_activeLock)
            return _activeDeviceKeys.ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    private readonly SpectrumStreamService? _spectrumStream;

    public SdrManager(
        ISettingsService             settings,
        IHubContext<RadioHub>        hub,
        RadioStateService            state,
        ICatClient                   cat,
        ILogger<SdrManager>          logger,
        BrowserPresence              presence,
        AccScopeService              acc,
        SpectrumStreamService?       spectrumStream = null)
    {
        _acc            = acc;
        _settings       = settings;
        _hub            = hub;
        _state          = state;
        _cat            = cat;
        _logger         = logger;
        _presence       = presence;
        _spectrumStream = spectrumStream;
        _presence.Changed += OnPresenceChanged;

        // The dial moves through the IF OUT as the operator works the
        // filter (see YaesuIfOutOffset), so a cropped window has to follow
        // it. Cheap: a ViewWindow message is a volatile swap in the worker,
        // and nothing is sent unless the centre actually moved.
        _state.PropertyChanged += OnRadioStateChanged;
    }

    private void OnRadioStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is "FrequencyA" or "ModeA" or "IfShiftA") _ = PushSpurIfFollowingRadioAsync("A");
        else if (e.PropertyName is "FrequencyB" or "ModeB" or "IfShiftB") _ = PushSpurIfFollowingRadioAsync("B");
        else if (e.PropertyName is "RttyShiftHz" or "DataOffsetHz" or "RttyShiftKnown" or "DataOffsetKnown")
        {
            _ = PushSpurIfFollowingRadioAsync("A");
            _ = PushSpurIfFollowingRadioAsync("B");
        }

        switch (e.PropertyName)
        {
            case "ModeA" or "IfWidthA" or "IfShiftA": _ = RecentreViewAsync("A"); break;
            case "ModeB" or "IfWidthB" or "IfShiftB": _ = RecentreViewAsync("B"); break;
            case "CwPitch" or "DataShiftHz" or "RttyShiftHz" or "DataOffsetHz": _ = RecentreViewAsync("A"); _ = RecentreViewAsync("B"); break;
        }
    }

    /// <summary>
    /// Where the spectrum is centred in this VFO's SDR stream right now: the
    /// dial (the radio's IF OUT for the receiver plus its current LO slide),
    /// or in DATA modes the filter's centre (YaesuIfOutOffset.ViewIfHz), or
    /// the SDR's own tune frequency for a model whose IF OUT is unmeasured.
    /// This is the centre of every software-zoom crop.
    /// </summary>
    private long DialCentreHz(string vfo, ApplicationSettings config)
    {
        bool b = vfo == "B";
        long set = b ? config.SdrIfFrequencyHzB : config.SdrIfFrequencyHzA;
        long? dial = !YaesuIfOutOffset.IfOutTapInUse(config.RadioModel, vfo, set) ? null : YaesuIfOutOffset.ViewIfHz(
            config.RadioModel, vfo,
            mode:        b ? _state.ModeB    : _state.ModeA,
            ifWidthCode: b ? _state.IfWidthB : _state.IfWidthA,
            ifShiftHz:   b ? _state.IfShiftB : _state.IfShiftA,
            cwPitchCode: _state.CwPitch,
            dataShiftHz: _state.DataShiftHz,
            offsets:     config.IfModeOffsets,
            rttyShiftHz: _state.RttyShiftHz,
            dataOffsetHz: _state.DataOffsetHz);
        // The IF OUT is inverted (higher RF is lower IF), so a hold above
        // the usual centre moves the crop down the stream.
        long hold = b ? Interlocked.Read(ref _holdRfB) : Interlocked.Read(ref _holdRfA);
        return (dial ?? set) - hold;
    }

    // FIXED on RTTY Contest: the RF offset of the held picture from the usual
    // centre, per VFO (POST /api/sdr/hold). 0 when FIXED is off.
    private long _holdRfA, _holdRfB;

    /// <summary>
    /// Cut this VFO's crop <paramref name="rfHz"/> from its usual centre, so
    /// a spectrum held still by FIXED is filled to both edges instead of
    /// running off the end of a crop that follows the dial (Bruce VK2RT,
    /// Discussion #250, 2026-10-29). The frames say where they were cut, so
    /// every pane still draws them in the right place.
    /// </summary>
    public Task SetHoldAsync(string vfo, long rfHz)
    {
        if (vfo == "B") Interlocked.Exchange(ref _holdRfB, rfHz);
        else            Interlocked.Exchange(ref _holdRfA, rfHz);
        return RecentreViewAsync(vfo);
    }

    /// <summary>
    /// Cancels both sessions so they restart with fresh settings. Triggered
    /// when the user saves SDR-related settings.
    /// </summary>
    public void RequestRestart()
    {
        RequestRestart("A");
        RequestRestart("B");
    }

    /// <summary>
    /// Cancels one VFO's session so it restarts with fresh settings, leaving
    /// the other VFO's worker streaming. Used by the span endpoint when the
    /// new span needs a different hardware rate (see TrySetSpanAsync).
    /// </summary>
    public void RequestRestart(string vfo)
    {
        if (vfo == "B") Cycle(ref _restartCtsB);
        else            Cycle(ref _restartCtsA);

        static void Cycle(ref CancellationTokenSource cts)
        {
            var old = Interlocked.Exchange(ref cts, new CancellationTokenSource());
            old.Cancel();
            old.Dispose();
        }
    }

    private void OnPresenceChanged(bool present)
    {
        lock (_parkLock)
        {
            _releaseCts?.Cancel();
            _releaseCts?.Dispose();
            _releaseCts = null;

            if (present)
            {
                if (!_parked) return;
                _parked = false;
                _logger.LogInformation("[SdrManager] A browser reconnected — starting the SDRs again");
                var old = Interlocked.Exchange(ref _resumeCts, new CancellationTokenSource());
                old.Cancel();
                old.Dispose();
                return;
            }

            _releaseCts = new CancellationTokenSource();
            _ = ReleaseAfterDelayAsync(_releaseCts.Token);
        }
    }

    private async Task ReleaseAfterDelayAsync(CancellationToken ct)
    {
        try
        {
            var config = await _settings.GetSettingsAsync().ConfigureAwait(false);
            if (!config.ReleaseSdrWhenBrowsersClose) return;
            await Task.Delay(ReleaseDelay, ct).ConfigureAwait(false);
            lock (_parkLock)
            {
                if (ct.IsCancellationRequested || _presence.AnyPresent || _parked) return;
                // Set before the restart, so each supervisor finds itself
                // parked when its session unwinds rather than respawning.
                _parked = true;
            }
            _logger.LogInformation("[SdrManager] No browser connected — stopping the SDRs so other programs can use them");
            RequestRestart();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[SdrManager] Could not release the SDRs after the last browser closed");
        }
    }

    private async Task WaitWhileParkedAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CancellationToken resume;
            lock (_parkLock)
            {
                if (!_parked) return;
                resume = _resumeCts.Token;
            }
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, resume);
            try { await Task.Delay(Timeout.Infinite, linked.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        }
    }

    private CancellationToken RestartTokenFor(string vfo) =>
        (vfo == "B" ? _restartCtsB : _restartCtsA).Token;

    private volatile bool _running;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Each VFO is supervised on its own loop so a restart of one never
        // touches the other. The two share nothing below this point: each
        // has its own worker process, TCP connection and device.
        _running = true;
        try
        {
            await Task.WhenAll(
                SuperviseAsync("A", stoppingToken),
                SuperviseAsync("B", stoppingToken)).ConfigureAwait(false);
        }
        finally { _running = false; }
    }

    private async Task SuperviseAsync(string vfo, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await WaitWhileParkedAsync(stoppingToken).ConfigureAwait(false);
            if (stoppingToken.IsCancellationRequested) break;

            var config       = await _settings.GetSettingsAsync().ConfigureAwait(false);
            var restartToken = RestartTokenFor(vfo);
            using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, restartToken);

            string? deviceKey = vfo == "B" ? config.SdrDeviceKeyB : config.SdrDeviceKeyA;
            if (string.IsNullOrWhiteSpace(deviceKey))
            {
                lock (_activeLock)
                    if (_starting.Remove(vfo, out var st)) st.TrySetResult(null);
                // Tell the frontend explicitly so the panel can clear itself
                // rather than show a stale state, then wait for a device to
                // be configured (a settings save cuts the wait short).
                await BroadcastStatus(vfo, "unconfigured", stoppingToken).ConfigureAwait(false);
                try { await Task.Delay(UnconfiguredPollMs, sessionCts.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { }
                continue;
            }

            await RunSessionAsync(vfo, deviceKey, config, sessionCts.Token).ConfigureAwait(false);

            // Retry after a pause unless a restart was requested, in which
            // case go straight round; a request arriving during the pause
            // cuts it short too.
            if (!stoppingToken.IsCancellationRequested && !restartToken.IsCancellationRequested)
            {
                try { await Task.Delay(RetryDelayMs, sessionCts.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }
    }

    // ── One worker session, tagged with VFO label ────────────────────────────

    private async Task RunSessionAsync(
        string              vfo,
        string              deviceKey,
        ApplicationSettings config,
        CancellationToken   stoppingToken)
    {
        // The ACC board is read in this process, never by a worker: the
        // worker would take any key it doesn't know for a SoapySDR device.
        if (AccScope.IsAccKey(deviceKey))
        {
            lock (_activeLock)
                if (_starting.Remove(vfo, out var st)) st.TrySetResult(null);
            await RunAccSessionAsync(vfo, deviceKey, config, stoppingToken).ConfigureAwait(false);
            return;
        }

        WorkerProcess? worker = null;
        TcpClient?     client = null;
        TaskCompletionSource<string?>? starting;   // a request waiting for this session's outcome
        lock (_activeLock) _starting.Remove(vfo, out starting);

        // The radio's own scope rather than an SDR on the IF tap. Its frames
        // arrive unplaced and are placed here from the radio's SS settings.
        bool radioScope = Ft710ScopeFrame.IsScopeKey(deviceKey);
        ScopePlacementState? placement = null;
        bool librariesMissing = false;

        try
        {
            await BroadcastStatus(vfo, "connecting", stoppingToken).ConfigureAwait(false);

            if (radioScope && !Ft710ScopeFrame.ModelHasBridge(config.RadioModel))
            {
                await BroadcastStatus(vfo, "disconnected", stoppingToken).ConfigureAwait(false);
                await BroadcastDetail(vfo,
                    "The radio's own scope is only available on the FT-710. Choose the FT-710 as the " +
                    "radio model in Settings, or choose an SDR for this panel.",
                    stoppingToken).ConfigureAwait(false);
                // Wait for a settings save rather than respawn every 5 s.
                await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
                return;
            }

            // Per-VFO span so each panel can run at a different width
            // (e.g. 2 MHz on the calling band, 2.5 kHz zoomed on the QSO).
            // The setting still carries the old name: below 250 kHz it is
            // no longer the hardware rate but a crop of a fixed 125 kHz
            // stream — SpectrumSpanPlan decides which.
            double spanHz = vfo == "B" ? config.SdrSampleRateHzB : config.SdrSampleRateHzA;
            // Per-VFO centre too: the FTdx101's SUB IF OUT is 100 kHz below
            // its MAIN one (see RadioCapabilities.DefaultSdrCentreHz).
            long   ifFrequencyHz = vfo == "B" ? config.SdrIfFrequencyHzB : config.SdrIfFrequencyHzA;
            int    trimHz        = vfo == "B" ? config.SdrFrequencyTrimHzB : config.SdrFrequencyTrimHzA;
            var    plan = SpectrumSpanPlan.For(
                spanHz,
                wideFftSize: config.SdrFftSize,
                zoomFftSize: ZoomFftSizeFor(config),
                dialHz:      DialCentreHz(vfo, config));

            NetworkStream stream;
            if (WorkerConnector is { } connect)
            {
                lock (_activeLock) _activeDeviceKeys[vfo] = deviceKey;
                stream = await connect(vfo, deviceKey, plan, TuneFor(vfo), stoppingToken).ConfigureAwait(false);
            }
            else
            {
                worker = WorkerProcess.Start(
                    _logger,
                    vfo:           vfo,
                    deviceKey:     deviceKey,
                    ifFrequencyHz: ifFrequencyHz,
                    trimHz:        trimHz,
                    sampleRateHz:  plan.HardwareRateHz,
                    fftSize:       plan.FftSize,
                    hopSize:       plan.HopSize,
                    viewCentreHz:  plan.ViewCentreHz,
                    viewSpanHz:    plan.ViewSpanHz,
                    tune:          TuneFor(vfo)?.ToArg() ?? "");

                lock (_activeLock) _activeDeviceKeys[vfo] = deviceKey;

                client = await ConnectToWorkerAsync(worker.Port, stoppingToken).ConfigureAwait(false);
                _logger.LogInformation("SDR {Vfo}: connected to worker on localhost:{Port}", vfo, worker.Port);
                stream = client.GetStream();
            }

            using var _stream = stream;
            var reader = new FrameReader(stream);
            var writer = new FrameWriter(stream);

            // Replay persisted DSP settings BEFORE publishing the writer so a
            // concurrent slider POST can't grab the slot mid-startup and race
            // its WriteDspSettingsAsync against ours on the same NetworkStream.
            // Force a WIDE clamp window and UNITY pre-dB gain. Since the client-side
            // auto-floor port the browser does all vertical scaling (the Range
            // slider) and all waterfall brightening (the Bright slider), so the
            // worker must stream the full, unmodified dynamic range. The persisted
            // Low/High and the old per-VFO Gain are deliberately ignored here —
            // unity gain keeps "Bright = Off" as the same dark waterfall baseline
            // for every user, matching the client's fixed colour window.
            const float wideFloor = -160f, wideCeiling = 0f;
            var dsp = new DspSettingsPayload(1.0f, wideFloor, wideCeiling);
            try { await writer.WriteDspSettingsAsync(dsp, stoppingToken).ConfigureAwait(false); }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SDR {Vfo}: initial DSP push failed — worker will run with defaults", vfo);
            }

            // A stored value outside the wire format becomes the default; the device may still
            // refuse one, which it reports (ApplyResult).
            if (IsSdrplay(deviceKey))
            {
                try
                {
                    await writer.WriteGainSettingsAsync(GainFor(vfo, config), stoppingToken).ConfigureAwait(false);
                    await writer.WriteCorrectionSettingsAsync(CorrectionFor(vfo, config), stoppingToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "SDR {Vfo}: initial gain / correction push failed — worker will run with the defaults", vfo);
                }
            }

            try { await writer.WriteFftSettingsAsync(FftFor(config), stoppingToken).ConfigureAwait(false); }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SDR {Vfo}: initial FFT settings push failed — worker will run with the defaults", vfo);
            }

            // FT-991A lines depend on radio state, so they are computed here, not in the worker.
            var spurCfg = MakeSpurConfig(vfo, config, plan);
            var spurNow = BuildSpurSettings(vfo, spurCfg);
            try
            {
                await writer.WriteSpurSettingsAsync(spurNow, stoppingToken).ConfigureAwait(false);
                _spurCfg[SpurIndex(vfo)]  = spurCfg;
                _spurSent[SpurIndex(vfo)] = spurNow;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SDR {Vfo}: initial spur settings push failed — worker will run without spur suppression", vfo);
            }

            // Now safe to expose the writer to the controller. The per-slot
            // semaphore serialises any subsequent slider POSTs.
            var writeLock = new SemaphoreSlim(1, 1);
            lock (_activeLock) _writers[vfo] = new WriterSlot(writer, writeLock, plan, config.SdrFftSize, ZoomFftSizeFor(config));

            if (radioScope)
            {
                placement = new ScopePlacementState();
                _ = PollScopePlacementAsync(vfo, placement, stoppingToken);
            }

            int heartbeatCounter = 0;

            while (!stoppingToken.IsCancellationRequested)
            {
                WorkerMessage? msg;
                try
                {
                    msg = await reader.ReadAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (IOException)
                {
                    _logger.LogInformation("SDR {Vfo}: worker disconnected — will restart", vfo);
                    break;
                }

                if (msg == null)
                {
                    _logger.LogInformation("SDR {Vfo}: worker EOF — will restart", vfo);
                    break;
                }

                // Every broadcast below is dispatched fire-and-forget (see Dispatch).
                // This loop's one job is to drain the worker; it must never block on
                // client I/O. Awaiting Clients.All.SendAsync waits on the *slowest*
                // client's transport pipe — a page frozen into the bfcache during
                // navigation, or any dead/slow socket, has a stalled pipe that large
                // spectrum frames quickly fill. A blocking await there freezes frame
                // delivery to *every* client for ~7 s until the zombie is reaped.
                switch (msg)
                {
                    case SpectrumFrameMsg sf when placement is not null:
                        // The scope is running, even if its frames are held
                        // back below: a settings save waiting on it may finish.
                        starting?.TrySetResult(null);
                        // Placed from the radio's span and mode, or held back
                        // with the reason on screen: a row drawn at a guessed
                        // frequency is worse than none.
                        var where = placement.Result;
                        if (where.CanPlace)
                        {
                            if (placement.ShownProblem is not null)
                            {
                                placement.ShownProblem = null;
                                Dispatch(BroadcastStatus(vfo, "streaming", stoppingToken), vfo);
                            }
                            // On FILTER the radio centres on the filter, not the dial.
                            long centre = _state.FrequencyA + (placement.ScopeCtrFilter
                                ? Ft710ScopePlacement.FilterCentreOffsetHz(_state.ModeA) : 0);
                            var placed = sf with { CentreHz = centre, SpanHz = where.SpanHz!.Value };
                            PublishFloatToStream(vfo, placed, rfOrdered: true);
                            if (RadioHub.HasSpectrumSubscribers(vfo))
                                Dispatch(BroadcastFrame(vfo, placed, stoppingToken, rfOrdered: true), vfo);
                        }
                        else if (where.Problem != placement.ShownProblem)
                        {
                            placement.ShownProblem = where.Problem;
                            _logger.LogInformation("SDR {Vfo}: FT-710 scope frames held back — {Problem}", vfo, where.Problem);
                            Dispatch(BroadcastStatus(vfo, "scopeplacement", stoppingToken), vfo);
                            Dispatch(BroadcastDetail(vfo, where.Problem ?? "", stoppingToken), vfo);
                        }

                        if (++heartbeatCounter >= StatusHeartbeatFrames)
                        {
                            heartbeatCounter = 0;
                            Dispatch(BroadcastStatus(vfo, placement.ShownProblem is null ? "streaming" : "scopeplacement", stoppingToken), vfo);
                            if (placement.ShownProblem is not null)
                                Dispatch(BroadcastDetail(vfo, placement.ShownProblem, stoppingToken), vfo);
                        }
                        break;

                    case SpectrumFrame16Msg sf16:
                        starting?.TrySetResult(null);
                        _spectrumStream?.Publish(vfo, sf16.CentreHz, sf16.SpanHz, rfOrdered: false, sf16.PackedBins.AsSpan(0, sf16.ByteLength));
                        if (RadioHub.HasSpectrumSubscribers(vfo))
                            Dispatch(BroadcastFrame16(vfo, sf16, stoppingToken), vfo);
                        else
                            sf16.ReturnToPool();

                        if (++heartbeatCounter >= StatusHeartbeatFrames)
                        {
                            heartbeatCounter = 0;
                            Dispatch(BroadcastStatus(vfo, "streaming", stoppingToken), vfo);
                        }
                        break;

                    case SpectrumFrameMsg sf:
                        starting?.TrySetResult(null);
                        PublishFloatToStream(vfo, sf, rfOrdered: false);
                        if (RadioHub.HasSpectrumSubscribers(vfo))
                            Dispatch(BroadcastFrame(vfo, sf, stoppingToken), vfo);

                        if (++heartbeatCounter >= StatusHeartbeatFrames)
                        {
                            heartbeatCounter = 0;
                            Dispatch(BroadcastStatus(vfo, "streaming", stoppingToken), vfo);
                        }
                        break;

                    case StatusUpdateMsg s:
                        _logger.LogInformation("SDR {Vfo}: worker status — {Status}", vfo, s.Status);
                        if (s.Status == "noft4222") librariesMissing = true;
                        // The radio scope sends no device info: "streaming"
                        // (its FT4222 is open) is its sign that it started.
                        if (radioScope && s.Status == "streaming") starting?.TrySetResult(null);
                        Dispatch(BroadcastStatus(vfo, s.Status, stoppingToken), vfo);
                        break;

                    case ApplyResultMsg ar:
                        if (ar.Error is not null) _logger.LogWarning("SDR {Vfo}: {Kind} refused — {Error}", vfo, ar.Kind, ar.Error);
                        lock (_activeLock)
                        {
                            // A waiting request gets the answer; only an unasked refusal (at start-up) is kept.
                            bool asked = _applying.TryGetValue((vfo, ar.Kind), out var waiting) && waiting.TrySetResult(ar.Error);
                            if (ar.Error is null) _refused.Remove((vfo, ar.Kind));
                            else if (!asked)      _refused[(vfo, ar.Kind)] = ar.Error;
                        }
                        break;

                    case DeviceInfoMsg di:
                        starting?.TrySetResult(null);
                        lock (_activeLock) _deviceInfo[vfo] = di.Json;
                        Dispatch(BroadcastInfo(vfo, di.Json, stoppingToken), vfo);
                        break;

                    case ErrorReportMsg er:
                        starting?.TrySetResult(er.Error);
                        _logger.LogWarning("SDR {Vfo}: worker error — {Error}", vfo, er.Error);
                        Dispatch(BroadcastDetail(vfo, er.Error, stoppingToken), vfo);
                        break;
                }
            }

            // FTDI's libraries are missing, and respawning the worker every
            // 5 s would only flash "connecting" over the install instructions.
            // Wait for the files to appear (or a settings save) instead.
            while (librariesMissing && !Ft4222Libraries.BothPresent())
                await Task.Delay(RetryDelayMs, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown / restart request.
        }
        catch (Exception ex)
        {
            starting?.TrySetResult(ex.Message);
            _logger.LogError(ex, "SDR {Vfo}: session error — {Message}", vfo, ex.Message);
            await BroadcastStatus(vfo, "disconnected", stoppingToken).ConfigureAwait(false);
            await BroadcastDetail(vfo, ex.Message, stoppingToken).ConfigureAwait(false);
        }
        finally
        {
            starting?.TrySetResult("The SDR did not start.");
            WriterSlot? removedSlot = null;
            lock (_activeLock)
            {
                foreach (var key in _refused.Keys.Where(k => k.Vfo == vfo).ToList()) _refused.Remove(key);
                foreach (var (key, waiting) in _applying)
                    if (key.Vfo == vfo) waiting.TrySetResult("The SDR stopped before answering.");
                _activeDeviceKeys.Remove(vfo);
                _deviceInfo.Remove(vfo);
                _spurCfg[SpurIndex(vfo)]  = null;
                _spurSent[SpurIndex(vfo)] = null;
                if (_writers.Remove(vfo, out var slot)) removedSlot = slot;
            }
            removedSlot?.Lock.Dispose();
            try { client?.Close(); } catch { }
            if (worker != null)
            {
                await worker.StopAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
                worker.Dispose();
            }
        }
    }

    // ── The FTdx101's own scope from the ACC board ───────────────────────────

    private async Task RunAccSessionAsync(
        string              vfo,
        string              deviceKey,
        ApplicationSettings config,
        CancellationToken   ct)
    {
        bool sub = AccScope.IsSub(deviceKey);
        try
        {
            await BroadcastStatus(vfo, "connecting", ct).ConfigureAwait(false);

            if (!AccScope.ModelHasAcc(config.RadioModel))
            {
                await BroadcastStatus(vfo, "disconnected", ct).ConfigureAwait(false);
                await BroadcastDetail(vfo, AccScope.NotAnAccRadio, ct).ConfigureAwait(false);
                await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
                return;
            }

            if (sub && !AccScope.ModelHasAccSub(config.RadioModel))
            {
                await BroadcastStatus(vfo, "disconnected", ct).ConfigureAwait(false);
                await BroadcastDetail(vfo, AccScope.NoSubOnThisRadio, ct).ConfigureAwait(false);
                await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
                return;
            }

            lock (_activeLock) _activeDeviceKeys[vfo] = deviceKey;
            using var subscription = _acc.Subscribe();

            ulong  sequence  = 0;
            int    heartbeat = 0;
            string shown     = "connecting";
            // The panel draws the refined trace: each raw row is a separate
            // snapshot with a rough floor (see ScopeRefiner). How much is the
            // panel's Refine slider; a new step starts a new average.
            int    slot      = vfo == "B" ? 1 : 0;
            Volatile.Write(ref _accRefineLevel[slot], vfo == "B" ? config.AccRefineLevelB : config.AccRefineLevelA);
            int    refineLevel = Volatile.Read(ref _accRefineLevel[slot]);
            var    refiner   = new ScopeRefiner(AccScope.RefineWeight(refineLevel));
            var    levelWatch = new AccLevelWatch();
            string? shownDetail = null;

            void Show(string status, string? detail)
            {
                if (status == shown && detail == shownDetail) return;
                shown = status;
                shownDetail = detail;
                if (detail is not null)
                    _logger.LogInformation("SDR {Vfo}: ACC scope {Status} — {Detail}", vfo, status, detail);
                Dispatch(BroadcastStatus(vfo, status, ct), vfo);
                if (detail is not null) Dispatch(BroadcastDetail(vfo, detail, ct), vfo);
            }

            while (!ct.IsCancellationRequested)
            {
                AccFrame? frame = null;
                using (var wait = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    wait.CancelAfter(AccNoFrameMs);
                    try { frame = await subscription.Frames.ReadAsync(wait.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
                }

                if (frame is null)
                {
                    var (status, detail) = AccScope.WhenNoFrames(_acc.State);
                    Show(status, detail);
                    continue;
                }

                int level = Volatile.Read(ref _accRefineLevel[slot]);
                if (level != refineLevel)
                {
                    refineLevel = level;
                    refiner = new ScopeRefiner(AccScope.RefineWeight(level));
                }

                var scope    = sub ? frame.Sub : frame.Main;
                if (scope.IsValid && levelWatch.Add(scope.Levels))
                {
                    Volatile.Write(ref _accLevelProblem[slot], (int)levelWatch.Problem);
                    var warning = AccScope.LevelWarning(levelWatch.Problem);
                    if (warning is { } w) _logger.LogInformation("SDR {Vfo}: ACC scope — {Detail}", vfo, w.Detail);
                    else _logger.LogInformation("SDR {Vfo}: ACC scope level is fine again", vfo);
                }
                var spectrum = AccScope.ToSpectrum(scope, ++sequence, refiner.Add(scope));
                if (spectrum is null)
                {
                    Show("scopeplacement", AccScope.UnplacedProblem);
                    continue;
                }

                Show("streaming", null);
                PublishFloatToStream(vfo, spectrum, rfOrdered: true);
                if (RadioHub.HasSpectrumSubscribers(vfo))
                    Dispatch(BroadcastFrame(vfo, spectrum, ct, rfOrdered: true), vfo);

                if (++heartbeat >= StatusHeartbeatFrames)
                {
                    heartbeat = 0;
                    Dispatch(BroadcastStatus(vfo, "streaming", ct), vfo);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SDR {Vfo}: ACC scope session error — {Message}", vfo, ex.Message);
            await BroadcastStatus(vfo, "disconnected", ct).ConfigureAwait(false);
            await BroadcastDetail(vfo, ex.Message, ct).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _accLevelProblem[vfo == "B" ? 1 : 0], (int)AccLevelProblem.None);
            lock (_activeLock) _activeDeviceKeys.Remove(vfo);
        }
    }

    /// <summary>
    /// Set the radio's own scope span for an ACC scope panel, over CAT, as
    /// the Scope panel does: SS P1 5 span. P1 is the panel's receiver, 0 for
    /// Main and 1 for Sub. Nothing is restarted; the next frame says the new
    /// span. Returns false when the radio isn't connected or is busy.
    /// </summary>
    /// <summary>
    /// Sets how much a panel smooths the ACC scope, as a Refine slider step
    /// (AccScope.RefineWeights). Takes effect on the panel's next frame if it
    /// is showing the ACC scope, else when it next does.
    /// </summary>
    public void SetAccRefineLevel(string vfo, int level)
    {
        if (!AccScope.IsRefineLevel(level)) throw new ArgumentOutOfRangeException(nameof(level));
        Volatile.Write(ref _accRefineLevel[vfo == "B" ? 1 : 0], level);
    }

    public Task<bool> TrySetAccSpanAsync(string deviceKey, char spanDigit, CancellationToken ct = default) =>
        TrySetRadioScopeSpanAsync(ScopeCommands.BandDigit(AccScope.IsSub(deviceKey)), spanDigit,
            AccScope.IsSub(deviceKey) ? "ACC scope Sub" : "ACC scope Main", ct);

    /// <summary>
    /// Sets the FT-710's own scope span over CAT (SS05, P1 fixed at 0) for a
    /// panel showing the FT-710 scope. Nothing is restarted: the placement
    /// poll reads SS05 back within a second and the frames are placed at the
    /// new span. Returns false when the radio isn't connected or is busy.
    /// </summary>
    public Task<bool> TrySetFt710ScopeSpanAsync(char spanDigit, CancellationToken ct = default) =>
        TrySetRadioScopeSpanAsync('0', spanDigit, "FT-710 scope", ct);

    private async Task<bool> TrySetRadioScopeSpanAsync(char band, char spanDigit, string what, CancellationToken ct)
    {
        if (!_cat.IsConnected) return false;
        if (!await ScopeCatGate.Instance.WaitAsync(2_000, ct).ConfigureAwait(false)) return false;
        try
        {
            await _cat.SendWithoutReplyAsync(ScopeCommands.Set(band, ScopeCommands.Span, spanDigit), "SdrScope", ct).ConfigureAwait(false);
            _logger.LogInformation("{What}: span set to code {Span}", what, spanDigit);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{What}: could not set the radio's span — {Message}", what, ex.Message);
            return false;
        }
        finally { ScopeCatGate.Instance.Release(); }
    }

    // ── Spur suppression (profiles: SpurProfile.cs; embedded JSON under Services/Sdr/SpurProfiles) ───

    /// <summary>Built-in (embedded JSON) and user custom spur profiles.</summary>
    public SpurProfileStore SpurProfiles { get; } = new();

    private sealed record SpurConfig(
        string[] SdrProfileIds, string[] RadioProfileIds,
        string? Model, long IfSetHz, double TuneHz, double RateHz);

    // Last config per VFO (A = 0, B = 1), so a retune needs no settings read.
    private readonly SpurConfig?[]          _spurCfg  = new SpurConfig?[2];
    private readonly SpurSettingsPayload?[] _spurSent = new SpurSettingsPayload?[2];

    private static int SpurIndex(string vfo) => vfo == "B" ? 1 : 0;

    private static SpurConfig MakeSpurConfig(string vfo, ApplicationSettings c, SpectrumSpanPlan.Plan plan)
    {
        bool b = vfo == "B";
        long set = b ? c.SdrIfFrequencyHzB : c.SdrIfFrequencyHzA;
        int  trim = b ? c.SdrFrequencyTrimHzB : c.SdrFrequencyTrimHzA;
        var sdrIds   = (b ? c.SdrSpurSdrProfilesB   : c.SdrSpurSdrProfilesA)?.Where(SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? Array.Empty<string>();
        var radioIds = (b ? c.SdrSpurRadioProfilesB : c.SdrSpurRadioProfilesA)?.Where(SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? Array.Empty<string>();
        return new SpurConfig(sdrIds, radioIds, c.RadioModel, set, set + trim, plan.HardwareRateHz);
    }

    private SpurSettingsPayload BuildSpurSettings(string vfo, SpurConfig cfg)
    {
        var lines = Array.Empty<SpurModel.RfLine>();
        if (cfg.RadioProfileIds.Length > 0)
        {
            var profiles = cfg.RadioProfileIds
                .Select(id => SpurProfiles.TryGet(id))
                .OfType<SpurProfileDefinition>()
                .ToArray();
            if (profiles.Length > 0)
            {
                bool b = vfo == "B";
                long vfoHz = b ? _state.FrequencyB : _state.FrequencyA;
                string? mode = b ? _state.ModeB : _state.ModeA;
                int ifShift = b ? _state.IfShiftB : _state.IfShiftA;
                bool tapInUse = YaesuIfOutOffset.IfOutTapInUse(cfg.Model, vfo, cfg.IfSetHz);
                var radioCtx = new SpurRadioContext(
                    cfg.Model, vfo, tapInUse, vfoHz, mode, ifShift,
                    _state.RttyShiftHz, _state.DataOffsetHz,
                    _state.DataOffsetKnown, _state.RttyShiftKnown,
                    () => YaesuIfOutOffset.DialIfHz(cfg.Model ?? string.Empty, vfo, mode, null, ifShift, 0,
                        rttyShiftHz: _state.RttyShiftHz, dataOffsetHz: _state.DataOffsetHz));
                double half = 0.45 * cfg.RateHz;
                lines = SpurProfileEvaluator.EvaluateRadioProfiles(profiles, radioCtx)
                    .Where(l => Math.Abs(l.Hz - cfg.TuneHz) <= half)
                    .ToArray();
            }
        }
        return new SpurSettingsPayload(cfg.SdrProfileIds, lines);
    }

    private static bool SameSpur(SpurSettingsPayload a, SpurSettingsPayload b) =>
        a.SdrProfileIds.AsSpan().SequenceEqual(b.SdrProfileIds) && a.Lines.AsSpan().SequenceEqual(b.Lines);

    private async Task PushSpurAsync(string vfo, SpurConfig cfg, CancellationToken ct = default, bool force = false)
    {
        int i = SpurIndex(vfo);
        WriterSlot? slot;
        lock (_activeLock) _writers.TryGetValue(vfo, out slot);
        if (slot == null) return;
        try { await slot.Lock.WaitAsync(ct).ConfigureAwait(false); }
        catch (ObjectDisposedException) { return; }
        try
        {
            // Built under the lock, from the newest config: pushes triggered by a retune and by a
            // profile edit can overlap, and the one that writes last must carry the latest state.
            var payload = BuildSpurSettings(vfo, _spurCfg[i] ?? cfg);
            if (!force && _spurSent[i] is { } last && SameSpur(last, payload)) return;
            await slot.Writer.WriteSpurSettingsAsync(payload, ct).ConfigureAwait(false);
            _spurSent[i] = payload;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: failed to push spur settings — {Message}", vfo, ex.Message);
        }
        finally
        {
            try { slot.Lock.Release(); } catch (ObjectDisposedException) { /* session ended mid-write */ }
        }
    }

    private async Task PushSpurIfFollowingRadioAsync(string vfo)
    {
        try
        {
            if (_spurCfg[SpurIndex(vfo)] is { RadioProfileIds.Length: > 0 } cfg)
            {
                var profiles = cfg.RadioProfileIds.Select(id => SpurProfiles.TryGet(id)).OfType<SpurProfileDefinition>();
                if (SpurProfileEvaluator.HasRadioLoRules(profiles))
                    await PushSpurAsync(vfo, cfg).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: spur update failed — {Message}", vfo, ex.Message);
        }
    }

    /// <summary>
    /// Push the selected spur profiles to running workers; no restart. The profile store is
    /// re-read only when <paramref name="reloadProfiles"/> is set (import and delete have already reloaded it).
    /// </summary>
    public async Task RefreshSpurSettingsAsync(bool forcePush = false, bool reloadProfiles = false)
    {
        try
        {
            if (reloadProfiles) SpurProfiles.Reload();
            var config = await _settings.GetSettingsAsync().ConfigureAwait(false);
            foreach (string vfo in new[] { "A", "B" })
            {
                WriterSlot? slot;
                lock (_activeLock) _writers.TryGetValue(vfo, out slot);
                if (slot == null) continue;
                var cfg = MakeSpurConfig(vfo, config, slot.Plan);
                _spurCfg[SpurIndex(vfo)] = cfg;
                await PushSpurAsync(vfo, cfg, force: forcePush).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR: could not refresh spur settings — {Message}", ex.Message);
        }
    }
    /// <summary>
    /// Push a live DSP-knob update (gain + dB clamp) to the worker holding
    /// the given VFO. Returns false if no worker is currently connected for
    /// that VFO (settings should still be persisted by the caller so they
    /// get re-sent on next session start).
    /// </summary>
    public async Task<bool> TrySendDspSettingsAsync(
        string vfo,
        DspSettingsPayload settings,
        CancellationToken ct = default)
    {
        WriterSlot? slot;
        lock (_activeLock) _writers.TryGetValue(vfo, out slot);
        if (slot == null) return false;

        // Serialise writes per VFO so back-to-back slider POSTs can't
        // interleave bytes on the worker's NetworkStream. The semaphore
        // is disposed in RunSessionAsync's finally block; if disposal
        // races with us, the WaitAsync throws ObjectDisposedException
        // and we return false — the caller treats this the same as "no
        // worker connected", which is accurate at that point.
        try { await slot.Lock.WaitAsync(ct).ConfigureAwait(false); }
        catch (ObjectDisposedException) { return false; }
        try
        {
            await slot.Writer.WriteDspSettingsAsync(settings, ct).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: failed to push DSP settings — {Message}", vfo, ex.Message);
            return false;
        }
        finally
        {
            try { slot.Lock.Release(); } catch (ObjectDisposedException) { /* session ended mid-write */ }
        }
    }

    // ── Applied or refused ───────────────────────────────────────────────────

    internal Func<string, string, SpectrumSpanPlan.Plan, SdrTuneOverride?, CancellationToken, Task<NetworkStream>>? WorkerConnector { get; set; }
    internal int ApplyTimeoutMs { get; set; } = 3000;
    internal int StartTimeoutMs { get; set; } = 15000;

    /// <summary>RestartAndWaitAsync's answer when no start was heard in StartTimeoutMs.</summary>
    public const string StartTimedOut = "The SDR did not start in time.";

    private readonly Dictionary<(string Vfo, string Kind), TaskCompletionSource<string?>> _applying = new();
    private readonly Dictionary<(string Vfo, string Kind), string> _refused = new();
    private readonly Dictionary<string, TaskCompletionSource<string?>> _starting = new();
    private readonly Dictionary<string, SdrTuneOverride> _tune = new();
    private readonly SemaphoreSlim _applyOneAtATime = new(1, 1);

    internal static bool IsSdrplay(string? deviceKey) =>
        deviceKey?.StartsWith(SdrplayDevice.KeyPrefix, StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Investigation override of the receiver settings; gone when YWC exits.</summary>
    public SdrTuneOverride? TuneFor(string vfo) { lock (_activeLock) return _tune.GetValueOrDefault(vfo); }

    public void SetTune(string vfo, SdrTuneOverride? tune)
    {
        lock (_activeLock)
            if (tune is null) _tune.Remove(vfo); else _tune[vfo] = tune;
    }

    /// <summary>Settings the device refused when its worker started, still not applied.</summary>
    public string[] Refusals(string vfo)
    {
        lock (_activeLock) return _refused.Where(r => r.Key.Vfo == vfo).Select(r => r.Value).ToArray();
    }

    /// <summary>
    /// Sends a setting and waits for the device's answer. Sent=false: no worker holds the VFO.
    /// Error=null with Sent=true: the device took it.
    /// </summary>
    public async Task<(bool Sent, string? Error)> ApplyAsync(string vfo, string kind, Func<FrameWriter, CancellationToken, Task> write)
    {
        await _applyOneAtATime.WaitAsync().ConfigureAwait(false);
        var answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            lock (_activeLock)
            {
                if (!_writers.ContainsKey(vfo)) return (false, null);
                if (!_deviceInfo.ContainsKey(vfo)) return (true, "The SDR is still starting. Try again.");
                _applying[(vfo, kind)] = answer;
            }
            if (!await TrySendControlAsync(vfo, kind, write, default).ConfigureAwait(false))
                return (true, "The SDR stopped before the setting reached it.");
            return await Task.WhenAny(answer.Task, Task.Delay(ApplyTimeoutMs)).ConfigureAwait(false) == answer.Task
                ? (true, answer.Task.Result)
                : (true, "The SDR did not answer.");
        }
        finally
        {
            lock (_activeLock) _applying.Remove((vfo, kind));
            _applyOneAtATime.Release();
        }
    }

    /// <summary>Restarts a worker and waits for it. Null when it streams, or none is configured.</summary>
    public async Task<string?> RestartAndWaitAsync(string vfo)
    {
        var config = await _settings.GetSettingsAsync().ConfigureAwait(false);
        string? deviceKey = vfo == "B" ? config.SdrDeviceKeyB : config.SdrDeviceKeyA;
        bool parked;
        lock (_parkLock) parked = _parked;
        bool willRunWorker = _running && !parked
            && !string.IsNullOrWhiteSpace(deviceKey)
            && !AccScope.IsAccKey(deviceKey);

        TaskCompletionSource<string?>? outcome = null;
        lock (_activeLock)
        {
            if (willRunWorker || _activeDeviceKeys.ContainsKey(vfo))
            {
                if (_starting.TryGetValue(vfo, out var prev)) prev.TrySetResult("Restart superseded.");
                _starting[vfo] = outcome = new(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
        RequestRestart(vfo);
        if (outcome is null) return null;
        return await Task.WhenAny(outcome.Task, Task.Delay(StartTimeoutMs)).ConfigureAwait(false) == outcome.Task
            ? outcome.Task.Result
            : StartTimedOut;
    }

    /// <summary>Applies gain live when a worker runs, and persists only if the device did not refuse it.</summary>
    public async Task<(bool Applied, string? Error)> ApplyGainAsync(string vfo, GainSettingsPayload gain)
    {
        var (sent, error) = await ApplyAsync(vfo, "gain", (w, c) => w.WriteGainSettingsAsync(gain, c)).ConfigureAwait(false);
        if (error is not null) return (false, error);

        var settings = await _settings.GetSettingsAsync().ConfigureAwait(false);
        if (vfo == "B") (settings.SdrGainModeB, settings.SdrGrDbB, settings.SdrLnaStateB) = ((int)gain.Mode, gain.GrDb, gain.LnaState);
        else            (settings.SdrGainModeA, settings.SdrGrDbA, settings.SdrLnaStateA) = ((int)gain.Mode, gain.GrDb, gain.LnaState);
        await _settings.SaveSettingsAsync(settings).ConfigureAwait(false);
        return (sent, null);
    }

    /// <summary>Applies DC/IQ correction live when a worker runs, and persists only if the device did not refuse it.</summary>
    public async Task<(bool Applied, string? Error)> ApplyCorrectionAsync(string vfo, CorrectionSettingsPayload c)
    {
        var (sent, error) = await ApplyAsync(vfo, "correction", (w, t) => w.WriteCorrectionSettingsAsync(c, t)).ConfigureAwait(false);
        if (error is not null) return (false, error);

        var settings = await _settings.GetSettingsAsync().ConfigureAwait(false);
        if (vfo == "B") (settings.SdrDcEnableB, settings.SdrIqEnableB, settings.SdrDcCalB) = (c.DcEnable, c.IqEnable, c.DcCal);
        else            (settings.SdrDcEnableA, settings.SdrIqEnableA, settings.SdrDcCalA) = (c.DcEnable, c.IqEnable, c.DcCal);
        await _settings.SaveSettingsAsync(settings).ConfigureAwait(false);
        return (sent, null);
    }

    /// <summary>Applies FFT settings; rolls back all FFT fields if a required worker restart fails.</summary>
    public async Task<(bool Applied, bool Restarted, int WideFftSize, string? Error)> ApplyFftAsync(
        FftSettingsPayload fft, int zoomFftSize, int wideFftSize)
    {
        var settings = await _settings.GetSettingsAsync().ConfigureAwait(false);
        int previousWide = settings.SdrFftSize, previousZoom = settings.SdrZoomFftSize;
        int previousWindow = settings.SdrFftWindow, previousAverageMs = settings.SdrAverageMs;
        bool zoomMoved = ZoomFftSizeFor(settings) != zoomFftSize;
        bool wideMoved = wideFftSize != 0 && settings.SdrFftSize != wideFftSize;
        if (wideMoved) settings.SdrFftSize = wideFftSize;
        settings.SdrFftWindow   = fft.Window;
        settings.SdrAverageMs   = fft.AverageMs;
        settings.SdrZoomFftSize = zoomFftSize;
        await _settings.SaveSettingsAsync(settings).ConfigureAwait(false);

        if (zoomMoved || wideMoved)
        {
            var outcomes = await Task.WhenAll(RestartAndWaitAsync("A"), RestartAndWaitAsync("B")).ConfigureAwait(false);
            if (outcomes.FirstOrDefault(e => e is not null) is { } error)
            {
                settings = await _settings.GetSettingsAsync().ConfigureAwait(false);
                (settings.SdrFftSize, settings.SdrZoomFftSize, settings.SdrFftWindow, settings.SdrAverageMs) =
                    (previousWide, previousZoom, previousWindow, previousAverageMs);
                await _settings.SaveSettingsAsync(settings).ConfigureAwait(false);
                RequestRestart();
                return (false, true, previousWide, error);
            }
        }
        bool applied = await TrySendFftSettingsAsync("A", fft).ConfigureAwait(false);
        applied     |= await TrySendFftSettingsAsync("B", fft).ConfigureAwait(false);
        return (applied, zoomMoved || wideMoved, settings.SdrFftSize, null);
    }

    /// <summary>Applies a tune override and rolls back if the worker fails to restart.</summary>
    public async Task<string?> ApplyTuneAsync(string vfo, SdrTuneOverride? tune)
    {
        var previous = TuneFor(vfo);
        SetTune(vfo, tune);
        if (await RestartAndWaitAsync(vfo).ConfigureAwait(false) is not { } error) return null;
        SetTune(vfo, previous);
        RequestRestart(vfo);
        return error;
    }

    private readonly Dictionary<string, string> _deviceInfo = new();

    public string? DeviceInfo(string vfo) { lock (_activeLock) return _deviceInfo.GetValueOrDefault(vfo); }

    internal static int ZoomFftSizeFor(ApplicationSettings config) =>
        SpectrumSpanPlan.IsValidZoomFftSize(config.SdrZoomFftSize) ? config.SdrZoomFftSize : SpectrumSpanPlan.ZoomFftSize;

    internal static GainSettingsPayload GainFor(string vfo, ApplicationSettings config)
    {
        bool b = vfo == "B";
        var g = new GainSettingsPayload(
            (GainMode)(b ? config.SdrGainModeB : config.SdrGainModeA),
            b ? config.SdrGrDbB : config.SdrGrDbA,
            b ? config.SdrLnaStateB : config.SdrLnaStateA);
        return g.IsValid ? g : GainSettingsPayload.Default;
    }

    internal static CorrectionSettingsPayload CorrectionFor(string vfo, ApplicationSettings config)
    {
        bool b = vfo == "B";
        var c = new CorrectionSettingsPayload(
            b ? config.SdrDcEnableB : config.SdrDcEnableA,
            b ? config.SdrIqEnableB : config.SdrIqEnableA,
            b ? config.SdrDcCalB : config.SdrDcCalA);
        return c.IsValid ? c : CorrectionSettingsPayload.Default;
    }

    internal static FftSettingsPayload FftFor(ApplicationSettings config)
    {
        var f = new FftSettingsPayload(config.SdrFftWindow, config.SdrAverageMs);
        return f.IsValid ? f : FftSettingsPayload.Default;
    }

    public Task<bool> TrySendFftSettingsAsync(string vfo, FftSettingsPayload fft, CancellationToken ct = default) =>
        TrySendControlAsync(vfo, "FFT settings", (w, c) => w.WriteFftSettingsAsync(fft, c), ct);

    private async Task<bool> TrySendControlAsync(
        string vfo, string what, Func<FrameWriter, CancellationToken, Task> write, CancellationToken ct)
    {
        WriterSlot? slot;
        lock (_activeLock) _writers.TryGetValue(vfo, out slot);
        if (slot == null) return false;

        try { await slot.Lock.WaitAsync(ct).ConfigureAwait(false); }
        catch (ObjectDisposedException) { return false; }
        try
        {
            await write(slot.Writer, ct).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: failed to push {What} — {Message}", vfo, what, ex.Message);
            return false;
        }
        finally
        {
            try { slot.Lock.Release(); } catch (ObjectDisposedException) { /* session ended mid-write */ }
        }
    }

    /// <summary>
    /// Change the span of a running worker without restarting it. Only
    /// possible when the new span's plan runs the hardware exactly as the
    /// worker already does (see SpectrumSpanPlan) — in practice, between two
    /// software-zoom spans — so the change is one ViewWindow message.
    /// Returns false when a restart is needed instead — the caller has
    /// already persisted the new span, so RequestRestart picks it up.
    /// </summary>
    public async Task<bool> TrySetSpanAsync(string vfo, double spanHz, CancellationToken ct = default)
    {
        WriterSlot? slot;
        lock (_activeLock) _writers.TryGetValue(vfo, out slot);
        if (slot == null) return false;

        var config = await _settings.GetSettingsAsync().ConfigureAwait(false);
        var plan   = SpectrumSpanPlan.For(spanHz, slot.WideFftSize, DialCentreHz(vfo, config), slot.ZoomFftSize);
        if (!plan.SameHardwareAs(slot.Plan)) return false;

        return await PushViewAsync(vfo, slot, plan, $"span {spanHz} Hz", ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Move a running worker's crop window to wherever the dial now sits in
    /// the stream, after a filter change on the radio. A no-op when the
    /// worker sends the whole stream, when the centre has not moved, or
    /// when there is no worker.
    /// </summary>
    private async Task RecentreViewAsync(string vfo)
    {
        try
        {
            WriterSlot? slot;
            lock (_activeLock) _writers.TryGetValue(vfo, out slot);
            if (slot == null || !slot.Plan.Crops) return;

            var  config = await _settings.GetSettingsAsync().ConfigureAwait(false);
            long centre = DialCentreHz(vfo, config);
            if (centre == slot.Plan.ViewCentreHz) return;

            await PushViewAsync(vfo, slot, slot.Plan with { ViewCentreHz = centre }, "dial moved").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: failed to recentre view — {Message}", vfo, ex.Message);
        }
    }

    /// <summary>Send one ViewWindow for <paramref name="plan"/> and record it in the slot.</summary>
    private async Task<bool> PushViewAsync(string vfo, WriterSlot slot, SpectrumSpanPlan.Plan plan, string why, CancellationToken ct = default)
    {
        var view = new ViewWindowPayload(plan.ViewCentreHz, plan.ViewSpanHz);

        try { await slot.Lock.WaitAsync(ct).ConfigureAwait(false); }
        catch (ObjectDisposedException) { return false; }
        try
        {
            await slot.Writer.WriteViewWindowAsync(view, ct).ConfigureAwait(false);
            lock (_activeLock)
                if (_writers.TryGetValue(vfo, out var current) && ReferenceEquals(current, slot))
                    _writers[vfo] = slot with { Plan = plan };
            _logger.LogInformation("SDR {Vfo}: {Why} applied live (view {Centre} Hz ±{Half} Hz)",
                vfo, why, view.CentreHz, view.SpanHz / 2);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: failed to push view window — {Message}", vfo, ex.Message);
            return false;
        }
        finally
        {
            try { slot.Lock.Release(); } catch (ObjectDisposedException) { /* session ended mid-write */ }
        }
    }

    // ── The FT-710's own scope: where its rows sit ───────────────────────────

    /// <summary>
    /// Latest span/mode verdict for one radio-scope session. Written by the
    /// poller, read by the frame loop; a stale read costs one frame.
    /// </summary>
    private sealed class ScopePlacementState
    {
        private volatile Ft710ScopePlacement.Result _result = Ft710ScopePlacement.Resolve(null, null);
        public Ft710ScopePlacement.Result Result { get => _result; set => _result = value; }

        // SCOPE CTR is FILTER. False until read: CARRIER POINT is the
        // factory default, and it centres on the dial.
        private volatile bool _scopeCtrFilter;
        public bool ScopeCtrFilter { get => _scopeCtrFilter; set => _scopeCtrFilter = value; }

        // The problem last put on screen; "" = nothing shown yet, so the
        // first verdict, good or bad, is always announced. Frame loop only.
        public string? ShownProblem { get; set; } = "";
    }

    /// <summary>
    /// Reads the FT-710's scope span (SS05), mode (SS06) and SCOPE CTR
    /// (EX040202) once a second for
    /// as long as its scope session runs. Reads only: the scope mode is the
    /// operator's, and setting it from here would change their front panel.
    /// </summary>
    private async Task PollScopePlacementAsync(string vfo, ScopePlacementState state, CancellationToken ct)
    {
        char? span = null, mode = null;
        int misses = 0;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (_cat.IsConnected && await ScopeCatGate.Instance.WaitAsync(2_000, ct).ConfigureAwait(false))
                {
                    char? s, m;
                    bool? filter;
                    try
                    {
                        s = await ReadScopeValueAsync(ScopeCommands.Span, ct).ConfigureAwait(false);
                        m = await ReadScopeValueAsync(ScopeCommands.Mode, ct).ConfigureAwait(false);
                        filter = Ft710ScopePlacement.ParseScopeCtrIsFilter(
                            await _cat.SendCommandAsync(Ft710ScopePlacement.ScopeCtrRead, "SdrScope", ct).ConfigureAwait(false));
                    }
                    finally { ScopeCatGate.Instance.Release(); }

                    // An unanswered read keeps the last known setting.
                    if (filter is bool f && f != state.ScopeCtrFilter)
                    {
                        _logger.LogInformation("SDR {Vfo}: FT-710 SCOPE CTR is {Ctr}", vfo, f ? "FILTER" : "CARRIER POINT");
                        state.ScopeCtrFilter = f;
                    }

                    if (s is not null && m is not null)
                    {
                        misses = 0;
                        if (s != span || m != mode)
                            _logger.LogInformation("SDR {Vfo}: FT-710 scope span code {Span}, mode code {Mode}", vfo, s, m);
                        span = s;
                        mode = m;
                    }
                    else if (++misses >= ScopePlacementMaxMisses)
                    {
                        span = mode = null;
                    }
                    state.Result = Ft710ScopePlacement.Resolve(span, mode);
                }
                await Task.Delay(ScopePlacementPollMs, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SDR {Vfo}: FT-710 scope placement poll stopped — {Message}", vfo, ex.Message);
            state.Result = Ft710ScopePlacement.Resolve(null, null);
        }
    }

    private async Task<char?> ReadScopeValueAsync(char subCommand, CancellationToken ct)
    {
        // P1 is always 0 on the FT-710: one receiver, one scope.
        var answer = await _cat.SendCommandAsync(ScopeCommands.Read('0', subCommand), "SdrScope", ct).ConfigureAwait(false);
        return ScopeCommands.Value(answer, '0', subCommand);
    }

    private static async Task<TcpClient> ConnectToWorkerAsync(int port, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(WorkerConnectTimeoutMs);
        Exception? lastEx = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var c = new TcpClient();
                await c.ConnectAsync("127.0.0.1", port, ct).ConfigureAwait(false);
                return c;
            }
            catch (SocketException ex) { lastEx = ex; }
            await Task.Delay(100, ct).ConfigureAwait(false);
        }
        throw new TimeoutException(
            $"Could not connect to SDR worker on localhost:{port} within {WorkerConnectTimeoutMs}ms",
            lastEx);
    }

    // ── SignalR helpers — sdrId-tagged for per-VFO routing on the frontend ────

    // Fire-and-forget a hub broadcast so the worker read loop never blocks on
    // client I/O. Faults are expected here — a slow or aborted client's send will
    // throw — so we observe and swallow them rather than leaving the Task
    // unobserved. Frames and status are real-time and disposable; a dropped one
    // is corrected by the next.
    private void Dispatch(Task sendTask, string vfo)
    {
        _ = sendTask.ContinueWith(
            t => _logger.LogDebug(t.Exception, "SDR {Vfo}: hub broadcast dropped", vfo),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    // Long frames go as int16 tenths of a dB (a byte[] is base64 on the wire; see spectrum-bins.js).
    internal static object PackBins(float[] bins)
    {
        if (bins.Length <= 2048)
        {
            for (int i = 0; i < bins.Length; i++) bins[i] = MathF.Round(bins[i] * 10f) / 10f;
            return bins;
        }
        var packed = new byte[bins.Length * 2];
        for (int i = 0; i < bins.Length; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(
                packed.AsSpan(i * 2), FrameWriter.QuantizeDbToTenths(bins[i]));
        return packed;
    }

    private void PublishFloatToStream(string vfo, SpectrumFrameMsg sf, bool rfOrdered)
    {
        var stream = _spectrumStream;
        if (stream is null || !stream.HasSubscribers(vfo)) return;
        int byteLen = sf.Bins.Length * 2;
        byte[] packed = System.Buffers.ArrayPool<byte>.Shared.Rent(byteLen);
        try
        {
            for (int i = 0; i < sf.Bins.Length; i++)
                System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(
                    packed.AsSpan(i * 2), FrameWriter.QuantizeDbToTenths(sf.Bins[i]));
            stream.Publish(vfo, sf.CentreHz, sf.SpanHz, rfOrdered, packed.AsSpan(0, byteLen));
        }
        finally
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(packed);
        }
    }

    private async Task BroadcastFrame16(string vfo, SpectrumFrame16Msg sf, CancellationToken ct)
    {
        try
        {
            object bins;
            if (sf.BinCount <= 2048)
            {
                var floats = new float[sf.BinCount];
                for (int i = 0; i < sf.BinCount; i++)
                    floats[i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(sf.PackedBins.AsSpan(i * 2)) / 10f;
                bins = floats;
            }
            else
            {
                var exact = new byte[sf.ByteLength];
                Buffer.BlockCopy(sf.PackedBins, 0, exact, 0, sf.ByteLength);
                bins = exact;
            }
            await _hub.Clients.Group(RadioHub.SpectrumGroup(vfo)).SendAsync(
                "RadioStateUpdate",
                new
                {
                    property = "SpectrumUpdate",
                    value    = new { sdrId = vfo, bins, centreHz = sf.CentreHz, spanHz = sf.SpanHz, rfOrdered = false },
                },
                ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "SDR {Vfo}: spectrum frame broadcast dropped", vfo);
        }
        finally
        {
            sf.ReturnToPool();
        }
    }

    private async Task BroadcastFrame(string vfo, SpectrumFrameMsg sf, CancellationToken ct, bool rfOrdered = false)
    {
        try
        {
            object bins = PackBins(sf.Bins);
            await _hub.Clients.Group(RadioHub.SpectrumGroup(vfo)).SendAsync(
                "RadioStateUpdate",
                new
                {
                    property = "SpectrumUpdate",
                    value    = new { sdrId = vfo, bins, centreHz = sf.CentreHz, spanHz = sf.SpanHz, rfOrdered },
                },
                ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "SDR {Vfo}: spectrum frame broadcast dropped", vfo);
        }
    }

    private async Task BroadcastStatus(string vfo, string status, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.All.SendAsync(
                "RadioStateUpdate",
                new { property = "SdrStatus", value = new { sdrId = vfo, status } },
                ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "SDR {Vfo}: failed to broadcast status '{Status}'", vfo, status);
        }
    }

    private async Task BroadcastInfo(string vfo, string json, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.All.SendAsync(
                "RadioStateUpdate",
                new { property = "SdrInfo", value = new { sdrId = vfo, info = System.Text.Json.JsonDocument.Parse(json).RootElement } },
                ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch { }
    }

    private async Task BroadcastDetail(string vfo, string error, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.All.SendAsync(
                "RadioStateUpdate",
                new { property = "SdrError", value = new { sdrId = vfo, error } },
                ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch { }
    }
}
