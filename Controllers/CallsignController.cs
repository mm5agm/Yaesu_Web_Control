using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Callsign;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The Callsign lookup page's API (core CallsignLookupService). The login
    /// for HamQTH or QRZ.com stays on this PC: settings come back with
    /// hasPassword, never the password itself.
    /// </summary>
    [ApiController]
    [Route("api/callsign")]
    public class CallsignController : ControllerBase
    {
        private readonly CallsignLookupService _lookup;

        public CallsignController(CallsignLookupService lookup) => _lookup = lookup;

        [HttpGet("lookup/{call}")]
        public async Task<IActionResult> Lookup(string call, CancellationToken ct) =>
            Ok(await _lookup.LookupAsync(call, ct));

        [HttpGet("settings")]
        public IActionResult GetSettings()
        {
            var s = _lookup.Settings;
            return Ok(new { provider = s.Provider, user = s.User, hasPassword = s.Password.Length > 0 });
        }

        public sealed record SettingsBody(string? Provider, string? User, string? Password);

        [HttpPost("settings")]
        public async Task<IActionResult> SaveSettings([FromBody] SettingsBody body, CancellationToken ct) =>
            Ok(await _lookup.SaveAndTestAsync(body.Provider, body.User, body.Password, ct));
    }
}
