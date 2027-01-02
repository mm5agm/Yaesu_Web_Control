using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using System.Text.Json;
using System.Threading;

namespace Yaesu_Web_Control.Controllers
{
    // The CW keyer and its messages. The rest of this
    // controller, with its services and helpers, is in CatController.cs.
    public partial class CatController
    {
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

        // The messages with the callsign {CALL} stands for, for the CW Send
        // panel's M1 to M5 keys, which fill it in before sending.
        [HttpGet("cw/memories")]
        public async Task<IActionResult> GetCwMemories()
        {
            var settings = await _settingsService.GetSettingsAsync();
            return Ok(new { messages = settings.CwMessages, callsign = (settings.DxClusterLoginCallsign ?? "").Trim() });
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
    }
}
