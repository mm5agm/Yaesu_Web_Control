using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Recording;
using Yaesu_Web_Control.Services.Audio;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The QSO recorder page's API. Records the radio's received audio to
    /// .wav files (QsoRecorderService); lists, plays and deletes them. File
    /// names from the browser are checked by RecordingLibrary.IsSafeName, so
    /// nothing outside the recordings folder can be read or deleted.
    /// </summary>
    [ApiController]
    [Route("api/recorder")]
    public class RecorderController : ControllerBase
    {
        private readonly QsoRecorderService _recorder;

        public RecorderController(QsoRecorderService recorder) => _recorder = recorder;

        [HttpGet("status")]
        public IActionResult Status() =>
            Ok(new { status = _recorder.Recorder.Status(), folder = _recorder.Library.Folder });

        public sealed record StartBody(string? Call);

        [HttpPost("start")]
        public async Task<IActionResult> Start([FromBody] StartBody? body)
        {
            var (name, error) = await _recorder.StartAsync(body?.Call);
            return Ok(new { name = name ?? "", error = error ?? "" });
        }

        [HttpPost("stop")]
        public IActionResult Stop() => Ok(new { file = _recorder.Stop() });

        [HttpGet("files")]
        public IActionResult Files() => Ok(_recorder.Library.List());

        [HttpGet("files/{name}")]
        public IActionResult Download(string name, [FromQuery] bool download = false)
        {
            var path = _recorder.Library.PathFor(name);
            if (path is null || !System.IO.File.Exists(path))
                return NotFound();
            // FileShare.ReadWrite: the file being recorded can be played while it grows.
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return File(stream, "audio/wav", download ? name : null, enableRangeProcessing: true);
        }

        [HttpDelete("files/{name}")]
        public IActionResult Delete(string name)
        {
            if (!RecordingLibrary.IsSafeName(name))
                return BadRequest();
            return _recorder.Library.Delete(name, except: _recorder.Recorder.CurrentPath) ? NoContent() : NotFound();
        }
    }
}
