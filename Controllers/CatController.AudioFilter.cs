using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using System.Text.Json;
using System.Threading;

namespace Yaesu_Web_Control.Controllers
{
    // The audio filter, and the RTTY and DATA tones. The rest of this
    // controller, with its services and helpers, is in CatController.cs.
    public partial class CatController
    {
        // -- AUDIO FILTER (LCUT/HCUT FREQ + SLOPE per mode class) ------------
        //
        // Yaesu stores LCUT FREQ, LCUT SLOPE, HCUT FREQ, HCUT SLOPE as
        // per-mode-class menu values (one set per SSB/AM/FM/DATA/RTTY/CW),
        // accessed via the EX command. The address differs per radio model
        // and is looked up from AudioFilterMapService (which reads the
        // wwwroot/data/audio-filter-ex-map.json table sourced from each
        // radio's CAT manual).
        //
        // The {vfo} URL segment ("a" or "b") tells the controller which VFO's
        // *current mode* to look up. Since the radio stores values per
        // mode class (not per VFO), the actual EX address depends only on
        // the mode, not the VFO. When both VFOs share a mode they share the
        // values — the response includes vfoBMode/vfoAMode so the UI can
        // surface that to the user.

        public class AudioFilterValueResult
        {
            public string? Code { get; set; }     // raw P4 code from the radio, e.g. "05" or "0"
            public int?    Hz { get; set; }       // freq in Hz, or null for slopes / OFF / unsupported
            public string? Label { get; set; }    // human label (slope: "6 dB/oct"; freq: "300 Hz" or "OFF")
            public bool    Supported { get; set; }
        }

        public class AudioFilterReadResponse
        {
            public string  RadioModel       { get; set; } = "";
            public string  Vfo              { get; set; } = "";
            public string? VfoMode          { get; set; }   // friendly mode of the requested VFO
            public string? OtherVfoMode     { get; set; }   // friendly mode of the *other* VFO
            public string? ModeClass        { get; set; }   // SSB / AM / FM / DATA / RTTY / CW
            public string? OtherModeClass   { get; set; }   // mode class of the *other* VFO
            public bool    OtherVfoShares   { get; set; }   // true if other VFO is in same mode class
            public AudioFilterValueResult LcutFreq  { get; set; } = new();
            public AudioFilterValueResult LcutSlope { get; set; } = new();
            public AudioFilterValueResult HcutFreq  { get; set; } = new();
            public AudioFilterValueResult HcutSlope { get; set; } = new();
        }

        public class AudioFilterSetRequest
        {
            public string Code { get; set; } = "";   // raw P4 code, formatted to the right digit count
        }

        [HttpGet("audiofilter/{vfo}")]
        public async Task<IActionResult> ReadAudioFilter(string vfo)
        {
            var v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "Invalid VFO (must be 'a' or 'b')" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                var radioModel = settings.RadioModel ?? "";

                var resp = new AudioFilterReadResponse { RadioModel = radioModel, Vfo = v };

                if (!_audioFilterMap.IsRadioSupported(radioModel))
                {
                    // Not in the map — return a response with everything unsupported
                    // so the UI can grey out cleanly.
                    return Ok(resp);
                }

                resp.VfoMode        = v == "B" ? _radioStateService.ModeB : _radioStateService.ModeA;
                resp.OtherVfoMode   = v == "B" ? _radioStateService.ModeA : _radioStateService.ModeB;
                resp.ModeClass      = AudioFilterMapService.ModeClassFor(resp.VfoMode);
                resp.OtherModeClass = AudioFilterMapService.ModeClassFor(resp.OtherVfoMode);
                resp.OtherVfoShares = resp.ModeClass != null && resp.ModeClass == resp.OtherModeClass;

                if (resp.ModeClass == null)
                {
                    // Mode not yet known (radio still initialising) — return supported=false everywhere.
                    return Ok(resp);
                }

                resp.LcutFreq  = await ReadOneAudioFilterValue(radioModel, resp.ModeClass, "lcutFreq");
                resp.LcutSlope = await ReadOneAudioFilterValue(radioModel, resp.ModeClass, "lcutSlope");
                resp.HcutFreq  = await ReadOneAudioFilterValue(radioModel, resp.ModeClass, "hcutFreq");
                resp.HcutSlope = await ReadOneAudioFilterValue(radioModel, resp.ModeClass, "hcutSlope");

                return Ok(resp);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading audio filter for VFO {Vfo}", v);
                return StatusCode(500, new { error = "Failed to read audio filter values" });
            }
            finally { _requestSemaphore.Release(); }
        }

        private async Task<AudioFilterValueResult> ReadOneAudioFilterValue(
            string radioModel, string modeClass, string setting)
        {
            var result = new AudioFilterValueResult { Supported = false };

            var addr = _audioFilterMap.GetAddress(radioModel, modeClass, setting);
            if (addr == null) return result;

            var readCmd = _audioFilterMap.BuildReadCommand(radioModel, addr);
            var response = await _catClient.SendCommandAsync(readCmd, "WebUI", CancellationToken.None);
            var code = _audioFilterMap.ParseAnswerValueCode(radioModel, addr, response ?? "");
            if (code == null) return result;

            result.Supported = true;
            result.Code      = code;
            DecorateValueResult(result, setting, code);
            return result;
        }

        // Adds Hz / Label fields based on the raw code and which setting it is.
        private void DecorateValueResult(AudioFilterValueResult result, string setting, string code)
        {
            var ranges = _audioFilterMap.ValueRanges;
            if (setting == "lcutFreq" || setting == "hcutFreq")
            {
                var r = setting == "lcutFreq" ? ranges.LcutFreq : ranges.HcutFreq;
                if (code == r.Off)
                {
                    result.Label = "OFF";
                    result.Hz = null;
                }
                else if (int.TryParse(code, out int n))
                {
                    var hz = r.Min.Hz + (n - int.Parse(r.Min.Code)) * r.StepHz;
                    result.Hz = hz;
                    result.Label = $"{hz} Hz";
                }
            }
            else if (setting == "lcutSlope" || setting == "hcutSlope")
            {
                var opt = ranges.Slope.Options.FirstOrDefault(o => o.Code == code);
                result.Label = opt?.Label ?? code;
            }
        }

        [HttpPost("audiofilter/{vfo}/{setting}")]
        public async Task<IActionResult> WriteAudioFilter(
            string vfo, string setting, [FromBody] AudioFilterSetRequest request)
        {
            var v = (vfo ?? "").Trim().ToUpperInvariant();
            if (v != "A" && v != "B") return BadRequest(new { error = "Invalid VFO (must be 'a' or 'b')" });

            var allowedSettings = new[] { "lcutFreq", "lcutSlope", "hcutFreq", "hcutSlope" };
            if (!allowedSettings.Contains(setting))
                return BadRequest(new { error = $"Invalid setting (must be one of: {string.Join(", ", allowedSettings)})" });

            if (request == null || string.IsNullOrWhiteSpace(request.Code))
                return BadRequest(new { error = "Missing value code" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                var radioModel = settings.RadioModel ?? "";

                if (!_audioFilterMap.IsRadioSupported(radioModel))
                    return BadRequest(new { error = $"Audio filter not supported on radio model '{radioModel}'" });

                var mode = v == "B" ? _radioStateService.ModeB : _radioStateService.ModeA;
                var modeClass = AudioFilterMapService.ModeClassFor(mode);
                if (modeClass == null)
                    return StatusCode(503, new { error = "Radio mode not yet known; try again shortly" });

                var addr = _audioFilterMap.GetAddress(radioModel, modeClass, setting);
                if (addr == null)
                    return BadRequest(new { error = $"{setting} is not exposed for {modeClass} mode on {radioModel}" });

                if (!ValidateValueCode(setting, request.Code))
                    return BadRequest(new { error = $"Invalid value code '{request.Code}' for {setting}" });

                var cmd = _audioFilterMap.BuildSetCommand(radioModel, addr, request.Code);
                await _catClient.SendSetAsync(cmd, "WebUI", CancellationToken.None);

                // Re-read to confirm the radio accepted the write — EX writes
                // are documented as brittle, so we surface what the radio
                // actually stored rather than just trusting our request.
                var readCmd  = _audioFilterMap.BuildReadCommand(radioModel, addr);
                var response = await _catClient.SendCommandAsync(readCmd, "WebUI", CancellationToken.None);
                var actual   = _audioFilterMap.ParseAnswerValueCode(radioModel, addr, response ?? "");

                var result = new AudioFilterValueResult { Supported = true };
                if (actual != null)
                {
                    result.Code = actual;
                    DecorateValueResult(result, setting, actual);
                }
                else
                {
                    result.Code = request.Code;
                    DecorateValueResult(result, setting, request.Code);
                }

                return Ok(new { setting, modeClass, result });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error writing audio filter {Setting} for VFO {Vfo}", setting, v);
                return StatusCode(500, new { error = "Failed to write audio filter value" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Sanity-check the value code against the relevant value range.
        private bool ValidateValueCode(string setting, string code)
        {
            var ranges = _audioFilterMap.ValueRanges;
            if (setting == "lcutFreq" || setting == "hcutFreq")
            {
                var r = setting == "lcutFreq" ? ranges.LcutFreq : ranges.HcutFreq;
                if (code == r.Off) return true;
                if (!int.TryParse(code, out int n)) return false;
                if (!int.TryParse(r.Min.Code, out int min)) return false;
                if (!int.TryParse(r.Max.Code, out int max)) return false;
                return n >= min && n <= max && code.Length == r.Digits;
            }
            if (setting == "lcutSlope" || setting == "hcutSlope")
            {
                return ranges.Slope.Options.Any(o => o.Code == code);
            }
            return false;
        }

        // ── RTTY tone settings ───────────────────────────────────────────────
        // What audio frequencies the RTTY decoder is listening for. Read from
        // the radio's own extended menu rather than assumed, for the same
        // reason the CW click-to-tune offset uses the radio's KP pitch: the
        // operator may not be running the defaults, and a wrong mark frequency
        // puts click-to-tune out by up to 850 Hz.
        //
        // These are global menu settings, not per-VFO, so there is no vfo
        // route parameter. The values change about never, so the browser is
        // expected to read this once when it first needs it and cache.

        public class RttyTonesResponse
        {
            public string RadioModel { get; set; } = "";
            /// <summary>True when the values below came from the radio rather than the defaults.</summary>
            public bool   FromRadio  { get; set; }
            /// <summary>Audio frequency of the mark tone, Hz.</summary>
            public int    MarkHz     { get; set; } = RttyToneMap.DefaultMarkHz;
            /// <summary>Mark-to-space separation, Hz.</summary>
            public int    ShiftHz    { get; set; } = RttyToneMap.DefaultShiftHz;
            /// <summary>True when RX polarity is REV, i.e. mark sits below space in RF.</summary>
            public bool   PolarityRev { get; set; }
        }

        [HttpGet("rtty")]
        public async Task<IActionResult> ReadRttyTones()
        {
            var settings   = await _settingsService.GetSettingsAsync();
            var radioModel = settings.RadioModel ?? "";
            var resp = new RttyTonesResponse { RadioModel = radioModel };

            var addr = RttyToneMap.For(radioModel);
            if (addr == null)
            {
                // Unknown model — hand back the Yaesu defaults and say so, so
                // the caller can decide whether to trust them.
                return Ok(resp);
            }

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();

                var mark = await ReadExValueAsync(addr.MarkFreq);
                var markHz = RttyToneMap.MarkHzFromCode(mark);
                if (markHz.HasValue) { resp.MarkHz = markHz.Value; resp.FromRadio = true; }

                var shift = await ReadExValueAsync(addr.ShiftFreq);
                var shiftHz = RttyToneMap.ShiftHzFromCode(shift);
                if (shiftHz.HasValue)
                {
                    resp.ShiftHz = shiftHz.Value; resp.FromRadio = true;
                    _radioStateService.RttyShiftHz = shiftHz.Value;
                    _radioStateService.RttyShiftKnown = true;
                }

                if (addr.PolarityRx != null)
                {
                    var pol = await ReadExValueAsync(addr.PolarityRx);
                    if (pol != null) resp.PolarityRev = pol.TrimStart('0') == "1";
                }

                return Ok(resp);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading RTTY tone settings");
                // Defaults are still useful — a failed menu read shouldn't stop
                // click-to-tune working for the 99% who run 2125/170.
                return Ok(resp);
            }
            finally { _requestSemaphore.Release(); }
        }

        // DATA SHIFT (SSB) - "the carrier point in DATA mode", 0-3000 Hz. The
        // FTdx101 centres its DATA-L/U filter on this, so the spectrum's IF OUT
        // slide follows it (measured at 1000 Hz on 2026-09-24, #172). Only the
        // FTdx101MP/D address is verified (EX010405); other models report the
        // 1500 default and FromRadio = false.
        [HttpGet("datashift")]
        public async Task<IActionResult> ReadDataShift()
        {
            var settings   = await _settingsService.GetSettingsAsync();
            var radioModel = settings.RadioModel ?? "";
            bool is101 = radioModel is "FTdx101MP" or "FTdx101D";
            if (radioModel == "FT-991A") return await ReadDataOffset991Async(radioModel);
            if (!is101)
                return Ok(new { radioModel, fromRadio = false, dataShiftHz = _radioStateService.DataShiftHz });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var code = await ReadExValueAsync("010405");
                if (int.TryParse(code, out int hz) && hz >= 0 && hz <= 3000)
                {
                    _radioStateService.DataShiftHz = hz;
                    _radioStateService.DataShiftKnown = true;
                    return Ok(new { radioModel, fromRadio = true, dataShiftHz = hz });
                }
                return Ok(new { radioModel, fromRadio = false, dataShiftHz = _radioStateService.DataShiftHz });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading DATA SHIFT");
                return Ok(new { radioModel, fromRadio = false, dataShiftHz = _radioStateService.DataShiftHz });
            }
            finally { _requestSemaphore.Release(); }
        }

        // FT-991A: where a DATA signal sits from the dial on the IF OUT. Menu 062
        // DATA MODE = OTHERS (1) puts it at menu 064 OTHER DISP, 1:1; PSK (0)
        // leaves it on the dial (measured 2026-12-06, see docs). The page applies
        // + in DATA-U and - in DATA-L; the server keeps the value for the SDR crop.
        private async Task<IActionResult> ReadDataOffset991Async(string radioModel)
        {
            int current = _radioStateService.DataOffsetHz;
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var mode = await ReadExValueAsync("062");
                if (mode is "0" or "1")
                {
                    int hz = 0;
                    bool ok = mode == "0";   // PSK: on the dial, whatever 064 says
                    if (!ok)
                    {
                        var disp = await ReadExValueAsync("064");
                        ok = int.TryParse(disp, System.Globalization.NumberStyles.AllowLeadingSign,
                                          System.Globalization.CultureInfo.InvariantCulture, out hz)
                             && hz >= -3000 && hz <= 3000;
                    }
                    if (ok)
                    {
                        _radioStateService.DataOffsetHz = hz;
                        _radioStateService.DataOffsetKnown = true;
                        return Ok(new { radioModel, fromRadio = true, dataShiftHz = _radioStateService.DataShiftHz, dataOffsetHz = hz });
                    }
                }
                return Ok(new { radioModel, fromRadio = false, dataShiftHz = _radioStateService.DataShiftHz, dataOffsetHz = current });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading DATA offset");
                return Ok(new { radioModel, fromRadio = false, dataShiftHz = _radioStateService.DataShiftHz, dataOffsetHz = current });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Reads one EX menu item by its raw address (the text after "EX") and
        // returns the value code, or null if the radio didn't answer in the
        // expected shape. Shared by the RTTY and DATA SHIFT reads above.
        private async Task<string?> ReadExValueAsync(string? address)
        {
            if (string.IsNullOrEmpty(address)) return null;
            var response = await _catClient.SendCommandAsync($"EX{address};", "WebUI", CancellationToken.None);
            if (string.IsNullOrWhiteSpace(response)) return null;

            var body = response.TrimEnd(';');
            if (!body.StartsWith("EX", StringComparison.OrdinalIgnoreCase)) return null;
            body = body.Substring(2);
            if (!body.StartsWith(address, StringComparison.OrdinalIgnoreCase)) return null;
            var code = body.Substring(address.Length);
            return code.Length == 0 ? null : code;
        }
    }
}
