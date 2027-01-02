using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Cw;
using Yaesu_Web_Control.Services.Cw;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The CW reader's HTTP face: start it, stop it, poll it for text.
    ///
    /// Polling rather than a WebSocket on purpose. Decoded CW arrives a few
    /// characters at a time at a handful of characters a second, so a poll
    /// every half second is both cheap and quick enough to read as live, and
    /// it needs none of the reconnection handling a socket would. The audio
    /// bridge has a socket because audio cannot tolerate that latency; text
    /// can.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class CwController : ControllerBase
    {
        private readonly CwReaderService _reader;
        private readonly CwQsoLogService _log;
        private readonly CwReaderModeService _readerMode;
        private readonly CwAutoService _auto;
        private readonly CwAllStations _all;
        private readonly ILogger<CwController> _logger;

        public CwController(CwReaderService reader,
                            CwQsoLogService log,
                            CwReaderModeService readerMode,
                            CwAutoService auto,
                            CwAllStations all,
                            ILogger<CwController> logger)
        {
            _reader = reader;
            _log = log;
            _readerMode = readerMode;
            _auto = auto;
            _all = all;
            _logger = logger;
        }

        [HttpPost("start")]
        public async Task<IActionResult> Start(CancellationToken ct, [FromQuery] string? decoder = null)
        {
            try
            {
                await _reader.StartAsync(ct);
                return Ok(Snap(long.MaxValue, decoder));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start the CW reader");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("stop")]
        public async Task<IActionResult> Stop(CancellationToken ct, [FromQuery] string? decoder = null)
        {
            try
            {
                // The list has the filter wide open. Put it back first, and
                // stop the reader even if that fails.
                try { await _all.OffAsync(ct); }
                finally
                {
                    await _reader.StopAsync(ct);
                    _all.Stopped();
                }
                return Ok(Snap(long.MaxValue, decoder));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop the CW reader");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("clear")]
        public IActionResult Clear([FromQuery] string? decoder = null)
        {
            _reader.ClearText();
            _all.Clear();
            return Ok(Snap(long.MaxValue, decoder));
        }

        /// <summary>
        /// Record the audio the decoder is hearing, for the bench corpus.
        ///
        /// It taps the frames already flowing to the decoder rather than
        /// opening a device, so it needs the reader to be running - and it
        /// captures exactly what the decoder heard, which a separate recorder
        /// could not.
        /// </summary>
        [HttpPost("capture/start")]
        public IActionResult CaptureStart([FromQuery] string? name)
        {
            try
            {
                return Ok(new { path = _reader.StartCapture(name) });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start the CW bench capture");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Stop recording and write the sidecar beside the wav.
        /// </summary>
        [HttpPost("capture/stop")]
        public IActionResult CaptureStop()
        {
            try
            {
                var result = _reader.StopCapture();
                if (result is null) return Conflict(new { error = "Nothing was being captured." });
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to stop the CW bench capture");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Status plus whatever has been decoded since the caller's cursor.
        /// Pass the Cursor from the previous reply; 0 asks for everything the
        /// reader still holds. Each decoder has its own cursor; "recent" asks
        /// instead for the last so many seconds, on a change of decoder.
        /// </summary>
        /// <param name="decoder">"deep" for DEEP; anything else is FAST.</param>
        [HttpGet("poll")]
        public IActionResult Poll([FromQuery] long since = 0, [FromQuery] string? decoder = null,
                                  [FromQuery] double? recent = null)
        {
            _reader.NotePoll(IsDeep(decoder));
            return Ok(Snap(since, decoder, recent));
        }

        private CwReaderSnapshot Snap(long since, string? decoder, double? recent = null)
        {
            var snap = _reader.Snapshot(since, IsDeep(decoder), recent);
            if (snap.Deep != null) snap.AllStations = _all.View();
            return snap;
        }

        /// <summary>
        /// DEEP's list of every station in the passband: opens the filter and
        /// reads them all. Also the way back from one station to the list.
        /// </summary>
        [HttpPost("allstations/on")]
        public Task<IActionResult> AllStationsOn(CancellationToken ct) => AllStations(_all.OnAsync, ct);

        /// <summary>Closes the list and puts the filter back. With a station chosen, leaves that station as it is.</summary>
        [HttpPost("allstations/off")]
        public Task<IActionResult> AllStationsOff(CancellationToken ct) => AllStations(_all.OffAsync, ct);

        /// <summary>Tunes the radio to one station on the list and narrows the filter onto it. Never transmits.</summary>
        [HttpPost("allstations/select")]
        public Task<IActionResult> AllStationsSelect([FromQuery] int id, CancellationToken ct)
            => AllStations(t => _all.SelectAsync(id, t), ct);

        private async Task<IActionResult> AllStations(Func<CancellationToken, Task<CwAllStationsResult>> work, CancellationToken ct)
        {
            try
            {
                var result = await work(ct);
                return Ok(new
                {
                    ok = result.Ok,
                    message = result.Message,
                    problem = result.Problem || !result.Ok,
                    allStations = _all.View(),
                    readerMode = await _readerMode.StatusAsync(false, ct),
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "The CW station list failed");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private static bool IsDeep(string? decoder)
            => string.Equals(decoder, "deep", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Points for the phasor tuning aid since the caller's cursor.
        ///
        /// Separate from poll because it is only wanted while the aid is
        /// visible, and it carries roughly two hundred points a second when it
        /// is. Pass the Cursor from the previous reply; 0 asks for whatever the
        /// ring still holds.
        /// </summary>
        [HttpGet("phasor")]
        public IActionResult Phasor([FromQuery] long since = 0)
            => Ok(_reader.Phasor(since));

        /// <summary>
        /// The passband spectrum for the tuning display.
        ///
        /// No cursor, unlike phasor: this is a picture of the moment rather
        /// than a stream, so a dropped poll costs nothing and the caller never
        /// has to catch up.
        /// </summary>
        [HttpGet("spectrum")]
        public IActionResult Spectrum()
            => Ok(_reader.Spectrum());

        /// <summary>
        /// A draft log entry built from the recent copy and the radio's current
        /// state, for the operator to correct before saving.
        ///
        /// Every field comes back as a ranked list with the reason it was
        /// suggested, not as an answer. The decoder has been measured
        /// reporting full confidence on junk, so a form silently pre-filled
        /// from it would be worse than an empty one - the operator would have
        /// no reason to look at it twice.
        /// </summary>
        [HttpGet("qso/suggest")]
        public async Task<IActionResult> SuggestQso([FromQuery] string? decoder = null)
        {
            try
            {
                return Ok(await _log.SuggestAsync(deep: IsDeep(decoder)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build a QSO suggestion");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>Appends a confirmed QSO to the ADIF log.</summary>
        [HttpPost("qso")]
        public async Task<IActionResult> SaveQso([FromBody] CwQsoSave qso, CancellationToken ct)
        {
            if (qso is null || string.IsNullOrWhiteSpace(qso.Callsign))
                return BadRequest(new { error = "A QSO needs a callsign." });

            try
            {
                return Ok(await _log.SaveAsync(qso, ct));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log a QSO");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Sets the radio up for decoding - CW mode, a narrow filter, APF -
        /// and remembers what to put back.
        /// </summary>
        [HttpPost("readermode/on")]
        public async Task<IActionResult> ReaderModeOn([FromQuery] int? filterHz, CancellationToken ct)
        {
            try
            {
                return Ok(await _readerMode.EnableAsync(filterHz, ct));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enter Reader Mode");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Waits up to ten seconds for a readable station, moves the dial onto
        /// pitch and sets the filter for its speed. Starts the reader if it is
        /// not running. A station not found is a 200 with Ok false: it is an
        /// answer for the operator, not a fault.
        /// </summary>
        [HttpPost("auto")]
        public async Task<IActionResult> Auto(CancellationToken ct)
        {
            try
            {
                return Ok(await _auto.RunAsync(ct));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // The browser went away mid-run (page closed or reloaded).
                // Not a fault, and nobody is left to read a reply.
                _logger.LogInformation("CW Auto cancelled by the client");
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CW Auto failed");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>Puts back the mode, filter and APF Reader Mode changed.</summary>
        [HttpPost("readermode/off")]
        public async Task<IActionResult> ReaderModeOff(CancellationToken ct)
        {
            try
            {
                return Ok(await _readerMode.RestoreAsync(ct));
            }
            catch (Exception ex)
            {
                // Worth saying out loud: a failed restore leaves the operator's
                // radio narrow with APF on, and the message is how they find
                // out rather than wondering why the band went quiet.
                _logger.LogError(ex, "Failed to leave Reader Mode");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Reader Mode's view of the radio. <c>refresh=true</c> asks the radio
        /// instead of the cache, which the panel does before deciding whether
        /// to offer to set things up.
        /// </summary>
        [HttpGet("readermode")]
        public async Task<IActionResult> ReaderModeStatus([FromQuery] bool refresh, CancellationToken ct)
        {
            try
            {
                return Ok(await _readerMode.StatusAsync(refresh, ct));
            }
            catch (Exception ex)
            {
                // A status read that throws must not stop the operator
                // starting the decoder, so this is reported and not fatal.
                _logger.LogWarning(ex, "Could not read Reader Mode status");
                return Ok(await _readerMode.StatusAsync(false, ct));
            }
        }

        /// <summary>Where the log and this session's transcript are on disk.</summary>
        [HttpGet("files")]
        public IActionResult Files() => Ok(new
        {
            log = CwQsoLogService.LogPath,
            logExists = System.IO.File.Exists(CwQsoLogService.LogPath),
            transcript = _reader.TranscriptPath,
        });
    }
}
