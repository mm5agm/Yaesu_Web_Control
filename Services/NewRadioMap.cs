using RadioWebControl.Core.Services.Profiles;
using S = Yaesu_Web_Control.Models.ApplicationSettings;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// What a new radio can copy from another (NewRadioPage). A new setting must
    /// be added to one of these lists: NewRadioMapTests says so if it isn't. If
    /// in doubt it goes in Never, above all if it opens anything to the network,
    /// can transmit, or is about one radio or its cables.
    /// </summary>
    public static class NewRadioMap
    {
        public static readonly CopyMap Map = new(
            Groups:
            [
                new("station", "Callsign, locator and band plan", "", true,
                    [nameof(S.BandPlan), nameof(S.DxClusterLoginCallsign)],
                    []),
                new("spots", "DX spots and Reverse Beacon Network", "", true,
                    [
                    nameof(S.N1mmSpotFeedEnabled), nameof(S.N1mmSpotFeedPort), nameof(S.N1mmSpotFeedRelayCluster),
                    nameof(S.DxClusterEnabled), nameof(S.DxClusterHost), nameof(S.DxClusterPort), nameof(S.DxSpotAgeMinutes),
                    nameof(S.DxClusterPostLoginCommands), nameof(S.DxClusterWatchedCallsigns), nameof(S.Rbn)],
                    []),
                new("programs", "Loggers and other programs", "If WSJT-X is started with a rig name, change it in Settings afterwards", true,
                    [
                    nameof(S.N1mmCatServerEnabled), nameof(S.N1mmCatServerPort), nameof(S.HrdServerEnabled), nameof(S.HrdServerPort),
                    nameof(S.AcLogEnabled), nameof(S.AcLogHost), nameof(S.AcLogPort), nameof(S.AcLogSendWsjtxQsos),
                    nameof(S.AcLogSendSpotCalls), nameof(S.DxKeeperEnabled), nameof(S.DxKeeperHost), nameof(S.DxKeeperPort),
                    nameof(S.DxLabCommanderEnabled), nameof(S.DxLabCommanderAllowTune), nameof(S.DxKeeperSendSpotCalls),
                    nameof(S.Log4omCallsignEnabled), nameof(S.Log4omHost), nameof(S.Log4omPort), nameof(S.WsjtxCommandLine),
                    nameof(S.JtalertCommandLine), nameof(S.Log4omCommandLine), nameof(S.GridtrackerCommandLine),
                    nameof(S.FldigiCommandLine), nameof(S.App1Name), nameof(S.App2Name), nameof(S.App3Name), nameof(S.App4Name),
                    nameof(S.App5Name), nameof(S.ShowWsjtxButton), nameof(S.ShowJtalertButton), nameof(S.ShowLog4omButton),
                    nameof(S.ShowGridtrackerButton), nameof(S.ShowFldigiButton), nameof(S.N1mmCommandLine), nameof(S.DxlabCommandLine),
                    nameof(S.HrdLogCommandLine), nameof(S.AclogCommandLine), nameof(S.ShowN1mmButton), nameof(S.ShowDxlabButton),
                    nameof(S.ShowHrdLogButton), nameof(S.ShowAclogButton), nameof(S.WsjtxUdpAddress), nameof(S.WsjtxUdpPort),
                    nameof(S.WsjtxOnAnotherPc), nameof(S.WsjtxIntegrationEnabled)],
                    []),
                new("screen", "Colours, layout and screen choices", "Also CW messages and button labels", true,
                    [
                    nameof(S.HttpPort), nameof(S.AutoShutdownWhenNoBrowsers), nameof(S.TxAlertSwrLimit), nameof(S.TxAlertAlcEnabled),
                    nameof(S.TxAlertAlcPercent), nameof(S.OpenBrowserOnStartup), nameof(S.LastView), nameof(S.Ft8TilesEnabled),
                    nameof(S.Ft8TilesCqLimit), nameof(S.AutoModeChangeOnTune), nameof(S.CwMessages), nameof(S.CwReaderFilterHz),
                    nameof(S.CwReaderUseApf), nameof(S.ShowFrequencyArrowButtons)],
                    ["flex-layouts.json", "rtty-contest-layouts.json", "labels.json"]),
                new("voice", "Voice control and accessibility", "", true,
                    [
                    nameof(S.VoiceControlEnabled), nameof(S.VoiceSpokenConfirmationEnabled), nameof(S.VoiceNudgeStepHzA),
                    nameof(S.VoiceNudgeStepHzB), nameof(S.VoiceActiveLocale), nameof(S.VoiceSetupGridColumns),
                    nameof(S.VoiceSetupGridRows)],
                    ["Voice/", "Grammars/"]),
                new("rotator", "Rotator", "", true,
                    [],
                    ["rotator.json"]),
                new("memories", "Memories and memory banks", "Some channels may not suit this radio", false,
                    [],
                    ["memories.json", "memory-banks.json"]),
                new("buttons", "CAT buttons", "Commands differ between radios, and some may transmit", false,
                    [nameof(S.CatButtons)],
                    []),
            ],
            // The SWR that stops transmitting; never that the stop was switched off.
            Always: [nameof(S.SwrStopLimit)],
            // WebAddress is carried over only when it is "this PC only" (ProfileCopy).
            Never:
            [
                nameof(S.SerialPort), nameof(S.BaudRate), nameof(S.MeterPollIntervalMs), nameof(S.WebAddress),
                nameof(S.WebAddressMigrated), nameof(S.PowerOffAtExit), nameof(S.SoundFollowsVfo), nameof(S.TxAlertEnabled), nameof(S.SwrStopEnabled),
                nameof(S.N1mmCatServerAllowNetwork), nameof(S.RigctldAllowNetwork), nameof(S.HrdServerAllowNetwork),
                nameof(S.ReleaseSdrWhenBrowsersClose), nameof(S.RadioModel), nameof(S.DetailedLogging), nameof(S.LastRadioState),
                nameof(S.SdrDeviceKeyA), nameof(S.SdrDeviceKeyB), nameof(S.SdrDeviceKey), nameof(S.SdrSampleRateHzA),
                nameof(S.SdrSampleRateHzB), nameof(S.AccRefineLevelA), nameof(S.AccRefineLevelB), nameof(S.SdrSampleRateHz),
                nameof(S.SdrIfFrequencyHzA), nameof(S.SdrIfFrequencyHzB), nameof(S.SdrFrequencyTrimHzA), nameof(S.SdrFrequencyTrimHzB),
                nameof(S.SdrSpurSdrProfilesA), nameof(S.SdrSpurSdrProfilesB), nameof(S.SdrSpurRadioProfilesA),
                nameof(S.SdrSpurRadioProfilesB), nameof(S.IfModeOffsets), nameof(S.SdrIfFrequencyHz), nameof(S.SdrFftSize),
                nameof(S.SdrGainModeA), nameof(S.SdrGainModeB), nameof(S.SdrGrDbA), nameof(S.SdrGrDbB), nameof(S.SdrLnaStateA),
                nameof(S.SdrLnaStateB), nameof(S.SdrDcEnableA), nameof(S.SdrDcEnableB), nameof(S.SdrIqEnableA), nameof(S.SdrIqEnableB),
                nameof(S.SdrDcCalA), nameof(S.SdrDcCalB), nameof(S.SdrFftWindow), nameof(S.SdrAverageMs), nameof(S.SdrZoomFftSize),
                nameof(S.SdrSpectrumGainA), nameof(S.SdrSpectrumGainB), nameof(S.SdrSpectrumLowDbA), nameof(S.SdrSpectrumLowDbB),
                nameof(S.SdrSpectrumHighDbA), nameof(S.SdrSpectrumHighDbB), nameof(S.SdrplayInstallPath), nameof(S.BandProfilesA),
                nameof(S.BandProfilesB), nameof(S.InstalledRoofingFilters), nameof(S.RttyContestMode), nameof(S.RttyTunerSetMode),
                nameof(S.RttyTunerMode), nameof(S.RttyTunerWidths), nameof(S.RttyTunerTones), nameof(S.RttySetupCat),
                nameof(S.RttySetupOnBand), nameof(S.RttyAutoCentreMark), nameof(S.TxToggleKey), nameof(S.VoiceAdvancedModeEnabled),
                nameof(S.VoiceInputDeviceName), nameof(S.VoiceOutputDeviceName), nameof(S.AudioStreamingEnabled),
                nameof(S.AudioRadioRxDevice), nameof(S.AudioRadioTxDevice), nameof(S.PcVoiceKeyerInputDeviceName),
                nameof(S.PcVoiceKeyerOutputDeviceName), nameof(S.FilterScopeAudioEnabled), nameof(S.AudioRxGain),
                nameof(S.AudioTxGain), nameof(S.VideoDisplayEnabled), nameof(S.VideoCaptureDeviceKey), nameof(S.VideoAutoStart),
                nameof(S.VideoMaxWidth), nameof(S.VideoCaptureSize), nameof(S.VideoTargetFps), nameof(S.VideoJpegQuality),
                nameof(S.HttpsEnabled), nameof(S.HttpsPort), nameof(S.HttpsSanHosts), nameof(S.AllowedHostNames)
            ]);
    }
}
