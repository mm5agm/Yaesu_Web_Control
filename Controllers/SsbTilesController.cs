using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.SsbTiles;

namespace Yaesu_Web_Control.Controllers
{
    // SSB Tiles (/ssb-tiles, #332): Scan, Fine, Stop and Back. Band, mode and
    // spot clicks use the ordinary api/cat endpoints. Nothing here transmits.
    [ApiController]
    [Route("api/ssbtiles")]
    public class SsbTilesController : ControllerBase
    {
        private readonly SsbScanService _scan;
        private readonly RadioStateService _state;

        public SsbTilesController(SsbScanService scan, RadioStateService state)
        {
            _scan = scan;
            _state = state;
        }

        public class MoveRequest
        {
            public string Kind { get; set; } = "scan";
            public int Direction { get; set; }
            public int RateHz { get; set; }
            public long LoHz { get; set; }
            public long HiHz { get; set; }
        }

        public class StopRequest { public double BackSeconds { get; set; } }

        // The page polls this twice a second. It also keeps a scan going: with
        // no poll for a few seconds the scan stops.
        [HttpGet("status")]
        public IActionResult Status()
        {
            _scan.Renew();
            return Ok(new
            {
                connected = _state.IsConnected,
                frequency = _state.FrequencyA,
                mode = _state.ModeA ?? "",
                sMeter = _state.SMeterA ?? 0,
                transmitting = _state.IsTransmitting,
                kind = _scan.Kind,
                direction = _scan.Direction,
                rateHz = _scan.RateHzPerSecond,
                stoppedBy = _scan.StoppedBy,
                canGoBack = _scan.CanGoBack
            });
        }

        [HttpPost("move")]
        public IActionResult Move([FromBody] MoveRequest r)
        {
            var error = _scan.Start(r.Kind, r.Direction, r.RateHz, r.LoHz, r.HiHz);
            return error is null ? Ok(new { ok = true }) : BadRequest(new { error });
        }

        [HttpPost("stop")]
        public async Task<IActionResult> Stop([FromBody] StopRequest r)
        {
            var hz = await _scan.StopAsync(r.BackSeconds);
            return Ok(new { frequency = hz });
        }

        [HttpPost("back")]
        public async Task<IActionResult> Back([FromBody] StopRequest r)
        {
            var (hz, atStart) = await _scan.BackAsync();
            return Ok(new { frequency = hz, atStart, backSeconds = _scan.BackSecondsFromStop(r.BackSeconds) });
        }

        [HttpPost("forget")]
        public IActionResult Forget()
        {
            _scan.Forget();
            return Ok(new { ok = true });
        }
    }
}
