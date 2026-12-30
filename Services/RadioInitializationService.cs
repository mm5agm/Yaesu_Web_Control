using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Models;
using System.Diagnostics; // Place at the top of the file if not already present

namespace Yaesu_Web_Control.Services
{
    public class RadioInitializationService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IHubContext<RadioHub> _hubContext;
        private readonly BrowserLauncher _browserLauncher;
        private readonly CatMultiplexerService _multiplexer;
        private readonly HttpPortInfo _portInfo;

        // The shutdown sends start the moment the host starts stopping. By the
        // time StopAsync runs, the other services have often used up the 2 s
        // shutdown cap, and a send made from there gets a cancelled token.
        private Task? _shutdownSends;

        // #460: while the port is busy or missing, or the radio doesn't
        // answer, a background loop keeps trying and connects on its own.
        // One initialisation at a time: the loop, the power key and Settings
        // can all ask for one.
        internal static TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
        private readonly SemaphoreSlim _initGate = new(1, 1);
        private readonly SemaphoreSlim _retryWake = new(0, 1);
        private readonly object _retryLock = new();
        private Task? _retryTask;
        private CancellationToken _appStopping;

        public RadioInitializationService(
            IServiceProvider serviceProvider,
            IHubContext<RadioHub> hubContext,
            BrowserLauncher browserLauncher,
            CatMultiplexerService multiplexer,
            HttpPortInfo portInfo,
            IHostApplicationLifetime lifetime)
        {
            _serviceProvider = serviceProvider;
            _hubContext = hubContext;
            _browserLauncher = browserLauncher;
            _multiplexer = multiplexer;
            _portInfo = portInfo;

            lifetime.ApplicationStopping.Register(() => _shutdownSends = Task.Run(ShutdownSendsAsync));
        }

        public async Task InitializeRadioAsync()
        {
            await ExecuteInitializationAsync(CancellationToken.None);
        }

        /// <summary>The page's Reconnect now key: try at once rather than at the next tick.</summary>
        public void ReconnectNow()
        {
            if (AppStatus.InitializationStatus == "complete") return;
            lock (_retryLock)
            {
                if (_retryTask is { IsCompleted: false })
                {
                    if (_retryWake.CurrentCount == 0) _retryWake.Release();
                    return;
                }
            }
            _ = Task.Run(() => ExecuteInitializationAsync(_appStopping));
        }

        private void StartRetryLoop()
        {
            lock (_retryLock)
            {
                if (_retryTask is { IsCompleted: false }) return;
                _retryTask = Task.Run(() => RetryLoopAsync(_appStopping));
            }
        }

        private async Task RetryLoopAsync(CancellationToken ct)
        {
            using var scope = _serviceProvider.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<RadioInitializationService>>();
            var settingsService = scope.ServiceProvider.GetRequiredService<ISettingsService>();
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    try { await _retryWake.WaitAsync(RetryInterval, ct); }
                    catch (OperationCanceledException) { return; }

                    var status = AppStatus.InitializationStatus;
                    if (status == "complete") return;
                    if (status is "initializing") continue;   // someone else is connecting now

                    var settings = await settingsService.GetSettingsAsync();
                    if (string.IsNullOrWhiteSpace(settings.SerialPort) || settings.SerialPort == "Not Set") continue;

                    if (!_multiplexer.IsConnected)
                    {
                        if (!await _multiplexer.ConnectAsync(settings.SerialPort, settings.BaudRate, quiet: true))
                        {
                            await ReportPortProblemAsync(_multiplexer.LastConnectFailure, settings.SerialPort);
                            continue;
                        }
                        logger.LogInformation("[RadioInitializationService] {Port} opened, connecting to the radio", settings.SerialPort);
                    }
                    else
                    {
                        // The port is open but the radio said nothing: ask it
                        // again. FA; only reads the dial; nothing transmits.
                        var fa = await _multiplexer.SendCommandAsync("FA;", "Reconnect", ct);
                        if (string.IsNullOrWhiteSpace(fa) || !fa.StartsWith("FA")) continue;
                        logger.LogInformation("[RadioInitializationService] The radio is answering on {Port}, connecting", settings.SerialPort);
                    }

                    await ExecuteInitializationAsync(ct, fromRetry: true);
                    if (AppStatus.InitializationStatus == "complete") return;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "[RadioInitializationService] Reconnect loop stopped");
            }
        }

        private async Task ReportPortProblemAsync(ConnectFailure failure, string port)
        {
            var status = ConnectFailureText.Status(failure);
            var message = ConnectFailureText.Describe(failure, port);
            if (AppStatus.InitializationStatus == status && AppStatus.InitializationMessage == message) return;
            AppStatus.InitializationStatus = status;
            AppStatus.InitializationMessage = message;
            await _hubContext.Clients.All.SendAsync("InitializationStatus", status);
        }

        private async Task ExecuteInitializationAsync(CancellationToken stoppingToken, bool fromRetry = false)
        {
            if (!await _initGate.WaitAsync(TimeSpan.FromSeconds(60), stoppingToken)) return;
            try { await ExecuteInitializationCoreAsync(stoppingToken, fromRetry); }
            finally { _initGate.Release(); }
        }

        private async Task ExecuteInitializationCoreAsync(CancellationToken stoppingToken, bool fromRetry)
        {
            ILogger<RadioInitializationService>? logger = null; // Make logger nullable
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var settingsService = scope.ServiceProvider.GetRequiredService<ISettingsService>();
                var multiplexer = _multiplexer;
                var radioStateService = scope.ServiceProvider.GetRequiredService<RadioStateService>();
                var statePersistence = scope.ServiceProvider.GetRequiredService<RadioStatePersistenceService>();
                logger = scope.ServiceProvider.GetRequiredService<ILogger<RadioInitializationService>>();

                var settings = await settingsService.GetSettingsAsync();

                // Publish the radio model before anything that can return
                // early. It is a settings fact, not something discovered by
                // talking to the radio, and the three failure paths below - no
                // COM port, COM port will not open, radio not answering FA; -
                // all used to leave it empty. Anything reading it then behaves
                // as though no radio were configured: ScopeController answers
                // "No radio model is configured, so scope control is
                // unavailable" even though Settings plainly names one, and it
                // stays that way until the application is restarted. Powering
                // the radio on after YWC is enough to trigger it.
                radioStateService.IsSingleReceiver = RadioCapabilities.IsSingleReceiver(settings.RadioModel);
                radioStateService.RadioModel = settings.RadioModel;

                // Check if COM port is configured - if not, open the setup wizard
                // (The stub radio needs no COM port.)
                if (!StubRadio.Enabled && (string.IsNullOrWhiteSpace(settings.SerialPort) || settings.SerialPort == "Not Set"))
                {
                    logger.LogWarning("[RadioInitializationService] No COM port configured - opening the setup wizard");
                    AppStatus.InitializationStatus = "error";
                    await _hubContext.Clients.All.SendAsync("ShowSettingsPage");
                    if (!Debugger.IsAttached &&
                        string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                    {
                        _browserLauncher.OpenOnce(LaunchPage.SetupAt(_portInfo.RootUrl));
                    }
                    return;
                }

                if (!fromRetry)
                    logger.LogInformation("Attempting to connect to radio on port {SerialPort} at baud {BaudRate}", settings.SerialPort, settings.BaudRate);

                bool opened;
                try
                {
                    opened = await multiplexer.ConnectAsync(settings.SerialPort, settings.BaudRate);
                }
                catch (Exception connEx)
                {
                    // COM port error (wrong port, port in use, etc.) - open the setup wizard
                    logger.LogError(connEx, "[RadioInitializationService] Failed to open COM port {SerialPort} - opening the setup wizard", settings.SerialPort);
                    AppStatus.InitializationStatus = "error";
                    await _hubContext.Clients.All.SendAsync("ShowSettingsPage");
                    if (!Debugger.IsAttached &&
                        string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                    {
                        _browserLauncher.OpenOnce(LaunchPage.SetupAt(_portInfo.RootUrl));
                    }
                    return;
                }

                if (!opened)
                {
                    // #460: the port didn't open. Access denied means another
                    // program has it, not that the radio is off, so no
                    // power-on is tried. Keep trying in the background.
                    var failure = multiplexer.LastConnectFailure;
                    logger.LogWarning("[RadioInitializationService] {Port} did not open ({Failure}). Trying again every {Seconds} s in the background.",
                        settings.SerialPort, failure, (int)RetryInterval.TotalSeconds);
                    await ReportPortProblemAsync(failure, settings.SerialPort);
                    StartRetryLoop();
                    if (!fromRetry && !Debugger.IsAttached &&
                        string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                    {
                        // The main page shows what's wrong, and connects when it clears.
                        _browserLauncher.OpenOnce(LaunchPage.At(_portInfo.RootUrl));
                    }
                    return;
                }

                logger.LogInformation("Disabling auto information...");
                await multiplexer.DisableAutoInformationAsync();

                logger.LogInformation("Sending FA; command...");
                var faResponse = await multiplexer.SendCommandAsync("FA;", "Initialization", stoppingToken);
                // The port opens with DTR and RTS low, as a radio whose PC KEYING
                // uses either line transmits while it is up. A radio with its CAT
                // RTS menu on won't answer until RTS is up, so raise RTS only and ask again.
                if ((string.IsNullOrWhiteSpace(faResponse) || !faResponse.StartsWith("FA"))
                    && multiplexer.RaiseRtsForCat())
                {
                    await Task.Delay(100, stoppingToken);
                    faResponse = await multiplexer.SendCommandAsync("FA;", "Initialization", stoppingToken);
                    if (!string.IsNullOrWhiteSpace(faResponse) && faResponse.StartsWith("FA"))
                        logger.LogWarning("[RadioInitializationService] The radio answers only with RTS raised (its CAT RTS menu is probably on). If it ever transmits on its own, check that its PC KEYING settings don't use RTS.");
                    else
                        multiplexer.LowerRtsForCat(); // RTS didn't help: don't leave it up
                }
                if (string.IsNullOrWhiteSpace(faResponse) || !faResponse.StartsWith("FA"))
                {
                    // Radio not responding - likely OFF. Attempt to power on.
                    logger.LogWarning("[RadioInitializationService] Radio not responding to FA;. Attempting to power on...");
                    await multiplexer.SendCommandAsync("PS1;", "Initialization", stoppingToken); // Power ON
                    await Task.Delay(1200, stoppingToken); // Wait for radio to power up (empirical: 1.2s)
                    logger.LogInformation("Retrying FA; after power on attempt...");
                    faResponse = await multiplexer.SendCommandAsync("FA;", "Initialization", stoppingToken);

                    if (string.IsNullOrWhiteSpace(faResponse) || !faResponse.StartsWith("FA"))
                    {
                        // Still no response, treat as OFF
                        logger.LogWarning("[RadioInitializationService] Radio still not responding after power on attempt. User can power on via UI.");
                        radioStateService.RadioPowerOn = false;
                        AppStatus.InitializationStatus = "radio_off";
                        AppStatus.InitializationMessage = ConnectFailureText.RadioNotAnswering(settings.SerialPort);
                        await _hubContext.Clients.All.SendAsync("InitializationStatus", "radio_off");
                        // #460: connect on our own when it's switched on at the radio.
                        StartRetryLoop();
                        if (fromRetry) return;

                        // Open Settings page if radio is off (the port works, so the wizard would not help)
                        if (!Debugger.IsAttached && 
                            string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                        {
                            _browserLauncher.OpenOnce($"{_portInfo.RootUrl}/Settings");
                        }
                        return;
                    }
                    else
                    {
                        logger.LogInformation("[RadioInitializationService] Radio responded to FA; after power on attempt: {Response}", faResponse);
                    }
                }

                // Radio responded - it's ON
                radioStateService.RadioPowerOn = true;
                // IsSingleReceiver and RadioModel are set above, as soon as
                // settings are read. IsSingleReceiver tells the dispatcher to
                // route P1=0 ("Fixed" on single-receiver radios) responses to
                // whichever VFO is active per VS rather than always writing to
                // *A state. See #34 R2 controls-bleed fix.
                logger.LogInformation("[RadioInitializationService] Radio responded to FA;: {Response}", faResponse);

                // Safety: force the radio into RX before doing anything else.
                // Yaesu HF rigs preserve MOX/TX state across power cycles in
                // some firmwares, so a radio powered off mid-transmit (by YWC,
                // WSJT-X via rigctld, or a stuck PTT) can come back up still
                // transmitting. If we don't clear it here, the next operation
                // happens on a live carrier.
                try
                {
                    await multiplexer.SendCommandAsync("TX0;", "Initialization", stoppingToken);
                    radioStateService.IsTransmitting = false;
                    logger.LogInformation("[RadioInitializationService] Sent TX0; safety RX-enforce on connect");
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "[RadioInitializationService] TX0; safety RX-enforce failed (non-fatal)");
                }

                // Send initialization commands and wait for DT0 response (with timeout).
                // CatMultiplexerService.InitializeRadioAsync() enforces its own internal
                // 5s wait for the DT0 response and throws TimeoutException directly if it
                // doesn't arrive (it takes no CancellationToken, so a CTS here can't touch
                // it). Some radios don't send a DT0 response at all — confirmed via
                // iu1teu's log on Issue #65: the FTDX3000 never responds to DT0;, so this
                // fired on every single connection attempt and (before this fix) the
                // TimeoutException fell through to the top-level catch-all below, aborting
                // the whole initialization and bouncing the user to Settings in a loop.
                logger.LogInformation("[RadioInitializationService] Sending full initialization sequence and waiting for DT0 (timeout 5s)...");

                try
                {
                    await multiplexer.InitializeRadioAsync();
                    logger.LogInformation("[RadioInitializationService] ✓ DT0 received, initialization sequence complete.");
                }
                catch (TimeoutException)
                {
                    logger.LogWarning("[RadioInitializationService] ⚠ Timeout waiting for DT0 response - continuing anyway");
                }

                // 2. Load persisted state from .json
                var persistedState = statePersistence.Load();
                logger.LogInformation("[RadioInitializationService] Persisted values before initialization: " +
                    "ModeA={ModeA}, ModeB={ModeB}, Power={Power}, AntennaA={AntennaA}, AntennaB={AntennaB}, MicGain={MicGain}",
                    persistedState.ModeA, persistedState.ModeB, persistedState.Power, persistedState.AntennaA, persistedState.AntennaB, persistedState.MicGain);

                // 3. Send only non-empty/non-zero values to the radio (parallelized)
                var stateTasks = new List<Task>();
                // Mode (MD) is deliberately NOT restored from persisted state on
                // connect (Issue #38, SP3L-Jacek 2026-06-18). The radio is the
                // source of truth: if the operator changed mode on the front
                // panel while YWC was closed, restoring YWC's last-saved value
                // would silently overwrite their setting.
                // The MD0;/MD1; queries (sent during InitializeRadioAsync's
                // fast burst, and again in readQueries below) populate YWC's UI
                // with whatever the radio currently has. Same anti-pattern as
                // RF Power (#35), MIC GAIN / Speech Processor / PROC LEVEL (#16).
                // Antenna (AN) is deliberately NOT restored from persisted state on
                // connect (radio wins). AN0;/AN1; are sent during InitializeRadioAsync's
                // fast burst and re-polled every fourth meter cycle by MeterPollingService,
                // so the radio's actual selection is reflected without YWC overwriting it.
                // Restore AF Gain — only on dual-receiver radios. On
                // single-receiver the radio is the source of truth (same
                // precedent as Mode #38, RF Power #35, MIC Gain #16); the
                // AG0;/AG1; readQueries and ping-pong AG0; populate the UI.
                if (!radioStateService.IsSingleReceiver)
                {
                    if (persistedState.AfGainA > 0 && persistedState.AfGainA <= 255)
                    {
                        stateTasks.Add(multiplexer.SendCommandAsync($"AG0{persistedState.AfGainA:D3};", "Initialization", stoppingToken)
                            .ContinueWith(t => { if (!t.IsFaulted) radioStateService.AfGainA = persistedState.AfGainA; }));
                    }
                    if (persistedState.AfGainB > 0 && persistedState.AfGainB <= 255)
                    {
                        stateTasks.Add(multiplexer.SendCommandAsync($"AG1{persistedState.AfGainB:D3};", "Initialization", stoppingToken)
                            .ContinueWith(t => { if (!t.IsFaulted) radioStateService.AfGainB = persistedState.AfGainB; }));
                    }
                }
                // MIC GAIN, Speech Processor ON/OFF, and PROC LEVEL are
                // deliberately NOT restored from persisted state on connect
                // (Issue #16, SP3L-Jacek 2026-06-04). These three values
                // directly affect TX audio quality and are normally tuned
                // physically on the radio for optimal sound — a fresh YWC
                // install was writing its default `50` / `50` / off back to
                // the radio, blowing away the operator's carefully-set
                // MIC GAIN=33 / PROC LEVEL=100. The radio is the source of
                // truth: the `MG;`, `PR;`, `PL;` queries in `readQueries`
                // below will populate YWC's UI with whatever the radio
                // actually has. If the user changes a value via the YWC
                // slider afterwards, that sends the command to the radio
                // and the radio's state changes accordingly.
                // IF Width is read from the radio on connect (SH queries below) — not written here.
                // IF Shift is also deliberately NOT restored from persisted state
                // on connect (Issue #41, SP3L-Jacek 2026-06-18). Same anti-pattern
                // as Mode / RF Power / MIC Gain. The IS0;/IS1; queries below
                // populate YWC's UI with the radio's actual current values.
                await Task.WhenAll(stateTasks);

                // 4. Read actual radio state (frequencies, band, etc.) before marking initialized
                logger.LogInformation("[RadioInitializationService] Reading actual radio state...");

                // Query VFO A frequency
                var faFreqResponse = await multiplexer.SendCommandAsync("FA;", "Initialization", stoppingToken);
                if (!string.IsNullOrWhiteSpace(faFreqResponse) && faFreqResponse.StartsWith("FA"))
                {
                    var freqStr = faFreqResponse.Substring(2).TrimEnd(';');
                    if (freqStr.Length is 8 or 9)
                        radioStateService.FrequencyDigits = freqStr.Length;
                    if (int.TryParse(freqStr, out int freqHz))
                    {
                        radioStateService.FrequencyA = freqHz;
                        logger.LogInformation("[RadioInitializationService] VFO A frequency: {FreqHz} Hz", freqHz);
                    }
                }

                // Query VFO B frequency  
                var fbFreqResponse = await multiplexer.SendCommandAsync("FB;", "Initialization", stoppingToken);
                if (!string.IsNullOrWhiteSpace(fbFreqResponse) && fbFreqResponse.StartsWith("FB"))
                {
                    var freqStr = fbFreqResponse.Substring(2).TrimEnd(';');
                    if (freqStr.Length is 8 or 9)
                        radioStateService.FrequencyDigits = freqStr.Length;
                    if (int.TryParse(freqStr, out int freqHz))
                    {
                        radioStateService.FrequencyB = freqHz;
                        logger.LogInformation("[RadioInitializationService] VFO B frequency: {FreqHz} Hz", freqHz);
                    }
                }

                // Query TX VFO (FT0 = VFO A is TX, FT1 = VFO B is TX)
                var ftResponse = await multiplexer.SendCommandAsync("FT;", "Initialization", stoppingToken);
                if (!string.IsNullOrWhiteSpace(ftResponse) && ftResponse.StartsWith("FT"))
                {
                    var txVfoStr = ftResponse.Substring(2).TrimEnd(';');
                    if (int.TryParse(txVfoStr, out int txVfo))
                    {
                        radioStateService.TxVfo = txVfo;
                        logger.LogInformation("[RadioInitializationService] TX VFO: {TxVfo} ({VfoName})", txVfo, txVfo == 0 ? "VFO A" : "VFO B");
                    }
                }

                // Query Split mode (ST0=off, ST1=on, ST2=on+5kHz). The FTDX3000
                // and FT-991A have no ST: split there is TX on B, which FT has
                // just told us - the same rule the Split button uses for them.
                if (RadioCapabilities.SplitViaFtOnly(settings.RadioModel))
                {
                    radioStateService.SplitMode = radioStateService.TxVfo == 1 ? 1 : 0;
                }
                else if (await multiplexer.SendCommandAsync("ST;", "Initialization", stoppingToken) is string stResponse
                    && !string.IsNullOrWhiteSpace(stResponse) && stResponse.StartsWith("ST"))
                {
                    if (int.TryParse(stResponse.Substring(2, 1), out int splitMode))
                    {
                        radioStateService.SplitMode = splitMode;
                        logger.LogInformation("[RadioInitializationService] Split mode: {SplitMode}", splitMode);
                    }
                }

                // Query VS (VFO Select) — which VFO is the active operating
                // (RX) VFO. Required for the single-receiver normal-mode
                // greying to flip when the user presses A/B on the radio's
                // front panel. See #34 R2 / dispatcher VS case.
                // The FT-991A has no VS (RadioCapabilities.CanSelectRxVfo).
                if (RadioCapabilities.CanSelectRxVfo(settings.RadioModel))
                    await multiplexer.SendCommandAndDispatchAsync("VS;", "Initialization", stoppingToken);

                // The FTX-1 transmits on the side in use; split is anything else.
                if (RadioCapabilities.IsFtx1(settings.RadioModel))
                    radioStateService.SplitMode = radioStateService.TxVfo != radioStateService.ActiveVfo ? 1 : 0;

                // Query RX/TX clarifier on/off state (all models)
                var rtResponse = await multiplexer.SendCommandAsync("RT;", "Initialization", stoppingToken);
                if (!string.IsNullOrWhiteSpace(rtResponse) && rtResponse.StartsWith("RT"))
                {
                    if (int.TryParse(rtResponse.Substring(2, 1), out int rtVal))
                        radioStateService.RxClarOn = rtVal == 1;
                }
                var xtResponse = await multiplexer.SendCommandAsync("XT;", "Initialization", stoppingToken);
                if (!string.IsNullOrWhiteSpace(xtResponse) && xtResponse.StartsWith("XT"))
                {
                    if (int.TryParse(xtResponse.Substring(2, 1), out int xtVal))
                        radioStateService.TxClarOn = xtVal == 1;
                }

                // For FTdx10/FT-710: read per-VFO clarifier offsets via CF.
                // Read form is CF P1 P2 P3; — P1 0=MAIN/1=SUB, P2 is fixed at 0,
                // P3 1=offset. So VFO B is CF101;, not CF011;: the old CF011;
                // set P2=1, which the manual does not define, and it addressed
                // VFO A a second time rather than VFO B. These must also go
                // through SendCommandAndDispatchAsync — SendCommandAsync returns
                // the answer without dispatching it, so with the plain call the
                // radio replied and nothing ever read the reply. (2026-08-17)
                if (settings.RadioModel is "FTdx10" or "FT-710" or "FTX-1")
                {
                    await multiplexer.SendCommandAndDispatchAsync("CF001;", "Initialization", stoppingToken);
                    await multiplexer.SendCommandAndDispatchAsync("CF101;", "Initialization", stoppingToken);
                }

                // Read actual radio state — all dispatcher-handled commands.
                // These overwrite any defaults or persisted values with what the radio actually has.
                var readQueries = new[]
                {
                    // Mode (#38 — added 2026-06-18 to ensure mode is always read
                    // from the radio after the persisted-mode write was removed)
                    "MD0;", "MD1;",          // Mode A/B
                    // IF / filter
                    // SH is read with "SH{vfo};" — NOT "SH{vfo}0;". The leading-
                    // zero form "SH00;" / "SH10;" is interpreted by Yaesu radios
                    // as a SET-to-zero on that VFO, which is silently ignored
                    // (or worse). Reported as #40 by SP3L-Jacek 2026-06-18.
                    "SH0;", "SH1;",          // IF Width A/B
                    "IS0;", "IS1;",          // IF Shift A/B (#41 — was being
                                             //   overwritten with persisted value
                                             //   in stateTasks, now read instead)
                    // Receive controls A
                    "GT0;",                  // AGC A
                    "PA0;",                  // IPO/AMP A
                    "RA0;",                  // Attenuator A
                    "NR0;",                  // Noise Reduction A
                    "RL0;",                  // NR Level / DNR algorithm A (#47)
                    "NB0;",                  // Noise Blanker A
                    "NL0;",                  // NB Level A
                    "BC0;",                  // Auto Notch A
                    // Receive controls B
                    "GT1;",                  // AGC B
                    "PA1;",                  // IPO/AMP B
                    "RA1;",                  // Attenuator B
                    "NR1;",                  // Noise Reduction B
                    "RL1;",                  // NR Level / DNR algorithm B (#47)
                    "NB1;",                  // Noise Blanker B
                    "NL1;",                  // NB Level B
                    "BC1;",                  // Auto Notch B
                    // Manual Notch (#46 — never queried before, default 1000 Hz / OFF
                    // was shown regardless of radio state).
                    // BP{vfo}0{xxx}; reads the on/off; BP{vfo}1{xxx}; reads the
                    // frequency. The radio responds with the full BP message
                    // including parameter and value.
                    "BP00;", "BP01;",        // Manual Notch on/off + freq, VFO A
                    "BP10;", "BP11;",        // Manual Notch on/off + freq, VFO B
                    // Contour (#39 — never queried before, persisted value was
                    // always shown). CO command has four sub-parameters per VFO:
                    // 0=Contour on/off, 1=Contour freq, 2=APF on/off, 3=APF freq.
                    "CO00;", "CO01;", "CO02;", "CO03;",   // Contour + APF, VFO A
                    "CO10;", "CO11;", "CO12;", "CO13;",   // Contour + APF, VFO B
                    // RF Gain / Squelch
                    "RG0;", "RG1;",
                    "SQ0;", "SQ1;",
                    // Audio / TX
                    "AG0;", "AG1;",          // AF Gain A/B
                    "MG;",                   // MIC Gain
                    "PR;",                   // Speech Processor on/off
                    "PL;",                   // Processor Level
                    "PC;",                   // RF Power (Issue #35) — radio is
                                             //   source of truth on connect
                    "ML0;", "ML1;",          // Monitor on/off / level
                    // Front-panel METER SW selection. Needed so the FTdx101
                    // meter restores put back the operator's own pair rather
                    // than falling back to the POW+ALC default. Note that is
                    // both restores, not just this service's shutdown one:
                    // MeterPollingService returns the panel 10 s after TX
                    // goes idle using the same expression, so without this
                    // read the operator's pair was overwritten after the
                    // first over of every session. This
                    // used to live in CatMultiplexerService.GetInitialValues(),
                    // but that method's only call site was deleted on
                    // 2026-02-22 (5d83175, "Fixed initialization hang") and it
                    // was dead code from then until its removal on 2026-08-17 —
                    // so MS; had not actually been sent for months, and
                    // RadioMeterSelection was always null on a fresh start.
                    // Harmless on the other models:
                    // MS is a documented read on FTdx10 / FT-710 / FTDX3000,
                    // the dispatcher stores it verbatim, and only the FTdx101
                    // branch ever replays it.
                    "MS;",                   // METER SW (front-panel meter pair)
                    // CW
                    "KP;",                   // CW Pitch
                    "KS;",                   // CW Speed
                    "BI;",                   // CW Break-in mode
                    "SD;",                   // CW Break-in delay
                    // VOX
                    "VX;",                   // VOX on/off
                    "VG;",                   // VOX Gain
                    "VD;",                   // VOX Delay
                    // FM repeater CTCSS. MAIN only for both: CtcssMode and
                    // CtcssTone are single state properties, so reading SUB
                    // (CT1; / CN10;) would immediately overwrite MAIN's value
                    // with the sub receiver's. Neither was ever read before, so
                    // the FM panel showed its defaults no matter what the radio
                    // was actually set to. Read forms are CT P1; and
                    // CN P1 P2; — see CAT manual p.8. (2026-08-17)
                    "CT0;",                  // CTCSS mode, MAIN
                    "CN00;",                 // CTCSS tone number, MAIN
                };
                foreach (var q in CatCommands.ForModel(readQueries, settings.RadioModel))
                    await multiplexer.SendCommandAndDispatchAsync(q, "Initialization", stoppingToken);

                // Which receivers are on or muted.
                if (RadioCapabilities.CanMuteReceivers(settings.RadioModel))
                    await multiplexer.SendCommandAndDispatchAsync("FR;", "Initialization", stoppingToken);

                // CW BK-IN TYPE (Semi/Full) is a menu item, not part of BI.
                // Read after BI; so the dispatcher can combine the two. Only
                // where the address is confirmed - see CwBreakInCodes.
                if (CwBreakInCodes.BkInTypeExAddress(settings.RadioModel) is string bkTypeAddr)
                    await multiplexer.SendCommandAndDispatchAsync($"EX{bkTypeAddr};", "Initialization", stoppingToken);

                // CW WEIGHT, which CW Send times its pieces by - see CwWeightCodes.
                if (CwWeightCodes.ExAddress(settings.RadioModel) is string weightAddr)
                    await multiplexer.SendCommandAndDispatchAsync($"EX{weightAddr};", "Initialization", stoppingToken);

                // AMC output level and PROC TYPE: together they say what the
                // radio's PROC knob is setting - see AmcCodes.
                if (AmcCodes.ProcTypeExAddress(settings.RadioModel) is string procTypeAddr)
                {
                    await multiplexer.SendCommandAndDispatchAsync("AO;", "Initialization", stoppingToken);
                    await multiplexer.SendCommandAndDispatchAsync($"EX{procTypeAddr};", "Initialization", stoppingToken);
                }

                // 4b. Single-receiver "ping-pong" -- read the OTHER VFO's
                // P1=0-Fixed receive controls so YWC has both *A and *B
                // populated. Without this, the inactive panel shows defaults
                // (Jacek SP3L #34 pre5 — his proposed fix). Skipped on
                // dual-receiver since FTdx101 reports per-VFO via P1. Skipped
                // too where there is no VS to switch with (FT-991A): the
                // re-reads would all land in the same VFO's slot again.
                if (radioStateService.IsSingleReceiver && RadioCapabilities.CanSelectRxVfo(settings.RadioModel))
                {
                    var origVfo = radioStateService.ActiveVfo;
                    var otherVfo = 1 - origVfo;
                    logger.LogInformation(
                        "[RadioInitializationService] Single-receiver ping-pong: temporarily switching to VFO {Other} to read its stored receive controls",
                        otherVfo == 0 ? "A" : "B");

                    await _hubContext.Clients.All.SendAsync(
                        "VoiceStatusUpdate",
                        new { State = "ReadingRadioSettings", Message = $"Reading VFO {(otherVfo == 0 ? "A" : "B")} settings…" },
                        stoppingToken);
                    await _hubContext.Clients.All.SendAsync(
                        "RadioInfoStatus",
                        $"Reading VFO {(otherVfo == 0 ? "A" : "B")} settings…",
                        stoppingToken);

                    // Switch active VFO. The dispatcher's VS case updates
                    // RadioStateService.ActiveVfo synchronously when the
                    // response is dispatched.
                    await multiplexer.SendCommandAndDispatchAsync($"VS{otherVfo};", "Initialization", stoppingToken);
                    await Task.Delay(150, stoppingToken); // settle

                    // Re-query the P1=0-Fixed receive controls. Each response
                    // routes through SetPerVfo's 300 ms buffer; by the time
                    // the buffer flushes, ActiveVfo is still = otherVfo, so
                    // they land in the right slot.
                    foreach (var q in CatCommands.ForModel(CatCommands.SingleReceiverPerVfoQueries, settings.RadioModel))
                        await multiplexer.SendCommandAndDispatchAsync(q, "Initialization", stoppingToken);

                    // Wait for the buffered dispatches to drain (BufferDelayMs
                    // in CatMessageDispatcher = 300 ms) plus a little headroom.
                    await Task.Delay(400, stoppingToken);

                    // Swap back to the original VFO.
                    await multiplexer.SendCommandAndDispatchAsync($"VS{origVfo};", "Initialization", stoppingToken);
                    await Task.Delay(150, stoppingToken);

                    // Drain any belated broadcasts from the swap-back so they
                    // land in origVfo's slot before we mark init complete.
                    await Task.Delay(400, stoppingToken);

                    await _hubContext.Clients.All.SendAsync(
                        "RadioInfoStatus", "", stoppingToken);

                    logger.LogInformation(
                        "[RadioInitializationService] Ping-pong complete; both VFOs' receive-control state populated.");
                }

                // 5. Set IsInitialized = true FIRST to allow property changes to be persisted and broadcast
                radioStateService.IsInitialized = true;

                // Derive bands from the actual frequencies (must be AFTER IsInitialized = true)
                var bandA = radioStateService.GetBandFromFrequency(radioStateService.FrequencyA);
                var bandB = radioStateService.GetBandFromFrequency(radioStateService.FrequencyB);
                logger.LogInformation("[RadioInitializationService] Calculated bands from frequencies: A={BandA} ({FreqA} Hz), B={BandB} ({FreqB} Hz)",
                    bandA, radioStateService.FrequencyA, bandB, radioStateService.FrequencyB);

                radioStateService.SetBand("A", bandA);
                radioStateService.SetBand("B", bandB);
                logger.LogInformation("[RadioInitializationService] Bands set: A={BandA}, B={BandB}", bandA, bandB);

                // Backfill per-band antenna profiles when empty. Older
                // appsettings.user.json files have BandProfile entries that
                // pre-date the per-band antenna feature (Antenna="" by default)
                // — without this, users would see Antenna fields stay empty
                // until they manually clicked an antenna button on each band.
                // We only fill if Antenna is empty, never overwriting an
                // existing valid selection.
                try
                {
                    var profilesChanged = false;
                    if (!string.IsNullOrEmpty(bandA) && !string.IsNullOrEmpty(radioStateService.AntennaA))
                    {
                        if (!settings.BandProfilesA.TryGetValue(bandA, out var profA))
                            profA = new BandProfile();
                        if (string.IsNullOrEmpty(profA.Antenna))
                        {
                            profA.Antenna = radioStateService.AntennaA!;
                            settings.BandProfilesA[bandA] = profA;
                            profilesChanged = true;
                        }
                    }
                    if (!string.IsNullOrEmpty(bandB) && !string.IsNullOrEmpty(radioStateService.AntennaB))
                    {
                        if (!settings.BandProfilesB.TryGetValue(bandB, out var profB))
                            profB = new BandProfile();
                        if (string.IsNullOrEmpty(profB.Antenna))
                        {
                            profB.Antenna = radioStateService.AntennaB!;
                            settings.BandProfilesB[bandB] = profB;
                            profilesChanged = true;
                        }
                    }
                    if (profilesChanged)
                    {
                        await settingsService.SaveSettingsAsync(settings);
                        logger.LogInformation("[RadioInitializationService] Backfilled empty Antenna fields for current bands (A={BandA}/Ant{AntA}, B={BandB}/Ant{AntB})",
                            bandA, radioStateService.AntennaA, bandB, radioStateService.AntennaB);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "[RadioInitializationService] Per-band antenna backfill failed (non-fatal)");
                }

                // 6. Enable auto information
                await multiplexer.EnableAutoInformationAsync();

                // 7. (Formerly) "Use USB audio for DATA modes" auto-config.
                // Removed 2026-06-01 after RealTerm testing confirmed the EX command
                // addresses we were sending were not REAR SELECT — they wrote a value
                // to some other menu item that happens to exist at 010416 etc.
                // The radio menu (071 REAR SELECT on FTdx101) must be set to USB
                // manually. See USER_MANUAL §15 (FAQ) for the user-facing note.

                logger.LogInformation("[RadioInitializationService] ✓ Radio connected, initialized, and Auto Information streaming enabled");
                radioStateService.IsConnected = true;
                AppStatus.InitializationStatus = "complete";
                AppStatus.InitializationMessage = null;
                logger.LogInformation("[RadioInitializationService] InitializationStatus set to complete");
                await _hubContext.Clients.All.SendAsync("InitializationStatus", "complete");

                // Initialize VC Tune preselector module in the background so it
                // never delays the "complete" status or the browser opener.
                // VCTuneModule.InitializeAsync sends VT CAT commands; if the radio
                // is slow to respond those round-trips must not block this path.
                if (RadioCapabilities.SupportsVCTuneMain(settings.RadioModel))
                {
                    var vcTune = _serviceProvider.GetRequiredService<VCTuneModule>();
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(1500); // let AutoInfo streaming settle first
                        try
                        {
                            await vcTune.InitializeAsync(CancellationToken.None);
                        }
                        catch (Exception ex)
                        {
                            // VCTuneModule logs internally; swallow here so the
                            // fire-and-forget task never becomes an unobserved exception.
                            _ = ex;
                        }
                    });
                }

                // On success, open main page only in Production and not under debugger
                if (!Debugger.IsAttached && 
                    string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                {
                    _browserLauncher.OpenOnce(LaunchPage.At(_portInfo.RootUrl));
                }
            }
            catch (Exception ex)
            {
                AppStatus.InitializationStatus = "error";
                logger?.LogError(ex, "[RadioInitializationService] Radio initialization failed");
                await _hubContext.Clients.All.SendAsync("InitializationStatus", "error");
                await _hubContext.Clients.All.SendAsync("ShowSettingsPage");

                // On failure, open the setup wizard only in Production and not under debugger
                if (!Debugger.IsAttached &&
                    string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Production", StringComparison.OrdinalIgnoreCase))
                {
                    _browserLauncher.OpenOnce(LaunchPage.SetupAt(_portInfo.RootUrl));
                }
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _appStopping = stoppingToken;
            try
            {
                await ExecuteInitializationAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                // Prevent app crash - log the error and set status
                Console.WriteLine($"[RadioInitializationService] Fatal error: {ex.Message}");
                AppStatus.InitializationStatus = "error";

                // Try to open the setup wizard even if initialization completely failed
                try
                {
                    _browserLauncher.OpenOnce(LaunchPage.SetupAt(_portInfo.RootUrl));
                }
                catch { /* Ignore browser launch errors */ }
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            // Log-fence so we can see in the console exactly which stage of
            // shutdown stalls if anything ever hangs in here.
            using var scopeForLogger = _serviceProvider.CreateScope();
            var logger = scopeForLogger.ServiceProvider.GetService<ILogger<RadioInitializationService>>();
            logger?.LogInformation("[RadioInit] StopAsync entered");

            // Normally already running since ApplicationStopping; let it finish
            // before the port closes.
            await (_shutdownSends ?? ShutdownSendsAsync());

            logger?.LogInformation("[RadioInit] Disconnecting multiplexer");
            await _multiplexer.DisconnectAsync();
            logger?.LogInformation("[RadioInit] Multiplexer disconnected, calling base.StopAsync");
            await base.StopAsync(cancellationToken);
            logger?.LogInformation("[RadioInit] StopAsync complete");
        }

        /// <summary>
        /// The last CAT YWC sends: TX0;, the FTdx101 meter restore, then PS0;
        /// if the operator has PowerOffAtExit set. Each is best-effort with
        /// its own 1 s timeout so a hung send can't stall host shutdown.
        /// </summary>
        private async Task ShutdownSendsAsync()
        {
            using var scopeForLogger = _serviceProvider.CreateScope();
            var logger = scopeForLogger.ServiceProvider.GetService<ILogger<RadioInitializationService>>();

            // Safety: send TX0; before disconnecting so YWC never leaves the
            // radio in transmit. Some Yaesu firmwares preserve MOX/TX state
            // across power cycles, so a shutdown mid-transmit could otherwise
            // result in the radio coming back up still keying.
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                await _multiplexer.SendCommandAsync("TX0;", "RadioInit-Shutdown", cts.Token);
                logger?.LogInformation("[RadioInit] TX0; safety RX-enforce sent on shutdown");
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "[RadioInit] TX0; on shutdown failed — non-fatal");
            }

            // FTdx101 meter restore (discussion #6, F1ubw). MeterPollingService
            // borrows the radio's front-panel meter pair (MS13 = Comp + SWR) for
            // the duration of each transmission as the RM0 read workaround; if YWC
            // quits mid-borrow, without this restore the operator is left staring
            // at Comp + SWR until they power-cycle the radio or hit METER.
            //
            // Restores the operator's own selection when YWC has seen one (from the
            // MS; read at init or an auto-info push), falling back to the radio's
            // default POW + ALC pair otherwise — which is what this always sent
            // before the selection was tracked.
            //
            // Only FTdx101MP/D borrow the meters; other radios never touch MS.
            ApplicationSettings? settings = null;
            var radioStateService = scopeForLogger.ServiceProvider.GetRequiredService<RadioStateService>();
            try
            {
                var settingsService = scopeForLogger.ServiceProvider.GetRequiredService<ISettingsService>();
                settings = await settingsService.GetSettingsAsync();
                if (settings.RadioModel is "FTdx101MP" or "FTdx101D")
                {
                    var restore = radioStateService.RadioMeterSelection
                                  ?? CatCommands.DefaultFtdx101MeterSelection;
                    logger?.LogInformation("[RadioInit] Sending MS{Restore} to restore FTdx101 front-panel meters", restore);
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    await _multiplexer.SendCommandAsync(
                        $"MS{restore};", "RadioInit-Shutdown", cts.Token);
                    logger?.LogInformation("[RadioInit] Meter restore send completed");
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "[RadioInit] Meter restore send failed — non-fatal");
            }

            // PowerOffAtExit: switch the radio off last, after TX0; and the
            // meter restore. Not for Settings' Restart Now, which relaunches.
            if (settings?.PowerOffAtExit == true && !AppLifecycle.RestartRequested && radioStateService.IsConnected)
            {
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    await _multiplexer.SendCommandAsync("PS0;", "RadioInit-Shutdown", cts.Token);
                    radioStateService.RadioPowerOn = false;
                    logger?.LogInformation("[RadioInit] PS0; sent - radio switched off on exit");
                }
                catch (Exception ex)
                {
                    logger?.LogWarning(ex, "[RadioInit] PS0; on exit failed — non-fatal");
                }
            }
        }
    }
}