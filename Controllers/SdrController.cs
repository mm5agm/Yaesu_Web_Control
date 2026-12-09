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
            // If the request came from another PC, the user can't see the
            // dialog so the picker would appear to hang. Refuse with a clear
            // error so the remote user knows to come to the host machine.
            // A browser on this PC that opened YWC by its LAN address is
            // fine (#364).
            var remote = HttpContext.Connection.RemoteIpAddress;
            if (remote != null && !ThisPc.Is(remote))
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
                    // A dialog with no owner opens behind the browser, so
                    // Browse looked as if it did nothing (#364). An invisible
                    // owner, centred on the screen with the mouse pointer
                    // (the screen where Browse was clicked), places it there.
                    using var owner = new System.Windows.Forms.Form
                    {
                        TopMost         = true,
                        ShowInTaskbar   = false,
                        FormBorderStyle = System.Windows.Forms.FormBorderStyle.None,
                        StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen,
                        Size            = new System.Drawing.Size(1, 1),
                        Opacity         = 0,
                    };
                    owner.Show();
                    owner.Activate();
                    // A topmost owner isn't enough: the dialog itself isn't
                    // topmost, and Windows won't let a background program take
                    // the front, so on the bench it still opened behind the
                    // browser. Once the dialog is up, make it topmost and bring
                    // it forward (DialogWindow.BringToFront).
                    using var raise = new System.Windows.Forms.Timer { Interval = 50 };
                    int tries = 0;
                    raise.Tick += (_, _) =>
                    {
                        if (DialogWindow.BringToFront() || ++tries > 60) raise.Stop();
                    };
                    raise.Start();
                    var result = dlg.ShowDialog(owner);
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

        // GET  /api/sdr/spur
        // POST /api/sdr/spur/{vfo}   { sdrProfiles?, radioProfiles? }   (omitted = unchanged)

        public class SpurRequest
        {
            public List<string>? SdrProfiles   { get; set; }
            public List<string>? RadioProfiles { get; set; }
        }

        [HttpGet("spur")]
        public IActionResult GetSpur()
        {
            var s = _settings.GetCachedSettings();
            return Ok(new
            {
                a = new { sdrProfiles = s.SdrSpurSdrProfilesA, radioProfiles = s.SdrSpurRadioProfilesA },
                b = new { sdrProfiles = s.SdrSpurSdrProfilesB, radioProfiles = s.SdrSpurRadioProfilesB },
            });
        }

        [HttpPost("spur/{vfo}")]
        public async Task<IActionResult> SetSpur(string vfo, [FromBody] SpurRequest req)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            if (req == null)          return BadRequest(new { error = "missing body" });

            static List<string> CleanIds(List<string>? ids) =>
                (ids ?? new List<string>())
                    .Where(SpurProfileValidator.IsValidId)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

            var s = await _settings.GetSettingsAsync();
            if (v == "B")
            {
                if (req.SdrProfiles   is not null) s.SdrSpurSdrProfilesB   = CleanIds(req.SdrProfiles);
                if (req.RadioProfiles is not null) s.SdrSpurRadioProfilesB = CleanIds(req.RadioProfiles);
            }
            else
            {
                if (req.SdrProfiles   is not null) s.SdrSpurSdrProfilesA   = CleanIds(req.SdrProfiles);
                if (req.RadioProfiles is not null) s.SdrSpurRadioProfilesA = CleanIds(req.RadioProfiles);
            }
            await _settings.SaveSettingsAsync(s);
            await _sdrManager.RefreshSpurSettingsAsync();

            return Ok(new
            {
                sdrProfiles   = v == "B" ? s.SdrSpurSdrProfilesB   : s.SdrSpurSdrProfilesA,
                radioProfiles = v == "B" ? s.SdrSpurRadioProfilesB : s.SdrSpurRadioProfilesA,
            });
        }

        [HttpGet("spur-profiles")]
        public async Task<IActionResult> GetSpurProfiles()
        {
            // Re-read the folder only when a file changed (the list page polls this); running workers follow.
            if (_sdrManager.SpurProfiles.ReloadIfChanged())
                await _sdrManager.RefreshSpurSettingsAsync(forcePush: true);
            var profiles = _sdrManager.SpurProfiles.GetAll().Select(p => new
            {
                id = p.Id,
                name = p.Name,
                scope = p.Scope.ToLowerInvariant(),
                description = p.Description,
                isBuiltIn = p.IsBuiltIn,
                ruleCount = p.Rules.Count,
            });
            var invalid = _sdrManager.SpurProfiles.GetInvalid().Select(i => new { fileName = i.FileName, error = i.Error });
            return Ok(new { profiles, invalid, directory = _sdrManager.SpurProfiles.CustomDirectory });
        }

        public class ImportSpurProfileRequest
        {
            public string? Json { get; set; }
        }

        [HttpPost("spur-profiles/import")]
        [RequestSizeLimit(2 * SpurProfileValidator.MaxFileBytes)]   // the JSON is a string inside the body: room for escaping
        public async Task<IActionResult> ImportSpurProfile([FromBody] ImportSpurProfileRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Json))
                return BadRequest(new { error = "Profile JSON is required." });

            if (!_sdrManager.SpurProfiles.TryImportCustom(req.Json, out var imported, out var error) || imported is null)
                return BadRequest(new { error = error ?? "Invalid spur profile." });

            await _sdrManager.RefreshSpurSettingsAsync(forcePush: true);
            return Ok(new { id = imported.Id, name = imported.Name, scope = imported.Scope.ToLowerInvariant(), ruleCount = imported.Rules.Count });
        }

        [HttpGet("spur-profiles/{id}/export")]
        public IActionResult ExportSpurProfile(string id)
        {
            if (!SpurProfileValidator.IsValidId(id))
                return BadRequest(new { error = "Invalid profile id." });
            var profile = _sdrManager.SpurProfiles.TryGet(id);
            if (profile is null)
                return NotFound(new { error = "Profile not found." });
            return File(System.Text.Encoding.UTF8.GetBytes(profile.RawJson), "application/json", $"{profile.Id}.json");
        }

        [HttpDelete("spur-profiles/{id}")]
        public async Task<IActionResult> DeleteSpurProfile(string id)
        {
            if (!_sdrManager.SpurProfiles.TryDeleteCustom(id, out var error))
                return BadRequest(new { error = error ?? "Could not delete profile." });

            var s = await _settings.GetSettingsAsync();
            s.SdrSpurSdrProfilesA.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
            s.SdrSpurSdrProfilesB.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
            s.SdrSpurRadioProfilesA.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
            s.SdrSpurRadioProfilesB.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
            await _settings.SaveSettingsAsync(s);
            await _sdrManager.RefreshSpurSettingsAsync(forcePush: true);
            return Ok(new { deleted = id });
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

        // GET/POST /api/sdr/gain/{vfo}   { mode: "guard"|"fixed"|"agc", grDb: 20-59, lnaState: 0-9 }

        public class GainRequest
        {
            public string? Mode     { get; set; }
            public int     GrDb     { get; set; } = GainSettingsPayload.Default.GrDb;
            public int     LnaState { get; set; }
        }

        private static string ModeName(GainMode m) => m.ToString().ToLowerInvariant();

        [HttpGet("gain/{vfo}")]
        public async Task<IActionResult> GetGain(string vfo)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            var g = SdrManager.GainFor(v, await _settings.GetSettingsAsync());
            return Ok(new { mode = ModeName(g.Mode), grDb = g.GrDb, lnaState = g.LnaState });
        }

        [HttpPost("gain/{vfo}")]
        public async Task<IActionResult> SetGain(string vfo, [FromBody] GainRequest req)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            if (req == null)          return BadRequest(new { error = "missing body" });
            if (!Enum.TryParse<GainMode>(req.Mode, ignoreCase: true, out var mode) || !Enum.IsDefined(mode))
                return BadRequest(new { error = "mode must be 'guard', 'fixed' or 'agc'" });

            var gain = new GainSettingsPayload(mode, req.GrDb, req.LnaState);
            if (!gain.IsValid)
                return BadRequest(new { error = $"grDb must be {GainSettingsPayload.MinGrDb}-{GainSettingsPayload.MaxGrDb} and lnaState 0-{GainSettingsPayload.MaxLnaState}" });

            var settings = await _settings.GetSettingsAsync();
            if (NotSdrplay(v, settings) is { } refusal) return refusal;
            var (applied, error) = await _sdrManager.ApplyGainAsync(v, gain);
            if (error != null) return Conflict(new { error });
            return Ok(new { applied, mode = ModeName(mode), grDb = gain.GrDb, lnaState = gain.LnaState });
        }

        private IActionResult? NotSdrplay(string v, Models.ApplicationSettings s)
        {
            var key = v == "B" ? s.SdrDeviceKeyB : s.SdrDeviceKeyA;
            return string.IsNullOrWhiteSpace(key) || SdrManager.IsSdrplay(key)
                ? null : Conflict(new { error = "This setting is for SDRplay receivers only." });
        }

        // GET/POST /api/sdr/correction/{vfo}   { dcEnable, iqEnable, dcCal?: 0-3 }

        public class CorrectionRequest
        {
            public bool DcEnable { get; set; } = true;
            public bool IqEnable { get; set; } = true;
            public int? DcCal    { get; set; }
        }

        [HttpGet("correction/{vfo}")]
        public async Task<IActionResult> GetCorrection(string vfo)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            var c = SdrManager.CorrectionFor(v, await _settings.GetSettingsAsync());
            return Ok(new { dcEnable = c.DcEnable, iqEnable = c.IqEnable, dcCal = c.DcCal });
        }

        [HttpPost("correction/{vfo}")]
        public async Task<IActionResult> SetCorrection(string vfo, [FromBody] CorrectionRequest req)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            if (req == null)          return BadRequest(new { error = "missing body" });
            var settings = await _settings.GetSettingsAsync();
            var c = new CorrectionSettingsPayload(req.DcEnable, req.IqEnable, req.DcCal ?? SdrManager.CorrectionFor(v, settings).DcCal);
            if (!c.IsValid) return BadRequest(new { error = $"dcCal must be 0-{CorrectionSettingsPayload.MaxDcCal}" });
            if (NotSdrplay(v, settings) is { } refusal) return refusal;
            var (applied, error) = await _sdrManager.ApplyCorrectionAsync(v, c);
            if (error != null) return Conflict(new { error });
            return Ok(new { applied, dcEnable = c.DcEnable, iqEnable = c.IqEnable, dcCal = c.DcCal });
        }

        // GET/POST/DELETE /api/sdr/tune/{vfo}   investigation override of the span's receiver settings,
        // not saved: { ifMode: "lif"|"zif" } or { fsHz, ifKHz, bwKHz, decimation }.

        public class TuneRequest
        {
            public string? IfMode     { get; set; }
            public double  FsHz       { get; set; }
            public int     IfKHz      { get; set; }
            public int     BwKHz      { get; set; }
            public int     Decimation { get; set; }
        }

        [HttpGet("tune/{vfo}")]
        public IActionResult GetTune(string vfo)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            return Ok(new { tune = _sdrManager.TuneFor(v) });
        }

        [HttpPost("tune/{vfo}")]
        public async Task<IActionResult> SetTune(string vfo, [FromBody] TuneRequest req)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            if (req == null)          return BadRequest(new { error = "missing body" });
            var tune = new SdrTuneOverride(req.IfMode, req.FsHz, req.IfKHz, req.BwKHz, req.Decimation);
            if (tune.Error() is { } invalid) return BadRequest(new { error = invalid });
            var s = await _settings.GetSettingsAsync();
            if (NotSdrplay(v, s) is { } refusal) return refusal;
            double span = v == "B" ? s.SdrSampleRateHzB : s.SdrSampleRateHzA;
            try { SdrplayDevice.PlanFor(SpectrumSpanPlan.For(span, s.SdrFftSize, 0).HardwareRateHz, tune); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
            return await RetuneAsync(v, tune);
        }

        [HttpDelete("tune/{vfo}")]
        public async Task<IActionResult> ClearTune(string vfo)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            return await RetuneAsync(v, null);
        }

        private async Task<IActionResult> RetuneAsync(string v, SdrTuneOverride? tune) =>
            await _sdrManager.ApplyTuneAsync(v, tune) is { } error
                ? Conflict(new { error })
                : Ok(new { tune });

        // GET /api/sdr/receiver/{vfo}   everything the receiver panel shows; device is null until the worker reports.

        internal static bool HasReceiver(string? deviceKey) =>
            !string.IsNullOrWhiteSpace(deviceKey) && !AccScope.IsAccKey(deviceKey) && !Ft710ScopeFrame.IsScopeKey(deviceKey);

        [HttpGet("receiver/{vfo}")]
        public async Task<IActionResult> GetReceiver(string vfo)
        {
            string v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "vfo must be 'a' or 'b'" });
            var s = await _settings.GetSettingsAsync();
            var g = SdrManager.GainFor(v, s);
            var f = SdrManager.FftFor(s);
            var corr = SdrManager.CorrectionFor(v, s);
            object? device = null;
            if (_sdrManager.DeviceInfo(v) is string json)
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    device = doc.RootElement.Clone();
                }
                catch (System.Text.Json.JsonException) { /* the worker's report is not JSON: show no device */ }
            }
            return Ok(new
            {
                vfo = v,
                // No RX button for a VFO without an SDR.
                sdr = v == "B" ? HasReceiver(s.SdrDeviceKeyB) : HasReceiver(s.SdrDeviceKeyA),
                span = v == "B" ? s.SdrSampleRateHzB : s.SdrSampleRateHzA,
                spans = SpectrumSpanPlan.ValidSpans,
                // Gain, correction and device state exist for SDRplay receivers only.
                sdrplay = SdrManager.IsSdrplay(v == "B" ? s.SdrDeviceKeyB : s.SdrDeviceKeyA),
                refused = _sdrManager.Refusals(v),
                tune = _sdrManager.TuneFor(v),
                gain = new { mode = ModeName(g.Mode), grDb = g.GrDb, lnaState = g.LnaState },
                correction = new { dcEnable = corr.DcEnable, iqEnable = corr.IqEnable, dcCal = corr.DcCal },
                fft = new { window = WindowName(f.Window), averageMs = f.AverageMs, wideFftSize = s.SdrFftSize, zoomFftSize = SdrManager.ZoomFftSizeFor(s) },
                device,
            });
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

            var (applied, restarted, wideFftSize, error) = await _sdrManager.ApplyFftAsync(fft, req.ZoomFftSize, req.WideFftSize);
            if (error != null) return Conflict(new { error });
            return Ok(new { applied, restarted, wideFftSize, window = WindowName(fft.Window), averageMs = fft.AverageMs, zoomFftSize = req.ZoomFftSize });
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

    // Finds the folder dialog on the calling thread and brings it in front of
    // the browser (#364). Called from a timer on the dialog's own thread.
    internal static class DialogWindow
    {
        private delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint threadId, EnumProc proc, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int max);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint attach, uint attachTo, bool on);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        private static readonly IntPtr HwndTopmost = new(-1);
        private const uint SwpNoSize = 0x0001, SwpNoMove = 0x0002, SwpShowWindow = 0x0040;

        // True once the dialog has been found and raised.
        public static bool BringToFront()
        {
            uint me = GetCurrentThreadId();
            IntPtr dialog = IntPtr.Zero;
            EnumThreadWindows(me, (h, _) =>
            {
                var name = new System.Text.StringBuilder(32);
                GetClassName(h, name, name.Capacity);
                if (name.ToString() == "#32770" && IsWindowVisible(h)) { dialog = h; return false; }
                return true;
            }, IntPtr.Zero);
            if (dialog == IntPtr.Zero) return false;

            // Topmost: always visible above the browser, even if Windows
            // refuses to hand over the keyboard.
            SetWindowPos(dialog, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpShowWindow);

            // Sharing input with the window in front lets SetForegroundWindow
            // give the dialog the keyboard as well.
            uint front = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
            bool attached = front != 0 && front != me && AttachThreadInput(me, front, true);
            try
            {
                BringWindowToTop(dialog);
                SetForegroundWindow(dialog);
            }
            finally
            {
                if (attached) AttachThreadInput(me, front, false);
            }
            return true;
        }
    }
}
