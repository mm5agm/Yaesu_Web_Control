using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.RadioSetup;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The Radio setup check, on the Settings page and at the end of the setup
    /// wizard. GET only reads the radio. POST sets one named item to the value
    /// <see cref="RadioSetupCheck"/> holds for it; the
    /// caller can only pick another from the item's own Choices.
    /// </summary>
    [ApiController]
    [Route("api/radio-setup")]
    public class RadioSetupController : ControllerBase
    {
        private static readonly SemaphoreSlim Gate = new(1, 1);

        private readonly ICatClient _cat;
        private readonly ISettingsService _settings;
        private readonly RadioStateService _state;
        private readonly ILogger<RadioSetupController> _logger;

        public RadioSetupController(ICatClient cat, ISettingsService settings, RadioStateService state, ILogger<RadioSetupController> logger)
        {
            _cat = cat;
            _settings = settings;
            _state = state;
            _logger = logger;
        }

        private const string NotConnected = "The radio isn't connected. Connect it, then check again.";
        private const string Busy = "YWC is already checking the radio. Try again in a moment.";

        [HttpGet("")]
        public async Task<IActionResult> Read(CancellationToken ct)
        {
            if (!_cat.IsConnected) return StatusCode(503, new { error = NotConnected });
            var model = _settings.GetCachedSettings().RadioModel;
            var check = new RadioSetupCheck(_cat, _state, model);
            if (check.Ids.Count == 0)
                return Ok(new { supported = false, model, items = Array.Empty<RadioSetupItem>(),
                    message = $"YWC can't check the {model}'s menu settings." });
            if (!await Gate.WaitAsync(0, ct)) return Conflict(new { error = Busy });
            try
            {
                return Ok(new { supported = true, model, items = await check.ReadAllAsync(ct), message = check.LeftOut });
            }
            finally { Gate.Release(); }
        }

        [HttpPost("{id}")]
        public async Task<IActionResult> Set(string id, CancellationToken ct, [FromQuery] string? choice = null)
        {
            if (!_cat.IsConnected) return StatusCode(503, new { error = NotConnected });
            var check = new RadioSetupCheck(_cat, _state, _settings.GetCachedSettings().RadioModel);
            if (!check.Ids.Contains(id)) return NotFound(new { error = "That isn't a setting YWC sets on this radio." });
            if (choice is not null && !check.ChoicesFor(id).Contains(choice)) return BadRequest(new { error = "That isn't one of the choices for this setting." });
            if (!await Gate.WaitAsync(0, ct)) return Conflict(new { error = Busy });
            try
            {
                var r = await check.SetAsync(id, ct, choice);
                _logger.LogInformation("Radio setup check: {Item} now {Now}{Problem}", id, r.Item?.Now, r.Error is null ? "" : $" ({r.Error})");
                return r.Error is null ? Ok(new { item = r.Item }) : StatusCode(502, new { error = r.Error, item = r.Item });
            }
            finally { Gate.Release(); }
        }
    }
}
