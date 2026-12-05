using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.VoiceKeyer;
using Microsoft.AspNetCore.Mvc;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The PC voice keyer's API (/api/pc-voice-keyer): messages kept as .wav
    /// files on this PC. Play TRANSMITS; see <see cref="PcVoiceKeyerService"/>
    /// for when it refuses. Recording, naming, importing and deleting never key
    /// the radio.
    /// </summary>
    [ApiController]
    [Route("api/pc-voice-keyer")]
    public class PcVoiceKeyerController : ControllerBase
    {
        public const long MaxImportBytes = 12 * 1024 * 1024;

        private readonly PcVoiceKeyerService _keyer;
        private readonly RadioStateService _state;
        private readonly ISettingsService _settings;

        public PcVoiceKeyerController(PcVoiceKeyerService keyer, RadioStateService state, ISettingsService settings)
        {
            _keyer = keyer;
            _state = state;
            _settings = settings;
        }

        public sealed record IdRequest(string? Id);
        public sealed record NameRequest(string? Id, string? Name);
        public sealed record RecordStopRequest(string? Name);
        public sealed record DevicesRequest(string? Input, string? Output);

        [HttpGet("status")]
        public async Task<IActionResult> Status()
        {
            var (vfo, mode, refusal) = _keyer.Check();
            var output = _keyer.Audio.Unavailable is null ? await _keyer.OutputDeviceAsync() : null;
            if (refusal is null && output is null) refusal = "Choose the radio's USB sound device under Sound devices.";
            return Ok(new
            {
                vfo,
                mode,
                ready = refusal is null && !_state.IsTransmitting,
                reason = refusal,
                transmitting = _state.IsTransmitting,
                playing = _keyer.PlayingId,
                recording = _keyer.Recording,
                recordLevel = Math.Round(_keyer.Audio.RecordLevel, 3),
                recordSeconds = Math.Round(_keyer.RecordSecondsSoFar, 1),
                maxSeconds = PcVoiceKeyerService.MaxSeconds,
                maxMessages = PcVoiceMessageStore.MaxMessages,
                outputDevice = output,
                messages = _keyer.Store.List().Select(m => new { id = m.Id, name = m.Name, seconds = m.Seconds, peakDb = m.PeakDb }),
            });
        }

        [HttpPost("play")]
        public async Task<IActionResult> Play([FromBody] IdRequest request, CancellationToken ct)
        {
            var (ok, status, error) = await _keyer.PlayAsync(request.Id, ct);
            return ok ? Ok(new { playing = request.Id }) : StatusCode(status, new { error });
        }

        /// <summary>Stops a message (and unkeys) or a recording. Always allowed.</summary>
        [HttpPost("stop")]
        public async Task<IActionResult> Stop()
        {
            await _keyer.StopAsync();
            return Ok(new { stopped = true });
        }

        [HttpPost("record")]
        public async Task<IActionResult> Record()
        {
            var (ok, status, error) = await _keyer.StartRecordingAsync();
            return ok ? Ok(new { recording = true }) : StatusCode(status, new { error });
        }

        [HttpPost("record/stop")]
        public async Task<IActionResult> RecordStop([FromBody] RecordStopRequest? request)
        {
            var m = await _keyer.StopRecordingAsync(request?.Name);
            return Ok(new { saved = m is not null, id = m?.Id, name = m?.Name, seconds = m?.Seconds, peakDb = m?.PeakDb });
        }

        [HttpPost("import")]
        [RequestSizeLimit(MaxImportBytes)]
        public IActionResult Import(IFormFile? file, [FromForm] string? name, [FromForm] string? source)
        {
            if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a .wav file." });
            if (file.Length > MaxImportBytes) return BadRequest(new { error = "That file is too big." });
            using var stream = file.OpenReadStream();
            // A browser recording with no name gets "Message n"; an added file, its file name.
            var fallback = source == "browser" ? null : Path.GetFileNameWithoutExtension(file.FileName);
            var (m, error) = _keyer.Import(stream, string.IsNullOrWhiteSpace(name) ? fallback : name);
            return m is null ? BadRequest(new { error }) : Ok(new { id = m.Id, name = m.Name, seconds = m.Seconds });
        }

        [HttpPost("rename")]
        public IActionResult Rename([FromBody] NameRequest request) =>
            request.Id is not null && _keyer.Store.Rename(request.Id, request.Name)
                ? Ok(new { renamed = true })
                : NotFound(new { error = "No such message." });

        [HttpPost("delete")]
        public IActionResult Delete([FromBody] IdRequest request) =>
            request.Id is not null && _keyer.Delete(request.Id)
                ? Ok(new { deleted = true })
                : StatusCode(409, new { error = "That message is playing, or it's gone already." });

        [HttpGet("devices")]
        public async Task<IActionResult> Devices()
        {
            var s = await _settings.GetSettingsAsync();
            return Ok(new
            {
                inputs = _keyer.Microphones(),
                outputs = _keyer.Audio.OutputDevices(),
                input = NormalizeInput(s.PcVoiceKeyerInputDeviceName),
                output = NormalizeOutput(s.PcVoiceKeyerOutputDeviceName),
                inputInUse = await _keyer.MicrophoneAsync(),
                outputInUse = await _keyer.OutputDeviceAsync(),
            });
        }

        // The device-name clean-up lives in the Windows-only audio code; off
        // Windows there are no devices, so the saved name is shown as it is.
        private static string? NormalizeInput(string? name) =>
#if WINDOWS
            string.IsNullOrWhiteSpace(name) ? name : Services.Voice.MicrophoneCapture.Normalize(name);
#else
            name;
#endif

        private static string? NormalizeOutput(string? name) =>
#if WINDOWS
            string.IsNullOrWhiteSpace(name) ? name : Services.Voice.AudioOutput.Normalize(name);
#else
            name;
#endif

        [HttpPost("devices")]
        public async Task<IActionResult> SaveDevices([FromBody] DevicesRequest request)
        {
            var input = request.Input?.Trim() ?? "";
            var output = request.Output?.Trim() ?? "";
            if (input.Length > 0 && !_keyer.Microphones().Contains(input, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { error = "No such microphone." });
            if (output.Length > 0 && !_keyer.Audio.OutputDevices().Contains(output, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { error = "No such sound device." });
            var s = await _settings.GetSettingsAsync();
            s.PcVoiceKeyerInputDeviceName = input;
            s.PcVoiceKeyerOutputDeviceName = output;
            await _settings.SaveSettingsAsync(s);
            return Ok(new { input, output });
        }
    }
}
