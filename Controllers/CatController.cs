using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using System.Text.Json;
using System.Threading;

namespace Yaesu_Web_Control.Controllers
{
    // Also in: CatController.Receive.cs, .Vfo.cs, .Cw.cs and .AudioFilter.cs.
    [ApiController]
    [Route("api/[controller]")]
    [CatRefusalFilter]
    public partial class CatController : ControllerBase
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
    }
}
