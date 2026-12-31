namespace Yaesu_Web_Control.Models
{
    public class ApplicationSettings
    {
        // Connection Settings
        public string SerialPort { get; set; } = "COM3";
        public int BaudRate { get; set; } = 38400;

        // Delay between meter-poll cycles in milliseconds. Lower gives a faster
        // S-meter but increases CAT traffic on a bus shared with rigctld/WSJT-X.
        // Valid range: 50–1000. Default 200.
        public int MeterPollIntervalMs { get; set; } = 200;
        public string WebAddress { get; set; } = "0.0.0.0"; // Bind to all interfaces

        /// <summary>
        /// Set after the one-time startup migration that resets any pre-existing
        /// non-0.0.0.0 WebAddress (which was previously ignored) back to 0.0.0.0,
        /// and on every Settings save thereafter so user choices persist.
        /// </summary>
        public bool WebAddressMigrated { get; set; } = false;

        // HTTP port the web server listens on. Default 8080. If that port is
        // already in use, the app tries 8081…8089 in turn at startup and uses
        // the first one that's free. User can pin a specific port here if they
        // know 8080 always clashes on their machine (e.g. Plex, Jenkins).
        public int HttpPort { get; set; } = 8080;

        /// <summary>
        /// When true (default), the host exits ~30s after the last heartbeating
        /// browser tab disconnects. Set false to keep the process running with
        /// no browser connected (useful on macOS console hosts and headless shacks).
        /// </summary>
        public bool AutoShutdownWhenNoBrowsers { get; set; } = true;

        /// <summary>
        /// When true, YWC sends PS0; as it closes (tray Exit or the no-browser
        /// auto-shutdown), switching the radio off. Settings' Restart Now leaves
        /// it on. Off by default.
        /// </summary>
        public bool PowerOffAtExit { get; set; } = false;

        /// <summary>
        /// The high SWR / high ALC pop-up on every page (Discussion #257).
        /// On by default: it only appears while transmitting into a bad load
        /// or overdriving a data mode, which is exactly when to be told.
        /// SWR limit is a ratio (1.5-5.0); the ALC limit is a percentage of
        /// the meter's scale (10-100) and is only watched in DATA and PSK
        /// modes. See core Services/TxAlert/TxAlertMonitor.
        /// </summary>
        public bool TxAlertEnabled { get; set; } = true;
        public double TxAlertSwrLimit { get; set; } = 2.5;
        public bool TxAlertAlcEnabled { get; set; } = true;
        public double TxAlertAlcPercent { get; set; } = 50;

        /// <summary>
        /// Send transmit off when the SWR goes over the limit (1.5-5.0),
        /// whichever program keyed the radio. On at 3.0 by default, so a
        /// settings file from an older version gets it too. The setup wizard
        /// asks for it. See core Services/TxSafety/SwrStop.
        /// </summary>
        public bool SwrStopEnabled { get; set; } = true;
        public double SwrStopLimit { get; set; } = 3.0;

        /// <summary>
        /// The TCP CAT port for N1MM Logger+ (Services/N1mm/N1mmCatServer).
        /// Off by default: it passes N1MM's commands, transmit included, to
        /// the radio. Port 1024-65535. AllowNetwork listens on every
        /// interface instead of this PC only, for N1MM on another PC.
        /// </summary>
        public bool N1mmCatServerEnabled { get; set; } = false;
        public int N1mmCatServerPort { get; set; } = 4535;
        public bool N1mmCatServerAllowNetwork { get; set; } = false;

        /// <summary>
        /// Lets programs on other PCs use the rigctld port (4532). Off by
        /// default: rigctld can key the transmitter, so only programs on this
        /// PC may connect unless this is on. Ignored in Docker.
        /// </summary>
        public bool RigctldAllowNetwork { get; set; } = false;

        /// <summary>
        /// The port for HRD Logbook (Services/Hrd/HrdServer): YWC answers as
        /// HRD Rig Control's IP server, frequency and mode only, never
        /// transmit. Off by default. 7809 is Rig Control's own port.
        /// AllowNetwork listens on every interface instead of this PC only.
        /// </summary>
        public bool HrdServerEnabled { get; set; } = false;
        public int HrdServerPort { get; set; } = 7809;
        public bool HrdServerAllowNetwork { get; set; } = false;

        /// <summary>
        /// The link to N3FJP's Amateur Contact Log (Services/AcLog/AcLogClient):
        /// YWC connects to N3FJP's TCP API and sends the radio's frequency and
        /// mode; a spot clicked in N3FJP tunes the radio. Off by default.
        /// 1100 is N3FJP's default API port; the host is where N3FJP runs.
        /// </summary>
        public bool AcLogEnabled { get; set; } = false;
        public string AcLogHost { get; set; } = "127.0.0.1";
        public int AcLogPort { get; set; } = 1100;
        /// <summary>
        /// Each QSO WSJT-X logs goes to N3FJP too (ADDADIFRECORD), while the
        /// N3FJP link is on. On by default: YWC holds WSJT-X's UDP port, so
        /// N3FJP can't hear WSJT-X itself. Untick if another program (JTAlert,
        /// GridTracker) already logs them to N3FJP, or they'll go in twice.
        /// </summary>
        public bool AcLogSendWsjtxQsos { get; set; } = true;
        /// <summary>
        /// A clicked spot's call goes into N3FJP's Call box (Rick W2JAZ,
        /// 2026-12-11), while the N3FJP link is on. N3FJP follows the radio
        /// for frequency and mode, and the click has already tuned the radio.
        /// </summary>
        public bool AcLogSendSpotCalls { get; set; } = true;

        /// <summary>
        /// The DXKeeper link (Services/DxKeeper/DxKeeperClient): each QSO WSJT-X
        /// logs goes into DXLab DXKeeper through its TCP port (DXKeeper,
        /// Configuration, Defaults, Network Service). Off by default. 52001 is
        /// DXKeeper's port with DXLab's default base port 52000.
        /// </summary>
        public bool DxKeeperEnabled { get; set; } = false;
        public string DxKeeperHost { get; set; } = "127.0.0.1";
        public int DxKeeperPort { get; set; } = 52001;

        /// <summary>
        /// Stand in for DXLab Commander (Services/DxLab/DxLabCommanderService):
        /// YWC answers to Commander's DDE name, so DXKeeper and SpotCollector
        /// get the radio's frequency and mode from YWC while it holds the COM
        /// port (Rick W2JAZ, 2026-12-08: a 20 m CW QSO logged as 40 m).
        /// Windows only. Off by default; real Commander must not be running.
        /// </summary>
        public bool DxLabCommanderEnabled { get; set; } = false;

        /// <summary>Let DXLab tune the radio through the stand-in (a spot
        /// clicked in SpotCollector, Commander's QSY). Frequency and mode only.</summary>
        public bool DxLabCommanderAllowTune { get; set; } = true;

        /// <summary>Put a spot clicked in YWC into DXKeeper's Capture window
        /// (DXKeeper's newentry, as SpotCollector does), while the stand-in is on.</summary>
        public bool DxKeeperSendSpotCalls { get; set; } = true;

        /// <summary>
        /// The spot feed for N1MM's telnet window (Services/N1mm/N1mmSpotFeed):
        /// calls clicked in the CW Reader, and the DX cluster's spots when
        /// RelayCluster is on, land in N1MM's band map. Off by default. Uses
        /// N1mmCatServerAllowNetwork too.
        /// </summary>
        public bool N1mmSpotFeedEnabled { get; set; } = false;
        public int N1mmSpotFeedPort { get; set; } = 7373;
        public bool N1mmSpotFeedRelayCluster { get; set; } = true;

        /// <summary>
        /// A clicked DX spot's call goes to Log4OM's callsign box through its
        /// UDP Remote Control interface (Services/Loggers/LoggerCallsignService;
        /// Rick W2JAZ, 2026-12-06). Off by default. Log4OM follows frequency
        /// and mode through rigctld already.
        /// </summary>
        public bool Log4omCallsignEnabled { get; set; } = false;
        public string Log4omHost { get; set; } = "127.0.0.1";
        public int Log4omPort { get; set; } = 2241;

        /// <summary>
        /// When true, the SDR workers stop about 3 s after the last browser
        /// disconnects, so another program can open the SDR straight away,
        /// and start again when a browser reconnects. Default false: the SDRs
        /// keep running until the host itself exits (Discussion #171, Bruce).
        /// </summary>
        public bool ReleaseSdrWhenBrowsersClose { get; set; } = false;

        /// <summary>
        /// When true (default), the host opens the default browser to the control
        /// panel URL once after Kestrel starts. Set false to start quietly —
        /// open the UI from the system tray / menu bar, or browse to the URL
        /// yourself. Docker / containers always skip auto-open regardless.
        /// </summary>
        public bool OpenBrowserOnStartup { get; set; } = true;

        /// <summary>
        /// FTdx101 only: selecting the other VFO also mutes the receiver that was
        /// left and switches on the one selected (SoundFollowsVfoService).
        /// </summary>
        public bool SoundFollowsVfo { get; set; } = false;

        // The view last opened (an AppViews key: "classic", "experimental",
        // "radio" or "rtty-contest"). Written when one of those pages loads;
        // read by /start, which the app opens at start-up and from the tray,
        // so the operator lands back where they were. Classic until then.
        public string LastView { get; set; } = AppViews.Classic;

        public string RadioModel { get; set; } = "FTdx101MP"; // MP = dual receiver, D = single receiver

        /// <summary>
        /// When true, the log file records Debug as well as Information — every
        /// CAT command sent, every reply received, every state save and every
        /// browser status poll. Default OFF: on a live radio that is ~85,000
        /// extra lines and ~12 MB a day, almost none of which anyone ever reads.
        ///
        /// The normal log is NOT switched off by this, only trimmed. An
        /// opt-in-only log is never present for the first occurrence of an
        /// intermittent fault, which is the occurrence that gets reported.
        ///
        /// Applied live via <see cref="Services.LogLevelController"/> — no
        /// restart, because restarting to enable logging can destroy the state
        /// that caused the bug.
        /// </summary>
        public bool DetailedLogging { get; set; } = false;


        // External Applications - Command Lines.
        // RULE: paths containing spaces MUST be wrapped in double quotes; any
        // text after the closing quote (or after the first space, for unquoted
        // paths) is passed to the launched process as command-line arguments.
        // See USER_MANUAL.md "External Applications" for examples.
        public string WsjtxCommandLine { get; set; } = @"C:\WSJT\wsjtx\bin\wsjtx.exe --rig-name=WebApp";
        public string JtalertCommandLine { get; set; } = @"C:\HamApps\JTAlert\JTAlert.exe";
        public string Log4omCommandLine { get; set; } = @"""C:\Program Files (x86)\Log4OM 2\Log4OM.exe""";
        public string GridtrackerCommandLine { get; set; } = @"""C:\Program Files\GridTracker2\GridTracker2.exe""";
        public string FldigiCommandLine { get; set; } = @"""C:\Program Files\Fldigi-4.2.11\fldigi.exe""";

        // External Applications - Custom Names (user can rename buttons).
        // A blank name means the default: the Applications page shows the
        // default as grey placeholder text in an empty box, so a box saved
        // empty looked filled in and gave a button with no text, a thin red
        // line on Home (#420). Settings saved that way are mended on load.
        private string _app1Name = "WSJT-X", _app2Name = "JTAlert", _app3Name = "Log4OM",
                       _app4Name = "GridTracker", _app5Name = "Fldigi";
        public string App1Name { get => _app1Name; set => _app1Name = NameOr(value, "WSJT-X"); }
        public string App2Name { get => _app2Name; set => _app2Name = NameOr(value, "JTAlert"); }
        public string App3Name { get => _app3Name; set => _app3Name = NameOr(value, "Log4OM"); }
        public string App4Name { get => _app4Name; set => _app4Name = NameOr(value, "GridTracker"); }
        public string App5Name { get => _app5Name; set => _app5Name = NameOr(value, "Fldigi"); }
        private static string NameOr(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

        // External Applications - Show/Hide buttons (optional apps)
        public bool ShowWsjtxButton { get; set; } = true;
        public bool ShowJtalertButton { get; set; } = true;
        public bool ShowLog4omButton { get; set; } = true;
        // Default off — most users won't have GridTracker installed
        public bool ShowGridtrackerButton { get; set; } = false;
        // Default off — most users won't have Fldigi installed
        public bool ShowFldigiButton { get; set; } = false;

        // Logger buttons (Rick W2JAZ, 2026-12-10): open the logger from the
        // top of Home / Experimental. Off until ticked in Application Setup.
        // Same quoting rule and this-PC-only rule as the command lines above.
        // See Models/LoggerApps.cs.
        public string N1mmCommandLine { get; set; } = LoggerApps.N1mm.DefaultCommandLine;
        public string DxlabCommandLine { get; set; } = LoggerApps.Dxlab.DefaultCommandLine;
        public string HrdLogCommandLine { get; set; } = LoggerApps.HrdLog.DefaultCommandLine;
        public string AclogCommandLine { get; set; } = LoggerApps.Aclog.DefaultCommandLine;
        public bool ShowN1mmButton { get; set; } = false;
        public bool ShowDxlabButton { get; set; } = false;
        public bool ShowHrdLogButton { get; set; } = false;
        public bool ShowAclogButton { get; set; } = false;

        // WSJT-X UDP Settings
        // Default: Use the same multicast address as configured in WSJT-X
        // Common values: 224.0.0.1, 239.255.0.1, or 127.0.0.1 for unicast
        public string WsjtxUdpAddress { get; set; } = "239.255.0.1";
        public int WsjtxUdpPort { get; set; } = 2237;

        // Off: WSJT-X UDP packets are only believed from this PC (a Status packet
        // moves the radio's frequency). On: any PC on the network. Review 2026-12-10 item 3.
        public bool WsjtxOnAnotherPc { get; set; } = false;

        // When false, YWC does NOT bind the WSJT-X UDP port at startup, leaving
        // it free for another WSJT-X tool. Default true (unchanged behaviour) —
        // see WsjtxUdpService, which returns early when this is off.
        public bool WsjtxIntegrationEnabled { get; set; } = true;

        // FT8 Tiles (#332): the big one-click page for WSJT-Z. Off until the
        // operator confirms on the page itself, the first time it's opened: its
        // tiles ask WSJT-Z to answer stations. While off, the page's actions are
        // refused. The menus always list the page.
        public bool Ft8TilesEnabled { get; set; } = false;

        // FT8 Tiles Call CQ stops by itself after this many CQs in a row with
        // no answer (Mike 2E0UMF, 2026-11-28). An answer starts the count
        // again. 0 = call until Stop transmit.
        public int Ft8TilesCqLimit { get; set; } = 6;

        // Last Radio State (persisted between sessions)
        public RadioState LastRadioState { get; set; } = new();

        // Band Plan
        public string BandPlan { get; set; } = "Region1";

        // When true (default, and the behaviour since the spectrum display
        // arrived), tuning by clicking the spectrum or a DX spot also sets
        // the mode from the band plan. Bruce VK2RT asked for the off switch
        // for RTTY contest work (discussion #169): operators do not follow
        // the band plan, so a click at 7.050 meaning LSB was answered with
        // DATA-U, and a click on RTTY above 14.100 with USB.
        //
        // This is not cosmetic. SSB MOD SOURCE defaults to MIC and DATA MOD
        // SOURCE to REAR on both the FTdx101MP/D and the FTdx10, so a mode
        // change the operator did not ask for moves the transmit audio input
        // from the rear/USB port to the front-panel microphone. Receive goes
        // on decoding perfectly, which is why it only shows up on transmit.
        //
        // Off does NOT disable the mode a named band-plan segment carries
        // when it is picked from the segment dropdown: that is an explicit
        // choice of a segment, not a mode inferred from a frequency.
        public bool AutoModeChangeOnTune { get; set; } = true;

        // SDR Spectrum Display — per-VFO device assignment (v2.3.0+).
        //
        // SdrDeviceKeyA / SdrDeviceKeyB identify which physical SDR is wired
        // to each VFO's IF output. Each may be empty if that VFO has no SDR.
        // Both nullable to avoid the implicit [Required] from <Nullable>enable</Nullable>.
        //
        // SDRplay-format keys: "sdrplay:hw<N>-<serial>" (v2.3.0+) or the
        // legacy "sdrplay:<serial>" (still accepted; auto-migrated on save).
        // SoapySDR-format keys: "driver=rtlsdr,serial=00000001" etc.
        //
        // The SDRplay API enforces one device per process, so YWC spawns a
        // dedicated Yaesu_Sdr_Worker.exe process per SDR — see
        // docs/decisions/0001-dual-sdr-architecture.md.
        //
        // Migration from v2.2.x: SettingsService.AutoMigrateSdrFields auto-
        // promotes any value found in the legacy SdrDeviceKey property into
        // SdrDeviceKeyA on first read.
        public string? SdrDeviceKeyA { get; set; } = string.Empty;
        public string? SdrDeviceKeyB { get; set; } = string.Empty;

        // Legacy v2.2.x single-device field. KEPT as a hidden migration anchor:
        // SettingsService reads this and copies into SdrDeviceKeyA if A is empty,
        // then the next save writes SdrDeviceKey as empty so the file gradually
        // converges on the new shape. Do not reference outside SettingsService.
        public string? SdrDeviceKey { get; set; } = string.Empty;

        // Per-VFO sample rate (v2.3.0+). Each VFO's SDR can run at a different
        // span — typically 2 MHz on the calling band and 250 kHz zoomed in on
        // the working frequency. Default 0 is a "not set" sentinel so the
        // SettingsService migration can tell whether the value came from the
        // file or is the property's initial value — see MigrateSdrSampleRate.
        // After migration these are always > 0.
        public double SdrSampleRateHzA { get; set; } = 0;
        public double SdrSampleRateHzB { get; set; } = 0;

        // How much each panel smooths the FTdx101's ACC scope, as the panel's
        // Refine slider step: 0 is the raw rows, AccScope.MaxRefineLevel the
        // smoothest (AccScope.RefineWeights). Only used when the panel's
        // device is an "acc-scope:" key; an SDR's frames are already averaged.
        public int AccRefineLevelA { get; set; } = 3;   // AccScope.DefaultRefineLevel
        public int AccRefineLevelB { get; set; } = 3;   // AccScope.DefaultRefineLevel

        // Legacy v2.2.x single sample rate. KEPT as a hidden migration anchor:
        // SettingsService reads this and copies into both A and B if those
        // are still 0, then writes 0 on next save. Do not reference outside
        // SettingsService.
        public double SdrSampleRateHz { get; set; } = 0;

        // Per-VFO SDR centre frequency (added 2026-09-11). The FTdx101's two IF OUT
        // jacks are NOT on the same frequency: MAIN is 9.005 MHz, SUB is
        // 8.900 MHz (operating manual p.17), so one shared value left the
        // VFO B SDR looking 100 kHz above the SUB dial. Measured 2026-09-11;
        // see docs/design/sdr-spectrum-axis-investigation.md. Default 0 is
        // a "not set" sentinel for the SettingsService migration; after
        // migration these are always > 0.
        public long SdrIfFrequencyHzA { get; set; } = 0;
        public long SdrIfFrequencyHzB { get; set; } = 0;


        // Per-VFO frequency trim (added 2026-09-12). Added to where the SDR
        // is physically tuned and nowhere else: the frame centre, the zoom
        // crop and the browser axis all keep using the nominal frequency.
        // Soaks up a dongle with no TCXO (a plain-crystal RSP1 is ~5 ppm,
        // 44 Hz at 8.9 MHz — measured on Colin's VFO B) and any error in
        // the radio's IF OUT constant. Invisible at 2 MHz, a fifth of the
        // screen at a 1 kHz span. Set by nudging until a carrier sits under
        // the dial line.
        public int SdrFrequencyTrimHzA { get; set; } = 0;
        public int SdrFrequencyTrimHzB { get; set; } = 0;

        // Display-only spur suppression: selected built-in or custom profile IDs per VFO
        // (empty = off by default). SDR and radio profiles are applied independently.
        public List<string> SdrSpurSdrProfilesA   { get; set; } = new();
        public List<string> SdrSpurSdrProfilesB   { get; set; } = new();
        public List<string> SdrSpurRadioProfilesA { get; set; } = new();
        public List<string> SdrSpurRadioProfilesB { get; set; } = new();

        // Per-mode IF OUT offsets, operator-set (FT-991A on a 69.450 MHz tap).
        // Null fields use the built-in default; see IfModeOffsets.
        public IfModeOffsets IfModeOffsets { get; set; } = new();

        // Legacy single IF frequency. KEPT as a hidden migration anchor:
        // SettingsService reads this and fills A/B from it, then writes 0
        // on next save. Do not reference outside SettingsService.
        public long SdrIfFrequencyHz { get; set; } = 0;
        public int SdrFftSize { get; set; } = 1024;

        // Per-VFO spectrum DSP knobs (see SpectrumProcessor). Live-controlled
        // from the three sliders on each spectrum panel; persisted here so
        // settings survive YWC restarts and re-apply to a new worker session.
        //
        //   Gain    — pre-dB linear gain G (design doc §4.1). 1.0 = no boost.
        //   LowDb   — display clamp lower bound (SDR Console "Low"). Bins below
        //             this are pinned. Default -120 = full SDR range.
        //   HighDb  — display clamp upper bound (SDR Console "High"). Default
        //             0 = full SDR range.
        // RSP gain per VFO: 0 guard, 1 fixed, 2 AGC (GainMode).
        public int SdrGainModeA   { get; set; } = 0;
        public int SdrGainModeB   { get; set; } = 0;
        public int SdrGrDbA       { get; set; } = 40;
        public int SdrGrDbB       { get; set; } = 40;
        public int SdrLnaStateA   { get; set; } = 0;
        public int SdrLnaStateB   { get; set; } = 0;

        // SDRplay API DC / IQ correction and DC calibration mode per VFO.
        public bool SdrDcEnableA  { get; set; } = true;
        public bool SdrDcEnableB  { get; set; } = true;
        public bool SdrIqEnableA  { get; set; } = true;
        public bool SdrIqEnableB  { get; set; } = true;
        public int  SdrDcCalA     { get; set; } = 3;
        public int  SdrDcCalB     { get; set; } = 3;

        // Window: 0 Hann, 1 Hamming, 2 Blackman-Harris. Average time constant 0-5000 ms.
        public int SdrFftWindow  { get; set; } = 0;
        public int SdrAverageMs  { get; set; } = 100;
        // FFT length for spans of 100 kHz and below (4096-65536, power of two).
        public int SdrZoomFftSize { get; set; } = 16384;

        public float SdrSpectrumGainA   { get; set; } = 1.0f;
        public float SdrSpectrumGainB   { get; set; } = 1.0f;
        public float SdrSpectrumLowDbA  { get; set; } = -120f;
        public float SdrSpectrumLowDbB  { get; set; } = -120f;
        public float SdrSpectrumHighDbA { get; set; } = 0f;
        public float SdrSpectrumHighDbB { get; set; } = 0f;

        // Optional user override for the SDRplay API install directory
        // (the folder that contains the x64\sdrplay_api.dll subfolder).
        // Leave blank for auto-detect: SdrplayDllResolver tries the app
        // directory, then standard Program Files locations. Only needed
        // when the SDRplay API was installed to a non-default location
        // AND its bin folder wasn't added to PATH.
        public string? SdrplayInstallPath { get; set; } = string.Empty;

        // CW keyer message memories M1-M5 (sent via KY command)
        public List<string> CwMessages { get; set; } = new() { "CQ CQ DE {CALL}", "TU 73", "QRZ?", "UR 5NN", "DE {CALL}" };

        // Reader Mode's target IF width, in Hz. The reader decodes far better
        // through a narrow filter than through a wide one full of adjacent
        // signals, and 250 Hz is narrow enough to help without being so narrow
        // that a slightly mistuned signal falls outside it. Configurable
        // because the right answer depends on the operator's ear as much as on
        // the radio: someone who tunes precisely may prefer 100, and someone
        // working a crowded band by ear may want 400. The radio is asked for
        // the nearest width it actually has - see YaesuIfWidth.CodeForHz.
        public int CwReaderFilterHz { get; set; } = 250;

        // Whether Reader Mode also switches the audio peak filter on. APF
        // narrows further still, in the audio domain, and it is the single
        // biggest improvement available to a decoder on a weak signal. Left
        // switchable because APF rings, and an operator listening as well as
        // reading may not want it.
        public bool CwReaderUseApf { get; set; } = true;

        // Per-band IF Width/Shift/Mode memory — keyed by band name (e.g. "20m")
        public Dictionary<string, BandProfile> BandProfilesA { get; set; } = new();
        public Dictionary<string, BandProfile> BandProfilesB { get; set; } = new();

        // DX cluster settings. No default host — the user picks their cluster
        // explicitly from Settings before enabling. Empty host = feature off.
        // The string properties below are nullable to avoid the implicit [Required]
        // from <Nullable>enable</Nullable>; without that, an empty input on the
        // Settings page makes jQuery unobtrusive validation block form submission
        // client-side with no visible error, so Save Settings appears to do nothing.
        public bool DxClusterEnabled { get; set; } = false;
        public string? DxClusterHost { get; set; } = "";
        public int DxClusterPort { get; set; } = 7300;
        public string? DxClusterLoginCallsign { get; set; } = "";
        public int DxSpotAgeMinutes { get; set; } = 15;

        // Cluster commands to send each time we log in. One per line.
        // Useful for set/qra YOUR-GRID, set/name YOUR-NAME, set/filter, set/skimmer etc.
        // Commands are sent in order after the callsign is accepted.
        public string? DxClusterPostLoginCommands { get; set; } = "";

        // Callsigns or callsign prefixes to watch. Each line is matched
        // case-insensitively. A trailing * makes it a prefix match
        // ("G4*" matches G4ABC, G4XYZ). No wildcards = exact match.
        // Lines starting with # are ignored. Empty = feature off.
        public string? DxClusterWatchedCallsigns { get; set; } = "";

        /// <summary>Reverse Beacon Network spots: on/off and filters, set in the DX Spots list.</summary>
        public RadioWebControl.Core.Services.Spots.Rbn.RbnSettings? Rbn { get; set; } = new();

        // Optional roofing filters installed in the radio (FTdx101MP/D only).
        // "6"=12kHz and "7"=3kHz are always fitted. "8"=1.2kHz, "9"=600Hz, "A"=300Hz are optional.
        // FTdx10 has fixed roofing filters and ignores this setting.
        public List<string> InstalledRoofingFilters { get; set; } = new() { "6", "7", "8", "9", "A" };

        // ── RTTY ──────────────────────────────────────────────────────────
        // Whether the RTTY tuner shows only what you need to tune a signal
        // in: the tone controls and the crossed figure with its readouts,
        // without the hint text, and with the two message lines holding a
        // fixed height so the panel stops changing size as they report.
        //
        // Named for what asks for it. A contest operator already has a
        // decoder - MMTTY, 2Tone, N1MM's own - and what they want from here
        // is the one thing their logger cannot draw: the crossed figure,
        // small, on a second monitor, next to everything else fighting for
        // that screen.
        //
        // In this app the tuner is already only the tuner, so this does less
        // than its name suggests: there is no decode panel here to leave out
        // (that is IWC's RTTY reader, and the shared panel for it has not
        // landed here yet). What it does do is the one thing Bruce VK2RT
        // asked for after CQ WW RTTY 2026 and did not get - a panel that
        // holds still while he is working it. The setting exists under the
        // same name in both apps so an operator who runs both finds the same
        // switch, and it grows teeth here the day the reader arrives.
        public bool RttyContestMode { get; set; } = false;

        // Whether starting the RTTY tuner puts the radio into RTTY first.
        //
        // The tuner opens on whatever the radio was last doing, and a CW filter
        // cannot carry an RTTY tone pair - so the figure draws a convincing
        // ellipse out of one tone and the skirt of the other, which is worse than
        // drawing nothing. On by default for that reason. Switchable because an
        // operator running AFSK from their own software owns their radio's mode,
        // and because anyone who would rather the software never touched the mode
        // is entitled to that. RttyTunerModeService switches out of any mode that
        // is not already RTTY, sizes the filter to the signal Auto measured, and
        // puts mode and filter back when the tuner closes.
        public bool RttyTunerSetMode { get; set; } = true;

        // The mode that switch puts the radio in, and that the RTTY Contest
        // band keys use: RTTY-L, RTTY-U, DATA-L or DATA-U. Bruce VK2RT,
        // 2026-10-26: he runs AFSK through the radio's codec in DATA-L, and
        // with RTTY-L fixed here the tuner kept taking him out of it.
        // Anything else reads as RTTY-L (RttyTunerModeService.TargetMode).
        public string RttyTunerMode { get; set; } = "RTTY-L";

        // IF widths the operator set by hand while the tuner was open, as SH
        // codes keyed "model|mode|band". The tuner uses one in place of the
        // width it would work out (RttyTunerModeService.WidthSetByHandAsync).
        // Bruce VK2RT, Discussion #257; per band since #250, 2026-11-01, and
        // older "model|mode" keys are no longer read. Not on the Settings
        // page; that page's save leaves it as it is.
        public Dictionary<string, string> RttyTunerWidths { get; set; } = new();

        // The tones the RTTY tuner last ran on. Browser storage is kept per
        // address - http and https, localhost and 127.0.0.1, another browser -
        // so a window on an address that had never been set started the shared
        // tuner on 2125 and every other window followed it (Bruce VK2RT,
        // Discussion #250). Each tuner now starts from these. Null until the
        // tuner has run.
        public RttyTones? RttyTunerTones { get; set; }

        // The operator's RTTY setup, CAT commands sent by the CAT SET key on RTTY
        // Contest; a line starting "20m:" is for that band only. See
        // RttySetupCat. Bruce VK2RT, Discussion #250.
        public string RttySetupCat { get; set; } = "";

        // Whether a band key on RTTY Contest sends the setup for that band too.
        public bool RttySetupOnBand { get; set; } = false;

        // The operator's CAT buttons: up to 34, each a name and CAT commands in
        // the RTTY setup's format (a line starting "20m:" is for that band only),
        // and, if wanted, second commands for Shift+click.
        // A button only sends its commands; anything that could transmit or write
        // a memory is refused (RttySetupCat). Bruce VK2RT, who used Flrig's.
        public List<CatButton> CatButtons { get; set; } = new();

        // Whether a confident Auto answer also moves the VFO so the measured mark
        // lands on the tuner's mark.
        //
        // Measured on the bench on 2026-10-08: with the dial 350 Hz out, Auto got
        // the 450 Hz shift right on eight presses out of eight and the speed right
        // on three, because a tone pair off-centre in the IF arrives with one tone
        // attenuated and keying with unequal halves cannot be timed. Correcting
        // the tuning is therefore what a confident tone measurement is worth
        // spending. Switchable because it moves the operator's VFO, which is
        // their property; and refused anyway unless the radio is in its own FSK
        // mode - see RttyMarkCentre.
        public bool RttyAutoCentreMark { get; set; } = true;

        // ── Accessibility ─────────────────────────────────────────────────
        // When true, the VFO frequency displays show up/down arrow buttons
        // alongside the digit display so users who can't use a mouse wheel
        // (head-tracking + on-screen keyboard, mouse-only users with reduced
        // dexterity) can step the selected digit by clicking. Default OFF
        // so users with mouse wheels see the uncluttered default layout.
        // Yuri W4YSW request 2026-06-17.
        public bool ShowFrequencyArrowButtons { get; set; } = false;

        // Browser key that toggles TX (transmit). Empty / null = disabled.
        // Stored as a KeyboardEvent.key value such as "t" or "F8", except
        // Space which is stored as the token "Space" (a lone " " cannot
        // survive HTML form / input value round-trips).
        // Ignored while typing in inputs to avoid accidental keying during
        // form entry or frequency editing.
        // Nullable so an empty input does not get an implicit [Required] from
        // <Nullable>enable</Nullable> — that would make jQuery unobtrusive
        // validation silently block the entire Settings form (same class of
        // bug as #65 / SdrplayInstallPath and the DX-cluster fields).
        public string? TxToggleKey { get; set; } = "";

        // ── Voice Control (in-process SAPI) ───────────────────────────────
        // When true, the navbar mic button is shown and the SAPI recogniser
        // engages on PTT. Default OFF -- voice control is opt-in so users
        // who didn't ask for it don't get surprise mic-permission prompts
        // and don't pay the small CPU cost of holding a SAPI engine alive.
        // v2.4.0 feature (replaces the parked Alexa work). See
        // docs/VoiceControl/v1-plan.md.
        public bool VoiceControlEnabled { get; set; } = false;

        // After every recognised voice command, speak a confirmation phrase
        // ("Move to fourteen point zero seven four megahertz, successful")
        // back through the PC's default audio output. Default ON when voice
        // control is enabled -- key accessibility feature for partially-
        // sighted operators (Yuri W4YSW, Thomas OZ1JTE) who can't see the
        // screen to know whether a CAT command landed. Users who find it
        // chatty can disable here without disabling voice control itself.
        public bool VoiceSpokenConfirmationEnabled { get; set; } = true;

        // Step size used by the NudgeUp / NudgeDown voice commands (Hz),
        // independently per VFO -- each VFO's mic button on the Index page
        // has its own step-size dropdown next to it. Options exposed: 10,
        // 100, 1000, 10000, 100000. VFO B is only reachable on dual-receiver
        // radios (RadioCapabilities.IsDualReceiver); the field still exists
        // for single-receiver radios but nothing writes/reads it there.
        public long VoiceNudgeStepHzA { get; set; } = 10_000;
        public long VoiceNudgeStepHzB { get; set; } = 10_000;

        // When true, Custom Command (macro) CAT strings are accepted
        // regardless of prefix during validation. Default OFF: a Custom
        // Command's CAT string must start with a prefix one of the built-in
        // Core Commands already trusts (see VoicePhraseValidator's CAT
        // allowlist) -- "recombine the primitives the app already trusts,
        // don't grant new ones." This is the gate an imported/shared voice
        // pack's CAT strings pass through; see
        // docs/VoiceControl/language-pack-manager-design.md §5.5.
        public bool VoiceAdvancedModeEnabled { get; set; } = false;

        // Active recognition locale (BCP-47, e.g. "en-GB"). Distinct from
        // "installed languages": a user can have several packs installed
        // under Grammars\<culture>\ and only one active at a time -- SAPI's
        // SpeechRecognitionEngine is constructed for a single culture (see
        // VoiceControlService.SwitchLocaleAsync). Switching doesn't require
        // an app restart. Defaults to en-GB since that's the only pack that
        // ships today. docs/VoiceControl/language-pack-manager-design.md §4.4.
        public string VoiceActiveLocale { get; set; } = "en-GB";

        // Recording device the speech recogniser listens to (MME product name,
        // e.g. "Microphone (USB Audio Device)"). Empty = Windows default
        // recording device. System.Speech can only bind to the default device
        // or a raw stream, so a chosen device is captured ourselves and fed to
        // SAPI via SetInputToAudioStream (see Services/Voice/MicrophoneCapture.cs).
        // Name-keyed rather than index-keyed because a device's index shifts as
        // others are plugged/unplugged, whereas the picked name is stable.
        public string VoiceInputDeviceName { get; set; } = "";

        // Playback device the spoken confirmation announcements play through
        // (MME product name). Empty = Windows default playback device. If the
        // Windows default is claimed by something else (WSJT-X, rig audio) the
        // operator may never hear confirmations, so they can point them at their
        // own speakers/headset here. System.Speech can't target an output device
        // by name, so the chosen-device path renders the phrase to a WAV and
        // plays it via NAudio (see Services/Voice/AudioOutput.cs, VoiceTtsService).
        public string VoiceOutputDeviceName { get; set; } = "";

        // Voice Setup page (docs/design/voice-setup-tiles.md §2): how many word
        // tiles across and down, each 1 to 6. 3 x 3 gives big tiles for a
        // switch or eye-gaze user; 5 x 5 suits a big monitor.
        public int VoiceSetupGridColumns { get; set; } = 3;
        public int VoiceSetupGridRows { get; set; } = 3;

        // ── Remote Audio (browser ↔ radio USB) ─────────────────────────────
        // Opt-in Opus/PCM bridge so a remote browser can hear radio RX and send
        // mic audio into radio TX over the existing LAN/VPN path. Off by default.
        public bool AudioStreamingEnabled { get; set; } = false;

        /// <summary>
        /// PortAudio capture device for radio RX (USB recording). Required when
        /// <see cref="AudioStreamingEnabled"/> — no OS-default fallback (wrong mic).
        /// Stored as <c>{name} [{hostApi}]</c> (e.g. <c>Microphone (USB Audio CODEC) [Windows WASAPI]</c>)
        /// so Windows duplicates across MME/WASAPI/DirectSound/WDM-KS stay distinct.
        /// Legacy bare names still resolve.
        /// </summary>
        public string? AudioRadioRxDevice { get; set; } = "";

        /// <summary>
        /// PortAudio playback device for radio TX (USB playback). Required when
        /// <see cref="AudioStreamingEnabled"/> — blank must not fall back to PC
        /// speakers (browser mic feedback). Same <c>{name} [{hostApi}]</c> key
        /// format as <see cref="AudioRadioRxDevice"/>.
        /// </summary>
        public string? AudioRadioTxDevice { get; set; } = "";

        /// <summary>PC voice keyer: the PC microphone it records from (WinMM name). Blank = the Windows default that isn't the radio.</summary>
        public string? PcVoiceKeyerInputDeviceName { get; set; } = "";

        /// <summary>PC voice keyer: the radio's USB sound device it plays messages to (WinMM name). Blank = found automatically.</summary>
        public string? PcVoiceKeyerOutputDeviceName { get; set; } = "";

        /// <summary>
        /// Let the Filter Function Display on the main page show the spectrum
        /// of the radio's RX audio, analysed on the host. Needs only
        /// <see cref="AudioRadioRxDevice"/>; Remote Audio itself need not be
        /// on. The capture is held open only while a page is showing the
        /// display, and released when the last one closes.
        /// </summary>
        public bool FilterScopeAudioEnabled { get; set; } = true;

        public float AudioRxGain { get; set; } = 1.0f;
        public float AudioTxGain { get; set; } = 1.0f;

        // ── Radio Display (USB UVC / HDMI capture → MJPEG) ────────────────
        // Opt-in panel that grabs frames from a USB webcam or HDMI capture
        // dongle and serves them as MJPEG. Off by default. Tuned for Pi-class
        // hosts and ~800×480/600 radio panels (see VideoMaxWidth / FPS / quality).
        public bool VideoDisplayEnabled { get; set; } = false;

        /// <summary>
        /// Capture device key from <c>/api/video/devices</c>
        /// (<c>index:N</c>, or macOS <c>uid:…</c>). Empty = no device selected.
        /// </summary>
        public string? VideoCaptureDeviceKey { get; set; } = "";

        /// <summary>
        /// Start the Radio Display stream as soon as a page showing it opens,
        /// when a capture device is chosen. On by default: an operator has one
        /// HDMI capture dongle, so there is nothing to pick each time. Set in
        /// Settings, the Setup Wizard, or the Auto box on the panel.
        /// </summary>
        public bool VideoAutoStart { get; set; } = true;

        /// <summary>
        /// Downscale frames wider than this before JPEG encode. 0 = no downscale.
        /// Default 800 matches FTDX-10-class panels and avoids 1080p encode cost on a Pi.
        /// </summary>
        public int VideoMaxWidth { get; set; } = 800;

        /// <summary>
        /// Capture size for the Radio Display, as <c>"WxH"</c>. Empty (the
        /// default) means automatic — the ranked pin pick, which is right for
        /// almost everyone. An explicit value pins the capture to that MJPEG
        /// mode and becomes the encode width, overriding
        /// <see cref="VideoMaxWidth"/>. A value the current device does not
        /// offer falls back to automatic rather than failing to open.
        /// </summary>
        public string? VideoCaptureSize { get; set; } = "";

        /// <summary>
        /// Target encode rate. Allowed: 15, 30, 60 (Radio Display panel).
        /// Rates above the capture device's advertised maximum are hidden.
        /// </summary>
        public int VideoTargetFps { get; set; } = 15;

        /// <summary>
        /// JPEG quality. Allowed: 40, 65, 85 (Low / Medium / Max on the Radio Display panel).
        /// Default 85 (Max): keep the capture JPEG. Low/Medium recompress.
        /// </summary>
        public int VideoJpegQuality { get; set; } = 85;

        // ── Optional HTTPS (self-signed; restart to apply) ────────────────
        // Required for getUserMedia from a remote browser (secure context).
        public bool HttpsEnabled { get; set; } = false;
        public int HttpsPort { get; set; } = 8443;

        /// <summary>
        /// Extra SAN hostnames/IPs (newline or comma separated) baked into the
        /// self-signed cert — e.g. WireGuard IP or LAN hostname.
        /// </summary>
        public string? HttpsSanHosts { get; set; } = "";

        /// <summary>
        /// Extra Host names (newline, comma or space separated) the browser guard accepts, beyond
        /// localhost, this PC's own names and addresses, and <see cref="HttpsSanHosts"/> - e.g. a
        /// DDNS name or the public name of a reverse proxy. Applies without a restart.
        /// </summary>
        public string? AllowedHostNames { get; set; } = "";
    }

    public class RadioState
    {
        // VFO-A State
        public long FrequencyA { get; set; } = 14074000; // Default: 14.074 MHz (FT8)
        public string ModeA { get; set; } = "USB";
        public string AntennaA { get; set; } = "1";

        // VFO-B State
        public long FrequencyB { get; set; } = 14074000; // Default: 14.074 MHz (FT8)
        public string ModeB { get; set; } = "USB";
        public string AntennaB { get; set; } = "1";

        // IF Width/Shift
        public string IfWidthA { get; set; } = "8";
        public string IfWidthB { get; set; } = "8";
        public int IfShiftA { get; set; } = 0;
        public int IfShiftB { get; set; } = 0;

        // RF Gain (read from radio on connect — default 255 = max gain)
        public int RfGainA { get; set; } = 255;
        public int RfGainB { get; set; } = 255;

        // Squelch (read from radio on connect — default 0 = open)
        public int SquelchA { get; set; } = 0;
        public int SquelchB { get; set; } = 0;
    }

    // The RTTY tuner's tones, as ApplicationSettings.RttyTunerTones keeps them.
    public class RttyTones
    {
        public double MarkHz { get; set; }
        public int ShiftHz { get; set; }
        public bool Reverse { get; set; }
        public double Baud { get; set; }
    }

    // Stores per-band frequency, IF Width/Shift, Mode and Antenna so they are restored when the operator returns to a band.
    public class BandProfile
    {
        // The frequency the band was left on. 0 = none kept yet, as in profiles
        // saved before this field existed (Services/BandMemory.cs).
        public long FrequencyHz { get; set; }
        public string IfWidthCode { get; set; } = "";
        public int IfShiftHz { get; set; } = 0;
        public string Mode { get; set; } = "";
        // Antenna selection ("1" / "2" / "3"). Empty for legacy profiles
        // saved before this field existed — guard restore with IsNullOrEmpty.
        public string Antenna { get; set; } = "";
    }

    /// <summary>One of the operator's CAT buttons (Settings, CAT buttons).</summary>
    public sealed class CatButton
    {
        public string Name { get; set; } = "";
        public string Commands { get; set; } = "";
        /// <summary>Sent instead on Shift+click, right-click or a long press; empty for none.</summary>
        public string Second { get; set; } = "";
        /// <summary>The banks this button is in, by name (Bruce VK2RT, D#759). It is always in All.</summary>
        public List<string> Banks { get; set; } = new();
    }
}