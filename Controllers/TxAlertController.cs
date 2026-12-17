using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.TxAlert;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers;

/// <summary>
/// The high SWR / high ALC alert, and the last time a high SWR made YWC turn
/// transmit off, for core js/txalert/tx-alert.js on every
/// page (Discussion #257). Read-only.
/// </summary>
[ApiController]
[Route("api/txalert")]
public class TxAlertController : ControllerBase
{
    private readonly TxAlertService _alerts;

    private readonly SwrStop _swrStop;

    public TxAlertController(TxAlertService alerts, SwrStop swrStop)
    {
        _alerts = alerts;
        _swrStop = swrStop;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var s = _alerts.Snapshot;
        Response.Headers.CacheControl = "no-store";
        return Ok(new { enabled = s.Enabled, run = _alerts.Run, swr = Dto(s.Swr), alc = Dto(s.Alc), stop = Dto(_swrStop.Last) });
    }

    private static object? Dto(SwrStopEvent? e) => e is null ? null : new
    {
        id = e.Id,
        swr = Math.Round(e.Swr, 2),
        limit = e.Limit,
        at = e.At.ToString("o"),
        stillTransmitting = e.StillTransmitting,
    };

    private static object? Dto(TxAlertEvent? e) => e is null ? null : new
    {
        id = e.Id,
        active = e.Active,
        peak = Math.Round(e.Peak, 2),
        limit = e.Limit,
        at = e.At.ToString("o"),
        mode = e.Mode,
    };
}
