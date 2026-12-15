using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Propagation;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// GET api/propagation: N0NBH's solar figures and band conditions from
    /// hamqsl.com, for the Propagation page. Fetched at most once an hour
    /// (core SolarDataCache). 204 until the first fetch succeeds.
    /// </summary>
    [ApiController]
    [Route("api/propagation")]
    public class PropagationController : ControllerBase
    {
        private readonly SolarDataCache _cache;

        public PropagationController(SolarDataCache cache) => _cache = cache;

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken ct)
        {
            var report = await _cache.GetAsync(ct);
            return report is null ? NoContent() : Ok(report);
        }
    }
}
