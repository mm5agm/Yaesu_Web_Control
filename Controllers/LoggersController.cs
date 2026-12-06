using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services.Loggers;

namespace Yaesu_Web_Control.Controllers;

/// <summary>
/// A clicked spot's call for the logger (core js/loggers/logger-callsign.js).
/// Sends text to Log4OM; never touches the radio.
/// </summary>
[ApiController]
[Route("api/loggers")]
public class LoggersController : ControllerBase
{
    private readonly LoggerCallsignService _service;

    public LoggersController(LoggerCallsignService service) => _service = service;

    // GET api/loggers/callsign: is sending clicked calls to Log4OM on.
    [HttpGet("callsign")]
    public IActionResult Status()
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(new { log4om = _service.Log4omEnabled });
    }

    // POST api/loggers/callsign { "call": "DL1ABC" }: put the call in Log4OM's callsign box.
    // Always 200: a click on a spot never shows an error because a logger is off.
    [HttpPost("callsign")]
    public async Task<IActionResult> Callsign([FromBody] CallRequest request, CancellationToken ct)
    {
        var r = await _service.SendCallsignAsync(request?.Call, ct);
        return Ok(new { sent = r.Sent, message = r.Message });
    }

    // POST api/loggers/log4om/check { "host": "127.0.0.1", "port": 2241 }: the Settings page's Check connection.
    [HttpPost("log4om/check")]
    public async Task<IActionResult> Check([FromBody] CheckRequest request, CancellationToken ct)
    {
        var r = await _service.CheckAsync(request?.Host, request?.Port ?? 0, ct);
        return Ok(new { ok = r.Sent, message = r.Message });
    }

    public record CallRequest(string? Call);
    public record CheckRequest(string? Host, int Port);
}
