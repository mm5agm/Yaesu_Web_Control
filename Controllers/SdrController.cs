// Yaesu Web Control – SDR REST Controller
// Provides device enumeration for the Settings page dropdown.
// No UI logic, no SignalR, no calibration.
//
// Response shape: { devices: [...], notes: ["..."] }
// 'notes' contains plain-English installation guidance when drivers are missing.

using Yaesu_Web_Control.Services.Sdr;
using Yaesu_Web_Control.Services;
using Microsoft.AspNetCore.Mvc;

namespace Yaesu_Web_Control.Controllers
{
    [ApiController]
    [Route("api/sdr")]
    public class SdrController : ControllerBase
    {
        private readonly ILogger<SdrController> _logger;
        private readonly SdrManager             _sdrManager;
        private readonly ISettingsService       _settings;

        public SdrController(ILogger<SdrController> logger, SdrManager sdrManager, ISettingsService settings)
        {
            _logger     = logger;
            _sdrManager = sdrManager;
            _settings   = settings;
        }

        /// <summary>
        /// Returns connected SDR devices plus plain-English installation notes.
        /// Devices currently held by running workers get `inUse=true` so the
        /// Settings page can label them as "in use" rather than misleadingly
        /// reporting them as missing — the SDRplay API hides Selected devices
        /// from subsequent GetDevices calls, so this controller can't see
        /// them through normal enumeration.
        /// Always responds 200.
        /// <paramref name="retry"/> is true from the Scan button and false
        /// from the automatic scan on page open; only the former re-runs a
        /// SoapySDR scan that already crashed this session (#164).
        /// </summary>
        private const string Ft710ScopeLabel = "FT-710 internal scope (USB, menu SCU-LAN10 = ON)";

        /// <summary>
        /// The operator's per-mode IF OUT offsets (Settings, FT-991A). The
        /// browser's if-out-offset.js reads this so its axis uses the same
        /// numbers as the worker's crop window. Null fields mean "default".
        /// </summary>
        [HttpGet("if-mode-offsets")]
        public IActionResult GetIfModeOffsets()
            => Ok(_settings.GetCachedSettings().IfModeOffsets ?? new Models.IfModeOffsets());

        [HttpGet("devices")]
        public IActionResult GetDevices([FromQuery] bool retry = false)
        {
            var all   = new List<SdrDeviceInfo>();
            // Notes are collected separately as deferred-add candidates and only
            // attached to the final response if `all` is still empty after we've
            // merged in worker-held devices. Otherwise we'd report 'No SDR
            // devices detected' alongside a populated dropdown — which is what
            // users saw on v2.3.1/v2.3.2 when their SDRs were actively
            // streaming via workers (the direct enumeration legitimately
            // returns 0 because the API hides Selected devices, but the
            // dropdown ends up populated by the worker merge below).
            var pendingNotes = new List<string>();
            var notes        = new List<string>();

            // ── SDRplay (sdrplay_api.dll) ────────────────────────────────────────
            var sdrplay = SdrplayDevice.EnumerateDevices(out string? sdrplayNote);
            if (sdrplay.Count > 0)
            {
                all.AddRange(sdrplay);
                _logger.LogDebug("SDR: Found {Count} SDRplay device(s)", sdrplay.Count);
            }
            else if (sdrplayNote != null)
            {
                pendingNotes.Add(sdrplayNote);
                _logger.LogWarning("SDR: SDRplay — {Note}", sdrplayNote);
            }

            // ── SoapySDR (SoapySDR.dll) ──────────────────────────────────────────
            // Runs in a child process. SoapySDRDevice_enumerate probes every
            // backend module and its dependencies, and a bad one faults with
            // an access violation that kills whichever process called it —
            // #143 lost the whole app on every Settings page load. Now the
            // child dies and this reports it. See SoapySdrScan.
            var scan = SoapySdrScan.Run(_logger, retry);
            if (scan.Error == null)
            {
                var soapy = scan.Devices;

                // One driver crashed and the others were scanned on their own
                // (#404): the note names it.
                if (scan.Message != null) notes.Add(scan.Message);

                // Always record the raw enumerate result — a plain device count plus
                // the driver of each hit. When a user reports "my RTL-SDR works in
                // other apps but not here", this one line separates "SoapySDR saw it
                // but we filtered/failed it" from "SoapySDR itself returned nothing".
                _logger.LogInformation(
                    "SDR: SoapySDR enumerate returned {Count} device(s){Drivers}",
                    soapy.Count,
                    soapy.Count == 0
                        ? ""
                        : " — drivers: " + string.Join(", ", soapy.Select(d => d.Driver)));

                // If the direct SDRplay path already found devices, suppress SoapySDR's
                // sdrplay-driver entries — they are the same physical hardware via an
                // inferior code path and would show as duplicates in the dropdown.
                var soapyFiltered = sdrplay.Count > 0
                    ? soapy.Where(d => !d.Driver.Equals("sdrplay", StringComparison.OrdinalIgnoreCase)).ToList()
                    : soapy;

                if (soapyFiltered.Count > 0)
                {
                    all.AddRange(soapyFiltered);
                    _logger.LogDebug("SDR: Found {Count} SoapySDR device(s)", soapyFiltered.Count);
                }
                else if (soapy.Count == 0 && all.Count == 0)
                {
                    // No devices found via any path — diag deferred to the
                    // post-worker-merge gate below.
                    string diag = scan.Diagnostics ?? "(none)";
                    pendingNotes.Add("No SDR devices detected. " +
                                     "Plugin details: | " + diag.Replace("\n", " | "));
                    _logger.LogWarning("SDR: SoapySDR no devices. {Diag}", diag);
                }
            }
            else if (scan.Error == "DllNotFound")
            {
                bool missingDependency = (scan.Message ?? "").Contains("dependencies",
                    StringComparison.OrdinalIgnoreCase);

                // SoapySDR.dll itself is missing — a different problem from
                // "the DLL is fine but no devices are plugged in". This note
                // is always relevant to the user regardless of what workers
                // are doing, so it goes straight to the response.
                notes.Add(missingDependency
                    ? "SoapySDR.dll loaded but a dependency it needs is missing. " +
                      "Try re-installing the application — the installer bundles all required DLLs."
                    : "SoapySDR.dll not found. Try re-installing the application — the installer " +
                      "should have placed SoapySDR\\bin\\SoapySDR.dll in the application folder.");
                _logger.LogWarning("SDR: SoapySDR DllNotFoundException — {Msg}", scan.Message);
            }
            else
            {
                // Crashed, timed out, no worker, or an exception inside the
                // child — SoapySdrScan has already logged the detail and
                // worded the note for the operator.
                notes.Add(scan.Message ?? $"SoapySDR scan failed ({scan.Error}).");
            }

            // ── The FT-710's own scope (the FT4222H inside the radio) ─────────
            // Not enumerated: the first open of the bridge can hang for a
            // long time (see WorkerHost), and a Settings scan must not. It is
            // offered whenever the radio is set up as an FT-710, and the
            // worker says plainly if it cannot find it.
            if (Ft710ScopeFrame.ModelHasBridge(_settings.GetCachedSettings().RadioModel))
            {
                all.Add(new SdrDeviceInfo(Ft710ScopeFrame.Ft710Key, Ft710ScopeLabel, "radio"));
                if (!Ft4222Libraries.BothPresent())
                    notes.Add(Ft4222Libraries.MissingMessage);
            }

            // ── The FTdx101's own scope from its ACC socket (the ACC board) ──
            // Offered whenever the radio is set up as an FTdx101MP or D, one
            // entry per receiver; not probed here, because finding the board
            // takes a few seconds per Espressif port and a scan must not. The
            // panel says plainly if the board isn't there.
            if (AccScope.ModelHasAcc(_settings.GetCachedSettings().RadioModel))
            {
                all.Add(new SdrDeviceInfo(AccScope.MainKey, AccScope.MainLabel, "radio"));
                if (AccScope.ModelHasAccSub(_settings.GetCachedSettings().RadioModel))
                all.Add(new SdrDeviceInfo(AccScope.SubKey,  AccScope.SubLabel,  "radio"));
            }

            // Merge in devices currently held by running workers. The SDRplay
            // API hides Selected devices from GetDevices in other processes,
            // so without this the Settings Scan would report the user's
            // already-configured device as "not found" while it's actively
            // streaming — confusing.
            var enumeratedKeys = new HashSet<string>(all.Select(d => d.Key), StringComparer.OrdinalIgnoreCase);
            var activeByVfo    = _sdrManager.GetActiveDeviceKeys();   // vfo → key
            var inUseKeys      = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (vfo, key) in activeByVfo)
            {
                inUseKeys.Add(key);
                if (enumeratedKeys.Contains(key)) continue;   // already in the list

                // Build a synthetic entry from the key alone.
                string label, driver;
                if (AccScope.IsAccKey(key))
                {
                    label  = AccScope.LabelFor(key);
                    driver = "radio";
                }
                else if (Ft710ScopeFrame.IsScopeKey(key))
                {
                    label  = Ft710ScopeLabel;
                    driver = "radio";
                }
                else if (key.StartsWith(SdrplayDevice.KeyPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    label  = SdrplayDevice.LabelForKey(key);
                    driver = "sdrplay";
                }
                else
                {
                    // SoapySDR kwargs string — use it directly as label.
                    label  = key;
                    driver = "soapy";
                }
                all.Add(new SdrDeviceInfo(key, label, driver));
                _logger.LogDebug("SDR: surfaced active worker device {Key} (VFO {Vfo}) — direct enumeration hid it", key, vfo);
            }

            // An RSPduo is listed once per tuner, but while one tuner streams
            // the API hides the whole box, so its other tuner vanished from
            // the list too (#165, Bruce VK2RT on #161). Put it back, so a
            // receiver can be switched to the other socket, and say why the
            // two can't run at once: YWC runs an RSPduo on one tuner at a
            // time (USER_MANUAL 15.3).
            foreach (var key in inUseKeys.ToList())
            {
                var other = SdrplayDevice.OtherRspDuoTunerKey(key);
                if (other == null || inUseKeys.Contains(other))
                    continue;
                if (!all.Any(d => string.Equals(d.Key, other, StringComparison.OrdinalIgnoreCase)))
                    all.Add(new SdrDeviceInfo(other, SdrplayDevice.LabelForKey(other), "sdrplay"));
                notes.Add($"{SdrplayDevice.LabelForKey(key)} is streaming now. To use the RSPduo's other " +
                          "socket, choose its other tuner for the same receiver. YWC runs an RSPduo on " +
                          "one tuner at a time, so it can't feed both VFO A and VFO B yet.");
            }

            // Only surface the "no SDRplay devices found" / "no devices detected"
            // notes if the device list is STILL empty after the worker-held merge.
            // If workers are holding devices, those messages are misleading —
            // direct enumeration found nothing because of the API's Selected-device
            // hiding behaviour, not because the user actually has no SDRs.
            if (all.Count == 0)
            {
                notes.AddRange(pendingNotes);
            }

            return Ok(new
            {
                devices = all.Select(d => new
                {
                    d.Key,
                    d.Label,
                    d.Driver,
                    inUse = inUseKeys.Contains(d.Key),
                }),
                notes
            });
        }

        // ── SDRplay install path helpers (for the Settings page) ────────────
        //
        // GET  /api/sdr/sdrplay/detected-installdir
        //   Returns { detected: "..." | null } — the path SdrplayDllResolver
        //   would resolve to right now, useful for the Settings page to show
        //   "Auto-detected: <path>" alongside the user-override input.
        //
        // POST /api/sdr/sdrplay/pick-installdir  body { startPath: "..." }
        //   Opens a native Windows FolderBrowserDialog on the YWC host so
        //   the user can navigate to the SDRplay install folder. Returns
        //   { picked: "..." | null } where null means the user cancelled.
        //   The dialog runs on a temporary STA thread; the request thread
        //   awaits the user's selection.

        [HttpGet("sdrplay/detected-installdir")]
        public IActionResult DetectedSdrplayInstallDir()
        {
            return Ok(new { detected = SdrplayDllResolver.DetectInstallDir() });
        }

        public class PickInstallDirRequest
        {
            public string? StartPath { get; set; }
        }

        [HttpPost("sdrplay/pick-installdir")]
        public async Task<IActionResult> PickSdrplayInstallDir([FromBody] PickInstallDirRequest? request)
        {
            // The folder picker is a native dialog on the YWC host's desktop.
            // If the request came from a remote IP, the user can't see the
            // dialog so the picker would appear to hang. Refuse with a clear
            // error so the remote user knows to come to the host machine.
            var remote = HttpContext.Connection.RemoteIpAddress;
            if (remote != null && !System.Net.IPAddress.IsLoopback(remote))
            {
                return BadRequest(new {
                    error = "The folder browser opens on the YWC host machine's desktop, so it only works when the browser is running on the same PC as YWC. Either open YWC's Settings page in a browser on the host machine to use Browse…, or type the path manually into the field on this remote browser."
                });
            }

            string start = request?.StartPath ?? SdrplayDllResolver.DetectInstallDir() ?? @"C:\Program Files\SDRplay\API";
            try
            {
                var picked = await PickFolderAsync(
                    description: "Select the SDRplay API install folder (the one containing the x64 subfolder)",
                    startPath:   start);
                return Ok(new { picked });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Native folder picker failed");
                return StatusCode(500, new { error = "Folder picker failed: " + ex.Message });
            }
        }

        // Shows System.Windows.Forms.FolderBrowserDialog on a fresh STA
        // thread (HTTP request threads aren't STA). The dialog opens on
        // the YWC host machine's desktop — appropriate when the user is
        // running YWC at http://localhost:8080 (the common case).
        private static Task<string?> PickFolderAsync(string description, string startPath)
        {
            var tcs = new TaskCompletionSource<string?>();
            var thread = new Thread(() =>
            {
                try
                {
#pragma warning disable CA1416 // Validate platform compatibility (project is win-only)
                    using var dlg = new System.Windows.Forms.FolderBrowserDialog
                    {
                        Description           = description,
                        UseDescriptionForTitle = true,
                        ShowNewFolderButton   = false,
                        SelectedPath          = Directory.Exists(startPath) ? startPath : "",
                    };
                    var result = dlg.ShowDialog();
                    tcs.SetResult(result == System.Windows.Forms.DialogResult.OK ? dlg.SelectedPath : null);
#pragma warning restore CA1416
                }
                catch (Exception ex) { tcs.SetException(ex); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            return tcs.Task;
        }

        // ── Spectrum DSP knobs (Gain only, since the auto-floor port) ───────
        //
        // POST /api/sdr/dsp/{vfo}  body { gainLinear }
        //
        // Since the client-side auto-floor port (see wwwroot/js/sdr/spectrum-panel.js),
        // the trace's vertical scaling is done entirely in the browser — the worker's
        // dB clamp window is FORCED WIDE ([WideDbFloor, WideDbCeiling]) so the client
        // always receives the full dynamic range to auto-range against. The only
        // per-VFO knob left here is GainLinear (waterfall brightness). We still write
        // the wide window into Low/High settings so existing users' stale narrow
        // Low/High values auto-migrate on the first Gain change (and SdrManager pushes
        // the same wide window on worker spawn).
        //
        // Persists to appsettings.user.json AND pushes live to the worker holding
        // {vfo}. Returns { applied = true|false } — applied=false means the persist
        // succeeded but no worker was connected to push to.

        // Fixed wide clamp window — the client auto-floor windows within this.
        private const float WideDbFloor   = -160f;
        private const float WideDbCeiling = 0f;

        public class DspSettingsRequest
        {
            public float GainLinear { get; set; } = 1.0f;
            // DbFloor/DbCeiling are accepted for backward compatibility but ignored:
            // the worker window is forced wide (see WideDbFloor/WideDbCeiling).
            public float DbFloor    { get; set; } = WideDbFloor;
            public float DbCeiling  { get; set; } = WideDbCeiling;
        }

        // GET/POST /api/sdr/fft   { window: "hann"|"hamming"|"blackmanharris", averageMs: 0-5000, zoomFftSize: 4096-65536 }
        // zoomFftSize restarts the workers; the rest applies live.

        public class FftRequest
        {
            public string? Window      { get; set; }
            public int     AverageMs   { get; set; } = FftSettingsPayload.Default.AverageMs;
            public int     ZoomFftSize { get; set; } = SpectrumSpanPlan.ZoomFftSize;
            /// <summary>FFT length of the spans above 100 kHz; 0 leaves it as it is.</summary>
            public int     WideFftSize { get; set; } = 0;
        }

        private static string WindowName(int w) => ((RadioWebControl.Core.Services.Spectrum.SpectrumWindowKind)w).ToString().ToLowerInvariant();

        [HttpGet("fft")]
        public async Task<IActionResult> GetFft()
        {
            var s = await _settings.GetSettingsAsync();
            var f = SdrManager.FftFor(s);
            return Ok(new { window = WindowName(f.Window), averageMs = f.AverageMs, zoomFftSize = SdrManager.ZoomFftSizeFor(s), wideFftSize = s.SdrFftSize });
        }

        [HttpPost("fft")]
        public async Task<IActionResult> SetFft([FromBody] FftRequest req)
        {
            if (req == null) return BadRequest(new { error = "missing body" });
            if (!Enum.TryParse<RadioWebControl.Core.Services.Spectrum.SpectrumWindowKind>(req.Window, ignoreCase: true, out var kind)
                || !Enum.IsDefined(kind))
                return BadRequest(new { error = "window must be 'hann', 'hamming' or 'blackmanharris'" });
            var fft = new FftSettingsPayload((int)kind, req.AverageMs);
            if (!fft.IsValid)
                return BadRequest(new { error = $"averageMs must be 0-{FftSettingsPayload.MaxAverageMs}" });
            if (!SpectrumSpanPlan.IsValidZoomFftSize(req.ZoomFftSize))
                return BadRequest(new { error = "zoomFftSize must be a power of two from 4096 to 65536" });

            if (req.WideFftSize != 0 && !SpectrumSpanPlan.IsValidWideFftSize(req.WideFftSize))
                return BadRequest(new { error = "wideFftSize must be a power of two from 512 to 65536" });

            var settings   = await _settings.GetSettingsAsync();
            bool zoomMoved = SdrManager.ZoomFftSizeFor(settings) != req.ZoomFftSize;
            bool wideMoved = req.WideFftSize != 0 && settings.SdrFftSize != req.WideFftSize;
            if (wideMoved) settings.SdrFftSize = req.WideFftSize;
            settings.SdrFftWindow   = fft.Window;
            settings.SdrAverageMs   = fft.AverageMs;
            settings.SdrZoomFftSize = req.ZoomFftSize;
            await _settings.SaveSettingsAsync(settings);

            if (zoomMoved || wideMoved) _sdrManager.RequestRestart();   // the new length comes with the new workers
            bool applied = await _sdrManager.TrySendFftSettingsAsync("A", fft);
            applied     |= await _sdrManager.TrySendFftSettingsAsync("B", fft);
            return Ok(new { applied, restarted = zoomMoved || wideMoved, wideFftSize = settings.SdrFftSize, window = WindowName(fft.Window), averageMs = fft.AverageMs, zoomFftSize = req.ZoomFftSize });
        }

        [HttpPost("dsp/{vfo}")]
        public async Task<IActionResult> SetDspSettings(string vfo, [FromBody] DspSettingsRequest req)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            if (req == null)          return BadRequest(new { error = "missing body" });
            if (!float.IsFinite(req.GainLinear) || req.GainLinear <= 0)
                return BadRequest(new { error = "gainLinear must be > 0" });

            // Persist to settings (round-trip read-modify-write). Force the wide
            // clamp window so any stale narrow Low/High is migrated away.
            var settings = await _settings.GetSettingsAsync();
            if (v == "B")
            {
                settings.SdrSpectrumGainB   = req.GainLinear;
                settings.SdrSpectrumLowDbB  = WideDbFloor;
                settings.SdrSpectrumHighDbB = WideDbCeiling;
            }
            else
            {
                settings.SdrSpectrumGainA   = req.GainLinear;
                settings.SdrSpectrumLowDbA  = WideDbFloor;
                settings.SdrSpectrumHighDbA = WideDbCeiling;
            }
            await _settings.SaveSettingsAsync(settings);

            // Push live to the worker if one is connected for this VFO.
            bool applied = await _sdrManager.TrySendDspSettingsAsync(
                v, new DspSettingsPayload(req.GainLinear, WideDbFloor, WideDbCeiling));

            return Ok(new { applied });
        }
    }
}
