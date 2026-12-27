using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.VoiceKeyer;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The SSB voice keyer: plays one of the radio's own recorded voice
    /// messages (PB01;..PB05;) or stops it (PB00;). Playing a message
    /// TRANSMITS. Nothing here runs on its own: a message is only played from
    /// the operator's button press, only in a phone mode, and never on the
    /// five-byte CAT radios, which have no PB command.
    ///
    /// It also records the messages (LM0n; arms the recorder, a short press of
    /// the mic PTT starts it, LM00; stops: bench-checked on the FTdx101MP
    /// 2026-12-03) on the radios
    /// whose LM command takes that form. Recording doesn't transmit, but it's
    /// held to the same phone-mode check, as the radio records only there.
    ///
    /// Not yet bench-checked: the manuals agree on PB0n;, but KY's parameter
    /// once turned out not to match its manual.
    /// </summary>
    [ApiController]
    [Route("api/voicekeyer")]
    public class VoiceKeyerController : ControllerBase
    {
        private readonly ICatClient _catClient;
        private readonly ISettingsService _settingsService;
        private readonly RadioStateService _state;
        private readonly ILogger<VoiceKeyerController> _logger;

        public VoiceKeyerController(ICatClient catClient, ISettingsService settingsService,
            RadioStateService state, ILogger<VoiceKeyerController> logger)
        {
            _catClient = catClient;
            _settingsService = settingsService;
            _state = state;
            _logger = logger;
        }

        public sealed record PlayRequest(int Channel);

        [HttpGet("status")]
        public IActionResult Status()
        {
            var (vfo, mode, refusal) = Check();
            return Ok(new
            {
                channels = VoiceKeyerCommands.YaesuChannels,
                vfo,
                mode,
                ready = refusal is null,
                reason = refusal,
                canRecord = RadioCapabilities.HasCatVoiceRecording(_state.RadioModel),
                recordSeconds = 20,
                transmitting = _state.IsTransmitting,
                // ALC while a message plays, 0-100 of the meter's scale, so the
                // page can show how loud each recording is. The radio gives no
                // mic level on receive, so there's none while recording.
                alc = _state.IsTransmitting ? Math.Round((_state.ALCMeter ?? 0) / 255.0 * 100.0) : 0,
                alcLimit = _settingsService?.GetCachedSettings().TxAlertAlcPercent ?? 50,
            });
        }

        [HttpPost("play")]
        public async Task<IActionResult> Play([FromBody] PlayRequest request)
        {
            if (request.Channel < 1 || request.Channel > VoiceKeyerCommands.YaesuChannels)
                return BadRequest(new { error = $"Message must be 1 to {VoiceKeyerCommands.YaesuChannels}." });

            var (vfo, mode, refusal) = Check();
            if (refusal is not null)
            {
                _logger.LogInformation("Voice message {Channel} refused: {Reason}", request.Channel, refusal);
                return StatusCode(409, new { error = refusal, vfo, mode });
            }

            try
            {
                await EnsureConnectedAsync();
                if (_catClient.TransmitRefusal is { } refused)
                {
                    _logger.LogInformation("Voice message {Channel} refused: {Reason}", request.Channel, refused);
                    return StatusCode(409, new { error = refused, vfo, mode });
                }
                var cmd = VoiceKeyerCommands.YaesuPlay(request.Channel);
                _logger.LogInformation("Voice message {Channel}: {Cmd} (VFO {Vfo}, {Mode})", request.Channel, cmd, vfo, mode);
                await _catClient.SendWithoutReplyAsync(cmd, "WebUI", CancellationToken.None);
                return Ok(new { playing = request.Channel });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Voice message {Channel} failed", request.Channel);
                return StatusCode(500, new { error = "Couldn't send the message to the radio." });
            }
        }

        /// <summary>Starts recording message n from the mic (LM0n;). Doesn't transmit.</summary>
        [HttpPost("record")]
        public async Task<IActionResult> Record([FromBody] PlayRequest request)
        {
            if (request.Channel < 1 || request.Channel > VoiceKeyerCommands.YaesuChannels)
                return BadRequest(new { error = $"Message must be 1 to {VoiceKeyerCommands.YaesuChannels}." });
            if (!RadioCapabilities.HasCatVoiceRecording(_state.RadioModel))
                return StatusCode(409, new { error = $"Record messages on the {_state.RadioModel} itself: it has no CAT command for it that YWC uses." });

            var (vfo, mode, refusal) = Check();
            if (refusal is not null)
            {
                _logger.LogInformation("Voice record {Channel} refused: {Reason}", request.Channel, refusal);
                return StatusCode(409, new { error = refusal, vfo, mode });
            }
            if (_state.IsTransmitting)
                return StatusCode(409, new { error = "The radio is transmitting. Stop first, then record.", vfo, mode });

            try
            {
                await EnsureConnectedAsync();
                var cmd = VoiceKeyerCommands.YaesuRecord(request.Channel);
                _logger.LogInformation("Voice record {Channel}: {Cmd} (VFO {Vfo}, {Mode})", request.Channel, cmd, vfo, mode);
                await _catClient.SendWithoutReplyAsync(cmd, "WebUI", CancellationToken.None);
                return Ok(new { recording = request.Channel });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Voice record {Channel} failed", request.Channel);
                return StatusCode(500, new { error = "Couldn't send record to the radio." });
            }
        }

        /// <summary>Stops a recording (LM00;). Always allowed, in any mode.</summary>
        [HttpPost("record/stop")]
        public async Task<IActionResult> RecordStop()
        {
            if (!RadioCapabilities.HasCatVoiceRecording(_state.RadioModel))
                return Ok(new { stopped = false });
            try
            {
                await EnsureConnectedAsync();
                _logger.LogInformation("Voice record stop: {Cmd}", VoiceKeyerCommands.YaesuRecordStop);
                await _catClient.SendWithoutReplyAsync(VoiceKeyerCommands.YaesuRecordStop, "WebUI", CancellationToken.None);
                return Ok(new { stopped = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Voice record stop failed");
                return StatusCode(500, new { error = "Couldn't send stop to the radio." });
            }
        }

        /// <summary>Stop is always allowed, in any mode.</summary>
        [HttpPost("stop")]
        public async Task<IActionResult> Stop()
        {
            if (RadioCapabilities.UsesFiveByteCat(_state.RadioModel))
                return Ok(new { stopped = false });
            try
            {
                await EnsureConnectedAsync();
                _logger.LogInformation("Voice message stop: {Cmd}", VoiceKeyerCommands.YaesuStop);
                await _catClient.SendWithoutReplyAsync(VoiceKeyerCommands.YaesuStop, "WebUI", CancellationToken.None);
                return Ok(new { stopped = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Voice message stop failed");
                return StatusCode(500, new { error = "Couldn't send stop to the radio." });
            }
        }

        /// <summary>The transmit VFO, its mode, and why a message can't play (null if it can).</summary>
        private (string Vfo, string Mode, string? Refusal) Check()
        {
            // Same rule as EffectiveTxVfo in CatController: a single-receiver
            // radio in split transmits on the other VFO.
            int tx = _state.IsSingleReceiver
                ? (_state.SplitMode > 0 ? 1 - _state.ActiveVfo : _state.ActiveVfo)
                : _state.TxVfo;
            var vfo = tx == 1 ? "B" : "A";
            var mode = (tx == 1 ? _state.ModeB : _state.ModeA) ?? "";

            if (RadioCapabilities.UsesFiveByteCat(_state.RadioModel))
                return (vfo, mode, $"The {_state.RadioModel} has no CAT command to play voice messages.");
            if (!_catClient.IsConnected)
                return (vfo, mode, "The radio isn't connected.");
            if (string.IsNullOrEmpty(mode))
                return (vfo, mode, "The radio's mode isn't known yet.");
            if (!VoiceKeyerCommands.IsVoiceMode(mode))
                return (vfo, mode, $"VFO {vfo} is in {mode}. Voice messages play and record only in LSB, USB, AM or FM.");
            return (vfo, mode, null);
        }

        private async Task EnsureConnectedAsync()
        {
            if (!_catClient.IsConnected)
            {
                var settings = await _settingsService.GetSettingsAsync();
                await _catClient.ConnectAsync(settings.SerialPort, settings.BaudRate);
            }
        }
    }
}
