using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using System.Text.Json;
using System.Threading;

namespace Yaesu_Web_Control.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [CatRefusalFilter]
    public class CatController : ControllerBase
    {
        private readonly ICatClient _catClient;
        private readonly ISettingsService _settingsService;
        private readonly ILogger<CatController> _logger;
        private readonly RadioStateService _radioStateService;
        private readonly RadioStatePersistenceService _statePersistence;
        private readonly RadioInitializationService _radioInitService;
        private readonly AudioFilterMapService _audioFilterMap;
        private readonly CatMultiplexerService _multiplexer;
        // Unkeys web-page TX when its page stops sending keep-alives (review 2026-12-10 item 1).
        private readonly RadioWebControl.Core.Services.TxSafety.TxWatchdog? _txWatchdog;
        private static readonly SemaphoreSlim _requestSemaphore = new(1, 1);

        // -- P1=0-Fixed outgoing-command helpers -------------------------------
        //
        // On single-receiver radios (FTdx10 / FT-710 / FTDX3000 / FT-991A)
        // every P1=0-Fixed receive-control CAT command (GT, PA, RA, NR, NB,
        // NL, BC, BP, CO, SH, IS, SL, RL, AG, RG, SQ) must use P1=0 -- the
        // radio's firmware hard-codes that position to 0, and silently
        // rejects commands sent with P1=1 (which is what YWC was doing when
        // the user clicked a control on panel B). On dual-receiver (FTdx101)
        // P1 genuinely addresses MAIN vs SUB.
        //
        // SP3L Jacek #34 pre7: this is the outbound match for the inbound
        // dispatcher fix we did in pre5/pre6 (SetPerVfo). Without it, Jacek
        // saw "VFO-B active, Contour switching does not work, IF width does
        // not work" -- because CO1... and SH1... were being sent and the
        // FTdx10 was ignoring them.

        /// <summary>
        /// Returns the P1 character for a per-VFO CAT command, given the
        /// user's clicked receiver ("A" or "B"). Delegates to
        /// <see cref="RadioCapabilities.VfoP1"/> -- see that method for the
        /// single- vs dual-receiver rule.
        /// </summary>
        private string VfoP1Outgoing(string receiver) =>
            RadioCapabilities.VfoP1(_radioStateService.IsSingleReceiver, receiver);

        // A follow-up set whose refusal must not fail the request (the radio
        // refuses some, e.g. the FT-991A has no APF in CO).
        private async Task TrySetAsync(string command, string clientId, CancellationToken cancellationToken = default)
        {
            try { await _catClient.SendSetAsync(command, clientId, cancellationToken); }
            catch (CatRejectedException ex) { _logger.LogInformation("Not applied: the radio refused {Command}", ex.Command); }
        }

        // The radio answered a set with "?;" (see CatMultiplexerService.SendSetAsync).
        private IActionResult RadioRefused(CatRejectedException ex) =>
            StatusCode(502, CatRefusalFilterAttribute.Body(ex));

        // 409: the FTX-1 page controls show this one to the operator.
        private IActionResult SideRefused(CatRejectedException ex) =>
            RadioCapabilities.IsFtx1(_radioStateService.RadioModel)
                ? StatusCode(409, new { error = RadioCapabilities.Ftx1SingleReceiveMessage })
                : RadioRefused(ex);

        /// <summary>
        /// Returns true if the per-VFO state write should target *B (vs *A)
        /// for a user-clicked receiver. Delegates to
        /// <see cref="RadioCapabilities.VfoIsB"/>.
        /// </summary>
        private bool VfoIsB(string receiver) =>
            RadioCapabilities.VfoIsB(_radioStateService.IsSingleReceiver, _radioStateService.ActiveVfo, receiver);

        [HttpPost("afgain/a")]
        public async Task<IActionResult> SetAfGainA([FromBody] int value)
        {
            if (value < 0 || value > 255)
                return BadRequest(new { error = "AF Gain value out of range (0-255)" });
            await EnsureConnectedAsync();
            // VfoP1Outgoing("A") = "0" on both single and dual receivers
            await _catClient.SendSetAsync($"AG{VfoP1Outgoing("A")}{value:D3};", "WebUI", CancellationToken.None);
            if (VfoIsB("A")) _radioStateService.AfGainB = value;
            else             _radioStateService.AfGainA = value;
            return Ok(new { message = $"AF Gain {value} set for Receiver A" });
        }

        [HttpPost("afgain/b")]
        public async Task<IActionResult> SetAfGainB([FromBody] int value)
        {
            if (value < 0 || value > 255)
                return BadRequest(new { error = "AF Gain value out of range (0-255)" });
            await EnsureConnectedAsync();
            // VfoP1Outgoing("B") = "0" on single-receiver (radio rejects AG1...),
            // "1" on dual-receiver (FTdx101 has independent SUB AF gain).
            await _catClient.SendSetAsync($"AG{VfoP1Outgoing("B")}{value:D3};", "WebUI", CancellationToken.None);
            if (VfoIsB("B")) _radioStateService.AfGainB = value;
            else             _radioStateService.AfGainA = value;
            return Ok(new { message = $"AF Gain {value} set for Receiver B" });
        }

        [HttpPost("micgain")]
        public async Task<IActionResult> SetMicGain([FromBody] MicGainRequest request)
        {
            _logger.LogInformation("[API] SetMicGain called: value={Value}", request.Value);

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                if (request.Value < 0 || request.Value > 100)
                    return BadRequest(new { error = "MIC Gain value out of range (0-100)" });

                string command = $"MG{request.Value:D3};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                // Persist MIC Gain value
                _logger.LogWarning("[MicGain API] Setting _radioStateService.MicGain to {Value}", request.Value);
                _radioStateService.MicGain = request.Value;

                _logger.LogInformation("Set MIC Gain to {Value}", request.Value);
                return Ok(new { message = $"MIC Gain set to {request.Value}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting MIC Gain");
                return StatusCode(500, new { error = "Failed to set MIC Gain" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("proc")]
        public async Task<IActionResult> SetProc([FromBody] ProcRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                // PR set format is "PR P1 P2 ;" where P1=0 selects Speech
                // Processor (P1=1 is Parametric Mic EQ, not what we want), and
                // P2=0=OFF / P2=1=ON. The CAT manual lists P2 as 1=OFF/2=ON
                // but bench testing on the FTdx101MP (2026-06-25) showed the
                // manual is wrong: 0=OFF and 1=ON are the values the radio
                // actually accepts. Sending "PR0;"/"PR1;" (without P2) is a
                // read command, which is why the button used to be a no-op.
                string command = request.Enabled ? "PR01;" : "PR00;";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);
                _radioStateService.ProcEnabled = request.Enabled;
                return Ok(new { message = $"PROC {(request.Enabled ? "ON" : "OFF")}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting PROC");
                return StatusCode(500, new { error = "Failed to set PROC" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("proclevel")]
        public async Task<IActionResult> SetProcLevel([FromBody] ProcLevelRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                if (request.Value < 0 || request.Value > 100)
                    return BadRequest(new { error = "PROC level out of range (0-100)" });
                await _catClient.SendSetAsync($"PL{request.Value:D3};", "WebUI", CancellationToken.None);

                // Read back to confirm what the radio actually stored.
                // Response format: "PLnnn;" (nnn = 000-100).
                var response = await _catClient.SendCommandAsync("PL;", "WebUI", CancellationToken.None);
                int actualValue = request.Value;
                if (!string.IsNullOrEmpty(response) && response.Length >= 5)
                {
                    var valueStr = response.Substring(2, 3);
                    if (int.TryParse(valueStr, out int parsed) && parsed >= 0 && parsed <= 100)
                        actualValue = parsed;
                }
                _radioStateService.ProcLevel = actualValue;
                if (actualValue != request.Value)
                    _logger.LogWarning("PROC level mismatch: requested {Requested}, radio returned {Actual}", request.Value, actualValue);
                return Ok(new { message = $"PROC level set to {actualValue}", actual = actualValue });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting PROC level");
                return StatusCode(500, new { error = "Failed to set PROC level" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        // AMC output level (AO, 1-100): what the radio's PROC knob sets while
        // the processor is off, or always with PROC TYPE on AMC - see AmcCodes.
        [HttpPost("amclevel")]
        public async Task<IActionResult> SetAmcLevel([FromBody] ProcLevelRequest request)
        {
            if (!AmcCodes.SupportsAmc(_radioStateService.RadioModel))
                return BadRequest(new { error = "AMC level is not supported on this radio" });
            if (request.Value < 1 || request.Value > 100)
                return BadRequest(new { error = "AMC level out of range (1-100)" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"AO{request.Value:D3};", "WebUI", CancellationToken.None);
                // Read back: the radio is the source of truth.
                var response = await _catClient.SendCommandAsync("AO;", "WebUI", CancellationToken.None);
                int actual = AmcCodes.ParseAmcLevel(response ?? "") ?? request.Value;
                _radioStateService.AmcLevel = actual;
                return Ok(new { actual });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting AMC level");
                return StatusCode(500, new { error = "Failed to set AMC level" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("radiopower")]
        public async Task<IActionResult> SetRadioPower([FromBody] RadioPowerRequest request)
        {
            _logger.LogInformation("[API] SetRadioPower called: powerOn={PowerOn}", request.PowerOn);
            try
            {
                if (request.PowerOn)
                {
                    _logger.LogInformation("Turning radio ON...");
                    await _catClient.SendCommandAsync("PS1;", "WebUI", CancellationToken.None);
                    await Task.Delay(1500);
                    await _catClient.SendCommandAsync("PS1;", "WebUI", CancellationToken.None);
                    // With the port shut nothing was sent, so don't say ON (IWC D#318).
                    if (_catClient.IsConnected)
                    {
                        _radioStateService.RadioPowerOn = true;
                        _logger.LogInformation("Radio power ON command sent");
                        await Task.Delay(3000);
                    }
                    _logger.LogInformation("Re-initializing radio after power on...");
                    await _radioInitService.InitializeRadioAsync();
                    if (!_catClient.IsConnected)
                    {
                        _radioStateService.RadioPowerOn = false;
                        var why = string.IsNullOrWhiteSpace(AppStatus.InitializationMessage)
                            ? "The radio's port is not open. Check it in Settings."
                            : AppStatus.InitializationMessage;
                        _logger.LogWarning("[API] SetRadioPower: power ON not sent: {Why}", why);
                        return StatusCode(503, new { error = why });
                    }
                    // Initialization sets it false when the radio does not answer;
                    // the hub says so if it comes up later.
                    var isOn = _radioStateService.RadioPowerOn;
                    _logger.LogInformation("[API] SetRadioPower completed: powerOn={PowerOn}", isOn);
                    return Ok(new { message = isOn ? "Radio powered ON and initialized" : "Power ON sent, but the radio has not answered yet", powerOn = isOn });
                }
                else
                {
                    _logger.LogInformation("Turning radio OFF...");
                    await _catClient.SendCommandAsync("PS0;", "WebUI", CancellationToken.None);
                    _radioStateService.RadioPowerOn = false;
                    AppStatus.InitializationStatus = "radio_off";
                    _logger.LogInformation("Radio power OFF command sent");
                    _logger.LogInformation("[API] SetRadioPower completed: powerOn=false");
                    return Ok(new { message = "Radio powered OFF", powerOn = false });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting radio power");
                return StatusCode(500, new { error = "Failed to set radio power" });
            }
        }

        [HttpGet("radiopower")]
        public IActionResult GetRadioPowerStatus()
        {
            return Ok(new { powerOn = _radioStateService.RadioPowerOn });
        }

        // 409 with the reason. The header is what core/js/ui/other-radios.js shows
        // it by, whichever button sent the request.
        private IActionResult TransmitRefused(string why)
        {
            _logger.LogWarning("[API] Transmit refused: {Reason}", why);
            Response.Headers["X-Tx-Refused"] = "1";
            return StatusCode(409, new { error = why, transmitting = _radioStateService.IsTransmitting });
        }

        [HttpPost("tx")]
        public async Task<IActionResult> ToggleTransmit([FromBody] TxRequest request)
        {
            _logger.LogInformation("[API] ToggleTransmit called: transmit={Transmit}", request.Transmit);
            try
            {
                if (request.Transmit && RadioCapabilities.UsesFiveByteCat(_radioStateService.RadioModel))
                {
                    // Ft847CatTransport never sends PTT on, so don't claim it
                    // happened (Discussion #379 log: "transmitting=true" after TX1 was ignored).
                    _logger.LogInformation("[API] ToggleTransmit: CAT PTT on is not enabled for the {Model}", _radioStateService.RadioModel);
                    return Ok(new { message = "CAT PTT on is not enabled for this radio", transmitting = false });
                }
                if (request.Transmit && _catClient.TransmitRefusal is { } refused)
                    return TransmitRefused(refused);
                if (request.Transmit)
                {
                    _logger.LogInformation("Turning TX ON...");
                    await _catClient.SendCommandAsync("TX1;", "WebUI", CancellationToken.None);
                    _radioStateService.IsTransmitting = true;
                    _txWatchdog?.Keyed(RadioWebControl.Core.Services.TxSafety.TxKeySource.WebPage, DateTimeOffset.UtcNow);
                    _logger.LogInformation("[API] ToggleTransmit completed: transmitting=true");
                    return Ok(new { message = "TX ON", transmitting = true });
                }
                else
                {
                    _logger.LogInformation("Turning TX OFF...");
                    await _catClient.SendCommandAsync("TX0;", "WebUI", CancellationToken.None);
                    _radioStateService.IsTransmitting = false;
                    _txWatchdog?.Unkeyed();
                    _logger.LogInformation("[API] ToggleTransmit completed: transmitting=false");
                    return Ok(new { message = "TX OFF", transmitting = false });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling TX");
                return StatusCode(500, new { error = "Failed to toggle TX" });
            }
        }

        /// <summary>
        /// The page holding web TX on calls this every 2 s (core js/ui/tx-keepalive.js).
        /// Without it for 8 s the TxWatchdogService sends TX0;. held=false tells the
        /// page TX is no longer the app's to hold, so it stops calling.
        /// </summary>
        [HttpPost("tx/keepalive")]
        public IActionResult TxKeepAlive()
        {
            bool held = _txWatchdog?.KeepAlive(DateTimeOffset.UtcNow) ?? false;
            return Ok(new { held });
        }

        [HttpGet("tx")]
        public IActionResult GetTxStatus()
        {
            return Ok(new {
                transmitting = _radioStateService.IsTransmitting,
                txVfo = EffectiveTxVfo(),
                // Raw FT value — kept for diagnostics; UI should use txVfo (effective).
                ftVfo = _radioStateService.TxVfo
            });
        }

        /// <summary>
        /// Same TX-VFO positioning rules as the Index TX button
        /// (single-receiver uses ActiveVfo / SplitMode; dual-receiver uses FT).
        /// </summary>
        private int EffectiveTxVfo()
        {
            if (_radioStateService.IsSingleReceiver)
            {
                if (_radioStateService.SplitMode > 0)
                    return _radioStateService.ActiveVfo == 0 ? 1 : 0;
                return _radioStateService.ActiveVfo;
            }
            return _radioStateService.TxVfo;
        }

        // Static band frequency mapping (apply this at the top of your class)
        private static readonly Dictionary<string, long> BandFreqs = new(StringComparer.OrdinalIgnoreCase)
        {
            { "160m", 1840000 }, { "80m", 3700000 }, { "60m", 5357000 },
            { "40m", 7100000 }, { "30m", 10136000 }, { "20m", 14074000 },
            { "17m", 18110000 }, { "15m", 21074000 }, { "12m", 24915000 },
            { "10m", 28074000 }, { "6m", 50313000 }, { "4m", 70100000 },
            // FT-991A, FT-847 and FT-817/818/857/897; SetBand refuses them on a radio whose range stops short.
            { "2m", 144300000 }, { "70cm", 432200000 }
        };

        public CatController(
            ICatClient catClient,
            ISettingsService settingsService,
            ILogger<CatController> logger,
            RadioStateService radioStateService,
            RadioStatePersistenceService statePersistence,
            RadioInitializationService radioInitService,
            AudioFilterMapService audioFilterMap,
            CatMultiplexerService multiplexer,
            RadioWebControl.Core.Services.TxSafety.TxWatchdog? txWatchdog = null)
        {
            _txWatchdog = txWatchdog;
            _catClient = catClient;
            _settingsService = settingsService;
            _logger = logger;
            _radioStateService = radioStateService;
            _statePersistence = statePersistence;
            _radioInitService = radioInitService;
            _audioFilterMap = audioFilterMap;
            _multiplexer = multiplexer;
        }

        private async Task EnsureConnectedAsync()
        {
            // RadioInitializationService handles connection and state restoration on startup.
            // This method only needs to verify the connection is still active.
            if (!_catClient.IsConnected)
            {
                var settings = await _settingsService.GetSettingsAsync();
                await _catClient.ConnectAsync(settings.SerialPort, settings.BaudRate);
            }
            // No redundant restoration needed - RadioInitializationService already did it
        }

        private async Task<string> GetMainVfoAsync()
        {
            var response = await _catClient.SendCommandAsync("IF;", "WebUI", CancellationToken.None);
            if (!string.IsNullOrEmpty(response) && response.Length > 5)
                return response[5] == '1' ? "B" : "A";
            return "A";
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetStatus()
        {
            if (_radioStateService.FrequencyA < 100 || _radioStateService.FrequencyB < 100)
            {
                await EnsureConnectedAsync();
            }

            // Debug: every browser status poll came through here, two lines each.
            _logger.LogDebug("[API] GetStatus called");
            _logger.LogDebug("[API Status] Returning: FreqA={FreqA}, BandA={BandA}, FreqB={FreqB}, BandB={BandB}",
                _radioStateService.FrequencyA, _radioStateService.BandA,
                _radioStateService.FrequencyB, _radioStateService.BandB);

            var settings = await _settingsService.GetSettingsAsync();
            return Ok(new
            {
                isConnected = _radioStateService.IsConnected,
                radioModel = settings.RadioModel,
                vfoA = new
                {
                    frequency = _radioStateService.FrequencyA,
                    band = _radioStateService.BandA,
                    sMeter = _radioStateService.SMeterA ?? 0,
                    power = _radioStateService.PowerMeter ?? 0,
                    mode = _radioStateService.ModeA ?? "",
                    antenna = _radioStateService.AntennaA ?? "",
                    afGain = _radioStateService.AfGainA,
                    rfGain = _radioStateService.RfGainA,
                    roofingFilter = _radioStateService.RoofingFilterA ?? "",
                    ifWidth = _radioStateService.IfWidthA ?? "",
                    ifShift = _radioStateService.IfShiftA,
                    att = _radioStateService.AttA ?? "",
                    ipo = _radioStateService.IpoA ?? "",
                    agc = _radioStateService.AgcA ?? ""
                },
                vfoB = new
                {
                    frequency = _radioStateService.FrequencyB,
                    band = _radioStateService.BandB,
                    sMeter = _radioStateService.SMeterB ?? 0,
                    mode = _radioStateService.ModeB ?? "",
                    antenna = _radioStateService.AntennaB ?? "",
                    afGain = _radioStateService.AfGainB,
                    rfGain = _radioStateService.RfGainB,
                    roofingFilter = _radioStateService.RoofingFilterB ?? "",
                    ifWidth = _radioStateService.IfWidthB ?? "",
                    ifShift = _radioStateService.IfShiftB,
                    att = _radioStateService.AttB ?? "",
                    ipo = _radioStateService.IpoB ?? "",
                    agc = _radioStateService.AgcB ?? ""
                },
                activeVfo = _radioStateService.ActiveVfo,
                micGain = _radioStateService.MicGain,
                powerMeter = _radioStateService.PowerMeter ?? 0,
                compressionMeter = _radioStateService.CompressionMeter ?? 0,
                swrMeter = _radioStateService.SWRMeter ?? 0,
                alcMeter = _radioStateService.ALCMeter ?? 0,
                iddMeter = _radioStateService.IDDMeter ?? 0,
                vddMeter = _radioStateService.VDDMeter ?? 0,
                temperature = _radioStateService.Temperature ?? 0
            });
        }

        [HttpGet("status/init")]
        public IActionResult GetInitStatus()
        {
            return Ok(new { status = AppStatus.InitializationStatus, message = AppStatus.InitializationMessage });
        }

        [HttpPost("frequency/a")]
        public async Task<IActionResult> SetFrequencyA([FromBody] FrequencyRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            _logger.LogInformation("[API] SetFrequencyA called: freq={Freq}", request.FrequencyHz);
            try
            {
                await EnsureConnectedAsync();
                var freq = request.FrequencyHz;
                if (!RadioCapabilities.IsTunableFrequency(_radioStateService.RadioModel, freq))
                    return BadRequest(new { error = "Frequency out of range" });

                var command = $"FA{freq:D9};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                _radioStateService.FrequencyA = freq;
                _radioStateService.MarkUserFrequencyWrite();  // suppress the FA/FB backstop poll briefly (single-receiver radios)

                _logger.LogInformation("Set Receiver A frequency to {Freq}", freq);
                _logger.LogInformation("[API] SetFrequencyA completed: freq={Freq}", freq);
                return Ok(new { message = $"Frequency {freq} Hz set for Receiver A" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Receiver A frequency");
                return StatusCode(500, new { error = "Failed to set frequency" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("frequency/b")]
        public async Task<IActionResult> SetFrequencyB([FromBody] FrequencyRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            _logger.LogInformation("[API] SetFrequencyB called: freq={Freq}", request.FrequencyHz);
            try
            {
                await EnsureConnectedAsync();
                var freq = request.FrequencyHz;
                if (!RadioCapabilities.IsTunableFrequency(_radioStateService.RadioModel, freq))
                    return BadRequest(new { error = "Frequency out of range" });

                var command = $"FB{freq:D9};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                _radioStateService.FrequencyB = freq;
                _radioStateService.MarkUserFrequencyWrite();  // suppress the FA/FB backstop poll briefly (single-receiver radios)

                _logger.LogInformation("Set Receiver B frequency to {Freq}", freq);
                _logger.LogInformation("[API] SetFrequencyB completed: freq={Freq}", freq);
                return Ok(new { message = $"Frequency {freq} Hz set for Receiver B" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Receiver B frequency");
                return StatusCode(500, new { error = "Failed to set frequency" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("band/a")]
        public async Task<IActionResult> SetBandA([FromBody] BandRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            _logger.LogInformation("[API] SetBandA called: band={Band}", request.Band);
            try
            {
                await EnsureConnectedAsync();

                if (!BandFreqs.TryGetValue(request.Band, out var freq))
                    return BadRequest(new { error = "Invalid band" });

                var settings = await _settingsService.GetSettingsAsync();
                if (freq > RadioCapabilities.FrequencyRangeHz(settings.RadioModel).MaxHz)
                    return BadRequest(new { error = $"{request.Band} is outside the {settings.RadioModel}'s range" });

                // Save current band profile before switching
                var oldBand = _radioStateService.BandA;
                if (!string.IsNullOrEmpty(oldBand) && oldBand != BandPlanService.UnknownBand)
                {
                    settings.BandProfilesA.TryGetValue(oldBand, out var kept);
                    settings.BandProfilesA[oldBand] = new BandProfile
                    {
                        FrequencyHz = BandMemory.FrequencyToKeep(oldBand, _radioStateService.FrequencyA, kept, _radioStateService.GetBandFromFrequency),
                        IfWidthCode = _radioStateService.IfWidthA,
                        IfShiftHz   = _radioStateService.IfShiftA,
                        Mode        = _radioStateService.ModeA ?? "",
                        Antenna     = _radioStateService.AntennaA ?? ""
                    };
                    await _settingsService.SaveSettingsAsync(settings);
                }

                // Back to where this band was left, or its starting frequency the first time.
                settings.BandProfilesA.TryGetValue(request.Band, out var profile);
                freq = BandMemory.FrequencyFor(request.Band, freq, profile, _radioStateService.GetBandFromFrequency);

                var command = $"FA{freq:D9};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                var actualFreq = await _catClient.QueryFrequencyAAsync("WebUI", CancellationToken.None);
                _radioStateService.SetBand("A", request.Band);
                _radioStateService.FrequencyA = actualFreq;

                // Restore saved profile for the new band if one exists
                if (profile != null)
                {
                    // Mode first: a width code means a different width in each mode,
                    // and the radio keeps one per mode.
                    if (!string.IsNullOrEmpty(profile.Mode))
                    {
                        await TrySetAsync(CatCommands.FormatMode(profile.Mode, false), "WebUI", CancellationToken.None);
                        _radioStateService.ModeA = profile.Mode;
                    }
                    if (!string.IsNullOrEmpty(profile.IfWidthCode))
                    {
                        await TrySetAsync(CatCommands.FormatIfWidth(settings.RadioModel, "0", int.Parse(profile.IfWidthCode), _radioStateService.ModeA), "WebUI", CancellationToken.None);
                        _radioStateService.IfWidthA = profile.IfWidthCode;
                    }
                    await TrySetAsync(CatCommands.FormatIfShift(settings.RadioModel, "0", profile.IfShiftHz), "WebUI", CancellationToken.None);
                    _radioStateService.IfShiftA = profile.IfShiftHz;
                    if (!string.IsNullOrEmpty(profile.Antenna))
                    {
                        await TrySetAsync($"AN0{profile.Antenna};", "WebUI", CancellationToken.None);
                        _radioStateService.AntennaA = profile.Antenna;
                    }
                }

                _logger.LogInformation("[API] SetBandA completed: band={Band}, freq={Freq}", request.Band, actualFreq);
                return Ok(new { message = $"Band {request.Band} selected", frequency = actualFreq });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Receiver A band");
                return StatusCode(500, new { error = "Failed to set band" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("band/b")]
        public async Task<IActionResult> SetBandB([FromBody] BandRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            _logger.LogInformation("[API] SetBandB called: band={Band}", request.Band);
            try
            {
                await EnsureConnectedAsync();

                if (!BandFreqs.TryGetValue(request.Band, out var freq))
                    return BadRequest(new { error = "Invalid band" });

                var settings = await _settingsService.GetSettingsAsync();
                if (freq > RadioCapabilities.FrequencyRangeHz(settings.RadioModel).MaxHz)
                    return BadRequest(new { error = $"{request.Band} is outside the {settings.RadioModel}'s range" });

                // Save current band profile before switching
                var oldBand = _radioStateService.BandB;
                if (!string.IsNullOrEmpty(oldBand) && oldBand != BandPlanService.UnknownBand)
                {
                    settings.BandProfilesB.TryGetValue(oldBand, out var kept);
                    settings.BandProfilesB[oldBand] = new BandProfile
                    {
                        FrequencyHz = BandMemory.FrequencyToKeep(oldBand, _radioStateService.FrequencyB, kept, _radioStateService.GetBandFromFrequency),
                        IfWidthCode = _radioStateService.IfWidthB,
                        IfShiftHz   = _radioStateService.IfShiftB,
                        Mode        = _radioStateService.ModeB ?? "",
                        Antenna     = _radioStateService.AntennaB ?? ""
                    };
                    await _settingsService.SaveSettingsAsync(settings);
                }

                // Back to where this band was left, or its starting frequency the first time.
                settings.BandProfilesB.TryGetValue(request.Band, out var profile);
                freq = BandMemory.FrequencyFor(request.Band, freq, profile, _radioStateService.GetBandFromFrequency);

                var command = $"FB{freq:D9};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                var actualFreq = await _catClient.QueryFrequencyBAsync("WebUI", CancellationToken.None);
                _radioStateService.SetBand("B", request.Band);
                _radioStateService.FrequencyB = actualFreq;

                // Restore saved profile for the new band if one exists
                if (profile != null)
                {
                    // Mode first: a width code means a different width in each mode,
                    // and the radio keeps one per mode.
                    if (!string.IsNullOrEmpty(profile.Mode))
                    {
                        await TrySetAsync(CatCommands.FormatMode(profile.Mode, true), "WebUI", CancellationToken.None);
                        _radioStateService.ModeB = profile.Mode;
                    }
                    if (!string.IsNullOrEmpty(profile.IfWidthCode))
                    {
                        await TrySetAsync(CatCommands.FormatIfWidth(settings.RadioModel, "1", int.Parse(profile.IfWidthCode), _radioStateService.ModeB), "WebUI", CancellationToken.None);
                        _radioStateService.IfWidthB = profile.IfWidthCode;
                    }
                    await TrySetAsync(CatCommands.FormatIfShift(settings.RadioModel, "1", profile.IfShiftHz), "WebUI", CancellationToken.None);
                    _radioStateService.IfShiftB = profile.IfShiftHz;
                    if (!string.IsNullOrEmpty(profile.Antenna))
                    {
                        await TrySetAsync($"AN1{profile.Antenna};", "WebUI", CancellationToken.None);
                        _radioStateService.AntennaB = profile.Antenna;
                    }
                }

                _logger.LogInformation("[API] SetBandB completed: band={Band}, freq={Freq}", request.Band, actualFreq);
                return Ok(new { message = $"Band {request.Band} selected", frequency = actualFreq });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Receiver B band");
                return StatusCode(500, new { error = "Failed to set band" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("antenna/a")]
        public async Task<IActionResult> SetAntennaA([FromBody] AntennaRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
            {
                return StatusCode(503, new { error = "Radio busy" });
            }

            try
            {
                await EnsureConnectedAsync();
                var command = $"AN0{request.Antenna};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                _radioStateService.AntennaA = request.Antenna;

                // Persist immediately into the current band's profile.
                // Without this, the antenna selection only lands in
                // settings.BandProfilesA when the user switches AWAY from
                // the band — so a shutdown mid-band would lose the choice.
                var bandA = _radioStateService.BandA;
                if (!string.IsNullOrEmpty(bandA) && bandA != BandPlanService.UnknownBand)
                {
                    var settings = await _settingsService.GetSettingsAsync();
                    if (!settings.BandProfilesA.TryGetValue(bandA, out var prof))
                        prof = new BandProfile();
                    prof.Antenna = request.Antenna;
                    settings.BandProfilesA[bandA] = prof;
                    await _settingsService.SaveSettingsAsync(settings);
                }

                _logger.LogInformation("Set Main antenna to {Antenna}", request.Antenna);
                return Ok(new { message = $"Antenna {request.Antenna} selected" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Main antenna");
                return StatusCode(500, new { error = "Failed to set antenna" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("antenna/b")]
        public async Task<IActionResult> SetAntennaB([FromBody] AntennaRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
            {
                return StatusCode(503, new { error = "Radio busy" });
            }

            try
            {
                await EnsureConnectedAsync();
                var command = $"AN1{request.Antenna};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                _radioStateService.AntennaB = request.Antenna;

                // Persist immediately into the current band's profile.
                // See SetAntennaA for the rationale.
                var bandB = _radioStateService.BandB;
                if (!string.IsNullOrEmpty(bandB) && bandB != BandPlanService.UnknownBand)
                {
                    var settings = await _settingsService.GetSettingsAsync();
                    if (!settings.BandProfilesB.TryGetValue(bandB, out var prof))
                        prof = new BandProfile();
                    prof.Antenna = request.Antenna;
                    settings.BandProfilesB[bandB] = prof;
                    await _settingsService.SaveSettingsAsync(settings);
                }

                _logger.LogInformation("Set Sub antenna to {Antenna}", request.Antenna);
                return Ok(new { message = $"Antenna {request.Antenna} selected" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Sub antenna");
                return StatusCode(500, new { error = "Failed to set antenna" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        // FTdx101MP/D roofing filter display names (response code -> display name)
        private static readonly Dictionary<string, string> RoofingFilterNames = new()
        {
            { "6", "12 kHz" },
            { "7", "3 kHz" },
            { "8", "1.2 kHz" },
            { "9", "600 Hz" },
            { "A", "300 Hz" }
        };

        // FTdx101MP/D roofing filter set codes (response code -> set code used in RF command)
        private static readonly Dictionary<string, string> RoofingFilterSetCodes = new()
        {
            { "6", "1" },  // 12 kHz
            { "7", "2" },  // 3 kHz
            { "8", "3" },  // 1.2 kHz (option)
            { "9", "4" },  // 600 Hz
            { "A", "5" }   // 300 Hz (option)
        };

        // FTdx10 roofing filter display names (RF read code P3 -> display name)
        private static readonly Dictionary<string, string> FtdxTenRoofingFilterNames = new()
        {
            { "6", "12 kHz" },
            { "7", "3 kHz" },
            { "9", "500 Hz" },
            { "A", "300 Hz" }
        };

        // FTdx10 roofing filter set codes (read code P3 -> set code P2 used in RF command)
        private static readonly Dictionary<string, string> FtdxTenRoofingFilterSetCodes = new()
        {
            { "6", "1" },  // 12 kHz
            { "7", "2" },  // 3 kHz
            { "9", "4" },  // 500 Hz
            { "A", "5" }   // 300 Hz (optional)
        };

        [HttpPost("roofingfilter/a")]
        public async Task<IActionResult> SetRoofingFilterA([FromBody] RoofingFilterRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();

                var settings = await _settingsService.GetSettingsAsync();
                bool isFtdx10  = settings.RadioModel == "FTdx10";
                bool isFtdx3000 = RadioCapabilities.IsFtdx3000Family(settings.RadioModel);

                if (!RadioCapabilities.HasRoofingFilterCat(settings.RadioModel))
                    return Ok(new { message = "Roofing filter is selected automatically by the radio" });

                if (isFtdx10)
                    return await SetFtdx10RoofingFilterAsync(request);

                if (isFtdx3000)
                    return await SetFtdx3000RoofingFilterAsync(request);

                // FTdx101MP/D: RF command with set code conversion
                if (!RoofingFilterSetCodes.TryGetValue(request.Filter, out var setCode))
                    return BadRequest(new { error = $"Invalid filter code: {request.Filter}" });

                var rfCommand = $"RF0{setCode};";
                _logger.LogInformation("Sending roofing filter command: {Command}", rfCommand);
                await _catClient.SendSetAsync(rfCommand, "WebUI", CancellationToken.None);

                await Task.Delay(100);
                var rfReadResponse = await _catClient.SendCommandAsync("RF0;", "WebUI", CancellationToken.None);
                _logger.LogInformation("Read back roofing filter response: {Response}", rfReadResponse);

                if (!string.IsNullOrEmpty(rfReadResponse) && rfReadResponse.Length >= 4)
                {
                    var actualFilter = rfReadResponse[3].ToString();
                    _radioStateService.RoofingFilterA = actualFilter;

                    if (actualFilter != request.Filter)
                    {
                        var requestedName = RoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
                        var actualName = RoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                        _logger.LogWarning("Roofing filter {Requested} not available, radio returned {Actual}", requestedName, actualName);
                        return Ok(new { message = $"Filter {requestedName} not installed. Using {actualName}.", warning = true, filter = actualFilter, filterName = actualName });
                    }

                    var filterName = RoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                    _logger.LogInformation("Set Main roofing filter to {Filter}", filterName);
                    return Ok(new { message = $"Roofing filter {filterName} selected", filter = actualFilter, filterName });
                }

                _radioStateService.RoofingFilterA = request.Filter;
                var fallbackName = RoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
                return Ok(new { message = $"Roofing filter {fallbackName} selected", filter = request.Filter, filterName = fallbackName });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Main roofing filter");
                return StatusCode(500, new { error = "Failed to set roofing filter" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("roofingfilter/b")]
        public async Task<IActionResult> SetRoofingFilterB([FromBody] RoofingFilterRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();

                var settings = await _settingsService.GetSettingsAsync();
                bool isFtdx10  = settings.RadioModel == "FTdx10";
                bool isFtdx3000 = RadioCapabilities.IsFtdx3000Family(settings.RadioModel);

                if (!RadioCapabilities.HasRoofingFilterCat(settings.RadioModel))
                    return Ok(new { message = "Roofing filter is selected automatically by the radio" });

                if (isFtdx10)
                    return await SetFtdx10RoofingFilterAsync(request);

                if (isFtdx3000)
                    return await SetFtdx3000RoofingFilterAsync(request);

                // FTdx101MP/D: RF command with set code conversion
                if (!RoofingFilterSetCodes.TryGetValue(request.Filter, out var setCode))
                    return BadRequest(new { error = $"Invalid filter code: {request.Filter}" });

                var rfCommand = $"RF1{setCode};";
                _logger.LogInformation("Sending roofing filter command: {Command}", rfCommand);
                await _catClient.SendSetAsync(rfCommand, "WebUI", CancellationToken.None);

                await Task.Delay(100);
                var rfReadResponse = await _catClient.SendCommandAsync("RF1;", "WebUI", CancellationToken.None);
                _logger.LogInformation("Read back roofing filter response: {Response}", rfReadResponse);

                if (!string.IsNullOrEmpty(rfReadResponse) && rfReadResponse.Length >= 4)
                {
                    var actualFilter = rfReadResponse[3].ToString();
                    _radioStateService.RoofingFilterB = actualFilter;

                    if (actualFilter != request.Filter)
                    {
                        var requestedName = RoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
                        var actualName = RoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                        _logger.LogWarning("Roofing filter {Requested} not available, radio returned {Actual}", requestedName, actualName);
                        return Ok(new { message = $"Filter {requestedName} not installed. Using {actualName}.", warning = true, filter = actualFilter, filterName = actualName });
                    }

                    var filterName = RoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                    _logger.LogInformation("Set Sub roofing filter to {Filter}", filterName);
                    return Ok(new { message = $"Roofing filter {filterName} selected", filter = actualFilter, filterName });
                }

                _radioStateService.RoofingFilterB = request.Filter;
                var fallbackName = RoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
                return Ok(new { message = $"Roofing filter {fallbackName} selected", filter = request.Filter, filterName = fallbackName });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Sub roofing filter");
                return StatusCode(500, new { error = "Failed to set roofing filter" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        /// <summary>
        /// FTdx10 single-receiver roofing filter: RF0 P2 set / RF0 P3 read.
        /// Per-VFO state is tracked in the active VFO slot (inactive panel is
        /// not editable on single-receiver radios).
        /// </summary>
        private async Task<IActionResult> SetFtdx10RoofingFilterAsync(RoofingFilterRequest request)
        {
            if (!FtdxTenRoofingFilterSetCodes.TryGetValue(request.Filter, out var setCode))
                return BadRequest(new { error = $"Invalid filter code: {request.Filter}" });

            var rfCommand = $"RF0{setCode};";
            _logger.LogInformation("Sending roofing filter command (FTdx10): {Command}", rfCommand);
            await _catClient.SendSetAsync(rfCommand, "WebUI", CancellationToken.None);

            await Task.Delay(100);
            var rfReadResponse = await _catClient.SendCommandAsync("RF0;", "WebUI", CancellationToken.None);
            _logger.LogInformation("Read back roofing filter response (FTdx10): {Response}", rfReadResponse);

            if (!string.IsNullOrEmpty(rfReadResponse) && rfReadResponse.Length >= 4)
            {
                var actualFilter = rfReadResponse[3].ToString();
                if (_radioStateService.ActiveVfo == 1) _radioStateService.RoofingFilterB = actualFilter;
                else                                   _radioStateService.RoofingFilterA = actualFilter;

                if (actualFilter != request.Filter)
                {
                    var requestedName = FtdxTenRoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
                    var actualName = FtdxTenRoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                    _logger.LogWarning("Roofing filter {Requested} not available, radio returned {Actual}", requestedName, actualName);
                    return Ok(new { message = $"Filter {requestedName} not installed. Using {actualName}.", warning = true, filter = actualFilter, filterName = actualName });
                }

                var filterName = FtdxTenRoofingFilterNames.GetValueOrDefault(actualFilter, actualFilter);
                _logger.LogInformation("Set roofing filter (FTdx10) to {Filter}", filterName);
                return Ok(new { message = $"Roofing filter {filterName} selected", filter = actualFilter, filterName });
            }

            if (_radioStateService.ActiveVfo == 1) _radioStateService.RoofingFilterB = request.Filter;
            else                                   _radioStateService.RoofingFilterA = request.Filter;
            var fallbackName = FtdxTenRoofingFilterNames.GetValueOrDefault(request.Filter, request.Filter);
            return Ok(new { message = $"Roofing filter {fallbackName} selected", filter = request.Filter, filterName = fallbackName });
        }

        /// <summary>
        /// FTDX3000 single-receiver roofing filter: RF0 P2 set / RF0 P3 read.
        /// The read-back code (P3) uses a different value space than the set code
        /// (P2) — 600 Hz reads back as 7, 300 Hz as 8, and AUTO reports the
        /// filter in circuit (4/5/6/9/A) — so the read code is normalised back
        /// to the dropdown's set-code space. Per-VFO state is tracked in the
        /// active VFO slot. See <see cref="Ftdx3000Roofing"/>.
        /// </summary>
        private async Task<IActionResult> SetFtdx3000RoofingFilterAsync(RoofingFilterRequest request)
        {
            // P1 is always 0 (single receiver); the set code is the filter number directly.
            await _catClient.SendSetAsync($"RF0{request.Filter};", "WebUI", CancellationToken.None);
            await Task.Delay(100);
            var readback = await _catClient.SendCommandAsync("RF0;", "WebUI", CancellationToken.None);

            var readCode = readback?.Length >= 4 ? readback[3].ToString() : request.Filter;
            var stateCode = Ftdx3000Roofing.NormalizeReadCode(readCode);
            var displayName = Ftdx3000Roofing.ReadCodeNames.GetValueOrDefault(readCode,
                              Ftdx3000Roofing.SetCodeNames.GetValueOrDefault(stateCode, stateCode));

            if (_radioStateService.ActiveVfo == 1) _radioStateService.RoofingFilterB = stateCode;
            else                                   _radioStateService.RoofingFilterA = stateCode;
            _logger.LogInformation("Set roofing filter (FTDX3000) to {Filter} (read code {ReadCode})", displayName, readCode);
            return Ok(new { message = $"Roofing filter set to {displayName}", filter = stateCode, filterName = displayName });
        }

        [HttpPost("mode/{receiver}")]
        public async Task<IActionResult> SetMode(string receiver, [FromBody] ModeRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                var recv = receiver.ToUpperInvariant();
                if (recv != "A" && recv != "B")
                    return BadRequest(new { error = "Invalid receiver specified" });

                // The body carries the MD P2 code ("8"), not a mode name. A
                // name used to be sent as it stood, the radio ignored the
                // invalid command, and the state and the reply said it worked.
                if (CatCommands.ModeCodeFor(request.Mode, _radioStateService.RadioModel) is not char modeCode)
                    return BadRequest(new { error = "Mode must be a single CAT mode code (MD P2), e.g. \"2\" for USB" });
                string displayMode = CatCommands.ModeFromCode(modeCode, _radioStateService.RadioModel)!;

                // MD is per-VFO even on single-receiver radios (FTdx10 CAT
                // manual: P1 0=MAIN/VFO-A, 1=SUB/VFO-B). VfoP1Outgoing would
                // send MD0 for both panels and change the active VFO's mode
                // when the operator edited the inactive one.
                bool requestedB = recv == "B";
                string mdP1 = RadioCapabilities.ModeP1(recv);

                // The FTDX3000, FTDX1200 and FT-991A have no MD1: MD0 sets the
                // VFO the radio is receiving on, and nothing reaches the other
                // one. Say so rather than send a command the radio refuses
                // (D#673: HTTP 502 from "Switch VFO B to CW").
                if (RadioCapabilities.ModeIsReceivingVfoOnly(_radioStateService.RadioModel))
                {
                    if ((_radioStateService.ActiveVfo == 1) != requestedB)
                        return StatusCode(409, new
                        {
                            error = $"The {_radioStateService.RadioModel} can only change the mode of the VFO it is receiving on. Change VFO {recv}'s mode on the radio.",
                            code = "otherVfoMode"
                        });
                    mdP1 = "0";
                }
                // The FTdx101MP answers "?;" to the first CW command after a
                // frequency change, and changes mode all the same (bench,
                // 2026-12-17). So a refusal counts only if the mode read back
                // below is not the one asked for.
                CatRejectedException? refused = null;
                try { await _catClient.SendSetAsync($"MD{mdP1}{modeCode};", "User"); }
                catch (CatRejectedException ex) { refused = ex; }

                // The radio is the source of truth: read the mode back and
                // report what it says, not what was asked for.
                var mdReadback = await _catClient.SendCommandAsync($"MD{mdP1};", "User");
                var outcome = CatCommands.CheckModeReadback(modeCode, mdReadback, _radioStateService.RadioModel, out var actualMode);
                if (actualMode is not null)
                {
                    if (requestedB) _radioStateService.ModeB = actualMode;
                    else            _radioStateService.ModeA = actualMode;
                }
                if (outcome != CatCommands.ModeWriteOutcome.Applied)
                {
                    if (refused is not null) return RadioRefused(refused);
                    _logger.LogWarning("Mode {Requested} for Receiver {Receiver} not applied: the radio reports {Actual}", displayMode, recv, actualMode ?? "no answer");
                    return StatusCode(502, new { error = $"The radio did not switch to {displayMode}", requested = displayMode, actual = actualMode });
                }

                // Re-apply Contour and APF state — a mode change on the live
                // receiver causes the radio to restore its per-mode Contour/APF
                // settings, overriding what we have set. Skip when the mode
                // change was on the inactive VFO of a single-receiver radio:
                // CO is P1=0-Fixed there, so re-applying would write the other
                // panel's contour onto the live VFO.
                bool liveReceiverChanged = !_radioStateService.IsSingleReceiver
                    || (_radioStateService.ActiveVfo == 1) == requestedB;

                if (liveReceiverChanged)
                {
                    var modeSettings = await _settingsService.GetSettingsAsync();
                    bool isFtdx3000 = RadioCapabilities.IsFtdx3000Family(modeSettings.RadioModel);
                    // P1=0 on FTDX3000 (special CO format) and on every single-receiver
                    // model (P1 Fixed=0). Dual-receiver -> P1 by VFO.
                    string p1 = isFtdx3000 ? "0" : VfoP1Outgoing(recv);

                    if (isFtdx3000)
                    {
                        bool cOn = _radioStateService.ContourOnA;
                        bool aOn = _radioStateService.ApfOnA;
                        if (cOn)
                        {
                            await TrySetAsync("CO0001;", "User");
                            int vv = Math.Max(1, Math.Min(40, _radioStateService.ContourFreqA / 100));
                            await TrySetAsync($"CO01{vv:D2};", "User");
                        }
                        else if (aOn)
                        {
                            await TrySetAsync("CO0002;", "User");
                            int vv = Math.Max(0, Math.Min(20, (_radioStateService.ApfFreqA / 25) + 10));
                            await TrySetAsync($"CO02{vv:D2};", "User");
                        }
                        else
                        {
                            await TrySetAsync("CO0000;", "User");
                        }
                    }
                    else
                    {
                        bool contourOn  = requestedB ? _radioStateService.ContourOnB  : _radioStateService.ContourOnA;
                        int  contourHz  = requestedB ? _radioStateService.ContourFreqB : _radioStateService.ContourFreqA;
                        bool apfOn      = requestedB ? _radioStateService.ApfOnB       : _radioStateService.ApfOnA;
                        int  apfHz      = requestedB ? _radioStateService.ApfFreqB     : _radioStateService.ApfFreqA;

                        int  cFreq = Math.Max(100, Math.Min(3200, contourHz));
                        await TrySetAsync($"CO{p1}0000{(contourOn ? 1 : 0)};", "User");
                        await TrySetAsync($"CO{p1}1{cFreq:D4};", "User");

                        if (CatCommands.ModeHasApf(actualMode))
                        {
                            int  aVvvv = Math.Max(0, Math.Min(50, (apfHz / 10) + 25));
                            await TrySetAsync($"CO{p1}2000{(apfOn ? 1 : 0)};", "User");
                            await TrySetAsync($"CO{p1}3{aVvvv:D4};", "User");
                        }
                    }
                }

                // Read IF width and IF shift back after the mode change. SH/IS
                // are not in the poll and the radio does not announce them
                // unsolicited, so the app's copy is only ever as fresh as the
                // last time something asked -- and the filter scope draws from
                // it, and since 2026-09-11 so does the spectrum axis offset, so
                // a stale width puts the trace a few hundred Hz out. A mode
                // change is the moment the operator is most likely to have
                // just been at the front panel, and it is cheap: two reads.
                //
                // The FTdx101MP keeps an SH code for each mode, so a mode change
                // changes the width: with 20 set in USB, DATA-U still read 17
                // and CW-U 11 (measured 2026-12-26; a note here from 2026-09-11
                // said the opposite).
                await _catClient.SendCommandAndDispatchAsync($"SH{mdP1};", "User");
                await _catClient.SendCommandAndDispatchAsync($"IS{mdP1};", "User");

                _logger.LogInformation("Sending CAT command: MD{Vfo}{Mode}; for Receiver {Receiver}", mdP1, modeCode, recv);
                return Ok(new { message = $"Mode {displayMode} selected for Receiver {receiver}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Receiver {Receiver} mode", receiver);
                return StatusCode(500, new { error = "Failed to set mode" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("power/{receiver}")]
        public async Task<IActionResult> SetPower(string receiver, [FromBody] PowerRequest request)
        {
            _logger.LogInformation("[Slider][CAT] SetPower endpoint called: receiver={Receiver}, watts={Watts}", receiver, request.Watts);
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();

                var settings = await _settingsService.GetSettingsAsync();
                // Same rule as effectiveTxVfo() in site.js: on a single-receiver
                // radio split moves TX to the other VFO.
                int txVfoIdx = _radioStateService.IsSingleReceiver
                    ? (_radioStateService.SplitMode > 0 ? 1 - _radioStateService.ActiveVfo : _radioStateService.ActiveVfo)
                    : _radioStateService.TxVfo;
                long txHz = txVfoIdx == 1 ? _radioStateService.FrequencyB : _radioStateService.FrequencyA;
                int maxPower = RadioCapabilities.MaxPowerWattsAt(settings.RadioModel, txHz);

                _logger.LogInformation("[API] Received SetPower request: receiver={Receiver}, Watts={Watts}, Model={Model}", receiver, request.Watts, settings.RadioModel);
                _logger.LogInformation("[API] DEBUG: Received slider value = {Watts}", request.Watts);

                if (request.Watts < 5 || request.Watts > maxPower)
                    return BadRequest(new { error = $"Power out of range (5-{maxPower}W for {settings.RadioModel})" });

                var command = $"PC{request.Watts:D3};";
                _logger.LogInformation("[API] Sending CAT command: {Command}", command);
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);
                // Immediately send PC; to read back power
                var readResponse = await _catClient.SendCommandAsync("PC;", "WebUI", CancellationToken.None);
                int actualPower = ParsePower(readResponse ?? "");
                _logger.LogInformation("[Slider][CAT] Sent PC command: watts={Watts}, readback={Readback}, actualPower={ActualPower}", request.Watts, readResponse, actualPower);

                _logger.LogInformation("[API] Setting Power to {ActualPower}", actualPower);
                _radioStateService.Power = actualPower;

                _logger.LogInformation("[API] Power set to {Power}W on {RadioModel}", actualPower, settings.RadioModel);
                return Ok(new { message = $"Power set to {actualPower}W", maxPower = maxPower });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting power");
                return StatusCode(500, new { error = "Failed to set power" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        // Add this helper method (put it near other helper methods like ParseSMeter)
        private int ParsePower(string response)
        {
            // Response format: PC123; (3 digits for watts)
            if (response.Length >= 5 && response.StartsWith("PC"))
            {
                if (int.TryParse(response.Substring(2, 3), out int watts))
                {
                    return watts;
                }
            }
            return 100; // Default to 100W if can't parse
        }

        [HttpPost("afgain")]
        public async Task<IActionResult> SetAfGain([FromBody] AfGainRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                if (request == null || (request.Band != "0" && request.Band != "1"))
                    return BadRequest(new { error = "Invalid band (must be '0' or '1')" });
                if (!int.TryParse(request.Value, out int val) || val < 0 || val > 255)
                    return BadRequest(new { error = "AF Gain value out of range (0-255)" });

                string command = $"AG{request.Band}{val:D3};";
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);

                // Read back the actual AF Gain value from the radio
                string readCmd = request.Band == "0" ? "AG0;" : "AG1;";
                var response = await _catClient.SendCommandAsync(readCmd, "WebUI", CancellationToken.None);
                int actualValue = val;
                if (!string.IsNullOrEmpty(response) && response.Length >= 6)
                {
                    // Response format: AG0nnn; or AG1nnn;
                    var valueStr = response.Substring(3, 3);
                    if (int.TryParse(valueStr, out int parsed))
                        actualValue = parsed;
                }

                // Persist the actual value
                if (request.Band == "0")
                    _radioStateService.AfGainA = actualValue;
                else if (request.Band == "1")
                    _radioStateService.AfGainB = actualValue;
                _logger.LogInformation("Set AF Gain band {Band} to {Requested} (actual: {Actual})", request.Band, val, actualValue);
                if (actualValue != val)
                    _logger.LogWarning("AF Gain mismatch: requested {Requested}, radio returned {Actual}", val, actualValue);
                return Ok(new { message = $"AF Gain set to {actualValue} for band {request.Band}", actual = actualValue });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting AF Gain");
                return StatusCode(500, new { error = "Failed to set AF Gain" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        public class BandRequest { public string Band { get; set; } = string.Empty; }
        public class AntennaRequest { public string Antenna { get; set; } = string.Empty; }
        public class ModeRequest { public string Mode { get; set; } = string.Empty; }
        public class FrequencyRequest { public long FrequencyHz { get; set; } }
        public class PowerRequest
        {
            public int Watts { get; set; }
        }

        public class MicGainRequest
        {
            public int Value { get; set; }
        }

        public class ProcRequest
        {
            public bool Enabled { get; set; }
        }

        public class ProcLevelRequest
        {
            public int Value { get; set; }
        }

        public class AfGainRequest
        {
            public string Band { get; set; } = string.Empty;
            public string Value { get; set; } = string.Empty;
        }

        public class RadioPowerRequest
        {
            public bool PowerOn { get; set; }
        }

        public class TxRequest
        {
            public bool Transmit { get; set; }
        }

        public class RoofingFilterRequest
        {
            public string Filter { get; set; } = string.Empty;
        }

        public class AgcRequest        { public string Code { get; set; } = string.Empty; }
        public class IpoRequest         { public string Code { get; set; } = string.Empty; }
        public class AutoNotchRequest   { public string Code { get; set; } = string.Empty; }
        public class NrRequest          { public string Code { get; set; } = string.Empty; }
        public class AttenuatorRequest  { public string Code { get; set; } = string.Empty; }
        public class ManualNotchRequest    { public string Enabled { get; set; } = "0"; }
        public class NoiseBlankerRequest       { public string Enabled { get; set; } = "0"; }
        public class ManualNotchFreqRequest    { public int FrequencyHz { get; set; } = 1000; }
        public class IfWidthRequest            { public string Code { get; set; } = "8"; }
        public class IfShiftRequest            { public int ShiftHz { get; set; } = 0; }

        [HttpPost("agc/{receiver}")]
        public async Task<IActionResult> SetAgc(string receiver, [FromBody] AgcRequest request)
        {
            var validCodes = new[] { "0", "1", "2", "3", "4" };
            if (!validCodes.Contains(request.Code))
                return BadRequest(new { error = $"Invalid AGC code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"GT{VfoP1Outgoing(receiver)}{request.Code};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.AgcB = request.Code;
                else                  _radioStateService.AgcA = request.Code;

                return Ok(new { message = $"AGC {receiver} set to {request.Code}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting AGC");
                return StatusCode(500, new { error = "Failed to set AGC" });
            }
            finally
            {
                _requestSemaphore.Release();
            }
        }

        [HttpPost("ipo/{receiver}")]
        public async Task<IActionResult> SetIpo(string receiver, [FromBody] IpoRequest request)
        {
            var validCodes = new[] { "0", "1", "2" };
            if (!validCodes.Contains(request.Code))
                return BadRequest(new { error = $"Invalid IPO/AMP code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"PA{VfoP1Outgoing(receiver)}{request.Code};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.IpoB = request.Code;
                else                  _radioStateService.IpoA = request.Code;

                return Ok(new { message = $"IPO/AMP {receiver} set to {request.Code}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting IPO/AMP");
                return StatusCode(500, new { error = "Failed to set IPO/AMP" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("autonotch/{receiver}")]
        public async Task<IActionResult> SetAutoNotch(string receiver, [FromBody] AutoNotchRequest request)
        {
            var validCodes = new[] { "0", "1" };
            if (!validCodes.Contains(request.Code))
                return BadRequest(new { error = $"Invalid Auto Notch code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"BC{VfoP1Outgoing(receiver)}{request.Code};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.AutoNotchB = request.Code;
                else                  _radioStateService.AutoNotchA = request.Code;

                return Ok(new { message = $"Auto Notch {receiver} set to {request.Code}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Auto Notch");
                return StatusCode(500, new { error = "Failed to set Auto Notch" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("nr/{receiver}")]
        public async Task<IActionResult> SetNr(string receiver, [FromBody] NrRequest request)
        {
            var validCodes = new[] { "0", "1" }; // NR P2 is OFF/ON on every supported radio (#144)
            if (!validCodes.Contains(request.Code))
                return BadRequest(new { error = $"Invalid NR code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"NR{VfoP1Outgoing(receiver)}{request.Code};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.NrB = request.Code;
                else                  _radioStateService.NrA = request.Code;

                return Ok(new { message = $"NR {receiver} set to {request.Code}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Noise Reduction");
                return StatusCode(500, new { error = "Failed to set Noise Reduction" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("attenuator/{receiver}")]
        public async Task<IActionResult> SetAttenuator(string receiver, [FromBody] AttenuatorRequest request)
        {
            var validCodes = new[] { "00", "06", "12", "18" };
            if (!validCodes.Contains(request.Code))
                return BadRequest(new { error = $"Invalid attenuator code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                // The FTX-1's attenuator is only on or off.
                if (RadioCapabilities.IsFtx1((await _settingsService.GetSettingsAsync()).RadioModel) && request.Code != "00")
                    request.Code = "06";
                var catCode = request.Code switch { "00" => "0", "06" => "1", "12" => "2", "18" => "3", _ => "0" };
                await _catClient.SendSetAsync($"RA{VfoP1Outgoing(receiver)}{catCode};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.AttB = request.Code;
                else                  _radioStateService.AttA = request.Code;

                return Ok(new { message = $"Attenuator {receiver} set to {request.Code}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Attenuator");
                return StatusCode(500, new { error = "Failed to set Attenuator" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("manualnotch/{receiver}")]
        public async Task<IActionResult> SetManualNotch(string receiver, [FromBody] ManualNotchRequest request)
        {
            var validValues = new[] { "0", "1" };
            if (!validValues.Contains(request.Enabled))
                return BadRequest(new { error = $"Invalid Manual Notch value: {request.Enabled}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                var val = request.Enabled == "1" ? "001" : "000";
                await _catClient.SendSetAsync($"BP{VfoP1Outgoing(receiver)}0{val};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.ManualNotchB = request.Enabled;
                else                  _radioStateService.ManualNotchA = request.Enabled;

                return Ok(new { message = $"Manual Notch {receiver} set to {request.Enabled}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Manual Notch");
                return StatusCode(500, new { error = "Failed to set Manual Notch" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("manualnotchfreq/{receiver}")]
        public async Task<IActionResult> SetManualNotchFreq(string receiver, [FromBody] ManualNotchFreqRequest request)
        {
            if (request.FrequencyHz < 10 || request.FrequencyHz > 3200)
                return BadRequest(new { error = $"Notch frequency must be 10–3200 Hz" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                var catValue = request.FrequencyHz / 10;
                await _catClient.SendSetAsync($"BP{VfoP1Outgoing(receiver)}1{catValue:D3};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.ManualNotchFreqB = request.FrequencyHz;
                else                  _radioStateService.ManualNotchFreqA = request.FrequencyHz;

                return Ok(new { message = $"Manual Notch freq {receiver} set to {request.FrequencyHz} Hz" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Manual Notch frequency");
                return StatusCode(500, new { error = "Failed to set Manual Notch frequency" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("noiseblanker/{receiver}")]
        public async Task<IActionResult> SetNoiseBlanker(string receiver, [FromBody] NoiseBlankerRequest request)
        {
            if (request.Enabled != "0" && request.Enabled != "1")
                return BadRequest(new { error = $"Invalid Noise Blanker value: {request.Enabled}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });

            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"NB{VfoP1Outgoing(receiver)}{request.Enabled};", "WebUI", CancellationToken.None);

                if (VfoIsB(receiver)) _radioStateService.NbB = request.Enabled;
                else                  _radioStateService.NbA = request.Enabled;

                return Ok(new { message = $"Noise Blanker {receiver} set to {request.Enabled}" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Noise Blanker");
                return StatusCode(500, new { error = "Failed to set Noise Blanker" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // GET — query the radio for its current IF Width code and refresh
        // RadioStateService. Used for live calibration discovery: the user
        // changes WIDTH on the radio's front panel, then hits this URL to
        // see what SH code came back. Returns 99 max to allow probing codes
        // beyond the official documented range (post-firmware extensions).
        [HttpGet("ifwidth/{receiver}")]
        public async Task<IActionResult> QueryIfWidth(string receiver)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var p1 = VfoP1Outgoing(receiver);
                // Dispatch the reply so RadioStateService.IfWidthA/B is updated
                // before we read it back. Plain SendCommandAsync hands the reply
                // to the awaiter and to nobody else, so the old "the dispatcher
                // will have updated it by now" here was never true.
                await _catClient.SendCommandAndDispatchAsync($"SH{p1};", "WebUI", CancellationToken.None);
                var current = VfoIsB(receiver) ? _radioStateService.IfWidthB : _radioStateService.IfWidthA;
                return Ok(new { vfo = receiver.ToUpper(), code = current });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying IF Width");
                return StatusCode(500, new { error = "Failed to query IF Width" });
            }
            finally { _requestSemaphore.Release(); }
        }

        private void SetIfWidthState(string receiver, string code)
        {
            if (VfoIsB(receiver)) _radioStateService.IfWidthB = code;
            else                  _radioStateService.IfWidthA = code;
        }

        // Dispatched, so the answer updates RadioStateService. No answer leaves
        // the state as it is.
        private Task ReadIfWidthAsync(string receiver) =>
            _catClient.SendCommandAndDispatchAsync($"SH{VfoP1Outgoing(receiver)};", "WebUI", CancellationToken.None);

        [HttpPost("ifwidth/{receiver}")]
        public async Task<IActionResult> SetIfWidth(string receiver, [FromBody] IfWidthRequest request,
                                                    [FromServices] Yaesu_Web_Control.Services.Rtty.RttyTunerModeService tunerMode)
        {
            // 0-99 allows probing post-firmware codes beyond the official 0-25 range.
            if (!int.TryParse(request.Code, out int codeNum) || codeNum < 0 || codeNum > 99)
                return BadRequest(new { error = $"Invalid IF Width code: {request.Code}" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                string? mode = VfoIsB(receiver) ? _radioStateService.ModeB : _radioStateService.ModeA;
                var was = VfoIsB(receiver) ? _radioStateService.IfWidthB : _radioStateService.IfWidthA;
                try
                {
                    await _catClient.SendSetAsync(CatCommands.FormatIfWidth(_radioStateService.RadioModel, VfoP1Outgoing(receiver), codeNum, mode), "WebUI", CancellationToken.None);
                }
                catch (CatRejectedException)
                {
                    // Every page still shows the width that was picked. Taking it
                    // and then putting the radio's own back sends them all the
                    // real one; unchanged state sends nothing.
                    SetIfWidthState(receiver, codeNum.ToString());
                    SetIfWidthState(receiver, was);
                    await ReadIfWidthAsync(receiver);
                    throw;
                }
                SetIfWidthState(receiver, request.Code);
                // With a Narrow/Wide switch the radio can stop short of the width
                // asked for without refusing it (#644), so show what it took.
                if (YaesuIfWidth.HasNarrowSwitch(_radioStateService.RadioModel))
                    await ReadIfWidthAsync(receiver);
                // A width chosen while the RTTY tuner is open is kept for it.
                if (!VfoIsB(receiver)) await tunerMode.WidthSetByHandAsync(request.Code);
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting IF Width");
                return StatusCode(500, new { error = "Failed to set IF Width" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("ifshift/{receiver}")]
        public async Task<IActionResult> SetIfShift(string receiver, [FromBody] IfShiftRequest request)
        {
            if (request.ShiftHz < -1000 || request.ShiftHz > 1000)
                return BadRequest(new { error = "IF Shift must be -1000 to +1000 Hz" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync(CatCommands.FormatIfShift(_radioStateService.RadioModel, VfoP1Outgoing(receiver), request.ShiftHz), "WebUI", CancellationToken.None);
                if (VfoIsB(receiver)) _radioStateService.IfShiftB = request.ShiftHz;
                else                  _radioStateService.IfShiftA = request.ShiftHz;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting IF Shift");
                return StatusCode(500, new { error = "Failed to set IF Shift" });
            }
            finally { _requestSemaphore.Release(); }
        }

        public class ContourRequest
        {
            public bool On { get; set; }
            public int FreqHz { get; set; } = 800;
        }

        public class ApfRequest
        {
            public bool On { get; set; }
            public int FreqHz { get; set; } = 0;
        }

        public class ClarifierRequest
        {
            public string Vfo { get; set; } = "A";
            public bool RxOn { get; set; }
            public bool TxOn { get; set; }
            public int OffsetHz { get; set; }
        }

        public class ClarifierNudgeRequest
        {
            public string Vfo { get; set; } = "A";
            public int DeltaHz { get; set; }
        }

        [HttpPost("contour/{receiver}")]
        public async Task<IActionResult> SetContour(string receiver, [FromBody] ContourRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                bool isFtdx3000 = RadioCapabilities.IsFtdx3000Family(settings.RadioModel);
                // VfoP1Outgoing forces "0" on every single-receiver model
                // (including FTDX3000 which is also single-receiver per
                // RadioCapabilities), so the FTDX3000 special-case can use
                // it too -- the original code's special-case existed because
                // the CO command itself has a different shape on FTDX3000,
                // not because of P1 routing differences.
                string p1 = isFtdx3000 ? "0" : VfoP1Outgoing(receiver);

                if (isFtdx3000)
                {
                    // Mode: 00=off, 01=contour on, 02=APF on
                    string mode = request.On ? "01" : "00";
                    await _catClient.SendSetAsync($"CO00{mode};", "WebUI", CancellationToken.None);
                    int vv = Math.Max(1, Math.Min(40, request.FreqHz / 100));
                    await _catClient.SendSetAsync($"CO01{vv:D2};", "WebUI", CancellationToken.None);
                }
                else
                {
                    int freq = Math.Max(100, Math.Min(3200, request.FreqHz));
                    await _catClient.SendSetAsync($"CO{p1}0000{(request.On ? 1 : 0)};", "WebUI", CancellationToken.None);
                    await _catClient.SendSetAsync($"CO{p1}1{freq:D4};", "WebUI", CancellationToken.None);
                }

                if (VfoIsB(receiver)) { _radioStateService.ContourOnB = request.On; _radioStateService.ContourFreqB = request.FreqHz; }
                else                  { _radioStateService.ContourOnA = request.On; _radioStateService.ContourFreqA = request.FreqHz; }

                if (isFtdx3000 && request.On)
                {
                    _radioStateService.ApfOnA = false;
                    _radioStateService.ApfOnB = false;
                }

                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting Contour");
                return StatusCode(500, new { error = "Failed to set Contour" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("apf/{receiver}")]
        public async Task<IActionResult> SetApf(string receiver, [FromBody] ApfRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                bool isFtdx3000 = RadioCapabilities.IsFtdx3000Family(settings.RadioModel);
                string p1 = isFtdx3000 ? "0" : VfoP1Outgoing(receiver);

                if (isFtdx3000)
                {
                    string mode = request.On ? "02" : "00";
                    await _catClient.SendSetAsync($"CO00{mode};", "WebUI", CancellationToken.None);
                    int vv = Math.Max(0, Math.Min(20, (request.FreqHz / 25) + 10));
                    await _catClient.SendSetAsync($"CO02{vv:D2};", "WebUI", CancellationToken.None);
                }
                else
                {
                    int vvvv = Math.Max(0, Math.Min(50, (request.FreqHz / 10) + 25));
                    await _catClient.SendSetAsync($"CO{p1}2000{(request.On ? 1 : 0)};", "WebUI", CancellationToken.None);
                    await _catClient.SendSetAsync($"CO{p1}3{vvvv:D4};", "WebUI", CancellationToken.None);
                }

                if (VfoIsB(receiver)) { _radioStateService.ApfOnB = request.On; _radioStateService.ApfFreqB = request.FreqHz; }
                else                  { _radioStateService.ApfOnA = request.On; _radioStateService.ApfFreqA = request.FreqHz; }

                if (isFtdx3000 && request.On)
                {
                    _radioStateService.ContourOnA = false;
                    _radioStateService.ContourOnB = false;
                }

                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting APF");
                return StatusCode(500, new { error = "Failed to set APF" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("clarifier")]
        public async Task<IActionResult> SetClarifier([FromBody] ClarifierRequest request)
        {
            if (request.OffsetHz < -9990 || request.OffsetHz > 9990)
                return BadRequest(new { error = "Clarifier offset must be -9990 to +9990 Hz" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                bool useCf = settings.RadioModel is "FTdx10" or "FT-710" or "FTX-1";
                string p1 = request.Vfo == "B" ? "1" : "0";

                if (useCf)
                {
                    int rxBit = request.RxOn ? 1 : 0;
                    int txBit = request.TxOn ? 1 : 0;
                    await _catClient.SendSetAsync($"CF{p1}00{rxBit}{txBit}000;", "WebUI", CancellationToken.None);
                    string sign = request.OffsetHz >= 0 ? "+" : "-";
                    await _catClient.SendSetAsync($"CF{p1}01{sign}{Math.Abs(request.OffsetHz):D4};", "WebUI", CancellationToken.None);
                }
                else
                {
                    await _catClient.SendSetAsync($"RT{(request.RxOn ? 1 : 0)};", "WebUI", CancellationToken.None);
                    await _catClient.SendSetAsync($"XT{(request.TxOn ? 1 : 0)};", "WebUI", CancellationToken.None);
                    await _catClient.SendSetAsync("RC;", "WebUI", CancellationToken.None);
                    if (request.OffsetHz > 0)
                        await _catClient.SendSetAsync($"RU{request.OffsetHz:D4};", "WebUI", CancellationToken.None);
                    else if (request.OffsetHz < 0)
                        await _catClient.SendSetAsync($"RD{Math.Abs(request.OffsetHz):D4};", "WebUI", CancellationToken.None);
                }

                if (request.Vfo == "B") _radioStateService.ClarifierOffsetB = request.OffsetHz;
                else                     _radioStateService.ClarifierOffsetA = request.OffsetHz;
                _radioStateService.RxClarOn = request.RxOn;
                _radioStateService.TxClarOn = request.TxOn;
                return Ok(new { message = "Clarifier updated" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting clarifier");
                return StatusCode(500, new { error = "Failed to set clarifier" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("clarifier/nudge")]
        public async Task<IActionResult> NudgeClarifier([FromBody] ClarifierNudgeRequest request)
        {
            int absHz = Math.Abs(request.DeltaHz);
            if (absHz == 0 || absHz > 9990)
                return BadRequest(new { error = "DeltaHz must be 1–9990 Hz" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var settings = await _settingsService.GetSettingsAsync();
                bool useCf = settings.RadioModel is "FTdx10" or "FT-710" or "FTX-1";
                string p1 = request.Vfo == "B" ? "1" : "0";

                int currentOffset = request.Vfo == "B" ? _radioStateService.ClarifierOffsetB : _radioStateService.ClarifierOffsetA;
                int newOffset = Math.Max(-9990, Math.Min(9990, currentOffset + request.DeltaHz));

                if (useCf)
                {
                    string sign = newOffset >= 0 ? "+" : "-";
                    await _catClient.SendSetAsync($"CF{p1}01{sign}{Math.Abs(newOffset):D4};", "WebUI", CancellationToken.None);
                }
                else
                {
                    // RU/RD are incremental — send only the delta, no RC clear
                    if (request.DeltaHz > 0)
                        await _catClient.SendSetAsync($"RU{absHz:D4};", "WebUI", CancellationToken.None);
                    else
                        await _catClient.SendSetAsync($"RD{absHz:D4};", "WebUI", CancellationToken.None);
                }

                if (request.Vfo == "B") _radioStateService.ClarifierOffsetB = newOffset;
                else                     _radioStateService.ClarifierOffsetA = newOffset;
                return Ok(new { offsetHz = newOffset });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error nudging clarifier");
                return StatusCode(500, new { error = "Failed to nudge clarifier" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("clarifier/reset")]
        public async Task<IActionResult> ResetClarifier([FromBody] ClarifierRequest request)
        {
            request.RxOn = true;
            request.TxOn = false;
            request.OffsetHz = 0;
            return await SetClarifier(request);
        }

        [HttpPost("split/{mode}")]
        public async Task<IActionResult> SetSplit(int mode)
        {
            if (mode < 0 || mode > 2)
                return BadRequest(new { error = "Split mode must be 0 (off), 1 (on), or 2 (quick split +5 kHz)" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();

                // FTDX3000 has no ST command (confirmed no-op by iu1teu/Giovanni on
                // #78) — split is driven by FT instead: FT2; = TX on VFO A (no split,
                // TX=RX), FT3; = TX on VFO B (split). Read-back FT; answers FT0 (TX=A)
                // / FT1 (TX=B). The other supported models (FTdx101/FTdx10/FT-710) all
                // have ST, so they fall through to the ST path below.
                var splitSettings = await _settingsService.GetSettingsAsync();
                if (!RadioCapabilities.CanSetSplit(splitSettings.RadioModel))
                {
                    if (mode != 0)
                        return StatusCode(409, new { error = RadioCapabilities.Ftx1SplitMessage });
                    await _catClient.SendSetAsync("ST0;", "WebUI", CancellationToken.None);
                    _radioStateService.TxVfo = _radioStateService.ActiveVfo;
                    _radioStateService.SplitMode = 0;
                    return Ok(new { splitMode = 0 });
                }
                if (RadioCapabilities.SplitViaFtOnly(splitSettings.RadioModel))
                {
                    if (mode == 2)
                    {
                        // Quick split: VFO B = VFO A + 5 kHz, then transmit on B.
                        var faQs = await _catClient.SendCommandAsync("FA;", "WebUI", CancellationToken.None);
                        if (!string.IsNullOrWhiteSpace(faQs) && faQs.StartsWith("FA") &&
                            long.TryParse(faQs.Substring(2).TrimEnd(';'), out long freqAqs))
                        {
                            long freqBqs = Math.Min(freqAqs + 5000, RadioCapabilities.FrequencyRangeHz(splitSettings.RadioModel).MaxHz);
                            await _catClient.SendSetAsync($"FB{freqBqs:D9};", "WebUI", CancellationToken.None);
                            _radioStateService.FrequencyB = freqBqs;
                        }
                    }

                    bool ftSplitOn = mode != 0;               // mode 1 or 2 → split on
                    await _catClient.SendSetAsync(ftSplitOn ? "FT3;" : "FT2;", "WebUI", CancellationToken.None);

                    var ftResp = await _catClient.SendCommandAsync("FT;", "WebUI", CancellationToken.None);
                    int ftTxVfo = ftSplitOn ? 1 : 0;
                    if (!string.IsNullOrWhiteSpace(ftResp) && ftResp.StartsWith("FT") && ftResp.Length >= 3)
                        ftTxVfo = ftResp[2] == '1' ? 1 : 0;
                    _radioStateService.TxVfo = ftTxVfo;
                    int ftSplitMode = ftTxVfo == 1 ? 1 : 0;
                    _radioStateService.SplitMode = ftSplitMode;
                    _logger.LogInformation("Split ({Model}) via FT: TX VFO = {TxVfo}, splitMode = {Mode}", splitSettings.RadioModel,
                        ftTxVfo == 1 ? "B" : "A", ftSplitMode);
                    return Ok(new { splitMode = ftSplitMode });
                }

                if (mode == 2)
                {
                    // Quick Split: implement explicitly so it works whether split is already on or off.
                    // ST2; on the FTdx101 only executes the +5 kHz part when transitioning from off→on;
                    // if split is already active the radio ignores the frequency offset. So we read
                    // VFO A, compute +5 kHz, set VFO B directly, then enable split.
                    var faResponse = await _catClient.SendCommandAsync("FA;", "WebUI", CancellationToken.None);
                    if (!string.IsNullOrWhiteSpace(faResponse) && faResponse.StartsWith("FA") &&
                        long.TryParse(faResponse.Substring(2).TrimEnd(';'), out long freqA))
                    {
                        long freqB = Math.Min(freqA + 5000, RadioCapabilities.FrequencyRangeHz(splitSettings.RadioModel).MaxHz);
                        await _catClient.SendSetAsync($"FB{freqB:D9};", "WebUI", CancellationToken.None);
                        _radioStateService.FrequencyB = freqB;
                    }
                    await _catClient.SendSetAsync("ST1;", "WebUI", CancellationToken.None);
                    _radioStateService.SplitMode = 1;
                    _logger.LogInformation("Quick Split: VFO B set to VFO A + 5 kHz, split ON");
                    return Ok(new { splitMode = 1 });
                }

                await _catClient.SendSetAsync($"ST{mode};", "WebUI", CancellationToken.None);

                // Read back actual state
                var stResponse = await _catClient.SendCommandAsync("ST;", "WebUI", CancellationToken.None);
                int actualMode = mode;
                if (!string.IsNullOrWhiteSpace(stResponse) && stResponse.StartsWith("ST"))
                    int.TryParse(stResponse.Substring(2, 1), out actualMode);
                _radioStateService.SplitMode = actualMode;

                _logger.LogInformation("Split mode set to {Mode}", actualMode);
                return Ok(new { splitMode = actualMode });
            }
            catch (CatRejectedException ex)
            {
                return SideRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting split mode");
                return StatusCode(500, new { error = "Failed to set split mode" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Quick Memory Bank store / recall / return-to-VFO. Mirrors the '101's
        // front-panel keys (OM §"Quick Memory Bank"):
        //   store  → QI;  = press-and-hold [QMB]: write MAIN band to the next slot.
        //   recall → QR;  = short-press [QMB]: enter QMB mode; repeat steps slots.
        //   vfo    → VM;  = press [V/M]: leave QMB mode, back to VFO.
        // Recall is MODAL — QR; puts the radio *into* QMB mode, and VM; is the
        // only way back — so the UI exposes all three, otherwise a web-only user
        // is stranded in QMB (matters most for accessibility users who can't
        // reach the radio's V/M key). All three are set-only opcodes with no
        // read-back; a recall changes frequency/mode, which reaches the UI via
        // the radio's auto-info (dual-receiver) or the FA/FB meter poll
        // (single-receiver). Gated in the UI by RadioCapabilities.SupportsQmb.
        // Route token is {op}, NOT {action}: "action" is a reserved ASP.NET Core
        // routing token (like {controller}/{area}/{page}) and an attribute route
        // that uses it silently fails to register — every request 404s. Cost me a
        // real debugging session; leave it named {op}.
        [HttpPost("qmb/{op}")]
        public async Task<IActionResult> Qmb(string op)
        {
            var a = op.ToLowerInvariant();
            string command = a switch
            {
                "store"  => "QI;",
                "recall" => "QR;",
                "vfo"    => "VM;",
                _        => ""
            };
            if (command.Length == 0)
                return BadRequest(new { error = "QMB action must be 'store', 'recall' or 'vfo'" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);
                _logger.LogInformation("QMB {Action} ({Command})", a, command);
                return Ok(new { qmb = a });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending QMB {Action}", a);
                return StatusCode(500, new { error = "Failed to send QMB command" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // The front panel's M▸VFO and VFO▸M (CAT manual: MC, MA, MB, AM).
        // Both act on the radio's CURRENT memory channel, which MC; reads:
        //   GET  memvfo           → { channel: "012" }
        //   POST memvfo/mtovfo-a  → MA;  current channel to MAIN (VFO-A)
        //   POST memvfo/mtovfo-b  → MB;  current channel to SUB  (VFO-B)
        //   POST memvfo/vfotom    → AM;  MAIN (VFO-A) over the current channel
        // AM; overwrites a channel on the radio, so it needs { channel } - the
        // one the operator was shown - and is refused if MC; now says another
        // (the front panel may have moved it in between). There is no SUB to
        // memory command.
        [HttpGet("memvfo")]
        public async Task<IActionResult> ReadMemoryChannel()
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                return Ok(new { channel = await ReadMemoryChannelAsync() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading memory channel");
                return StatusCode(500, new { error = "Failed to read memory channel" });
            }
            finally { _requestSemaphore.Release(); }
        }

        public sealed class MemoryVfoRequest { public string? Channel { get; set; } }

        // The radio panel's ◂M.CH / M.CH▸, like turning the radio's M-CH knob:
        // CH0; / CH1; step the radio's memory channel (empty ones are skipped
        // by the radio). In VFO mode the receiver then tunes to the channel
        // (MA; / MB;), as IWC's keys do, and the radio stays in VFO mode.
        //   POST memstep/up-a, up-b, down-a, down-b → { channel, memoryMode }
        [HttpPost("memstep/{op}")]
        public async Task<IActionResult> MemoryStep(string op)
        {
            var a = op.ToLowerInvariant();
            if (a is not ("up-a" or "up-b" or "down-a" or "down-b"))
                return BadRequest(new { error = "op must be up-a, up-b, down-a or down-b" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var ifr = Services.YaesuRadioScan.Parse(await _catClient.SendCommandAsync("IF;", "WebUI", CancellationToken.None));
                bool memory = ifr?.Memory == true;
                if (memory)
                    await _catClient.SendSetAsync(a.StartsWith("up") ? "CH0;" : "CH1;", "WebUI", CancellationToken.None);
                else
                {
                    // In VFO mode the FTdx101MP ignores CH, so pick the next channel with MC
                    // and copy it to the receiver (M-01 to M-99, wrapping round).
                    var now = await ReadMemoryChannelAsync();
                    int n = int.TryParse(now, out var v) && v is >= 1 and <= 99 ? v : 0;
                    n = a.StartsWith("up") ? (n >= 99 ? 1 : n + 1) : (n <= 1 ? 99 : n - 1);
                    await _catClient.SendSetAsync($"MC{n:000};", "WebUI", CancellationToken.None);
                    ifr = Services.YaesuRadioScan.Parse(await _catClient.SendCommandAsync("IF;", "WebUI", CancellationToken.None));
                    memory = ifr?.Memory == true;
                    if (!memory)
                        await _catClient.SendSetAsync(a.EndsWith("-b") ? "MB;" : "MA;", "WebUI", CancellationToken.None);
                }
                var channel = await ReadMemoryChannelAsync();
                _logger.LogInformation("Memory step {Op} to channel {Channel} ({Mode})", a, channel, memory ? "memory mode" : "VFO tuned");
                return Ok(new { channel, memoryMode = memory });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stepping the memory channel {Op}", a);
                return StatusCode(500, new { error = "Failed to step the memory channel" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // The keypad's CHANNEL choice (asked for on IWC D#318): the radio's
        // memory channel by its number, M-01 to M-99.
        //   GET  memchannel        → { channel: "012", memoryMode }
        //   POST memchannel/a/14   → { channel, memoryMode }
        // In memory mode the radio goes to the channel; in VFO mode the VFO is
        // tuned to it, as the M.CH keys do.
        [HttpGet("memchannel")]
        public async Task<IActionResult> ReadMemoryChannelAndMode()
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                return Ok(new { memoryMode = await InMemoryModeAsync(), channel = await ReadMemoryChannelAsync() });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading the memory channel and mode");
                return StatusCode(500, new { error = "Failed to read memory channel" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("memchannel/{vfo}/{n:int}")]
        public async Task<IActionResult> GoToMemoryChannel(string vfo, int n)
        {
            var v = vfo.ToUpperInvariant();
            if (v is not ("A" or "B")) return BadRequest(new { error = "vfo must be a or b" });
            if (n is < 1 or > 99) return BadRequest(new { error = "Memory channels are 1 to 99." });
            var model = _radioStateService.RadioModel ?? "";
            if (!RadioCapabilities.ChannelNumberVfos(model).Contains(v))
                return Conflict(new { error = "YWC can't do this on this radio." });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                bool memory = await InMemoryModeAsync();
                // Memory mode is VFO A's (MAIN's), and MC would move it.
                if (memory && v == "B")
                    return Conflict(new { error = "VFO-A is on a memory channel. Press V/M first." });
                // "?;" is an empty channel; nothing at all is a radio that didn't answer.
                var held = await _catClient.SendReadOrRefusalAsync($"MR{n:000};", "WebUI", CancellationToken.None, timeoutMs: 500);
                if (string.IsNullOrWhiteSpace(held))
                    return StatusCode(504, new { error = "The radio did not answer." });
                if (MemoryController.IsEmptyChannelReply(held, model))
                    return Conflict(new { error = $"Channel {n} is empty." });
                await _catClient.SendSetAsync($"MC{n:000};", "WebUI", CancellationToken.None);
                memory = memory || await InMemoryModeAsync();
                if (!memory)
                    await _catClient.SendSetAsync($"M{v};", "WebUI", CancellationToken.None);
                _logger.LogInformation("Memory channel {Channel} by number ({Mode})", n, memory ? "memory mode" : $"VFO-{v} tuned");
                return Ok(new { channel = n.ToString("000"), memoryMode = memory });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error going to memory channel {Channel}", n);
                return StatusCode(500, new { error = "Failed to go to the memory channel" });
            }
            finally { _requestSemaphore.Release(); }
        }

        private async Task<bool> InMemoryModeAsync() =>
            Services.YaesuRadioScan.Parse(await _catClient.SendCommandAsync("IF;", "WebUI", CancellationToken.None))?.Memory == true;

        [HttpPost("memvfo/{op}")]
        public async Task<IActionResult> MemoryVfo(string op, [FromBody] MemoryVfoRequest? req)
        {
            var a = op.ToLowerInvariant();
            string command = a switch
            {
                "mtovfo-a" => "MA;",
                "mtovfo-b" => "MB;",
                "vfotom"   => "AM;",
                _          => ""
            };
            if (command.Length == 0)
                return BadRequest(new { error = "op must be 'mtovfo-a', 'mtovfo-b' or 'vfotom'" });
            if (a == "vfotom" && string.IsNullOrWhiteSpace(req?.Channel))
                return BadRequest(new { error = "VFO to memory needs the channel it will overwrite" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var channel = await ReadMemoryChannelAsync();
                if (a == "vfotom" && !string.Equals(channel, req!.Channel!.Trim(), StringComparison.OrdinalIgnoreCase))
                    return Conflict(new { error = "The memory channel changed", channel });
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);
                _logger.LogInformation("Memory/VFO {Op} ({Command}) channel {Channel}", a, command, channel);
                return Ok(new { op = a, channel });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending memory/VFO {Op}", a);
                return StatusCode(500, new { error = "Failed to send memory/VFO command" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // MC; → "MC012;" → "012". Null if the radio answers in another shape.
        private async Task<string?> ReadMemoryChannelAsync()
        {
            var response = await _catClient.SendCommandAsync("MC;", "WebUI", CancellationToken.None);
            if (string.IsNullOrWhiteSpace(response)) return null;
            var body = response.Trim().TrimEnd(';');
            return body.Length > 2 && body.StartsWith("MC", StringComparison.OrdinalIgnoreCase) ? body.Substring(2) : null;
        }

        // Set the active/operating band on dual-receiver radios (FTdx101).
        // VS selects which band the main tuning knob controls: 0 = MAIN (VFO A),
        // 1 = SUB (VFO B). The radio auto-broadcasts VS, so the UI highlight
        // follows automatically; we also set ActiveVfo here to avoid UI flicker.
        [HttpPost("active-vfo/{vfo}")]
        public async Task<IActionResult> SetActiveVfo(string vfo)
        {
            var v = vfo.ToUpperInvariant();
            if (v != "A" && v != "B")
                return BadRequest(new { error = "VFO must be A or B" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var vs = v == "B" ? 1 : 0;
                await _catClient.SendSetAsync($"VS{vs};", "WebUI", CancellationToken.None);
                _radioStateService.ActiveVfo = vs;
                if (RadioCapabilities.IsFtx1(_radioStateService.RadioModel))
                {
                    // A refusal can be missed among the radio's other messages, so look.
                    var now = await _catClient.SendCommandAsync("VS;", "WebUI", CancellationToken.None);
                    if (now?.StartsWith("VS") == true && now.TrimEnd(';') != $"VS{vs}")
                    {
                        _radioStateService.ActiveVfo = 1 - vs;
                        return StatusCode(409, new { error = RadioCapabilities.Ftx1SingleReceiveMessage });
                    }
                    _radioStateService.TxVfo = vs;      // moves with it, see Ftx1Cat
                    _radioStateService.SplitMode = 0;
                }
                _logger.LogInformation("Active VFO set to {Vfo} (VS{Vs})", v, vs);
                return Ok(new { activeVfo = vs });
            }
            catch (CatRejectedException ex)
            {
                return SideRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting active VFO");
                return StatusCode(500, new { error = "Failed to set active VFO" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Independent RX / TX VFO selection for single-receiver radios (Giovanni
        // iu1teu, #78). Split is not a separate toggle here — it is derived: the
        // radio is in split whenever the TX VFO differs from the RX VFO. These
        // two endpoints plus the derived SplitMode back the web UI's RX/TX
        // selectors, and share the same FT/VS/FR plumbing the external API will use.
        [HttpPost("rx-vfo/{vfo}")]
        public async Task<IActionResult> SetRxVfo(string vfo)
        {
            var v = vfo.ToUpperInvariant();
            if (v != "A" && v != "B")
                return BadRequest(new { error = "VFO must be A or B" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var rxSettings = await _settingsService.GetSettingsAsync();
                var rx = v == "B" ? 1 : 0;

                // FT-991A: no VS and no FR, so the receiver cannot be moved to
                // VFO B over CAT. The page disables the button; this covers the API.
                if (!RadioCapabilities.CanSelectRxVfo(rxSettings.RadioModel) && rx != _radioStateService.ActiveVfo)
                    return BadRequest(new { error = "This radio cannot choose its receive VFO over CAT. Use Swap A/B instead." });

                // Capture TX before ActiveVfo moves — EffectiveTxVfo() depends on it.
                var wasSplit = _radioStateService.SplitMode > 0;
                var previousTx = EffectiveTxVfo();

                // The FTDX3000 selects the RX VFO via FR, and uses 0/4 (NOT 0/1):
                // FR0; = VFO-A RX, FR4; = VFO-B RX. Confirmed from a real FTDX3000
                // in daily use by iu1teu (#78) — it does not use VS for this. The
                // other single-receiver radios (FTdx10 / FT-710) have no FR and use
                // VS, the same command the active-vfo endpoint already sends.
                if (RadioCapabilities.IsFtdx3000Family(rxSettings.RadioModel))
                    await _catClient.SendSetAsync(v == "B" ? "FR4;" : "FR0;", "WebUI", CancellationToken.None);
                else if (RadioCapabilities.CanSelectRxVfo(rxSettings.RadioModel))
                    await _catClient.SendSetAsync($"VS{rx};", "WebUI", CancellationToken.None);

                _radioStateService.ActiveVfo = rx;

                // On single-receiver radios FT often stays at 0 when the operating
                // VFO moves (same root cause as the Index TX-button effective-VFO
                // rule). Deriving split from raw TxVfo made "RX B, both on B"
                // look like reverse split (RX B / TX A red). Keep non-split
                // moves coherent: TX follows RX. When already split, TX stays
                // put and split clears only if RX lands on that TX VFO.
                if (_radioStateService.IsSingleReceiver)
                {
                    if (!wasSplit)
                    {
                        _radioStateService.TxVfo = rx;
                        _radioStateService.SplitMode = 0;
                        if (RadioCapabilities.IsFtdx3000Family(rxSettings.RadioModel))
                        {
                            // FTDX3000: FT2; = TX with VFO A (no split). For
                            // both-on-B there is no "FT no-split on B" opcode —
                            // FR already steers the operating VFO; leave FT alone
                            // unless we need A. FT3; would force split onto B.
                            if (rx == 0)
                                await _catClient.SendSetAsync("FT2;", "WebUI", CancellationToken.None);
                        }
                        else
                        {
                            // FTdx10 / FT-710 / FT-991A: nudge FT to match so a
                            // later SetTxVfo / split derive sees a coherent value.
                            // Harmless when the radio ignores FT outside split.
                            await _catClient.SendSetAsync(FtSetCommand(rxSettings.RadioModel, rx), "WebUI", CancellationToken.None);
                        }
                    }
                    else
                    {
                        _radioStateService.TxVfo = previousTx;
                        _radioStateService.SplitMode = previousTx != rx ? 1 : 0;
                        if (_radioStateService.SplitMode == 0)
                        {
                            // Cleared split by moving RX onto the TX VFO.
                            if (RadioCapabilities.SplitViaFtOnly(rxSettings.RadioModel))
                                await _catClient.SendSetAsync("FT2;", "WebUI", CancellationToken.None);
                            else
                                await _catClient.SendSetAsync("ST0;", "WebUI", CancellationToken.None);
                        }
                    }
                }
                else
                {
                    if (RadioCapabilities.IsFtx1(rxSettings.RadioModel))
                        _radioStateService.TxVfo = rx;  // moves with it, see Ftx1Cat
                    _radioStateService.SplitMode = _radioStateService.TxVfo != rx ? 1 : 0;
                }

                _logger.LogInformation("RX VFO set to {Vfo} (tx={Tx}, split={Split})",
                    v, _radioStateService.TxVfo == 1 ? "B" : "A", _radioStateService.SplitMode);
                return Ok(new {
                    rxVfo = rx,
                    txVfo = EffectiveTxVfo(),
                    splitMode = _radioStateService.SplitMode
                });
            }
            catch (CatRejectedException ex)
            {
                return SideRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting RX VFO");
                return StatusCode(500, new { error = "Failed to set RX VFO" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // FT set form for "transmit on VFO A / B". The FT-991A's CAT manual
        // documents only P1 = 2 (A) / 3 (B) for a set; its read still answers
        // 0 / 1. The other models keep the FT0 / FT1 that #78 proved.
        private static string FtSetCommand(string radioModel, int txVfo) =>
            radioModel == "FT-991A" ? $"FT{txVfo + 2};" : $"FT{txVfo};";

        [HttpPost("tx-vfo/{vfo}")]
        public async Task<IActionResult> SetTxVfo(string vfo)
        {
            var v = vfo.ToUpperInvariant();
            if (v != "A" && v != "B")
                return BadRequest(new { error = "VFO must be A or B" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var tx = v == "B" ? 1 : 0;
                var txSettings = await _settingsService.GetSettingsAsync();
                var splitOn = tx != _radioStateService.ActiveVfo;
                if (splitOn && !RadioCapabilities.CanSetSplit(txSettings.RadioModel))
                    return StatusCode(409, new { error = RadioCapabilities.Ftx1SplitMessage });

                // FT selects the transmit VFO: FT0; = TX on A, FT1; = TX on B.
                // Proven on FTDX3000 for the independent TX selector (#78).
                // (The Split button path on FTDX3000 uses FT2/FT3 instead.)
                await _catClient.SendSetAsync(FtSetCommand(txSettings.RadioModel, tx), "WebUI", CancellationToken.None);

                // FTdx10 / FT-710 also need ST to engage/clear split; the
                // FTDX3000 and FT-991A have no ST (FT alone does it).
                if (_radioStateService.IsSingleReceiver && !RadioCapabilities.SplitViaFtOnly(txSettings.RadioModel))
                    await _catClient.SendSetAsync(splitOn ? "ST1;" : "ST0;", "WebUI", CancellationToken.None);

                _radioStateService.TxVfo = tx;
                _radioStateService.SplitMode = splitOn ? 1 : 0;
                _logger.LogInformation("TX VFO set to {Vfo} (split={Split})", v, _radioStateService.SplitMode);
                return Ok(new { txVfo = EffectiveTxVfo(), splitMode = _radioStateService.SplitMode });
            }
            catch (CatRejectedException ex)
            {
                return SideRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting TX VFO");
                return StatusCode(500, new { error = "Failed to set TX VFO" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("swap-vfo")]
        public async Task<IActionResult> SwapVfo()
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync("SV;", "WebUI", CancellationToken.None);

                // Read back both frequencies immediately — auto-info will also arrive but this avoids UI flicker
                var faResponse = await _catClient.SendCommandAsync("FA;", "WebUI", CancellationToken.None);
                if (!string.IsNullOrWhiteSpace(faResponse) && faResponse.StartsWith("FA") &&
                    long.TryParse(faResponse.Substring(2).TrimEnd(';'), out long freqA))
                {
                    _radioStateService.FrequencyA = freqA;
                }

                var fbResponse = await _catClient.SendCommandAsync("FB;", "WebUI", CancellationToken.None);
                if (!string.IsNullOrWhiteSpace(fbResponse) && fbResponse.StartsWith("FB") &&
                    long.TryParse(fbResponse.Substring(2).TrimEnd(';'), out long freqB))
                {
                    _radioStateService.FrequencyB = freqB;
                }

                // Re-query ATU state. On single-receiver radios like the
                // FTdx10 the AC command is global at the CAT layer, but the
                // radio firmware stores ATU on/off per-VFO internally and
                // re-applies the now-active VFO's value after SV;. Reading
                // it back here keeps YWC's display in sync. See issue #34
                // discussion with Jacek SP3L for the empirical evidence.
                //
                // We parse the reply directly because the multiplexer
                // consumes direct command replies into _pendingResponses
                // before they reach CatMessageDispatcher.
                try
                {
                    var acResponse = await _catClient.SendCommandAsync("AC;", "WebUI", CancellationToken.None);
                    if (!string.IsNullOrEmpty(acResponse) && acResponse.StartsWith("AC") && acResponse.Length >= 5)
                    {
                        _radioStateService.AtuEnabled = acResponse[4] == '1';
                    }
                    _logger.LogDebug("Post-swap AC; reply: {Reply}", acResponse ?? "(null)");
                }
                catch (Exception acEx)
                {
                    _logger.LogDebug(acEx, "Post-swap AC; query failed (non-fatal)");
                }

                _logger.LogInformation("VFO A and VFO B swapped");
                return Ok(new { message = "VFO swapped" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error swapping VFO");
                return StatusCode(500, new { error = "Failed to swap VFO" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // POST /api/cat/copy-vfo/{direction}
        //   direction = "ba" → copy VFO B to VFO A (Yaesu BA; CAT command)
        //   direction = "ab" → copy VFO A to VFO B (Yaesu AB; CAT command)
        //
        // Differs from swap (SV) in that it does NOT exchange — the source
        // VFO keeps its value. Useful for transmitting on VFO B's frequency
        // without enabling split: copy B→A and the radio's normal TX (which
        // uses VFO A) is now on the desired frequency.
        [HttpPost("copy-vfo/{direction}")]
        public async Task<IActionResult> CopyVfo(string direction)
        {
            var dir = (direction ?? "").ToLowerInvariant();
            if (dir != "ba" && dir != "ab")
                return BadRequest(new { error = "direction must be 'ba' or 'ab'" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var cmd = dir == "ba" ? "BA;" : "AB;";
                await _catClient.SendSetAsync(cmd, "WebUI", CancellationToken.None);

                // Read back both frequencies so the UI reflects the new state immediately.
                var faResponse = await _catClient.SendCommandAsync("FA;", "WebUI", CancellationToken.None);
                if (!string.IsNullOrWhiteSpace(faResponse) && faResponse.StartsWith("FA") &&
                    long.TryParse(faResponse.Substring(2).TrimEnd(';'), out long freqA))
                {
                    _radioStateService.FrequencyA = freqA;
                }
                var fbResponse = await _catClient.SendCommandAsync("FB;", "WebUI", CancellationToken.None);
                if (!string.IsNullOrWhiteSpace(fbResponse) && fbResponse.StartsWith("FB") &&
                    long.TryParse(fbResponse.Substring(2).TrimEnd(';'), out long freqB))
                {
                    _radioStateService.FrequencyB = freqB;
                }

                _logger.LogInformation("VFO copy {Dir} completed", dir.ToUpperInvariant());
                return Ok(new { message = $"VFO {dir.ToUpperInvariant()} copy completed" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error copying VFO ({Dir})", dir);
                return StatusCode(500, new { error = "Failed to copy VFO" });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("reinitialize")]
        public async Task<IActionResult> Reinitialize()
        {
            // Test Connection ("Reinitialize") used to call the full
            // RadioInitializationService.InitializeRadioAsync() — the same
            // heavyweight startup sequence the app runs at launch (multiplexer
            // connect + ~30 read queries + state restoration, takes 5+ seconds).
            // That worked the first time the user clicked it (cold install) but
            // CRASHED YWC entirely when clicked while everything was running:
            // the deep init races with MeterPollingService, the SDR
            // workers, in-flight WebUI commands, etc. Reported by Colin on
            // v2.3.3 — first click reported a false "radio not responding"
            // (from the race), second click hard-crashed the process so the
            // browser saw "Failed to fetch".
            //
            // Replacement logic: if the multiplexer is already connected (the
            // overwhelmingly common case — Test Connection is normally pressed
            // to verify a working setup), just send the ID; probe through the
            // existing CAT client. The multiplexer handles command queuing
            // correctly, so the probe coexists peacefully with meter polling.
            //
            // Only run the heavyweight init if the multiplexer is genuinely
            // disconnected (user changed Settings, plugged in the radio, and
            // wants Test Connection to attempt a fresh connection) — that's
            // the original recover-from-broken-state use case.
            try
            {
                _logger.LogInformation("Test Connection requested from Settings page (IsConnected={IsConnected})", _catClient.IsConnected);

                if (!_catClient.IsConnected)
                {
                    _logger.LogInformation("Test Connection: not currently connected — running full radio initialization");
                    await _radioInitService.InitializeRadioAsync();
                }

                // Verify the radio is actually responding. Standard Yaesu
                // identification probe ID; — require a parseable reply that
                // starts with 'ID' and includes a semicolon (e.g. 'ID0570;'
                // from an FTdx101MP). 2s timeout gives the multiplexer's
                // command queue plenty of room behind a busy meter poll.
                //
                // Without this check the button reported success whenever
                // SerialPort.Open() succeeded, even when the radio was not
                // actually responding to CAT (Juergen WB4EM, Disc #14: a
                // virtual-port-sharer in the chain swallowed the chatter but
                // Open() still succeeded, so the user was falsely reassured).
                string? probe = null;
                try
                {
                    probe = await _catClient.SendCommandAsync("ID;", "TestConnection", CancellationToken.None, timeoutMs: 2000);
                }
                catch (Exception probeEx)
                {
                    _logger.LogWarning(probeEx, "Test Connection: ID; probe threw");
                }

                // Probe must start with 'ID' and include at least the 4-character
                // radio-identifier code (e.g. 'ID0682' for FTdx101MP, 'ID0570'
                // for FTdx101D, etc). We do NOT require a trailing semicolon —
                // the multiplexer strips the CAT terminator as part of response
                // parsing, so what we see here is e.g. 'ID0682' even though the
                // wire response was 'ID0682;'. v2.3.3/v2.3.4 had a Contains(';')
                // check that always failed against the multiplexer's parsed
                // output — producing the false-negative "Radio did not respond"
                // even when CAT was working perfectly. Reported by Colin via
                // the log at 18:16, after the v2.3.4 crash fix landed but the
                // probe still reported failure.
                bool probeOk = !string.IsNullOrEmpty(probe)
                    && probe.StartsWith("ID", StringComparison.Ordinal)
                    && probe.Length >= 6;
                if (!probeOk)
                {
                    _logger.LogWarning(
                        "Test Connection: ID; probe failed. Reply='{Probe}' (null/empty/garbled means CAT is not actually reaching the radio).",
                        probe ?? "(null)");
                    return Ok(new
                    {
                        success = false,
                        message = "Radio did not respond to a CAT probe. " +
                                  "Check the radio is powered on, CAT is enabled in the radio's menu, " +
                                  "and the COM port is connected directly to the radio (not via a " +
                                  "virtual-port sharer like VSPE, OmniRig or com0com).",
                    });
                }

                var idCode = probe!.StartsWith("ID", StringComparison.Ordinal) ? probe.Substring(2).TrimEnd(';') : probe;
                _logger.LogInformation("Test Connection: probe OK — radio replied '{Probe}'", probe);
                return Ok(new { success = true, message = $"Connection succeeded — radio ID {idCode}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Test Connection failed");
                return Ok(new { success = false, message = ex.Message });
            }
        }

        // --- ATU ---
        public class AtuRequest { public bool Enabled { get; set; } }

        [HttpPost("atu")]
        public async Task<IActionResult> SetAtu([FromBody] AtuRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                // AC P1 P2 P3 ;  — P3=1 ATU ON, P3=0 ATU OFF (P1/P2 always 0)
                string cmd = request.Enabled ? "AC001;" : "AC000;";
                await _catClient.SendSetAsync(cmd, "WebUI", CancellationToken.None);
                _radioStateService.AtuEnabled = request.Enabled;
                return Ok(new { atuEnabled = request.Enabled });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting ATU");
                return StatusCode(500, new { error = "Failed to set ATU" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Auto-tune trigger. Sending AC002; toggles the radio's auto-tune
        // cycle — once to start, once to stop. The UI binds this to a
        // long-press of the ATU button.
        //
        // The Yaesu CAT manuals (FTdx10 and FTdx101MP both, page 6) say
        // P2 of AC is "Fixed at 0" — so the radio does NOT report tuning-
        // in-progress over CAT. The "Tuning…" UI state therefore has to be
        // managed client-side: the frontend assumes tuning is active for a
        // safe upper-bound window after pressing, then triggers a state
        // refresh via the GET endpoint below to capture the settled on/off.
        [HttpPost("atu/tune")]
        public async Task<IActionResult> StartAtuTune()
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                if (_catClient.TransmitRefusal is { } refused)
                    return TransmitRefused(refused);
                await _catClient.SendSetAsync("AC002;", "WebUI", CancellationToken.None);
                _logger.LogInformation("ATU auto-tune toggled (AC002;)");
                return Ok(new { message = "ATU tune toggled" });
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling ATU auto-tune");
                return StatusCode(500, new { error = "Failed to toggle ATU tune" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Refresh the ATU on/off state by querying AC; from the radio.
        // Called by the frontend after a tune cycle in case the radio
        // didn't auto-report the settled state.
        //
        // Important: CatMultiplexerService.OnMessageReceived consumes
        // direct command replies into _pendingResponses BEFORE they reach
        // CatMessageDispatcher (only unsolicited auto-info messages flow
        // through the dispatcher). So we have to parse the AC reply
        // ourselves and update RadioStateService directly here.
        //
        // Reply format after the multiplexer strips the trailing ';':
        //   "AC" P1 P2 P3   — 5 characters, P3 at index 4.
        //   P3: 0=Tuner OFF, 1=Tuner ON, 2=Tuning Start/Stop
        [HttpGet("atu")]
        public async Task<IActionResult> RefreshAtuState()
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var reply = await _catClient.SendCommandAsync("AC;", "WebUI", CancellationToken.None);
                if (!string.IsNullOrEmpty(reply) && reply.StartsWith("AC") && reply.Length >= 5)
                {
                    _radioStateService.AtuEnabled = reply[4] == '1';
                    _logger.LogDebug("ATU refresh: parsed AtuEnabled={State} from reply '{Reply}'",
                        _radioStateService.AtuEnabled, reply);
                }
                else
                {
                    _logger.LogWarning("ATU refresh: unexpected AC; reply '{Reply}' (not parsed)", reply ?? "(null)");
                }
                return Ok(new { atuEnabled = _radioStateService.AtuEnabled });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing ATU state");
                return StatusCode(500, new { error = "Failed to refresh ATU state" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- FRONT-PANEL TX METERS (MS) ---
        // Backs the Radio Display meter pop-up: the choices come from
        // FrontPanelMeters, so the browser never carries its own copy of the
        // per-model MS table.
        //
        // The FTdx101's meters are borrowed (MS13) while transmitting so RM0 can
        // read COMP + SWR. A choice made during a borrow is recorded and NOT sent:
        // writing MS then would break the TX meter read, and the TX-idle restore
        // in MeterPollingService puts the recorded choice on the panel anyway.
        public class MeterSelectionRequest { public List<string> Codes { get; set; } = new(); }

        [HttpGet("meters")]
        public async Task<IActionResult> GetMeterSelection()
        {
            var model = (await _settingsService.GetSettingsAsync()).RadioModel;
            var layout = FrontPanelMeters.For(model);
            if (layout is null)
                return Ok(new { supported = false, radioModel = model });

            if (!_radioStateService.MetersBorrowed && await _requestSemaphore.WaitAsync(2000))
            {
                // Read it fresh: the cache only moves on the radio's own MS
                // auto-info, and a reply read here never reaches the dispatcher.
                try
                {
                    await EnsureConnectedAsync();
                    var reply = await _catClient.SendCommandAsync("MS;", "WebUI", CancellationToken.None);
                    var digits = reply?.TrimEnd(';');
                    if (digits is { Length: >= 3 } && digits.StartsWith("MS") && !_radioStateService.MetersBorrowed)
                        _radioStateService.ReportMeterSelection(digits.Substring(2));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "MS read failed; answering from the cached meter selection");
                }
                finally { _requestSemaphore.Release(); }
            }

            return Ok(MeterSelectionResponse(model, layout));
        }

        [HttpPost("meters")]
        public async Task<IActionResult> SetMeterSelection([FromBody] MeterSelectionRequest request)
        {
            var model = (await _settingsService.GetSettingsAsync()).RadioModel;
            var layout = FrontPanelMeters.For(model);
            if (layout is null)
                return BadRequest(new { error = $"No meter selection for {model}" });

            var digits = FrontPanelMeters.BuildDigits(model, request.Codes);
            if (digits is null)
                return BadRequest(new { error = "Invalid meter selection" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                // Record (and pin) first, then send: the pin tells the meter
                // poller to stop borrowing, even mid-over, and to treat the next
                // RM0 read as belonging to these meters.
                _radioStateService.SetOperatorMeterSelection(digits);
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"MS{digits};", "WebUI", CancellationToken.None);
                return Ok(MeterSelectionResponse(model, layout));
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting front-panel meters");
                return StatusCode(500, new { error = "Failed to set meters" });
            }
            finally { _requestSemaphore.Release(); }
        }

        private object MeterSelectionResponse(string model, FrontPanelMeters.Layout layout) => new
        {
            supported = true,
            radioModel = model,
            borrowed = _radioStateService.MetersBorrowed,
            pinned = _radioStateService.MetersPinnedByOperator,
            txGaugesLost = FrontPanelMeters.TxGaugesLost(model, _radioStateService.RadioMeterSelection),
            slots = layout.Slots.Select(s => new
            {
                id = s.Id,
                label = s.Label,
                options = s.Options.Select(o => new { code = o.Code, label = o.Label })
            }),
            selected = FrontPanelMeters.ParseDigits(model, _radioStateService.RadioMeterSelection)
        };

        // --- NB LEVEL ---
        public class NbLevelRequest { public int Level { get; set; } = 10; }

        [HttpPost("nblevel/{receiver}")]
        public async Task<IActionResult> SetNbLevel(string receiver, [FromBody] NbLevelRequest request)
        {
            if (request.Level < 1 || request.Level > 20)
                return BadRequest(new { error = "NB level must be 1–20" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"NL{VfoP1Outgoing(receiver)}{request.Level:D3};", "WebUI", CancellationToken.None);
                if (VfoIsB(receiver)) _radioStateService.NbLevelB = request.Level;
                else                  _radioStateService.NbLevelA = request.Level;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting NB level");
                return StatusCode(500, new { error = "Failed to set NB level" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- NR LEVEL (DNR algorithm on FTdx10) ---
        public class NrLevelRequest { public int Level { get; set; } = 1; }

        [HttpPost("nrlevel/{receiver}")]
        public async Task<IActionResult> SetNrLevel(string receiver, [FromBody] NrLevelRequest request)
        {
            if (request.Level < 1 || request.Level > 15)
                return BadRequest(new { error = "NR level must be 1–15" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"RL{VfoP1Outgoing(receiver)}{request.Level:D2};", "WebUI", CancellationToken.None);
                if (VfoIsB(receiver)) _radioStateService.NrLevelB = request.Level;
                else                  _radioStateService.NrLevelA = request.Level;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting NR level");
                return StatusCode(500, new { error = "Failed to set NR level" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- CW PITCH ---
        public class CwPitchRequest { public int Code { get; set; } = 30; }

        [HttpPost("cwpitch")]
        public async Task<IActionResult> SetCwPitch([FromBody] CwPitchRequest request)
        {
            if (request.Code < 0 || request.Code > 75)
                return BadRequest(new { error = "CW pitch code must be 0–75 (300–1050 Hz)" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"KP{request.Code:D2};", "WebUI", CancellationToken.None);
                _radioStateService.CwPitch = request.Code;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting CW pitch");
                return StatusCode(500, new { error = "Failed to set CW pitch" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- RF GAIN ---
        public class RfGainRequest { public int Value { get; set; } = 255; }

        [HttpPost("rfgain/{receiver}")]
        public async Task<IActionResult> SetRfGain(string receiver, [FromBody] RfGainRequest request)
        {
            if (request.Value < 0 || request.Value > 255)
                return BadRequest(new { error = "RF Gain must be 0–255" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"RG{VfoP1Outgoing(receiver)}{request.Value:D3};", "WebUI", CancellationToken.None);
                if (VfoIsB(receiver)) _radioStateService.RfGainB = request.Value;
                else                  _radioStateService.RfGainA = request.Value;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting RF gain");
                return StatusCode(500, new { error = "Failed to set RF gain" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- SQUELCH ---
        public class SquelchRequest { public int Value { get; set; } = 0; }

        [HttpPost("squelch/{receiver}")]
        public async Task<IActionResult> SetSquelch(string receiver, [FromBody] SquelchRequest request)
        {
            int squelchMax = RadioCapabilities.SquelchMax(_radioStateService.RadioModel);
            if (request.Value < 0 || request.Value > squelchMax)
                return BadRequest(new { error = $"Squelch must be 0–{squelchMax}" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"SQ{VfoP1Outgoing(receiver)}{request.Value:D3};", "WebUI", CancellationToken.None);
                if (VfoIsB(receiver)) _radioStateService.SquelchB = request.Value;
                else                  _radioStateService.SquelchA = request.Value;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting squelch");
                return StatusCode(500, new { error = "Failed to set squelch" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- RECEIVER ON / MUTED (the FTdx101's RX keys) ---
        public class ReceiverOnRequest { public bool On { get; set; } }

        [HttpPost("receiver/{receiver}")]
        public async Task<IActionResult> SetReceiverOn(string receiver, [FromBody] ReceiverOnRequest request)
        {
            if (receiver.ToUpperInvariant() is not ("A" or "B"))
                return BadRequest(new { error = "Receiver must be A or B" });
            if (!RadioCapabilities.CanMuteReceivers(_radioStateService.RadioModel))
                return StatusCode(409, new { error = "Only the FTdx101MP and FTdx101D can mute one receiver over CAT." });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var b = receiver.ToUpperInvariant() == "B";
                var main = b ? _radioStateService.ReceiverOnA : request.On;
                var sub = b ? request.On : _radioStateService.ReceiverOnB;
                await _catClient.SendSetAsync(CatCommands.ReceiversOn(main, sub), "WebUI", CancellationToken.None);
                _radioStateService.ReceiverOnA = main;
                _radioStateService.ReceiverOnB = sub;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error switching a receiver on or off");
                return StatusCode(500, new { error = "Failed to switch the receiver" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- MONITOR ON/OFF ---
        public class MonitorOnRequest { public bool On { get; set; } }

        [HttpPost("monitoron")]
        public async Task<IActionResult> SetMonitorOn([FromBody] MonitorOnRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync(request.On ? "ML0001;" : "ML0000;", "WebUI", CancellationToken.None);
                _radioStateService.MonitorOn = request.On;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting monitor on/off");
                return StatusCode(500, new { error = "Failed to set monitor" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- MONITOR LEVEL ---
        public class MonitorLevelRequest { public int Level { get; set; } = 0; }

        [HttpPost("monitorlevel/{receiver}")]
        public async Task<IActionResult> SetMonitorLevel(string receiver, [FromBody] MonitorLevelRequest request)
        {
            if (request.Level < 0 || request.Level > 100)
                return BadRequest(new { error = "Monitor level must be 0–100" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();

                // ML's P1 is NOT the receiver - it selects which monitor
                // property you are addressing: "ML P1 P2P2P2;" with P1=0 for
                // MONI on/off (P2 = 000 off / 001 on) and P1=1 for MONI level
                // (P2 = 000-100). Measured on the FTdx101MP 2026-09-09 and
                // confirmed against the CAT manual's own column positions.
                //
                // This sent ML0<level>, i.e. the on/off parameter, so the level
                // slider has never set the level on any supported radio: every
                // value except 0 and 1 was rejected outright, and those two
                // silently switched the monitor off and on instead. There is
                // one monitor level on the radio, not one per receiver, so the
                // route's {receiver} has nothing to select - it is kept so
                // existing callers and the saved UI state still bind.
                await _catClient.SendSetAsync($"ML1{request.Level:D3};", "WebUI", CancellationToken.None);
                _radioStateService.MonitorLevelA = request.Level;
                _radioStateService.MonitorLevelB = request.Level;
                return Ok();
            }
            catch (CatRejectedException ex)
            {
                return RadioRefused(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting monitor level");
                return StatusCode(500, new { error = "Failed to set monitor level" });
            }
            finally { _requestSemaphore.Release(); }
        }

        // --- CONNECT / DISCONNECT ---
        [HttpPost("connect")]
        public async Task<IActionResult> Connect()
        {
            try
            {
                await _radioInitService.InitializeRadioAsync();
                AppStatus.InitializationStatus = "complete";
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manual connect failed");
                AppStatus.InitializationStatus = "error";
                return Ok(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("disconnect")]
        public async Task<IActionResult> Disconnect([FromServices] Yaesu_Web_Control.Services.Cw.CwKeyingService cwKeying)
        {
            // Closing the port while the radio is keyed would leave nothing to
            // unkey it, so a transmitting radio keeps its link.
            if (_radioStateService.IsTransmitting)
                return Ok(new { success = false, message = "Transmitting - unkey before disconnecting" });
            try
            {
                // The multiplexer owns the port. _catClient.DisconnectAsync is
                // deliberately a no-op, so calling it left the port open and the
                // key only changed colour. Closing it here frees the COM port for
                // other programs until Connect opens it again.
                await _multiplexer.DisconnectAsync();
                // The paddle's key port can key the radio too, so it goes with it
                // (OneRadioTransmitService counts it as a radio connected).
                cwKeying.SetKeyPort(null);
                _radioStateService.IsConnected = false;
                AppStatus.InitializationStatus = "disconnected";
                _logger.LogInformation("CAT link closed by the operator");
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manual disconnect failed");
                return Ok(new { success = false, message = ex.Message });
            }
        }

        // --- VOX ---
        public class VoxRequest
        {
            public bool On { get; set; }
            public int Gain { get; set; } = 50;
            public int Delay { get; set; } = 50;
            public int AntiVoxGain { get; set; } = 50;
        }

        [HttpPost("vox")]
        public async Task<IActionResult> SetVox([FromBody] VoxRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                if (request.On && _catClient.TransmitRefusal is { } refused)
                    return TransmitRefused(refused);
                await _catClient.SendSetAsync($"VX{(request.On ? 1 : 0)};", "WebUI", CancellationToken.None);
                _radioStateService.VoxOn = request.On;
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting VOX"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        public class VoxGainRequest { public int Gain { get; set; } = 50; }
        public class VoxDelayRequest { public int Delay { get; set; } = 50; }
        public class AntiVoxGainRequest { public int Gain { get; set; } = 50; }

        [HttpPost("vox/gain")]
        public async Task<IActionResult> SetVoxGain([FromBody] VoxGainRequest request)
        {
            if (request.Gain < 0 || request.Gain > 100)
                return BadRequest(new { error = "Gain 0–100" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"VG{request.Gain:D3};", "WebUI", CancellationToken.None);
                _radioStateService.VoxGain = request.Gain;
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting VOX gain"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("vox/delay")]
        public async Task<IActionResult> SetVoxDelay([FromBody] VoxDelayRequest request)
        {
            if (request.Delay < 0 || request.Delay > 2500)
                return BadRequest(new { error = "Delay 0–2500 ms" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"VD{request.Delay:D4};", "WebUI", CancellationToken.None);
                _radioStateService.VoxDelay = request.Delay;
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting VOX delay"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("vox/antivox")]
        public async Task<IActionResult> SetAntiVoxGain([FromBody] AntiVoxGainRequest request)
        {
            if (request.Gain < 0 || request.Gain > 100)
                return BadRequest(new { error = "Anti-VOX gain 0–100" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                // Anti-VOX is typically stored in menu — store locally only
                _radioStateService.AntiVoxGain = request.Gain;
                return Ok();
            }
            catch (Exception ex) { _logger.LogError(ex, "Error setting anti-VOX gain"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // --- FM REPEATER ---
        public class FmRepeaterRequest
        {
            public string ShiftDir { get; set; } = "0";
            public int OffsetHz { get; set; } = 600000;
            public string CtcssMode { get; set; } = "00";
            // CN's P3, so a 3-digit Table 1 index — 000 = 67.0 Hz.
            public string CtcssTone { get; set; } = "000";
        }

        [HttpPost("fmrepeater")]
        public async Task<IActionResult> SetFmRepeater([FromBody] FmRepeaterRequest request)
        {
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                if (new[] { "0", "1", "2", "3" }.Contains(request.ShiftDir))
                {
                    await _catClient.SendSetAsync($"RS{request.ShiftDir};", "WebUI", CancellationToken.None);
                    _radioStateService.FmShiftDir = request.ShiftDir;
                }
                int offsetClamp = Math.Max(0, Math.Min(999999, request.OffsetHz));
                await _catClient.SendSetAsync($"RO{offsetClamp:D6};", "WebUI", CancellationToken.None);
                _radioStateService.FmOffsetHz = offsetClamp;
                // CT P1 P2; — MAIN only, P2 0=OFF / 1=ENC/DEC / 2=ENC. "03" was
                // accepted here and sent as CT03;, which is not a defined P2.
                if (new[] { "00", "01", "02" }.Contains(request.CtcssMode))
                {
                    await _catClient.SendSetAsync($"CT{request.CtcssMode};", "WebUI", CancellationToken.None);
                    _radioStateService.CtcssMode = request.CtcssMode;
                }
                // CN P1 P2 P3P3P3; — P1=0 MAIN, P2=0 CTCSS, P3 000-049.
                // This used to send CN{tone};, which with the old 2-digit tone
                // codes produced 5-character frames like CN01; — that is CN's
                // *Read* form (CN P1 P2;), so the radio's tone was never set at
                // all and the app got an answer back it did not dispatch.
                if (int.TryParse(request.CtcssTone, out int toneIdx) && toneIdx >= 0 && toneIdx <= 49)
                {
                    await _catClient.SendSetAsync($"CN00{toneIdx:D3};", "WebUI", CancellationToken.None);
                    _radioStateService.CtcssTone = toneIdx.ToString("D3");
                }
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting FM repeater"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // --- CW KEYER ---
        public class CwSpeedRequest { public int Speed { get; set; } = 20; }
        public class CwBreakInRequest { public string Mode { get; set; } = "0"; }
        public class CwBreakInDelayRequest { public int DelayMs { get; set; } = 200; }
        public class CwWeightRequest { public int Weight { get; set; } = CwWeightCodes.Textbook; }

        // CW WEIGHT, the keyer's dot:dash ratio, in tenths (30 = 1:3.0). CW
        // Send times each piece by it, and the keyer panels set it. A menu
        // item, so it is read and written with EX at the address in
        // CwWeightCodes; a model with none answers supported = false.
        [HttpGet("cw/weight")]
        public async Task<IActionResult> GetCwWeight()
        {
            var model = _radioStateService.RadioModel;
            var addr = CwWeightCodes.ExAddress(model);
            if (addr == null) return Ok(new { supported = false, weight = (int?)null });
            if (!await _requestSemaphore.WaitAsync(2000))
                return Ok(new { supported = true, weight = NullIfZero(_radioStateService.CwWeight) });
            try
            {
                await EnsureConnectedAsync();
                if (CwWeightCodes.ParseValue(await ReadExValueAsync(addr)) is int w)
                    _radioStateService.CwWeight = w;
                return Ok(new { supported = true, weight = NullIfZero(_radioStateService.CwWeight) });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "CW weight read failed");
                return Ok(new { supported = true, weight = NullIfZero(_radioStateService.CwWeight) });
            }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("cw/weight")]
        public async Task<IActionResult> SetCwWeight([FromBody] CwWeightRequest request)
        {
            if (request.Weight < CwWeightCodes.Min || request.Weight > CwWeightCodes.Max)
                return BadRequest(new { error = "CW weight 25-45 (2.5-4.5)" });
            var model = _radioStateService.RadioModel;
            var command = CwWeightCodes.SetCommand(model, request.Weight);
            if (command == null)
                return BadRequest(new { error = "YWC can't set CW weight on this radio" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync(command, "WebUI", CancellationToken.None);
                // The radio is the source of truth: report what it now holds.
                var read = CwWeightCodes.ParseValue(await ReadExValueAsync(CwWeightCodes.ExAddress(model)));
                _radioStateService.CwWeight = read ?? request.Weight;
                return Ok(new { weight = _radioStateService.CwWeight, readBack = read != null });
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting CW weight"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        private static int? NullIfZero(int v) => v == 0 ? null : v;

        [HttpPost("cw/speed")]
        public async Task<IActionResult> SetCwSpeed([FromBody] CwSpeedRequest request)
        {
            if (request.Speed < 4 || request.Speed > 60)
                return BadRequest(new { error = "CW speed 4–60 WPM" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await _catClient.SendSetAsync($"KS{request.Speed:D3};", "WebUI", CancellationToken.None);
                _radioStateService.CwSpeed = request.Speed;
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting CW speed"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // CW Auto Zero In — fire-and-forget trigger. Radio nudges the VFO so
        // the received CW signal sits exactly at the operator's preferred CW
        // pitch (the value set via KP). Requested by IK2XRW Alessandro (#55).
        //
        // Yaesu format: ZI{P1};
        //   P1 = 0  MAIN band (= VFO A on dual-receiver, the only receiver
        //           on single-receiver radios)
        //   P1 = 1  SUB band (FTdx101 only; rejected on single-receiver)
        //
        // {vfo} URL segment selects which VFO:
        //   "a"      → P1=0 explicitly                    (VFO A button)
        //   "b"      → P1=1 on dual-receiver, P1=0 forced on single-receiver
        //              (which silently rejects P1=1 on P1=0-Fixed commands)
        //   "active" → follow VS / single-receiver fall-back. Used by the
        //              CW Keyer popup button so one click does the right
        //              thing without needing to know which side is in focus.
        [HttpPost("cw/zin/{vfo}")]
        public async Task<IActionResult> CwZeroIn(string vfo)
        {
            string v = (vfo ?? "").Trim().ToLowerInvariant();
            if (v != "a" && v != "b" && v != "active")
                return BadRequest(new { error = "VFO must be 'a', 'b', or 'active'" });

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                string p1;
                if (v == "active")
                {
                    p1 = _radioStateService.IsSingleReceiver
                        ? "0"
                        : (_radioStateService.ActiveVfo == 1 ? "1" : "0");
                }
                else
                {
                    // Explicit per-VFO targeting. On single-receiver radios
                    // P1=1 is silently ignored by the radio firmware, so the
                    // VFO B button is functionally a no-op there — that's
                    // accurate to how the hardware behaves.
                    p1 = _radioStateService.IsSingleReceiver
                        ? "0"
                        : (v == "b" ? "1" : "0");
                }
                await _catClient.SendSetAsync($"ZI{p1};", "WebUI", CancellationToken.None);
                return Ok();
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error sending CW Zero In"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("cw/breakin")]
        public async Task<IActionResult> SetCwBreakIn([FromBody] CwBreakInRequest request)
        {
            if (!new[] { "0", "1", "2" }.Contains(request.Mode))
                return BadRequest(new { error = "Break-in mode 0/1/2" });
            // BI is only off/on. Semi/Full is the CW BK-IN TYPE menu, written
            // only where its address is confirmed; elsewhere Full isn't offered.
            // Until 2026-10-02 "2" went out as BI2;, which the radio ignored.
            var bkAddr = CwBreakInCodes.BkInTypeExAddress(_radioStateService.RadioModel);
            if (request.Mode == "2" && bkAddr == null)
                return BadRequest(new { error = "Full break-in isn't available for this radio" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                if (request.Mode != "0" && bkAddr != null)
                    await _catClient.SendSetAsync($"EX{bkAddr}{(request.Mode == "2" ? '1' : '0')};", "WebUI", CancellationToken.None);
                await _catClient.SendSetAsync(request.Mode == "0" ? "BI0;" : "BI1;", "WebUI", CancellationToken.None);

                // The radio is the source of truth: report what it now holds.
                var on = await ReadBreakInAsync();
                var type = bkAddr != null ? await ReadExValueAsync(bkAddr) : null;
                string actual = on == null ? request.Mode
                              : on == "0" ? "0"
                              : type == null ? (request.Mode == "0" ? "1" : request.Mode)
                              : type == "1" ? "2" : "1";
                // What was read back, for the dispatcher too: it pairs the
                // radio's own BI reports with these.
                if (on != null) _radioStateService.CwBreakInOn = on != "0";
                if (type != null) _radioStateService.CwBreakInFull = type == "1";
                _radioStateService.CwBreakIn = actual;
                return Ok(new { mode = actual });
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting CW break-in"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        [HttpPost("cw/breakindelay")]
        public async Task<IActionResult> SetCwBreakInDelay([FromBody] CwBreakInDelayRequest request)
        {
            if (request.DelayMs < CwBreakInCodes.MinDelayMs || request.DelayMs > CwBreakInCodes.MaxDelayMs)
                return BadRequest(new { error = $"Delay {CwBreakInCodes.MinDelayMs}-{CwBreakInCodes.MaxDelayMs} ms" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                // FTdx101/FTdx10/FT-710 take a step number, FTDX3000 takes ms.
                // Until 2026-10-02 every model was sent ms, which the
                // step-number radios ignored.
                var model = _radioStateService.RadioModel;
                await _catClient.SendSetAsync(CwBreakInCodes.SetDelayCommand(model, request.DelayMs), "WebUI", CancellationToken.None);
                var answer = await _catClient.SendCommandAsync("SD;", "WebUI", CancellationToken.None, 400);
                int delay = (answer != null ? CwBreakInCodes.ParseDelayMs(answer) : null)
                            ?? CwBreakInCodes.SnapDelayMs(model, request.DelayMs);
                _radioStateService.CwBreakInDelay = delay;
                return Ok(new { delayMs = delay });
            }
            catch (CatRejectedException ex) { return RadioRefused(ex); }
            catch (Exception ex) { _logger.LogError(ex, "Error setting CW break-in delay"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        public class CwMessageRequest
        {
            public string Message { get; set; } = "";

            /// <summary>Radio keyer slot 1-5 this message maps to (M1 = 1).</summary>
            public int Slot { get; set; } = 1;

            /// <summary>
            /// CW Send's second and later pieces of one line: write and play,
            /// nothing else. The first piece already made every read below,
            /// and each one is a CAT round trip heard as a long word space at
            /// the join.
            /// </summary>
            public bool Continuation { get; set; }
        }

        // The radio's own limit on a keyer memory (KM, "up to 50 characters").
        // YWC used to cap at 24, which was neither this nor anything else.
        private const int KeyerMemoryMaxChars = 50;

        // End-of-message marker the radio stores after a keyer memory's text.
        private const char KeyerMemoryTerminator = '}';

        // Characters the keyer accepts. Anything else is dropped rather than
        // rejected, so one stray punctuation mark does not fail the whole send.
        private static string CleanCw(string text, int max) =>
            new string((text ?? "").ToUpperInvariant().Where(c =>
                (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ||
                c == ' ' || c == '?' || c == '/' || c == '.' || c == ','
            ).Take(max).ToArray());

        // Read one of the radio's five keyer memories: "KM P1;" -> "KM P1 <text>;".
        // Pure read, no transmit, so this is also the safe way to prove the KM
        // family works on a model nobody has bench-checked yet.
        // Store text in one of the radio's five keyer memories. The radio's own
        // '}' terminator is appended here; without it the previous, longer
        // message is left trailing after the new one.
        // KM and KY are set commands and the radio never answers them, so
        // SendCommandAsync always waits out its whole timeout. The default 150 ms
        // is harmless for a button press, but CW Send pays it at every join
        // between pieces, as silence. waitMs is how long to leave the radio
        // before the next command.
        private async Task WriteKeyerMemoryAsync(int slot, string text, int waitMs = 150) =>
            await _catClient.SendCommandAsync(
                $"KM{slot}{text}{KeyerMemoryTerminator};", "WebUI", CancellationToken.None, waitMs);

        // Unmeasured: how soon the radio will take a KY after a KM. 30 ms is
        // several times the ~4 ms a 15-character KM takes on the wire at 38400.
        private const int CwContinuationKmWaitMs = 30;
        // KY's wait is pure delay before the HTTP reply, and CW Send times the
        // next piece from that reply, so it is silence at every join too.
        private const int CwKyWaitMs = 10;

        private async Task<string?> ReadKeyerMemoryAsync(int slot)
        {
            // 400 ms rather than the 150 ms default: this answer carries up to
            // 50 characters of text, not the usual handful of digits.
            var response = await _catClient.SendCommandAsync(
                $"KM{slot};", "WebUI", CancellationToken.None, 400);
            if (string.IsNullOrEmpty(response)) return null;

            // The multiplexer may or may not leave the terminator on, so accept
            // both rather than depending on which side trimmed it.
            var body = response.Trim().TrimEnd(';').Trim();
            if (body.Length < 3 || !body.StartsWith("KM", StringComparison.Ordinal)) return null;
            if (body[2] != (char)('0' + slot)) return null;

            // The radio marks the end of the stored message with '}' - measured
            // on the FTdx101MP 2026-09-09, where empty slots read back as a
            // bare "}" and used ones as "DE FTDX101 K}". The CAT manual does
            // not mention it. It is a terminator, not part of the operator's
            // text, so it never reaches the UI.
            return body.Substring(3).TrimEnd(KeyerMemoryTerminator);
        }

        // P1 for KY is NOT the slot number.
        //
        // MEASURED on an FTdx101MP, 2026-09-09: KY1;-KY5; do nothing whatever -
        // the radio accepts them, answers nothing (KY is Set-only) and never
        // starts a playback. KY6;-KYA; play keyer memories 1-5.
        //
        // The proof is slot 3, which was empty at the time: KY8; was the single
        // value in 6-A that started no playback, and 6789A maps onto 1-5 exactly.
        // Detected with the radio's own RI4 (PLAY) flag - "RI4;" answers "RI41"
        // while a playback runs and "RI40" when it ends - which is the same flag
        // the radio raises when you touch REC/PLAY on its front panel.
        //
        // The CAT manual invites the wrong reading: it labels P1 1-5 "Keyer
        // Memory n Playback" and 6-A "Message Keyer n Playback", so 1-5 looks
        // like the obvious choice for the M1-M5 memories written by KM. It is
        // not. Every Yaesu CAT manual checked (FT-991A, FTdx10, FTDX3000,
        // FT-710, FTX-1, and both '101 revisions) carries the same wording, so
        // this is likely wrong on all of them.
        private static char KeyerPlaybackParam(int slot) => "6789A"[slot - 1];

        // Stopping a playback: there is no way to do it. Not "no way found
        // yet" - the FTdx101 CAT set does not contain one.
        //
        // MEASURED on an FTdx101MP, 2026-09-09, 5W into a dummy load, with
        // TX polled every ~150ms alongside RI4. A known message ("TEST TEST")
        // keys from 0.2s to 6.18s and RI4 clears at 6.0s as the keying stops,
        // so RI4 is honest about when a Message Keyer playback ends and
        // 6.18s is what "it ran to the end" looks like.
        //
        // Sent 2s into that message, every one of these left the natural end
        // untouched: KY0;, KY1;, TX0;, KR0; (keyer off), MX0;, BI0; (break-in
        // off does not even unkey it), and rewriting the playing memory
        // underneath it with KM. All ended at 6.16-6.43s.
        //
        // KY1; deserves its own warning, because it is a trap. It clears RI4
        // within 30ms while the transmission carries on to the end. It was
        // shipped here earlier the same day as the stop, on a measurement
        // made with break-in off and RI4 as the only detector - the flag
        // going out looked exactly like a stop, and with no RF there was no
        // second witness. On air it is worse than useless: no stop, AND the
        // app loses track of the playback. Withdrawn.
        //
        // The manual agrees, for what it is worth. The only Stop parameters
        // anywhere in the FTdx101 CAT set are DVS recording, DVS playback and
        // the antenna tuner. KY is ten playbacks - Keyer Memory 1-5 and
        // Message Keyer 1-5 - and no stop.
        //
        // RI4 is the radio's own PLAY flag: "RI41" while a keyer playback is
        // running, "RI40" when it is not. RI is read-only and answers with
        // break-in off, so a playback can be watched without any RF at all.
        // null means the read did not come back - under TX-tier meter traffic
        // a 600ms window can be missed - and that is NOT the same answer as
        // "nothing is playing". Conflating the two is what made the first cut
        // of this feature fail on the bench: one missed read and the next
        // button press sent instead of stopping, which RESTARTS the message.
        // Keyer speed, so the panel can say how long a playback will take.
        // KS is three digits of words per minute (004-060).
        private async Task<int?> ReadKeyerSpeedAsync()
        {
            var r = await _catClient!.SendCommandAsync("KS;", "WebUI", CancellationToken.None, 600);
            if (string.IsNullOrEmpty(r)) return null;
            var i = r.IndexOf("KS", StringComparison.Ordinal);
            if (i < 0 || r.Length < i + 5) return null;
            return int.TryParse(r.Substring(i + 2, 3), out var wpm) && wpm > 0 ? wpm : null;
        }

        // How long this message will take to send, in milliseconds.
        //
        // PARIS: a "word" is 50 dit units and five characters, so ten units
        // per character once the inter-character and word gaps are shared out.
        // A unit is 1200/wpm ms.
        //
        // Checked against the on-air yardstick from 2026-09-09: "TEST TEST"
        // is 9 characters and keyed for 6.0s, which this formula puts at
        // 18 wpm - the speed the radio was actually set to. It is an
        // estimate, not a measurement, so it is only ever used as a floor
        // for the button state, never as the thing that ends a playback.
        private static int EstimateCwDurationMs(string text, int wpm)
            => (int)Math.Clamp((long)text.Length * 10L * 1200L / Math.Max(1, wpm), 500L, 120000L);

        private async Task<bool?> ReadPlaybackActiveAsync()
        {
            var r = await _catClient!.SendCommandAsync("RI4;", "WebUI", CancellationToken.None, 600);
            if (r == null) return null;
            if (r.Contains("RI41")) return true;
            if (r.Contains("RI40")) return false;
            return null;
        }

        // Which slot we last started. Only ever touched inside the request
        // semaphore, and only ever trusted when RI4 says something really is
        // playing - so a message that ended on its own leaves nothing stale
        // behind, and the next press sends rather than silently stopping.
        private static int _playingSlot;

        // Read the break-in state: "BI;" -> "BI0" off / "BI1" on (Semi or
        // Full is the CW BK-IN TYPE menu, not BI).
        // Null when the radio did not answer, which is treated as "do not
        // block the send" rather than as off.
        private async Task<string?> ReadBreakInAsync()
        {
            var r = await _catClient.SendCommandAsync("BI;", "WebUI", CancellationToken.None, 400);
            if (string.IsNullOrWhiteSpace(r)) return null;
            var body = r.Trim().TrimEnd(';').Trim();
            if (body.Length < 3 || !body.StartsWith("BI", StringComparison.Ordinal)) return null;
            return body.Substring(2, 1);
        }

        // M1-M5. There is no CAT command on any supported Yaesu that keys
        // arbitrary text. KY only triggers playback of a memory the radio
        // already holds - "KY P1;" with P1 = 1-5 for a keyer memory and 6-A
        // for a message keyer (FT-710 uses "KY P1 P2;", also playback-only).
        //
        // This endpoint sent "KY <text>;" from v1.6.0 until 2026-09-09, which
        // matches no documented form on any of the five models, and pressing
        // M1 was bench-confirmed to do nothing at all on the FTdx101MP.
        //
        // The working pair is KM to load the text and KY to play the slot - and
        // KY's parameter is 6-A for slots 1-5, not 1-5; see KeyerPlaybackParam. The
        // slot is read back first and written only when it differs, so an
        // operator whose front-panel memories already say the right thing sees
        // no writes, and YWC never rewrites a memory for a button not pressed.
        [HttpPost("cw/send")]
        public async Task<IActionResult> SendCwMessage([FromBody] CwMessageRequest request)
        {
            if (string.IsNullOrEmpty(request.Message))
                return BadRequest(new { error = "Empty message" });
            if (request.Slot < 1 || request.Slot > 5)
                return BadRequest(new { error = "Slot must be 1-5" });

            // {CALL} is documented as a callsign placeholder but nothing ever
            // expanded it, so the shipped default went out as "CQ CQ DE CALL".
            // It resolves to the same station call the CW logger already uses.
            var settings = await _settingsService.GetSettingsAsync();
            var expanded = request.Message.Replace(
                "{CALL}", settings.DxClusterLoginCallsign ?? "", StringComparison.OrdinalIgnoreCase);

            var clean = CleanCw(expanded, KeyerMemoryMaxChars);
            if (string.IsNullOrEmpty(clean))
                return BadRequest(new { error = "No valid CW characters" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();

                // The CW panels show this error themselves.
                if (_catClient.TransmitRefusal is { } refused)
                {
                    _logger.LogInformation("CW M{Slot} refused: {Reason}", request.Slot, refused);
                    return StatusCode(409, new { error = refused });
                }

                // A press while something is playing cannot stop it, so say
                // so rather than start a second message on top of the first.
                // Sending KY again does not stop it either - it restarts the
                // message from the beginning, which is the last thing a hand
                // reaching for a stop button wants.
                // A continuation piece skips this: the piece before it is the
                // only thing that could be playing, CW Send has already waited
                // it out, and RI4 has never asserted for a KY playback on the
                // bench radio anyway.
                if (!request.Continuation && await ReadPlaybackActiveAsync() == true)
                {
                    _logger.LogInformation("CW M{Slot} pressed while playing - no stop exists", request.Slot);
                    return StatusCode(409, new
                    {
                        error = "A message is already sending. The radio has no CAT command to stop it, so this one has to finish."
                    });
                }

                // KY plays a memory only while the transmit VFO is in CW. In any
                // other mode the radio accepts KM and KY without complaint and
                // keys nothing - not even the monitor - which is what an
                // operator in DATA-U saw on 2026-10-01. Refuse and say why, so
                // the panel can offer to switch rather than look like it sent.
                // The mode is the app's live copy (the radio announces MD
                // changes), so this costs no CAT round trip between pieces of a
                // CW Send line. Unknown is let through rather than blocked.
                var txVfo = _radioStateService.TxVfo == 1 ? "B" : "A";
                var txMode = txVfo == "B" ? _radioStateService.ModeB : _radioStateService.ModeA;
                if (!string.IsNullOrEmpty(txMode) && txMode != "CW-U" && txMode != "CW-L")
                {
                    _logger.LogInformation("CW M{Slot} refused: transmit VFO {Vfo} is in {Mode}", request.Slot, txVfo, txMode);
                    return StatusCode(409, new
                    {
                        error = $"VFO {txVfo} is in {txMode}, so the radio won't play CW. Switch VFO {txVfo} to CW first.",
                        code = "notCw",
                        vfo = txVfo,
                        mode = txMode
                    });
                }

                // A continuation always writes: the slot holds the previous
                // piece, which by construction is different text, so reading it
                // back first is a round trip that can only say "write it".
                var stored = request.Continuation ? null : await ReadKeyerMemoryAsync(request.Slot);
                if (stored is null && !request.Continuation)
                {
                    _logger.LogWarning(
                        "Keyer memory {Slot} did not read back; writing it rather than refusing to send",
                        request.Slot);
                }

                bool wroteMemory = stored is null
                    || !string.Equals(stored.TrimEnd(), clean, StringComparison.Ordinal);
                if (wroteMemory)
                    await WriteKeyerMemoryAsync(request.Slot, clean, request.Continuation ? CwContinuationKmWaitMs : 150);

                // Break-in decides whether a playback reaches the antenna. With
                // it off the radio plays the memory to the sidetone monitor and
                // transmits nothing - FTdx101MP/D operating manual p.64, which
                // makes "Press the [BK-IN] key to enable transmission" step 1 of
                // On-The-Air CW Message Playback.
                //
                // Between 2026-09-09 and the KY fix this refused the send with a
                // 409. That was the wrong call twice over. The manual's own
                // "Checking the CW Memory Contents" procedure deliberately uses
                // break-in OFF plus the monitor to audition a memory without
                // going on the air, so refusing it removed a feature; and the
                // silence that prompted the guard was never break-in at all, it
                // was KY's parameter being wrong.
                //
                // So send it either way and say which happened. The caller gets
                // "transmitted", and the panel's aria-live line reports it - an
                // operator who cannot see the BK-IN lamp must still be told
                // whether that message went out or only to the headphones.
                // A continuation uses the app's live copies of break-in and
                // speed (the radio announces changes to both) instead of
                // asking again - see CwMessageRequest.Continuation.
                var breakIn = request.Continuation ? _radioStateService.CwBreakIn : await ReadBreakInAsync();
                bool transmitted = breakIn != "0";

                // Read the speed before starting, not after: once KY is away
                // the radio is busy keying and a KS read competes with it.
                int? wpm = request.Continuation ? _radioStateService.CwSpeed : await ReadKeyerSpeedAsync();

                // CW WEIGHT too, for the same reason, and because a heavier
                // weight keys each piece for longer than the textbook: CW
                // Send times the next piece by it (YWC D#686). Read once a
                // line, so a change made on the radio's own menu counts from
                // the next line; continuations use the app's copy.
                if (!request.Continuation && CwWeightCodes.ExAddress(_radioStateService.RadioModel) is string weightAddr
                    && CwWeightCodes.ParseValue(await ReadExValueAsync(weightAddr)) is int weightRead)
                    _radioStateService.CwWeight = weightRead;
                int? weight = NullIfZero(_radioStateService.CwWeight);

                await _catClient.SendCommandAsync($"KY{KeyerPlaybackParam(request.Slot)};", "WebUI", CancellationToken.None, CwKyWaitMs);
                _playingSlot = request.Slot;
                // Logged at Information, with the stop above it: an operator
                // pressing a button is rare enough to be worth a line, and
                // between the two of them the log says whether a press reached
                // the app at all - which is the first thing you want to know
                // when someone reports that a button did nothing.
                _logger.LogInformation(
                    "CW M{Slot} playback started (break-in {BreakIn}, {Where})",
                    request.Slot, breakIn, transmitted ? "on air" : "monitor only");
                return Ok(new
                {
                    stopped = false,
                    sent = clean,
                    slot = request.Slot,
                    wroteMemory,
                    breakIn,
                    transmitted,
                    estimatedMs = EstimateCwDurationMs(clean, wpm ?? 18),
                    // Tenths (35 = 1:3.5), null when not known.
                    weight,
                    weightSupported = CwWeightCodes.Supported(_radioStateService.RadioModel),
                    note = transmitted
                        ? null
                        : "Break-in is off, so this played to the monitor only and was not transmitted."
                });
            }
            catch (Exception ex) { _logger.LogError(ex, "Error sending CW message"); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // Is a keyer playback running, and which button started it? The panel
        // polls this while it believes one is playing so the button can offer
        // "stop" only while there is something to stop, and go back to its
        // normal label the moment the message ends on its own.
        [HttpGet("cw/playing")]
        public async Task<IActionResult> GetCwPlaying()
        {
            if (_catClient == null) return StatusCode(503, new { error = "Not connected" });
            // A short wait, and no error if it times out - this is polled, and
            // the meter loop has better things to do than queue behind it.
            if (!await _requestSemaphore.WaitAsync(600))
                return Ok(new { playing = (bool?)null, slot = _playingSlot });
            try
            {
                bool? playing = await ReadPlaybackActiveAsync();
                if (playing == false) _playingSlot = 0;
                return Ok(new { playing, slot = _playingSlot });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "CW playback poll failed");
                return Ok(new { playing = (bool?)null, slot = _playingSlot });
            }
            finally { _requestSemaphore.Release(); }
        }

        // Read-only dump of everything that decides whether an M button does
        // anything. Added after a bench session where a press was accepted,
        // logged, and produced no CW at all - with no way to ask the radio
        // why without rebuilding the app. Reads only; sends nothing that
        // changes state and cannot transmit.
        [HttpGet("cw/state")]
        public async Task<IActionResult> GetCwState()
        {
            if (_catClient == null) return StatusCode(503, new { error = "Not connected" });
            if (!await _requestSemaphore.WaitAsync(2000)) return StatusCode(503, new { error = "Radio busy" });
            try
            {
                var r = new Dictionary<string, string?>();
                foreach (var cmd in new[] { "BI;", "KR;", "RI4;", "ML0;", "ML1;", "KS;", "KM1;", "TX;" })
                    r[cmd] = await _catClient.SendCommandAsync(cmd, "WebUI", CancellationToken.None, 600);
                return Ok(r);
            }
            finally { _requestSemaphore.Release(); }
        }


        public class KeyerMemoryRequest { public string Text { get; set; } = ""; }

        // Store a keyer memory WITHOUT sending it. Writing a memory is not a
        // transmission - only KY keys the radio - so this is safe to call on a
        // radio you are not licensed, ready or willing to put on the air.
        [HttpPut("cw/keyer/{slot:int}")]
        public async Task<IActionResult> SetKeyerMemory(int slot, [FromBody] KeyerMemoryRequest request)
        {
            if (slot < 1 || slot > 5)
                return BadRequest(new { error = "Slot must be 1-5" });

            var settings = await _settingsService.GetSettingsAsync();
            var expanded = (request?.Text ?? "").Replace(
                "{CALL}", settings.DxClusterLoginCallsign ?? "", StringComparison.OrdinalIgnoreCase);
            var clean = CleanCw(expanded, KeyerMemoryMaxChars);

            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                await WriteKeyerMemoryAsync(slot, clean);
                var readBack = await ReadKeyerMemoryAsync(slot);
                return Ok(new { slot, wrote = clean, readBack, matches = string.Equals(readBack, clean, StringComparison.Ordinal) });
            }
            catch (Exception ex) { _logger.LogError(ex, "Error writing keyer memory {Slot}", slot); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // Read-only view of what the radio actually holds in a keyer slot.
        // No transmit, so it is safe to call on a model whose KM support has
        // not been verified - which, at the time of writing, is all of them
        // except the FTdx101MP.
        [HttpGet("cw/keyer/{slot:int}")]
        public async Task<IActionResult> GetKeyerMemory(int slot)
        {
            if (slot < 1 || slot > 5)
                return BadRequest(new { error = "Slot must be 1-5" });
            if (!await _requestSemaphore.WaitAsync(2000))
                return StatusCode(503, new { error = "Radio busy" });
            try
            {
                await EnsureConnectedAsync();
                var text = await ReadKeyerMemoryAsync(slot);
                return Ok(new { slot, text, read = text is not null });
            }
            catch (Exception ex) { _logger.LogError(ex, "Error reading keyer memory {Slot}", slot); return StatusCode(500, new { error = "Failed" }); }
            finally { _requestSemaphore.Release(); }
        }

        // --- CW MESSAGES ---
        [HttpGet("cw/messages")]
        public async Task<IActionResult> GetCwMessages()
        {
            var settings = await _settingsService.GetSettingsAsync();
            return Ok(settings.CwMessages);
        }

        [HttpPost("cw/messages")]
        public async Task<IActionResult> SaveCwMessages([FromBody] List<string> messages)
        {
            if (messages == null || messages.Count != 5)
                return BadRequest(new { error = "Exactly 5 messages required" });
            var settings = await _settingsService.GetSettingsAsync();
            settings.CwMessages = messages.Select(m => m ?? "").Take(5).ToList();
            await _settingsService.SaveSettingsAsync(settings);
            return Ok(new { saved = true });
        }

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
