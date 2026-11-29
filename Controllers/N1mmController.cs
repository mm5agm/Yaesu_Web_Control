using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services.N1mm;

namespace Yaesu_Web_Control.Controllers;

/// <summary>
/// The N1MM spot feed, for the CW Reader's clickable calls (core
/// js/cw/cw-reader-panel.js). Sends a spot to N1MM's telnet window; never
/// touches the radio.
/// </summary>
[ApiController]
[Route("api/n1mm")]
public class N1mmController : ControllerBase
{
    private readonly N1mmSpotFeed _feed;

    public N1mmController(N1mmSpotFeed feed) => _feed = feed;

    // GET api/n1mm/spotfeed: is the feed on, and is N1MM connected.
    [HttpGet("spotfeed")]
    public IActionResult SpotFeed()
    {
        var (listening, port, clients) = _feed.Status;
        Response.Headers.CacheControl = "no-store";
        return Ok(new { enabled = listening, port, clients });
    }

    // POST api/n1mm/spot { "call": "DL1ABC" }: spot a clicked call on the radio's frequency.
    [HttpPost("spot")]
    public IActionResult Spot([FromBody] SpotRequest request)
    {
        var (ok, message, line) = _feed.SpotClicked(request?.Call ?? "");
        return ok ? Ok(new { sent = true, message, line }) : Conflict(new { error = message });
    }

    public record SpotRequest(string Call);
}
