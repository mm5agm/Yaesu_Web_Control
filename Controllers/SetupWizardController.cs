using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Audio;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// Backs the first-run setup wizard (/setup, core/js/setup).
    ///
    /// Like FeatureSetupController it is not a general settings-write
    /// endpoint: it writes the radio model, serial port, baud rate, band
    /// plan and high SWR stop, nothing else, and only values the Settings page
    /// offers (SetupWizardOptions, SwrStopLimits). The connection test is the existing Test
    /// Connection (POST api/cat/reinitialize), which only reads the radio's ID.
    ///
    /// The wizard's extra pages (About you, and one page per feature ticked)
    /// save through POST you and POST extras/{id}. Each of those writes only
    /// the fields its own page shows, by name, and nothing that keys the
    /// radio. Every one of these settings is read live by its service, so no
    /// restart is needed.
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
        public sealed record SwrStopRequest(bool Enabled, double Limit);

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
                swrStopEnabled = s.SwrStopEnabled,
                swrStopLimit = SwrStopLimits.Clamp(s.SwrStopLimit),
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

        /// <summary>The SWR above which YWC turns transmit off (SwrStopService).</summary>
        [HttpPost("swr-stop")]
        public async Task<IActionResult> SwrStop([FromBody] SwrStopRequest request)
        {
            if (!(request.Limit >= SwrStopLimits.MinLimit && request.Limit <= SwrStopLimits.MaxLimit))
                return BadRequest(new { error = $"Enter an SWR from {SwrStopLimits.MinLimit:0.0} to {SwrStopLimits.MaxLimit:0.0}." });
            var current = await _settings.GetSettingsAsync();
            current.SwrStopEnabled = request.Enabled;
            current.SwrStopLimit = SwrStopLimits.Clamp(request.Limit);
            await _settings.SaveSettingsAsync(current);
            _logger.LogInformation("Setup wizard saved SwrStop={On} at {Limit}", current.SwrStopEnabled, current.SwrStopLimit);
            return Ok(new { saved = true });
        }

        // ── The extra pages ────────────────────────────────────────────────

        /// <summary>The extra pages' fields, by setting name, and the sound devices to choose from.</summary>
        [HttpGet("extras")]
        public async Task<IActionResult> Extras()
        {
            var s = await _settings.GetSettingsAsync();
            return Ok(new
            {
                values = new Dictionary<string, object?>
                {
                    ["callsign"] = s.DxClusterLoginCallsign ?? "",
                    [nameof(s.WsjtxIntegrationEnabled)] = s.WsjtxIntegrationEnabled,
                    [nameof(s.DxClusterEnabled)] = s.DxClusterEnabled,
                    [nameof(s.DxClusterHost)] = s.DxClusterHost ?? "",
                    [nameof(s.DxClusterPort)] = s.DxClusterPort,
                    [nameof(s.Log4omCallsignEnabled)] = s.Log4omCallsignEnabled,
                    [nameof(s.N1mmCatServerEnabled)] = s.N1mmCatServerEnabled,
                    [nameof(s.N1mmSpotFeedEnabled)] = s.N1mmSpotFeedEnabled,
                    [nameof(s.HrdServerEnabled)] = s.HrdServerEnabled,
                    [nameof(s.AcLogEnabled)] = s.AcLogEnabled,
                    [nameof(s.DxKeeperEnabled)] = s.DxKeeperEnabled,
                    [nameof(s.AudioStreamingEnabled)] = s.AudioStreamingEnabled,
                    [nameof(s.AudioRadioRxDevice)] = s.AudioRadioRxDevice ?? "",
                    [nameof(s.AudioRadioTxDevice)] = s.AudioRadioTxDevice ?? "",
                    [nameof(s.VideoDisplayEnabled)] = s.VideoDisplayEnabled,
                    [nameof(s.VideoCaptureDeviceKey)] = s.VideoCaptureDeviceKey ?? "",
                    [nameof(s.VideoAutoStart)] = s.VideoAutoStart,
                },
                lists = new
                {
                    inputs = DeviceList(input: true),
                    outputs = DeviceList(input: false),
                    videoDevices = VideoDeviceList(s.VideoCaptureDeviceKey ?? ""),
                },
            });
        }

        // The capture devices Windows lists, without opening any of them (a
        // probe could fight a running capture). The saved one stays in the
        // list when it is unplugged, so saving the page doesn't lose it.
        private object[] VideoDeviceList(string savedKey)
        {
            var list = new List<object>();
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var d in Yaesu_Web_Control.Services.Video.VideoDeviceEnumerator.ListDevices(allowProbe: false))
                {
                    if (string.IsNullOrWhiteSpace(d.Key) || !keys.Add(d.Key)) continue;
                    list.Add(new { value = d.Key, label = d.Label });
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Setup wizard could not list capture devices");
            }
            if (savedKey.Length > 0 && !keys.Contains(savedKey))
                list.Add(new { value = savedKey, label = "Saved device (not plugged in)" });
            return list.ToArray();
        }

        // The radio's own USB sound device first, marked with a star. While
        // Remote Audio holds the devices the enumerator may only have its
        // cached list, which can be empty.
        private object[] DeviceList(bool input)
        {
            try
            {
                var list = input ? AudioDeviceEnumerator.ListInputs() : AudioDeviceEnumerator.ListOutputs();
                return StarRadio(list, input, RadioAudioDevices.Find());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Setup wizard could not list the {Kind} devices", input ? "recording" : "playback");
                return Array.Empty<object>();
            }
        }

        public sealed record YouRequest(string? Callsign);

        /// <summary>
        /// Saves the operator's callsign as the DX cluster login, the one place
        /// the app keeps it. The grid square stays in the browser, where the
        /// Spot Map, Callsign Lookup and Rotator pages keep it.
        /// </summary>
        [HttpPost("you")]
        public async Task<IActionResult> You([FromBody] YouRequest request)
        {
            var call = (request.Callsign ?? "").Trim().ToUpperInvariant();
            if (!SetupWizardOptions.IsCallsign(call))
                return BadRequest(new { error = "That doesn't look like a callsign." });
            var s = await _settings.GetSettingsAsync();
            s.DxClusterLoginCallsign = call;
            await _settings.SaveSettingsAsync(s);
            _logger.LogInformation("Setup wizard saved the callsign {Call}", call);
            return Ok(new { saved = true });
        }

        /// <summary>
        /// Saves one feature page. Only that page's fields are read from the
        /// body; anything else in it is ignored.
        /// </summary>
        [HttpPost("extras/{id}")]
        public async Task<IActionResult> SaveExtra(string id, [FromBody] Dictionary<string, JsonElement>? body)
        {
            body ??= new();
            var s = await _settings.GetSettingsAsync();
            string message;
            switch (id)
            {
                case "ft8":
                    s.WsjtxIntegrationEnabled = Bool(body, nameof(s.WsjtxIntegrationEnabled));
                    message = s.WsjtxIntegrationEnabled
                        ? "Reading WSJT-X's decodes is on. Install WSJT-X yourself if you haven't, and type its settings in as the steps say."
                        : "Reading WSJT-X's decodes is off.";
                    break;

                case "spots":
                {
                    bool on = Bool(body, nameof(s.DxClusterEnabled));
                    var host = Text(body, nameof(s.DxClusterHost));
                    int port = Int(body, nameof(s.DxClusterPort));
                    if (on)
                    {
                        if (host.Length == 0 || host.Length > 253 || host.Any(char.IsWhiteSpace))
                            return Ok(new { success = false, error = "Enter the cluster's address, for example dxc.nc7j.com." });
                        if (port <= 0 || port > 65535)
                            return Ok(new { success = false, error = "Enter the cluster's port, usually 7300 or 7373." });
                        if (string.IsNullOrWhiteSpace(s.DxClusterLoginCallsign))
                            return Ok(new { success = false, error = "The cluster logs you in with your callsign: go Back to About you and enter it." });
                    }
                    s.DxClusterEnabled = on;
                    s.DxClusterHost = host;
                    s.DxClusterPort = port is > 0 and <= 65535 ? port : 7300;
                    message = on ? "Saved. The cluster connects within about 15 seconds." : "The DX cluster is off.";
                    break;
                }

                case "logger":
                    s.Log4omCallsignEnabled = Bool(body, nameof(s.Log4omCallsignEnabled));
                    s.N1mmCatServerEnabled = Bool(body, nameof(s.N1mmCatServerEnabled));
                    s.N1mmSpotFeedEnabled = Bool(body, nameof(s.N1mmSpotFeedEnabled));
                    s.HrdServerEnabled = Bool(body, nameof(s.HrdServerEnabled));
                    s.AcLogEnabled = Bool(body, nameof(s.AcLogEnabled));
                    s.DxKeeperEnabled = Bool(body, nameof(s.DxKeeperEnabled));
                    message = "Saved. Log4OM and other programs use the rigctld port 4532"
                        + (s.N1mmCatServerEnabled ? "; N1MM's CAT port 4535 starts within a few seconds" : "")
                        + (s.N1mmSpotFeedEnabled ? "; the spot feed for N1MM is on port " + s.N1mmSpotFeedPort : "")
                        + (s.HrdServerEnabled ? "; HRD Logbook's port " + s.HrdServerPort + " starts within a few seconds" : "")
                        + (s.AcLogEnabled ? "; YWC connects to N3FJP on port " + s.AcLogPort + " once its TCP API is on" : "")
                        + (s.DxKeeperEnabled ? "; WSJT-X QSOs go to DXKeeper on port " + s.DxKeeperPort : "") + ".";
                    break;

                case "audio":
                {
                    bool on = Bool(body, nameof(s.AudioStreamingEnabled));
                    var rx = Text(body, nameof(s.AudioRadioRxDevice));
                    var tx = Text(body, nameof(s.AudioRadioTxDevice));
                    if (on && (rx.Length == 0 || tx.Length == 0))
                        return Ok(new { success = false, error = "Choose the radio's USB recording device and its USB playback device." });
                    if (rx.Length > 300 || tx.Length > 300)
                        return BadRequest(new { error = "That device name is too long." });
                    s.AudioStreamingEnabled = on;
                    if (rx.Length > 0) s.AudioRadioRxDevice = rx;
                    if (tx.Length > 0) s.AudioRadioTxDevice = tx;
                    message = on ? "Remote Audio is on. Press the speaker button on the Radio page to listen." : "Remote Audio is off.";
                    break;
                }

                case "display":
                {
                    bool on = Bool(body, nameof(s.VideoDisplayEnabled));
                    var key = Text(body, nameof(s.VideoCaptureDeviceKey));
                    if (on && key.Length == 0)
                        return Ok(new { success = false, error = "Choose the HDMI capture device (often called USB Video)." });
                    if (key.Length > 0 && !Yaesu_Web_Control.Services.Video.VideoDeviceKey.IsPersistableKey(key))
                        return BadRequest(new { error = "That capture device isn't valid. Refresh the page and choose it again." });
                    s.VideoDisplayEnabled = on;
                    if (key.Length > 0) s.VideoCaptureDeviceKey = Yaesu_Web_Control.Services.Video.VideoDeviceKey.Upgrade(key);
                    s.VideoAutoStart = Bool(body, nameof(s.VideoAutoStart));
                    message = on
                        ? "Radio Display is on. It shows on the Classic, Experimental and Radio pages, and each can pop it out into its own window."
                        : "Radio Display is off.";
                    break;
                }

                default:
                    return NotFound(new { error = "There is no setup page called " + id + "." });
            }
            await _settings.SaveSettingsAsync(s);
            _logger.LogInformation("Setup wizard saved the {Page} page", id);
            return Ok(new { success = true, message });
        }

        /// <summary>
        /// The devices, the radio's own first with a star. The radio's are the
        /// ones on the same USB hub as a plugged-in Yaesu's COM ports, as on
        /// the Settings page, so another radio's USB sound card (an Icom's
        /// "USB Audio Device", say) gets no star. Only when no Yaesu is found
        /// that way (not Windows, or not plugged in) does the name decide.
        /// </summary>
        internal static object[] StarRadio(IEnumerable<AudioDeviceInfo> list, bool input, RadioAudioDevices.Found found)
        {
            bool byHub = found.Inputs.Count + found.Outputs.Count > 0;
            return list
                .Select(d => (d, radio: byHub ? found.IsRadio(d.Name, input) : AudioDeviceEnumerator.LooksLikeRadioUsbCodec(d.Name)))
                .OrderByDescending(x => x.radio)
                .Select(x => (object)new { value = x.d.PersistenceKey, label = (x.radio ? "★ " : "") + x.d.DisplayName })
                .ToArray();
        }

        private static bool Bool(Dictionary<string, JsonElement> body, string key) =>
            body.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.True;

        private static string Text(Dictionary<string, JsonElement> body, string key) =>
            body.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";

        private static int Int(Dictionary<string, JsonElement> body, string key) =>
            body.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : 0;
    }
}
