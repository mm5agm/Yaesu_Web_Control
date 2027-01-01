using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.QuickSettings;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The Quick settings list (core js/ui/quick-settings.js): switches worth
    /// changing in the middle of operating, without opening Settings. Stop on
    /// high SWR, the network switches and the ones needing a restart are left
    /// on the Settings page on purpose.
    /// </summary>
    [ApiController]
    [Route("api/quick-settings")]
    public class QuickSettingsController : ControllerBase
    {
        public static readonly QuickSwitches<ApplicationSettings> Switches = new(
            new("auto-mode", "Follow the band plan",
                "Clicking the spectrum or a DX spot also sets the mode the band plan gives for that frequency.",
                s => s.AutoModeChangeOnTune, (s, on) => s.AutoModeChangeOnTune = on),
            new("sound-vfo", "Sound follows the selected VFO",
                "Selecting a VFO mutes the other receiver. Off: both can be heard. Acts from the next time you change VFO.",
                s => s.SoundFollowsVfo, (s, on) => s.SoundFollowsVfo = on,
                s => RadioCapabilities.CanMuteReceivers(s.RadioModel)),
            new("rtty-mode", "RTTY tuner sets and holds the mode",
                "The radio goes to your RTTY mode when the tuner starts, and is put back there if it changes while the tuner is open.",
                s => s.RttyTunerSetMode, (s, on) => s.RttyTunerSetMode = on),
            new("rtty-centre", "RTTY Auto tunes the signal in",
                "When Auto is sure of a signal, the dial moves to put it on the tuner's mark.",
                s => s.RttyAutoCentreMark, (s, on) => s.RttyAutoCentreMark = on),
            new("cw-apf", "CW Reader mode uses APF",
                "The audio peak filter helps on a weak signal, but rings. Used the next time CW Reader Mode is switched on.",
                s => s.CwReaderUseApf, (s, on) => s.CwReaderUseApf = on),
            new("tx-alerts", "Show transmit alerts",
                "The warnings for high SWR and high ALC. Stop on high SWR is separate, and is in Settings.",
                s => s.TxAlertEnabled, (s, on) => s.TxAlertEnabled = on),
            new("alc-alert", "Alert on high ALC in DATA and PSK modes",
                "Part of the transmit alerts.",
                s => s.TxAlertAlcEnabled, (s, on) => s.TxAlertAlcEnabled = on, s => s.TxAlertEnabled),
            new("n3fjp-spots", "Send a clicked spot's call to N3FJP",
                "Fills in the call in N3FJP when you click a spot.",
                s => s.AcLogSendSpotCalls, (s, on) => s.AcLogSendSpotCalls = on, s => s.AcLogEnabled),
            new("dxkeeper-spots", "Send a clicked spot's call to DXKeeper",
                "Fills in the call in DXKeeper when you click a spot.",
                s => s.DxKeeperSendSpotCalls, (s, on) => s.DxKeeperSendSpotCalls = on, s => s.DxLabCommanderEnabled),
            new("detailed-log", "Detailed logging, for a bug report",
                "Records every command and reply. Switch it on, make the fault happen, and switch it off again.",
                s => s.DetailedLogging, (s, on) => s.DetailedLogging = on, Saved: LogLevelController.Apply));

        private readonly ISettingsService _settings;
        private readonly Action<string, object> _tellPages;

        [ActivatorUtilitiesConstructor]
        public QuickSettingsController(ISettingsService settings, RadioStateService state)
            : this(settings, state.BroadcastTransient) { }

        public QuickSettingsController(ISettingsService settings, Action<string, object> tellPages)
        {
            _settings = settings;
            _tellPages = tellPages;
        }

        [HttpGet]
        public async Task<IActionResult> Get() => Ok(Switches.List(await _settings.GetSettingsAsync()));

        public sealed record SetBody(string? Id, bool? On);

        [HttpPost]
        public async Task<IActionResult> Set([FromBody] SetBody body)
        {
            if (body.On is not { } on) return BadRequest(new { error = "Say on or off." });
            var settings = await _settings.GetSettingsAsync();
            if (!await Switches.SetAsync(settings, body.Id, on, _settings.SaveSettingsAsync))
                return NotFound(new { error = "There is no such switch for this radio." });
            // Every open page, so a second browser and an open Settings page agree.
            _tellPages("QuickSetting", new { id = body.Id, on });
            return Ok(Switches.List(settings));
        }
    }
}
