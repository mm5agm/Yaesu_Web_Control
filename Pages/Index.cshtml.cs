using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Yaesu_Web_Control.Services;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;

namespace Yaesu_Web_Control.Pages
{
    // Add this at the top or in a suitable namespace
    public class RadioStateViewModel
    {
        public VfoViewModel vfoA { get; set; } = new VfoViewModel();
        public VfoViewModel vfoB { get; set; } = new VfoViewModel();
    }

    public class VfoViewModel
    {
        public long frequency { get; set; }
        public string band { get; set; } = string.Empty;
        public int sMeter { get; set; }
        public int power { get; set; } // <-- KEEP this property for VFO A usage
        public string mode { get; set; } = string.Empty;
        public string antenna { get; set; } = string.Empty;
    }

    public class IndexModel : PageModel
    {
        private readonly RadioStateService _radioStateService;
        private readonly ISettingsService _settingsService;

        public IndexModel(RadioStateService radioStateService, ISettingsService settingsService)
        {
            _radioStateService = radioStateService;
            _settingsService = settingsService;
        }

        public string SelectedBandA { get; set; } = string.Empty;
        public string SelectedBandB { get; set; } = string.Empty;

        // External app button visibility and names
        public bool ShowApp1Button { get; set; } = true;
        public bool ShowApp2Button { get; set; } = true;
        public bool ShowApp3Button { get; set; } = true;
        public bool ShowApp4Button { get; set; } = false;
        public bool ShowApp5Button { get; set; } = false;
        public string App1Name { get; set; } = "WSJT-X";
        public string App2Name { get; set; } = "JTAlert";
        public string App3Name { get; set; } = "Log4OM";
        public string App4Name { get; set; } = "GridTracker";
        public string App5Name { get; set; } = "Fldigi";

        /// <summary>Logger buttons ticked in Application Setup (none in Docker). Models/LoggerApps.cs.</summary>
        public IReadOnlyList<Models.LoggerApp> LoggerButtons { get; set; } = [];

        // MIC Gain persisted value
        public int MicGain { get; set; } = 50;

        public bool ProcEnabled { get; set; } = false;
        public int ProcLevel { get; set; } = 50;

        public bool AtuEnabled { get; set; } = false;
        public int AfGainA { get; set; } = 0;
        public int AfGainB { get; set; } = 0;
        public bool MonitorOn { get; set; } = false;
        public int MonitorLevelA { get; set; } = 0;
        public bool VoxOn { get; set; } = false;
        public int VoxGain { get; set; } = 50;
        public int VoxDelay { get; set; } = 50;
        public int AntiVoxGain { get; set; } = 50;
        public int CwSpeed { get; set; } = 20;
        public string CwBreakIn { get; set; } = "0";
        public int CwBreakInDelay { get; set; } = 200;
        public int CwWeight { get; set; }   // tenths, 0 = not known
        public int CwPitch { get; set; } = 30;
        public List<string> CwMessages { get; set; } = new() { "CQ CQ DE {CALL}", "TU 73", "QRZ?", "UR 5NN", "DE {CALL}" };
        public string FmShiftDir { get; set; } = "0";
        public int FmOffsetHz { get; set; } = 600000;
        public string CtcssMode { get; set; } = "00";
        public string CtcssTone { get; set; } = "000";

        public double SdrSampleRateHz  { get; set; } = 2_000_000;
        public double SdrSampleRateHzA { get; set; } = 2_000_000;
        public double SdrSampleRateHzB { get; set; } = 2_000_000;

        // Per-VFO spectrum DSP knobs — initial values for the Low/High/Zoom
        // sliders on each spectrum panel. Persisted server-side; see
        // ApplicationSettings.SdrSpectrum* and Controllers/SdrController dsp endpoint.
        public float SdrSpectrumGainA   { get; set; } = 1.0f;
        public float SdrSpectrumGainB   { get; set; } = 1.0f;
        public float SdrSpectrumLowDbA  { get; set; } = -120f;
        public float SdrSpectrumLowDbB  { get; set; } = -120f;
        public float SdrSpectrumHighDbA { get; set; } = 0f;
        public float SdrSpectrumHighDbB { get; set; } = 0f;

        public string BandPlan { get; set; } = "Region1";

        /// <summary>The operator's RTTY mode: what the tuner switches to, and
        /// what the RTTY Contest band keys use.</summary>
        public string RttyMode { get; set; } = Services.Rtty.RttyTunerModeService.RttyMode;

        /// <summary>When false, tuning by clicking the spectrum or a DX spot
        /// leaves the mode alone instead of setting it from the band plan.
        /// Settings &gt; Band Plan; discussion #169.</summary>
        public bool AutoModeChangeOnTune { get; set; } = true;
        public string RadioModel { get; set; } = "FTdx101MP";

        /// <summary>The older Yaesu CAT (the FT-847 and FT-817/818/857/897): the pages hide what it cannot reach.</summary>
        public bool LimitedCat => RadioCapabilities.HasLimitedCat(RadioModel);

        /// <summary>The radio can be told which VFO to receive on: on the FT-817/818 that is the one limited-CAT key the Radio page keeps.</summary>
        public bool CanSelectRxVfo => RadioCapabilities.CanSelectRxVfo(RadioModel);
        public List<string> InstalledRoofingFilters { get; set; } = new() { "6", "7", "8", "9", "A" };

        // Accessibility — show ▲/▼ arrow buttons beside each VFO's frequency
        // display for users who can't use a scroll wheel (Yuri W4YSW, etc.).
        // Default false; user enables via Settings > Accessibility.
        public bool ShowFrequencyArrowButtons { get; set; } = false;

        /// <summary>True when Settings has Radio Display enabled, so Index can
        /// hide the standalone Radio Scope card (those controls live on the
        /// video panel instead) and render the video toolbar.</summary>
        public bool VideoDisplayEnabled { get; set; } = false;

        // Optional browser key that toggles TX. Empty = disabled.
        public string TxToggleKey { get; set; } = string.Empty;

        /// <summary>True on the Windows product host (tray/voice/SDR available).</summary>
#if WINDOWS
        public bool IsWindowsHost { get; } = true;
#else
        public bool IsWindowsHost { get; } = false;
#endif

        // Voice control nudge step defaults for each VFO's mic button
        // dropdown, server-rendered so voice-control.js has a starting
        // value before it can fetch/receive anything.
        public long VoiceNudgeStepHzA { get; set; } = 10_000;
        public long VoiceNudgeStepHzB { get; set; } = 10_000;
        // Voice control on (Settings > Voice Control). Windows only: SAPI does
        // the recognising, so the CAT-only host never shows the mic keys.
        // The Radio page uses it; Classic and Experimental read the setting in
        // their layouts.
        public bool VoiceEnabled { get; set; }

        public RadioStateService RadioState => _radioStateService;

        public RadioStateViewModel State { get; set; } = new RadioStateViewModel();

        // The view this page is, saved as ApplicationSettings.LastView when it
        // loads so the next start-up opens it (see /start). Null on the
        // pop-out windows that share this model.
        protected virtual string? ViewKey => Models.AppViews.Classic;

        public async Task<IActionResult> OnGetAsync()
        {
            // Deliberately no server-side redirect to Settings on
            // InitializationStatus == "error" here. If radio initialization
            // keeps failing (e.g. an unhandled exception deep in the init
            // sequence — see Issue #65, FTDX3000), that status flag can get
            // stuck at "error" indefinitely, since nothing resets it except
            // a fully successful re-init. A hard redirect here trapped users
            // on the Settings page with no way back to Home even after they
            // proved the radio was reachable (Test Connection succeeding).
            // The client-side initOverlay/pollInitStatus in site.js already
            // surfaces the error with a link to Settings without forcing
            // navigation, which is the correct, non-trapping UX.

            // Load app button visibility and names
            var settings = await _settingsService.GetSettingsAsync();

            // Remember this view so the next start-up opens it (see /start).
            if (ViewKey is { } view && settings.LastView != view)
            {
                settings.LastView = view;
                await _settingsService.SaveSettingsAsync(settings);
            }
#if WINDOWS
            VoiceEnabled = settings.VoiceControlEnabled;
#endif
            // In Docker the buttons can't start anything: the container has no
            // desktop and none of the user's programs, so they're hidden there.
            var canLaunchApps = !HostRuntime.IsContainer;
            ShowApp1Button = canLaunchApps && settings.ShowWsjtxButton;
            ShowApp2Button = canLaunchApps && settings.ShowJtalertButton;
            ShowApp3Button = canLaunchApps && settings.ShowLog4omButton;
            ShowApp4Button = canLaunchApps && settings.ShowGridtrackerButton;
            ShowApp5Button = canLaunchApps && settings.ShowFldigiButton;
            LoggerButtons = canLaunchApps
                ? Models.LoggerApps.All.Where(a => Models.LoggerApps.Show(settings, a)).ToList()
                : [];
            ShowFrequencyArrowButtons = settings.ShowFrequencyArrowButtons;
            TxToggleKey = settings.TxToggleKey == " " ? "Space" : (settings.TxToggleKey ?? string.Empty);
            App1Name = settings.App1Name;
            App2Name = settings.App2Name;
            App3Name = settings.App3Name;
            App4Name = settings.App4Name;
            App5Name = settings.App5Name;
            SdrSampleRateHz  = settings.SdrSampleRateHzA;     // legacy single value, used by old code paths
            SdrSampleRateHzA = settings.SdrSampleRateHzA;
            SdrSampleRateHzB = settings.SdrSampleRateHzB;
            SdrSpectrumGainA   = settings.SdrSpectrumGainA;
            SdrSpectrumGainB   = settings.SdrSpectrumGainB;
            SdrSpectrumLowDbA  = settings.SdrSpectrumLowDbA;
            SdrSpectrumLowDbB  = settings.SdrSpectrumLowDbB;
            SdrSpectrumHighDbA = settings.SdrSpectrumHighDbA;
            SdrSpectrumHighDbB = settings.SdrSpectrumHighDbB;
            VoiceNudgeStepHzA = settings.VoiceNudgeStepHzA;
            VoiceNudgeStepHzB = settings.VoiceNudgeStepHzB;
            BandPlan = settings.BandPlan switch { "UK" => "Region1", "USA" => "Region2", var v => v };
            AutoModeChangeOnTune = settings.AutoModeChangeOnTune;
            RttyMode = Services.Rtty.RttyTunerModeService.TargetMode(settings);
            RadioModel = settings.RadioModel;
            InstalledRoofingFilters = settings.InstalledRoofingFilters;
            VideoDisplayEnabled = settings.VideoDisplayEnabled;

            // Load persisted MIC Gain, PROC, and other TX controls
            MicGain = _radioStateService.MicGain;
            ProcEnabled = _radioStateService.ProcEnabled;
            ProcLevel = _radioStateService.ProcLevel;
            AtuEnabled = _radioStateService.AtuEnabled;
            AfGainA = _radioStateService.AfGainA;
            AfGainB = _radioStateService.AfGainB;
            MonitorOn = _radioStateService.MonitorOn;
            MonitorLevelA = _radioStateService.MonitorLevelA;
            VoxOn = _radioStateService.VoxOn;
            VoxGain = _radioStateService.VoxGain;
            VoxDelay = _radioStateService.VoxDelay;
            AntiVoxGain = _radioStateService.AntiVoxGain;
            CwSpeed = _radioStateService.CwSpeed;
            CwBreakIn = _radioStateService.CwBreakIn;
            CwBreakInDelay = _radioStateService.CwBreakInDelay;
            CwWeight = _radioStateService.CwWeight;
            CwPitch = _radioStateService.CwPitch;
            CwMessages = settings.CwMessages;
            FmShiftDir = _radioStateService.FmShiftDir;
            FmOffsetHz = _radioStateService.FmOffsetHz;
            CtcssMode = _radioStateService.CtcssMode;
            CtcssTone = _radioStateService.CtcssTone;

            // VFO A (keep as is)
            State.vfoA.frequency = _radioStateService.FrequencyA;
            State.vfoA.band = _radioStateService.BandA;
            State.vfoA.sMeter = _radioStateService.SMeterA ?? 0;
            State.vfoA.power = _radioStateService.Power;
            State.vfoA.mode = _radioStateService.ModeA ?? "";
            State.vfoA.antenna = _radioStateService.AntennaA ?? "";

            // VFO B (remove power assignment)
            State.vfoB.frequency = _radioStateService.FrequencyB;
            State.vfoB.band = _radioStateService.BandB;
            State.vfoB.sMeter = _radioStateService.SMeterB ?? 0;
            State.vfoB.mode = _radioStateService.ModeB ?? "";
            State.vfoB.antenna = _radioStateService.AntennaB ?? "";

            return Page();
        }
    }
}