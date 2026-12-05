using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// Backs the first-run setup wizard (/setup, core/js/setup).
    ///
    /// Like FeatureSetupController it is not a general settings-write
    /// endpoint: it writes the radio model, serial port, baud rate and band
    /// plan, nothing else, and only values the Settings page offers
    /// (SetupWizardOptions). The connection test is the existing Test
    /// Connection (POST api/cat/reinitialize), which only reads the radio's ID.
    /// </summary>
    [ApiController]
    [Route("api/setup-wizard")]
    public class SetupWizardController : ControllerBase
    {
        private readonly ISettingsService _settings;
        private readonly RadioInitializationService? _radioInit;
        private readonly ILogger<SetupWizardController> _logger;

        public SetupWizardController(ISettingsService settings, RadioInitializationService? radioInit,
            ILogger<SetupWizardController> logger)
        {
            _settings = settings;
            _radioInit = radioInit;
            _logger = logger;
        }

        public sealed record RadioRequest(string? RadioModel, string? SerialPort, int BaudRate);
        public sealed record BandPlanRequest(string? BandPlan);

        [HttpGet("state")]
        public async Task<IActionResult> State()
        {
            var s = await _settings.GetSettingsAsync();
            return Ok(new
            {
                firstRun = _settings.IsFirstRun,
                radioModel = SetupWizardOptions.IsModel(s.RadioModel) ? s.RadioModel : "",
                serialPort = s.SerialPort == "Not Set" ? "" : s.SerialPort ?? "",
                baudRate = s.BaudRate,
                bandPlan = SetupWizardOptions.IsBandPlan(s.BandPlan) ? s.BandPlan : "",
            });
        }

        /// <summary>
        /// Saves the radio, port and baud rate. If any of them changed the
        /// radio is reconnected before this answers, so the Test Connection
        /// that follows talks to the new port.
        /// </summary>
        [HttpPost("radio")]
        public async Task<IActionResult> Radio([FromBody] RadioRequest request)
        {
            var port = (request.SerialPort ?? "").Trim();
            if (!SetupWizardOptions.IsModel(request.RadioModel))
                return BadRequest(new { error = "Choose a radio from the list." });
            if (port.Length == 0 || port.Length > 260)
                return BadRequest(new { error = "Choose a port." });
            if (!SetupWizardOptions.IsBaud(request.BaudRate))
                return BadRequest(new { error = "Choose a baud rate from the list." });

            var current = await _settings.GetSettingsAsync();
            bool modelChanged = !string.Equals(current.RadioModel, request.RadioModel, StringComparison.Ordinal);
            bool changed = modelChanged
                || !string.Equals(current.SerialPort, port, StringComparison.OrdinalIgnoreCase)
                || current.BaudRate != request.BaudRate;

            current.RadioModel = request.RadioModel!;
            current.SerialPort = port;
            current.BaudRate = request.BaudRate;
            if (modelChanged)
            {
                // A new radio starts with its standard roofing filters; the
                // optional ones can be ticked in Settings.
                var roofing = RoofingFilters.For(current.RadioModel, null);
                if (roofing != null) current.InstalledRoofingFilters = roofing;
            }
            await _settings.SaveSettingsAsync(current);
            _logger.LogInformation("Setup wizard saved RadioModel={Model}, SerialPort={Port}, BaudRate={Baud}",
                current.RadioModel, current.SerialPort, current.BaudRate);

            if (changed && _radioInit != null)
            {
                AppStatus.InitializationStatus = "initializing";
                await _radioInit.InitializeRadioAsync();
            }

            return Ok(new
            {
                saved = true,
                changed,
                // Same rule as Settings, except on a new installation: nothing
                // was open with the old radio then.
                restartNeeded = modelChanged && !_settings.IsFirstRun,
            });
        }

        [HttpPost("band-plan")]
        public async Task<IActionResult> BandPlan([FromBody] BandPlanRequest request)
        {
            if (!SetupWizardOptions.IsBandPlan(request.BandPlan))
                return BadRequest(new { error = "Choose a band plan from the list." });
            var current = await _settings.GetSettingsAsync();
            current.BandPlan = request.BandPlan!;
            await _settings.SaveSettingsAsync(current);
            _logger.LogInformation("Setup wizard saved BandPlan={BandPlan}", current.BandPlan);
            return Ok(new { saved = true });
        }
    }
}
