using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using System.Text.Json;
using System.Threading;

namespace Yaesu_Web_Control.Controllers
{
    // Split, memories and which VFO receives and transmits. The rest of this
    // controller, with its services and helpers, is in CatController.cs.
    public partial class CatController
    {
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
    }
}
