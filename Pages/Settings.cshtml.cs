using RadioWebControl.Core.Services.TxAlert;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using System.Diagnostics;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
#if WINDOWS
using Yaesu_Web_Control.Services.Sdr;
#endif
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Yaesu_Web_Control.Pages
{
    public class SettingsModel : PageModel
    {
        private readonly ISettingsService _settingsService;
        private readonly ILogger<SettingsModel> _logger;
        private readonly RadioInitializationService _radioInitializationService;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly IHubContext<RadioHub> _hubContext;
        private readonly HttpPortInfo _portInfo;
        private readonly DxClusterCredentialsStore _dxClusterCredentials;
#if WINDOWS
        private readonly SdrManager _sdrManager;
#endif

        /// <summary>True when this host was built as the Windows product (tray/voice/SDR).</summary>
#if WINDOWS
        public bool IsWindowsHost { get; } = true;
#else
        public bool IsWindowsHost { get; } = false;
#endif

        /// <summary>
        /// True when YWC_DEVELOPER=1 is set on this PC. Shows the hidden
        /// Developer section (bench tools) at the end of the page.
        /// </summary>
        public bool IsDeveloper { get; } = HostRuntime.IsDeveloper;

        /// <summary>
        /// The port YWC is actually listening on right now. This is the port
        /// the displayed network URLs on the Settings page use — so the
        /// Local-Access / Network-Access boxes always show something that
        /// actually works, even when the configured Settings.HttpPort has been
        /// changed but the app hasn't yet been restarted.
        /// </summary>
        public int CurrentRunningPort => _portInfo.Port;

        public IReadOnlyList<Yaesu_Web_Control.Services.Sdr.SpurProfileDefinition> AvailableSdrSpurProfiles { get; private set; }
            = Array.Empty<Yaesu_Web_Control.Services.Sdr.SpurProfileDefinition>();
        public IReadOnlyList<Yaesu_Web_Control.Services.Sdr.SpurProfileDefinition> AvailableRadioSpurProfiles { get; private set; }
            = Array.Empty<Yaesu_Web_Control.Services.Sdr.SpurProfileDefinition>();
        public IReadOnlyList<Yaesu_Web_Control.Services.Sdr.InvalidSpurProfile> InvalidSpurProfiles { get; private set; }
            = Array.Empty<Yaesu_Web_Control.Services.Sdr.InvalidSpurProfile>();

        private void LoadSpurProfileLists()
        {
            var store = new Yaesu_Web_Control.Services.Sdr.SpurProfileStore();
            var all = store.GetAll();
            AvailableSdrSpurProfiles   = all.Where(p => p.ParsedScope == Yaesu_Web_Control.Services.Sdr.SpurProfileScope.Sdr).ToList();
            AvailableRadioSpurProfiles = all.Where(p => p.ParsedScope == Yaesu_Web_Control.Services.Sdr.SpurProfileScope.Radio).ToList();
            InvalidSpurProfiles        = store.GetInvalid();
        }

        [BindProperty]
        public ApplicationSettings Settings { get; set; } = new();

        /// <summary>True when a DX cluster password is saved in the separate credential store.</summary>
        public bool DxClusterHasPassword => _dxClusterCredentials.HasPassword();

        /// <summary>Write-only input for replacing the DX cluster password; never populated on GET.</summary>
        [BindProperty]
        public string? DxClusterPasswordInput { get; set; }

        /// <summary>When checked on save, removes any stored DX cluster password.</summary>
        [BindProperty]
        public bool ClearDxClusterPassword { get; set; }

        /// <summary>
        /// Path the SdrplayDllResolver would currently auto-detect, or null
        /// if no SDRplay install was found in any of the standard locations.
        /// Shown on the Settings page next to the manual override input so
        /// users can see whether auto-detect is working and grab the path
        /// with one click if they want to fill the override.
        /// </summary>
        public string? DetectedSdrplayInstallPath { get; set; }

        [TempData]
        public string? StatusMessage { get; set; } = string.Empty;

        /// <summary>
        /// Set after a save where a restart-sensitive setting (most importantly
        /// RadioModel) was changed. Lifts the user past the bug reported as
        /// Issue #9 — the change has been written to disk and is picked up by
        /// backend services on their next read, but some frontend state and
        /// any open browser tabs from before the change can show the old radio.
        /// A full restart is the unambiguous way to reset everything.
        /// </summary>
        [TempData]
        public string? RestartRequiredReason { get; set; }

        public List<string> NetworkAddresses { get; set; } = new();

        /// <summary>The rigctld port's state (WSJT-X and loggers), for its Settings section.</summary>
        public (bool Listening, string? Why, int Clients)? RigctldStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.RigctldServer))
                is Yaesu_Web_Control.Services.RigctldServer s ? s.Status : null;

        /// <summary>The N1MM CAT port's state, for its Settings section.</summary>
        public (bool Listening, int Port, int Clients)? N1mmStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.N1mm.N1mmCatServer))
                is Yaesu_Web_Control.Services.N1mm.N1mmCatServer s ? s.Status : null;

        /// <summary>The HRD Logbook port's state, for its Settings section.</summary>
        public (bool Listening, int Port, int Clients)? HrdStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.Hrd.HrdServer))
                is Yaesu_Web_Control.Services.Hrd.HrdServer s ? s.Status : null;

        public (string? ConnectedTo, string? LastFailure)? AcLogStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.AcLog.AcLogClient))
                is Yaesu_Web_Control.Services.AcLog.AcLogClient c ? c.Status : null;

        public (string? LastSent, string? LastFailure, int Waiting)? DxKeeperStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient))
                is Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient d ? d.Status : null;

        /// <summary>The DXLab Commander stand-in's state, for the DXKeeper section.</summary>
        public (bool Running, int Clients, string? Error)? DxLabCommanderStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.DxLab.DxLabCommanderService))
                is Yaesu_Web_Control.Services.DxLab.DxLabCommanderService c ? c.Status : null;

        /// <summary>The N1MM spot feed's state, for its Settings section.</summary>
        public (bool Listening, int Port, int Clients)? N1mmSpotFeedStatus =>
            HttpContext?.RequestServices.GetService(typeof(Yaesu_Web_Control.Services.N1mm.N1mmSpotFeed))
                is Yaesu_Web_Control.Services.N1mm.N1mmSpotFeed s ? s.Status : null;

        public SettingsModel(
            ISettingsService settingsService,
            ILogger<SettingsModel> logger,
            RadioInitializationService radioInitializationService,
            IHostApplicationLifetime lifetime,
            IHubContext<RadioHub> hubContext,
            HttpPortInfo portInfo,
            DxClusterCredentialsStore dxClusterCredentials
#if WINDOWS
            , SdrManager sdrManager
#endif
            )
        {
            _settingsService = settingsService;
            _logger = logger;
            _radioInitializationService = radioInitializationService;
            _lifetime = lifetime;
            _hubContext = hubContext;
            _portInfo = portInfo;
            _dxClusterCredentials = dxClusterCredentials;
#if WINDOWS
            _sdrManager = sdrManager;
#endif
        }

        public async Task<IActionResult> OnGetAsync()
        {
            LoadSpurProfileLists();
            Settings = await _settingsService.GetSettingsAsync();
            Settings.BandPlan = Settings.BandPlan switch { "UK" => "Region1", "USA" => "Region2", var v => v };
            Settings.TxToggleKey = NormalizeTxToggleKey(Settings.TxToggleKey);
            // The Settings page binds a single Sample Rate dropdown that
            // represents 'reset both VFOs to this rate'. Show the current
            // A-side rate as the pre-selected option so the dropdown reflects
            // a sensible value rather than the legacy zero placeholder.
            Settings.SdrSampleRateHz = Settings.SdrSampleRateHzA;
            // Auto-detect the SDRplay install dir so the page can show the
            // user where the resolver is finding it (or that it's not).
#if WINDOWS
            DetectedSdrplayInstallPath = SdrplayDllResolver.DetectInstallDir();
#endif
            NetworkAddresses = GetLocalIPAddresses();
            return Page();
        }

        /// <summary>
        /// Settings page binds a single Sample Rate dropdown, showing VFO A's rate
        /// when the page opens. Changing it is a "reset both VFOs to this rate"
        /// control. Left alone it says nothing, so saving some other setting keeps
        /// the rates the span buttons on the main page set for each VFO.
        /// </summary>
        public static (double A, double B) SampleRatesAfterSave(double posted, double currentA, double currentB) =>
            posted > 0 && posted != currentA ? (posted, posted) : (currentA, currentB);

        public async Task<IActionResult> OnPostAsync()
        {
            LoadSpurProfileLists();
            // SdrDeviceKeyA / SdrDeviceKeyB are intentionally allowed to be empty
            // (empty = no SDR configured for that VFO). Must be removed BEFORE
            // ModelState.IsValid is checked, because the implicit [Required] from
            // <Nullable>enable</Nullable> would otherwise reject empty strings
            // and silently prevent the save.
            // SdrDeviceKey is the legacy v2.2.x field, still on the model so the
            // migration in SettingsService can carry over old saved values.
            ModelState.Remove("Settings.SdrDeviceKey");
            ModelState.Remove("Settings.SdrDeviceKeyA");
            ModelState.Remove("Settings.SdrDeviceKeyB");
            // SdrplayInstallPath is intentionally optional — blank = auto-detect.
            ModelState.Remove("Settings.SdrplayInstallPath");
            // DX cluster host/callsign also allowed empty (empty = feature disabled).
            ModelState.Remove("Settings.DxClusterHost");
            ModelState.Remove("Settings.DxClusterLoginCallsign");
            ModelState.Remove(nameof(DxClusterPasswordInput));
            ModelState.Remove("Settings.DxClusterPostLoginCommands");
            // Accessibility TX shortcut is optional — empty = disabled.
            ModelState.Remove("Settings.TxToggleKey");
            // Remote audio device names may be empty when the feature is off.
            // When enabled we require explicit RX/TX picks (see check below).
            ModelState.Remove("Settings.AudioRadioRxDevice");
            ModelState.Remove("Settings.AudioRadioTxDevice");
            ModelState.Remove("Settings.HttpsSanHosts");
            ModelState.Remove("Settings.AllowedHostNames");
            // The RTTY setup may be cleared: empty = nothing for CAT SET to send.
            // Without this an emptied box refused the whole save (Bruce VK2RT, #250).
            ModelState.Remove("Settings.RttySetupCat");

            if (!ModelState.IsValid)
            {
                // Log every ModelState error so we can see exactly which
                // field failed validation. Without this the page silently
                // redisplays with no visible error indication.
                foreach (var (key, entry) in ModelState)
                {
                    foreach (var err in entry.Errors)
                    {
                        _logger.LogWarning("[Settings] Validation error on {Key}: {Msg}",
                            key, err.ErrorMessage);
                    }
                }
                StatusMessage = "❌ Settings not saved — see console log for validation errors.";
                NetworkAddresses = GetLocalIPAddresses();
                return Page();
            }

            // Validate Serial Port format (Windows COM* vs Unix /dev/cu.*|/dev/tty.*)
            if (!IsValidSerialPort(Settings.SerialPort))
            {
                ModelState.AddModelError("Settings.SerialPort",
                    OperatingSystem.IsWindows()
                        ? "Serial port must start with 'COM' (e.g., COM3, COM4)."
                        : "Serial port must be a device path (e.g. /dev/cu.usbserial-…).");
                NetworkAddresses = GetLocalIPAddresses();
                return Page();
            }

            // One SDR can only be open in one worker. With the same device on
            // both VFOs, whichever worker opened it first kept it and the other
            // VFO showed "SDR device unavailable" (#190, Rick W2JAZ).
            if (!string.IsNullOrWhiteSpace(Settings.SdrDeviceKeyA) &&
                string.Equals(Settings.SdrDeviceKeyA, Settings.SdrDeviceKeyB, StringComparison.Ordinal))
            {
                ModelState.AddModelError("Settings.SdrDeviceKeyB",
                    "A and B can't use the same source. One SDR can only feed one VFO: choose (none) for the VFO it isn't wired to, or on an FTdx101, ACC scope, Main for A and ACC scope, Sub for B.");
                StatusMessage = "❌ Settings not saved — A and B can't use the same source.";
                NetworkAddresses = GetLocalIPAddresses();
                return Page();
            }

            // Remote Audio: refuse blank devices when enabled. Empty TX used to
            // open the PC speakers → browser-mic feedback into the room.
            if (Settings.AudioStreamingEnabled)
            {
                if (string.IsNullOrWhiteSpace(Settings.AudioRadioRxDevice))
                {
                    ModelState.AddModelError("Settings.AudioRadioRxDevice",
                        "Pick the radio’s USB recording / capture device (often “Microphone (USB Audio CODEC)” or a name you gave it).");
                }
                if (string.IsNullOrWhiteSpace(Settings.AudioRadioTxDevice))
                {
                    ModelState.AddModelError("Settings.AudioRadioTxDevice",
                        "Pick the radio’s USB Speakers / playback device — not your PC speakers. Blank TX causes mic feedback.");
                }
                if (!ModelState.IsValid)
                {
                    StatusMessage = "❌ Settings not saved — Remote Audio needs explicit radio RX and TX devices.";
                    NetworkAddresses = GetLocalIPAddresses();
                    return Page();
                }
            }

            if (!WebBindAddress.TryParse(Settings.WebAddress, out _, out var webAddressError))
            {
                ModelState.AddModelError("Settings.WebAddress", webAddressError!);
                StatusMessage = "❌ Settings not saved — invalid Web Server address.";
                NetworkAddresses = GetLocalIPAddresses();
                return Page();
            }

            try
            {
                // Read-modify-write: load current settings so fields not on this form
                // (external app paths, LastRadioState, etc.) are not overwritten with defaults.
                var current = await _settingsService.GetSettingsAsync();

                // Capture pre-change values for restart-sensitive fields BEFORE we
                // overwrite `current` — used below to decide whether the user
                // needs to restart for the change to fully take effect (Issue #9).
                var oldRadioModel = current.RadioModel;
                var oldWebAddress = current.WebAddress;
                var oldHttpPort   = current.HttpPort;
                var oldHttpsEnabled = current.HttpsEnabled;
                var oldHttpsPort    = current.HttpsPort;

                // Capture pre-change CAT connection values so the radio reconnect
                // below only fires when something that actually affects the CAT
                // link changed — previously it ran unconditionally on every save,
                // including fields like Accessibility/Voice Control toggles that
                // have nothing to do with the radio connection.
                var oldSerialPort = current.SerialPort;
                var oldBaudRate   = current.BaudRate;

                // Capture pre-change SDR values so we can ask SdrManager to
                // restart its worker(s) when any SDR-related setting changes.
                // This makes adding/removing a VFO B SDR take effect immediately
                // instead of needing a full app restart.
                var oldSdr        = SdrSettingsSnapshot.Capture(current);

                current.RadioModel        = Settings.RadioModel;
                // HttpPort is bound from a number input; clamp to a sane range.
                // 1024+ avoids privileged-port territory; we'd reach the upper
                // limit through user typo long before normal use.
                current.HttpPort          = (Settings.HttpPort >= 1 && Settings.HttpPort <= 65535)
                    ? Settings.HttpPort
                    : 8080;
                current.AutoShutdownWhenNoBrowsers = Settings.AutoShutdownWhenNoBrowsers;
                current.ReleaseSdrWhenBrowsersClose = Settings.ReleaseSdrWhenBrowsersClose;
                current.OpenBrowserOnStartup = Settings.OpenBrowserOnStartup;
                current.SerialPort        = Settings.SerialPort;
                current.BaudRate          = Settings.BaudRate;
                current.PowerOffAtExit    = Settings.PowerOffAtExit;
                current.SoundFollowsVfo   = Settings.SoundFollowsVfo;
                current.TxAlertEnabled    = Settings.TxAlertEnabled;
                current.TxAlertSwrLimit   = TxAlertLimits.ClampSwr(Settings.TxAlertSwrLimit);
                current.TxAlertAlcEnabled = Settings.TxAlertAlcEnabled;
                current.TxAlertAlcPercent = TxAlertLimits.ClampAlcPercent(Settings.TxAlertAlcPercent);
                current.SwrStopEnabled    = Settings.SwrStopEnabled;
                current.SwrStopLimit      = RadioWebControl.Core.Services.TxSafety.SwrStopLimits.Clamp(Settings.SwrStopLimit);
                current.N1mmCatServerEnabled      = Settings.N1mmCatServerEnabled;
                current.N1mmCatServerPort         = Yaesu_Web_Control.Services.N1mm.N1mmCatServer.ClampPort(Settings.N1mmCatServerPort);
                current.N1mmCatServerAllowNetwork = Settings.N1mmCatServerAllowNetwork;
                current.RigctldAllowNetwork       = Settings.RigctldAllowNetwork;
                current.HrdServerEnabled          = Settings.HrdServerEnabled;
                current.HrdServerPort             = Yaesu_Web_Control.Services.Hrd.HrdServer.ClampPort(Settings.HrdServerPort);
                current.HrdServerAllowNetwork     = Settings.HrdServerAllowNetwork;
                current.AcLogEnabled              = Settings.AcLogEnabled;
                current.AcLogHost                 = Yaesu_Web_Control.Services.AcLog.AcLogClient.CleanHost(Settings.AcLogHost);
                current.AcLogPort                 = Yaesu_Web_Control.Services.AcLog.AcLogClient.ClampPort(Settings.AcLogPort);
                current.AcLogSendWsjtxQsos        = Settings.AcLogSendWsjtxQsos;
                current.AcLogSendSpotCalls        = Settings.AcLogSendSpotCalls;
                current.DxKeeperEnabled           = Settings.DxKeeperEnabled;
                current.DxKeeperHost              = Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient.CleanHost(Settings.DxKeeperHost);
                current.DxKeeperPort              = Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient.ClampPort(Settings.DxKeeperPort);
                current.DxLabCommanderEnabled     = Settings.DxLabCommanderEnabled;
                current.DxLabCommanderAllowTune   = Settings.DxLabCommanderAllowTune;
                current.DxKeeperSendSpotCalls     = Settings.DxKeeperSendSpotCalls;
                current.N1mmSpotFeedEnabled       = Settings.N1mmSpotFeedEnabled;
                current.N1mmSpotFeedPort          = Yaesu_Web_Control.Services.N1mm.N1mmSpotFeed.ClampPort(Settings.N1mmSpotFeedPort);
                current.N1mmSpotFeedRelayCluster  = Settings.N1mmSpotFeedRelayCluster;
                current.Log4omCallsignEnabled     = Settings.Log4omCallsignEnabled;
                current.Log4omHost                = RadioWebControl.Core.Services.Loggers.Log4omRemoteControl.CleanHost(Settings.Log4omHost);
                current.Log4omPort                = RadioWebControl.Core.Services.Loggers.Log4omRemoteControl.ClampPort(Settings.Log4omPort);
                // The same range MeterPollingService holds it to.
                current.MeterPollIntervalMs = Math.Clamp(Settings.MeterPollIntervalMs, 50, 1000);
                current.WebAddress        = Settings.WebAddress;
                current.SdrDeviceKeyA     = Settings.SdrDeviceKeyA ?? string.Empty;
                current.SdrDeviceKeyB     = Settings.SdrDeviceKeyB ?? string.Empty;
                current.SdrDeviceKey      = string.Empty;  // legacy field — kept blank in v2.3.0+ files
                current.SdrplayInstallPath = Settings.SdrplayInstallPath ?? string.Empty;
                current.SdrIfFrequencyHzA = Settings.SdrIfFrequencyHzA;
                current.SdrIfFrequencyHzB = Settings.SdrIfFrequencyHzB;
                current.SdrIfFrequencyHz  = 0;             // legacy field — kept zero once the per-VFO fields exist
                current.IfModeOffsets     = (Settings.IfModeOffsets ?? new IfModeOffsets()).Copy();
                current.IfModeOffsets.Clamp();
                current.SdrFrequencyTrimHzA = Math.Clamp(Settings.SdrFrequencyTrimHzA, -10_000, 10_000);
                current.SdrFrequencyTrimHzB = Math.Clamp(Settings.SdrFrequencyTrimHzB, -10_000, 10_000);
                (current.SdrSampleRateHzA, current.SdrSampleRateHzB) = SampleRatesAfterSave(
                    Settings.SdrSampleRateHz, current.SdrSampleRateHzA, current.SdrSampleRateHzB);
                current.SdrSampleRateHz   = 0;             // legacy field — kept zero in v2.3.0+ files
                current.SdrFftSize        = Yaesu_Web_Control.Services.Sdr.SpectrumSpanPlan.IsValidWideFftSize(Settings.SdrFftSize) ? Settings.SdrFftSize : current.SdrFftSize;
                current.SdrSpurSdrProfilesA   = (Settings.SdrSpurSdrProfilesA   ?? new()).Where(Yaesu_Web_Control.Services.Sdr.SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                current.SdrSpurSdrProfilesB   = (Settings.SdrSpurSdrProfilesB   ?? new()).Where(Yaesu_Web_Control.Services.Sdr.SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                current.SdrSpurRadioProfilesA = (Settings.SdrSpurRadioProfilesA ?? new()).Where(Yaesu_Web_Control.Services.Sdr.SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                current.SdrSpurRadioProfilesB = (Settings.SdrSpurRadioProfilesB ?? new()).Where(Yaesu_Web_Control.Services.Sdr.SpurProfileValidator.IsValidId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                current.BandPlan          = Settings.BandPlan;
                current.AutoModeChangeOnTune = Settings.AutoModeChangeOnTune;
                // MP comes fully loaded; the others have standard filters plus
                // whichever optional ones are ticked (RoofingFilters.For).
                var roofing = RoofingFilters.For(Settings.RadioModel, Settings.InstalledRoofingFilters);
                if (roofing != null)
                    current.InstalledRoofingFilters = roofing;
                if (Settings.CwMessages != null && Settings.CwMessages.Count == 5)
                    current.CwMessages = Settings.CwMessages;

                // Reader Mode. The width is clamped rather than validated away:
                // a value outside this range would be handed to CodeForHz and
                // come back as the nearest real filter anyway, so rejecting the
                // whole save over it would cost the operator their other edits
                // for nothing.
                current.CwReaderFilterHz = Math.Clamp(Settings.CwReaderFilterHz, 50, 1000);
                current.CwReaderUseApf   = Settings.CwReaderUseApf;

                // RTTY. These three have to be copied here like everything
                // else: this handler writes field by field onto the stored
                // settings, so a property with no line in it is thrown away on
                // save while the page still says "saved successfully" and the
                // old value is what comes back. All three were added with
                // their checkboxes and without their copies, which is exactly
                // how that looks from the outside - a switch that will not
                // stay where it is put.
                current.RttyContestMode    = Settings.RttyContestMode;
                current.RttyTunerSetMode   = Settings.RttyTunerSetMode;
                current.RttyTunerMode      = Yaesu_Web_Control.Services.Rtty.RttyTunerModeService.Normalise(Settings.RttyTunerMode)
                                             ?? current.RttyTunerMode;
                current.RttyAutoCentreMark = Settings.RttyAutoCentreMark;
                current.RttySetupCat       = (Settings.RttySetupCat ?? "").Trim();
                current.RttySetupOnBand    = Settings.RttySetupOnBand;

                // DX cluster settings — copy through. Normalise callsign to upper case.
                // Password is stored separately in DxClusterCredentialsStore and never
                // written into ApplicationSettings or sent back to the browser.
                current.DxClusterEnabled         = Settings.DxClusterEnabled;
                current.DxClusterHost            = (Settings.DxClusterHost ?? "").Trim();
                current.DxClusterPort            = Settings.DxClusterPort > 0 ? Settings.DxClusterPort : 7300;
                current.DxClusterLoginCallsign   = (Settings.DxClusterLoginCallsign ?? "").Trim().ToUpperInvariant();
                if (ClearDxClusterPassword)
                    _dxClusterCredentials.ClearPassword();
                else if (!string.IsNullOrWhiteSpace(DxClusterPasswordInput))
                    _dxClusterCredentials.SavePassword(DxClusterPasswordInput);
                current.DxSpotAgeMinutes         = Settings.DxSpotAgeMinutes > 0 ? Settings.DxSpotAgeMinutes : 15;
                current.DxClusterPostLoginCommands = Settings.DxClusterPostLoginCommands ?? "";

                // Accessibility
                current.ShowFrequencyArrowButtons = Settings.ShowFrequencyArrowButtons;
                // Space cannot round-trip as a lone " " through HTML form posts —
                // store the KeyboardEvent.code token "Space" (and migrate legacy " ").
                current.TxToggleKey = NormalizeTxToggleKey(Settings.TxToggleKey);

                // Voice Control (v1)
                current.VoiceControlEnabled = Settings.VoiceControlEnabled;
                current.VoiceSpokenConfirmationEnabled = Settings.VoiceSpokenConfirmationEnabled;

                // Remote audio + optional HTTPS
                current.AudioStreamingEnabled = Settings.AudioStreamingEnabled;
                current.AudioRadioRxDevice = Settings.AudioRadioRxDevice ?? "";
                current.AudioRadioTxDevice = Settings.AudioRadioTxDevice ?? "";
                current.FilterScopeAudioEnabled = Settings.FilterScopeAudioEnabled;
                // AudioRxGain / AudioTxGain are live-only (Mic & Gain / pop-out → /api/audio/gain).
                // Do not overwrite them from this form — the inputs were removed from Settings.

                // Radio Display — on/off, the capture device and auto start live
                // here (and in the Setup Wizard). FPS / quality / size stay on
                // the Radio Display panel APIs. The capture loop rereads the
                // settings and reopens on a device change by itself.
                current.VideoDisplayEnabled = Settings.VideoDisplayEnabled;
                current.VideoAutoStart = Settings.VideoAutoStart;
                var videoKey = (Settings.VideoCaptureDeviceKey ?? "").Trim();
                if (videoKey.Length == 0)
                    current.VideoCaptureDeviceKey = "";
                else if (Yaesu_Web_Control.Services.Video.VideoDeviceKey.IsPersistableKey(videoKey))
                    current.VideoCaptureDeviceKey = Yaesu_Web_Control.Services.Video.VideoDeviceKey.Upgrade(videoKey);

                current.HttpsEnabled = Settings.HttpsEnabled;
                current.HttpsPort = (Settings.HttpsPort >= 1 && Settings.HttpsPort <= 65535)
                    ? Settings.HttpsPort
                    : 8443;
                current.HttpsSanHosts = Settings.HttpsSanHosts ?? "";
                current.AllowedHostNames = Settings.AllowedHostNames ?? "";

                // Diagnostics
                current.DetailedLogging = Settings.DetailedLogging;

                await _settingsService.SaveSettingsAsync(current);

                // Apply the log level immediately rather than at next startup.
                // A user who has just been asked for a detailed log needs it to
                // cover the fault they are about to reproduce, and restarting
                // to enable logging can clear the state that caused it.
                Yaesu_Web_Control.Services.LogLevelController.Apply(current.DetailedLogging);

                // Only reconnect the radio if something that actually affects the
                // CAT link changed — Radio Model (different init command set),
                // Serial Port, or Baud Rate. Previously this ran on every save
                // regardless of which field changed, so even an unrelated toggle
                // (e.g. Accessibility/Voice Control) would visibly reconnect the
                // radio.
                bool catConnectionChanged =
                       !string.Equals(oldRadioModel, current.RadioModel, StringComparison.Ordinal)
                    || !string.Equals(oldSerialPort, current.SerialPort, StringComparison.OrdinalIgnoreCase)
                    || oldBaudRate != current.BaudRate;

                if (catConnectionChanged)
                {
                    // Reset initialization status so app will try again
                    Yaesu_Web_Control.Services.AppStatus.InitializationStatus = "initializing";

                    // Automatic retry: trigger radio initialization in the background rather
                    // than awaiting it here. The full sequence (CAT burst, DT0 wait up to 5s,
                    // state restore, auto-info settle) can legitimately take several seconds,
                    // which was blocking this POST response and making Save appear to hang
                    // (wa6auf11, #73 follow-up). The existing initializing-overlay/polling on
                    // the main page already handles showing progress once redirected there.
                    // InitializeRadioAsync's own top-level catch means this never surfaces an
                    // unobserved exception.
                    _ = _radioInitializationService.InitializeRadioAsync();
                }

                // Decide whether a restart is needed BEFORE handling any SDR
                // worker restart failure so a simultaneous radio-model, address,
                // or port change still surfaces the restart-required banner even
                // if the SDR restart fails or rolls back.
                var reasons = new List<string>();
                if (!string.Equals(oldRadioModel, current.RadioModel, StringComparison.Ordinal))
                    reasons.Add($"radio model ({oldRadioModel} → {current.RadioModel})");
                if (!string.Equals(oldWebAddress, current.WebAddress, StringComparison.Ordinal))
                    reasons.Add($"web server address ({oldWebAddress} → {current.WebAddress})");
                if (oldHttpPort != current.HttpPort)
                    reasons.Add($"HTTP port ({oldHttpPort} → {current.HttpPort})");
                if (oldHttpsEnabled != current.HttpsEnabled || oldHttpsPort != current.HttpsPort)
                    reasons.Add("HTTPS settings");
                if (reasons.Count > 0)
                {
                    RestartRequiredReason = string.Join(" and ", reasons);
                }

                StatusMessage = "✓ Settings saved successfully.";

                // If any SDR-related setting changed, ask SdrManager to restart its
                // worker(s) so the new configuration takes effect immediately.
                // Without this, adding/removing/changing an SDR would silently
                // require a full app restart — the SdrManager loop only re-reads
                // settings when its CancellationToken fires.
                bool sdrCommonChanged =
                       oldSdr.FftSize != current.SdrFftSize
                    || !oldSdr.IfModeOffsets.SameAs(current.IfModeOffsets);
                bool sdrChangedA = sdrCommonChanged
                    || !string.Equals(oldSdr.DeviceKeyA, current.SdrDeviceKeyA ?? string.Empty, StringComparison.Ordinal)
                    || oldSdr.IfHzA         != current.SdrIfFrequencyHzA
                    || oldSdr.TrimA         != current.SdrFrequencyTrimHzA
                    || oldSdr.SampleRateHzA != current.SdrSampleRateHzA;
                bool sdrChangedB = sdrCommonChanged
                    || !string.Equals(oldSdr.DeviceKeyB, current.SdrDeviceKeyB ?? string.Empty, StringComparison.Ordinal)
                    || oldSdr.IfHzB         != current.SdrIfFrequencyHzB
                    || oldSdr.TrimB         != current.SdrFrequencyTrimHzB
                    || oldSdr.SampleRateHzB != current.SdrSampleRateHzB;
                if (sdrChangedA || sdrChangedB)
                {
#if WINDOWS
                    _logger.LogInformation("Settings: SDR settings changed — restarting SdrManager workers");
                    var sdrOutcome = await ApplySdrRestartOrRollbackAsync(
                        _sdrManager, _settingsService, current, oldSdr, sdrChangedA, sdrChangedB);
                    if (sdrOutcome.Error is not null)
                    {
                        if (sdrOutcome.RolledBack)
                        {
                            oldSdr.Restore(Settings);
                            Settings.SdrSampleRateHz = Settings.SdrSampleRateHzA;
                            StatusMessage = $"❌ SDR settings were not applied: {sdrOutcome.Error} Previous SDR settings restored.";
                            ModelState.AddModelError(string.Empty, $"SDR settings were not applied: {sdrOutcome.Error}");
                            DetectedSdrplayInstallPath = SdrplayDllResolver.DetectInstallDir();
                            NetworkAddresses = GetLocalIPAddresses();
                            return Page();
                        }

                        // Device is unplugged or the SDR service is not running: keep the saved
                        // selection so the worker can start automatically once it appears.
                        StatusMessage = $"⚠️ Settings saved, but the SDR could not start right now: {sdrOutcome.Error} It will start automatically when the device is connected.";
                    }
#else
                    _logger.LogInformation("Settings: SDR settings changed — ignored on this host (SDR not available)");
#endif
                }

#if WINDOWS
                _ = _sdrManager.RefreshSpurSettingsAsync();
#endif

                _logger.LogInformation(
                    "Settings updated: RadioModel={RadioModel}, SerialPort={SerialPort}, BaudRate={BaudRate}, WebAddress={WebAddress}",
                    Settings.RadioModel, Settings.SerialPort, Settings.BaudRate, Settings.WebAddress);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving settings");
                StatusMessage = "❌ Error saving settings. Please try again.";
                ModelState.AddModelError(string.Empty, "An error occurred while saving settings.");
                NetworkAddresses = GetLocalIPAddresses();
                return Page();
            }

            // Back to the Settings window if that's where Save was pressed.
            return Request.Query["window"] == "settings" ? RedirectToPage(new { window = "settings" }) : RedirectToPage();
        }

        /// <summary>
        /// Restart Now action — invoked from the restart-required banner on the
        /// Settings page. Spawns a small detached helper that waits two seconds
        /// then relaunches the YWC executable, broadcasts ServerShutdown so any
        /// open browser tab shows "Yaesu Web Control is restarting",
        /// and stops the host. The pages reload themselves once the app is back.
        ///
        /// Restart only works when running as the published `Yaesu_Web_Control.exe`
        /// — if YWC was launched via `dotnet run` the auto-relaunch path is
        /// skipped, but the host still stops cleanly. Dev users can rerun
        /// `dotnet run` manually.
        /// </summary>
        public async Task<IActionResult> OnPostRestartAsync()
        {
            // Tell open browser tabs the server is going down so they don't sit
            // on stale data. Best-effort — short timeout so we don't block the
            // restart if SignalR is slow.
            try
            {
                await _hubContext.Clients.All
                    .SendAsync("RadioStateUpdate", new { property = "ServerShutdown", value = true, restart = true })
                    .WaitAsync(TimeSpan.FromMilliseconds(300));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to broadcast ServerShutdown before restart");
            }

            // Schedule a relaunch of the same exe. We use a detached cmd helper
            // that waits 2 s (long enough for the current host to fully stop and
            // release its HTTP port) and then `start`s the exe — `start` returns
            // immediately so cmd exits cleanly, leaving the new YWC running.
            try
            {
                var exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath) &&
                    exePath.EndsWith("Yaesu_Web_Control.exe", StringComparison.OrdinalIgnoreCase) &&
                    System.IO.File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName  = "cmd.exe",
                        Arguments = $"/c timeout /t 2 /nobreak >nul && start \"\" \"{exePath}\"{RadioWebControl.Core.Services.RigName.RestartArguments(Environment.ProcessId)}",
                        UseShellExecute = false,
                        CreateNoWindow  = true,
                    });
                    _logger.LogInformation("Scheduled YWC relaunch via detached cmd helper: {Exe}", exePath);
                }
                else
                {
                    _logger.LogWarning("Skipping auto-relaunch — running under dotnet run or exe not found. User will need to relaunch manually.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to schedule YWC relaunch — user will need to relaunch manually");
            }

            // Stop the host. Hosted services (MeterPollingService, the tray icon,
            // etc.) get their StopAsync calls; the multiplexer's serial port is
            // closed cleanly via RadioInitializationService.StopAsync.
            // A restart is not a close: the radio stays on.
            Yaesu_Web_Control.Services.AppLifecycle.RestartRequested = true;
            _lifetime.StopApplication();
            return new EmptyResult();
        }

        private List<string> GetLocalIPAddresses()
        {
            var addresses = new List<string>();

            try
            {
                var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                                ni.NetworkInterfaceType != NetworkInterfaceType.Loopback);

                foreach (var networkInterface in networkInterfaces)
                {
                    var ipProperties = networkInterface.GetIPProperties();
                    foreach (var ip in ipProperties.UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork) // IPv4 only
                        {
                            addresses.Add(ip.Address.ToString());
                        }
                    }
                }

                _logger.LogDebug("Detected network addresses: {Addresses}", string.Join(", ", addresses));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to detect network addresses");
            }

            return addresses;
        }

        /// <summary>
        /// Windows: COM ports. Unix: serial device nodes under /dev (prefer cu.*).
        /// </summary>
        private static bool IsValidSerialPort(string? port)
        {
            if (string.IsNullOrWhiteSpace(port)) return false;
            if (OperatingSystem.IsWindows())
                return port.StartsWith("COM", StringComparison.OrdinalIgnoreCase);
            return port.StartsWith("/dev/", StringComparison.Ordinal);
        }

        /// <summary>
        /// Space cannot round-trip through an HTML form as a lone " " (Tag Helpers
        /// and browsers treat whitespace-only input values as empty). Persist the
        /// KeyboardEvent.code token instead; migrate any legacy " " on save.
        /// </summary>
        internal readonly record struct SdrSettingsSnapshot(
            string DeviceKeyA, string DeviceKeyB,
            long IfHzA, long IfHzB,
            int TrimA, int TrimB,
            double SampleRateHzA, double SampleRateHzB,
            int FftSize, IfModeOffsets IfModeOffsets)
        {
            public static SdrSettingsSnapshot Capture(ApplicationSettings s) => new(
                s.SdrDeviceKeyA ?? string.Empty, s.SdrDeviceKeyB ?? string.Empty,
                s.SdrIfFrequencyHzA, s.SdrIfFrequencyHzB,
                s.SdrFrequencyTrimHzA, s.SdrFrequencyTrimHzB,
                s.SdrSampleRateHzA, s.SdrSampleRateHzB,
                s.SdrFftSize, s.IfModeOffsets?.Copy() ?? new IfModeOffsets());

            public void Restore(ApplicationSettings s)
            {
                s.SdrDeviceKeyA       = DeviceKeyA;
                s.SdrDeviceKeyB       = DeviceKeyB;
                s.SdrIfFrequencyHzA   = IfHzA;
                s.SdrIfFrequencyHzB   = IfHzB;
                s.SdrFrequencyTrimHzA = TrimA;
                s.SdrFrequencyTrimHzB = TrimB;
                s.SdrSampleRateHzA    = SampleRateHzA;
                s.SdrSampleRateHzB    = SampleRateHzB;
                s.SdrFftSize          = FftSize;
                s.IfModeOffsets       = IfModeOffsets.Copy();
            }
        }

        internal readonly record struct SdrApplyOutcome(string? Error, bool RolledBack);

        /// <summary>
        /// True when a worker startup failure is because the SDR hardware is unplugged
        /// or the SDRplay API service is stopped, rather than an invalid setting.
        /// In that case Settings keeps the saved choice with a warning so the worker
        /// starts automatically once the device appears.
        /// </summary>
        internal static bool IsMissingDeviceError(string error) =>
               error.Contains("not found", StringComparison.OrdinalIgnoreCase)
            || error.Contains("Check it is connected", StringComparison.OrdinalIgnoreCase)
            || error.Contains("sdrplay_api_Open", StringComparison.OrdinalIgnoreCase)
            || error.Contains("could not open device", StringComparison.OrdinalIgnoreCase)
            || error.Contains("not installed", StringComparison.OrdinalIgnoreCase)
            || error.Contains("not running", StringComparison.OrdinalIgnoreCase)
            || error.Contains("no devices", StringComparison.OrdinalIgnoreCase);

        internal static async Task<SdrApplyOutcome> ApplySdrRestartOrRollbackAsync(
            Yaesu_Web_Control.Services.Sdr.SdrManager sdrManager,
            ISettingsService settingsService,
            ApplicationSettings saved,
            SdrSettingsSnapshot previous,
            bool changedA,
            bool changedB)
        {
            var tasks = new List<Task<string?>>(2);
            if (changedA) tasks.Add(sdrManager.RestartAndWaitAsync("A"));
            if (changedB) tasks.Add(sdrManager.RestartAndWaitAsync("B"));
            var outcomes = await Task.WhenAll(tasks);
            string? error = outcomes.FirstOrDefault(e => e is not null);
            if (error is null) return new SdrApplyOutcome(null, RolledBack: false);

            if (IsMissingDeviceError(error))
                return new SdrApplyOutcome(error, RolledBack: false);

            // The FT-710's USB scope can take more than the start wait to
            // open the first time after power-on, and the worker keeps
            // retrying. Keep the choice rather than undo it.
            if (error == Yaesu_Web_Control.Services.Sdr.SdrManager.StartTimedOut
                && ((changedA && Yaesu_Web_Control.Services.Sdr.Ft710ScopeFrame.IsScopeKey(saved.SdrDeviceKeyA))
                 || (changedB && Yaesu_Web_Control.Services.Sdr.Ft710ScopeFrame.IsScopeKey(saved.SdrDeviceKeyB))))
                return new SdrApplyOutcome(error, RolledBack: false);

            previous.Restore(saved);
            await settingsService.SaveSettingsAsync(saved);
            if (changedA) sdrManager.RequestRestart("A");
            if (changedB) sdrManager.RequestRestart("B");
            return new SdrApplyOutcome(error, RolledBack: true);
        }

        private static string NormalizeTxToggleKey(string? key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (key == " " || key.Equals("Space", StringComparison.OrdinalIgnoreCase))
                return "Space";
            return key;
        }
    }
}