using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;
using Yaesu_Web_Control.Services;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace Yaesu_Web_Control.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MemoryController : ControllerBase
    {
        private static readonly Dictionary<char, string> CodeToMode = new()
        {
            { '1', "LSB" }, { '2', "USB" }, { '3', "CW-U" }, { '4', "FM" },
            { '5', "AM" },  { '6', "RTTY-L" }, { '7', "CW-L" }, { '8', "DATA-L" },
            { '9', "RTTY-U" }, { 'A', "DATA-FM" }, { 'B', "FM-N" }, { 'C', "DATA-U" },
            { 'D', "AM-N" }, { 'E', "PSK" }, { 'F', "DATA-FM-N" },
            { 'H', "C4FM-DN" }, { 'I', "C4FM-VW" }   // FTX-1 only
        };

        private static readonly Dictionary<string, char> ModeToCode = new()
        {
            { "LSB", '1' }, { "USB", '2' }, { "CW-U", '3' }, { "FM", '4' },
            { "AM", '5' }, { "RTTY-L", '6' }, { "CW-L", '7' }, { "DATA-L", '8' },
            { "RTTY-U", '9' }, { "DATA-FM", 'A' }, { "FM-N", 'B' }, { "DATA-U", 'C' },
            { "AM-N", 'D' }, { "PSK", 'E' }, { "DATA-FM-N", 'F' },
            { "C4FM", 'E' },  // FT-991A: its code E is C4FM, not PSK
            { "C4FM-DN", 'H' }, { "C4FM-VW", 'I' }   // FTX-1 only
        };

        // The FTX-1's memory write is laid out differently and untried on a
        // real radio, so YWC reads its channels but never writes to them.
        private const string NoMemoryCommands =
            "This radio has no CAT commands for its memory channels, so YWC can't read or write them. Your YWC memories still work.";

        private const string Ftx1NoMemoryWrite =
            "YWC reads the FTX-1's memories but doesn't write to them yet. Your radio's channels are unchanged.";

        private readonly MemoryService _memoryService;
        private readonly ICatClient _catClient;
        private readonly ISettingsService _settingsService;
        private readonly RadioStateService _radioStateService;
        private readonly ILogger<MemoryController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly MemoryBankService _bankService;

        public MemoryController(
            MemoryService memoryService,
            ICatClient catClient,
            ISettingsService settingsService,
            RadioStateService radioStateService,
            ILogger<MemoryController> logger,
            IWebHostEnvironment env,
            MemoryBankService bankService)
        {
            _memoryService = memoryService;
            _catClient = catClient;
            _settingsService = settingsService;
            _radioStateService = radioStateService;
            _logger = logger;
            _env = env;
            _bankService = bankService;
        }

        // ── CRUD ─────────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetAll() => Ok(_memoryService.GetAll());

        // What the memory windows may offer for this radio: Import and Export
        // are hidden where the radio has no memory CAT commands, and Export
        // where YWC can't write them yet (FTX-1). Every window asks this, so
        // they all show the same buttons.
        [HttpGet("radio-support")]
        public async Task<IActionResult> RadioSupport()
        {
            var model = (await _settingsService.GetSettingsAsync()).RadioModel;
            bool cat = !MemoryCatFormat.HasNoMemoryCommands(model);
            return Ok(new
            {
                canImport = cat,
                canExport = cat && !RadioCapabilities.IsFtx1(model),
                lastChannel = MemoryChannelPlanner.LastChannelFor(model),
                dual = RadioCapabilities.IsDualReceiver(model),
                canScan = CanScan(model),
                scanning = _scanning,
            });
        }

        // ── Memory scan ─────────────────────────────────────────────────────
        // The radio's own memory scan. SC is the same on every model YWC scans
        // on (SC1; up, SC0; off). The FTX-1's SC also takes a MAIN/SUB digit,
        // and a bare VM; there stores the VFO in a channel, so not there.
        // SC scans whatever the radio is showing, so Start reads IF's P7
        // (fifth from the end: 0 VFO, 1 memory) and scans only in memory mode.
        // On the FTdx101 VM; is the [V/M] key (found 2026-12-21), so Start
        // presses it; the other manuals call VM "VFO-A to memory channel",
        // which may store a channel, so there the user presses V/M.
        // Scanning only receives. Stop leaves the radio on the channel where
        // it stopped, in memory mode, as the radio's own key does.
        private static volatile bool _scanning;

        internal static bool CanScan(string? model) =>
            !MemoryCatFormat.HasNoMemoryCommands(model) && !RadioCapabilities.IsFtx1(model);

        private static bool VmIsVfoMemoryKey(string? model) => model is "FTdx101MP" or "FTdx101D";

        public class ScanRequest
        {
            public string Action { get; set; } = "";   // "start" or "stop"
        }

        private const string NotOrdinaryChannelMessage =
            "The radio is on a PMS, 5 MHz or other special channel. Turn the radio's channel knob to a memory channel from 01 to 99, then press Scan again.";

        /// <summary>
        /// True when the IF reply's channel field (P1) is an ordinary memory
        /// channel, 001-099. PMS channels are P1L-P9U on the FT-710, FTDX10 and
        /// FTDX101 and 100-117 on the older radios; 5xx and EMG are special too.
        /// Scanning from one of those runs a PMS scan, not a memory scan.
        /// </summary>
        internal static bool IsOrdinaryMemoryChannel(string info) =>
            info.Length >= 5 && int.TryParse(info.AsSpan(2, 3), System.Globalization.NumberStyles.None, null, out int ch) && ch is >= 1 and <= 99;

        [HttpPost("scan")]
        public async Task<IActionResult> Scan([FromBody] ScanRequest request, CancellationToken ct)
        {
            var model = (await _settingsService.GetSettingsAsync()).RadioModel;
            if (!CanScan(model))
                return Conflict(new { error = "YWC can't start this radio's memory scan." });
            bool start = string.Equals(request?.Action, "start", StringComparison.OrdinalIgnoreCase);
            if (!start && !string.Equals(request?.Action, "stop", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { error = "action must be 'start' or 'stop'" });
            try
            {
                if (!start)
                {
                    await _catClient.SendSetAsync("SC0;", "MemScan", ct);
                    _scanning = false;
                    _logger.LogInformation("[Memories] Memory scan stopped (SC0)");
                    return Ok(new { scanning = false });
                }
                var info = (await _catClient.SendReadOrRefusalAsync("IF;", "MemScan", ct, timeoutMs: 500))?.TrimEnd(';');
                if (info == null || !info.StartsWith("IF") || info.Length < 10)
                    return StatusCode(503, new { error = "The radio did not answer. Is it connected?" });
                char p7 = info[^5];
                if (p7 != '1')
                {
                    if (p7 != '0' || !VmIsVfoMemoryKey(model))
                    {
                        _logger.LogInformation("[Memories] Memory scan not started: the radio is not in VFO or Memory mode ({Info})", info);
                        return Conflict(new { error = "Put the radio in Memory mode first (press V/M on the radio), then press Scan again." });
                    }
                    await _catClient.SendSetAsync("VM;", "MemScan", ct);
                    _logger.LogInformation("[Memories] Pressed [V/M] to put the radio in memory mode for the scan");
                    await Task.Delay(200, ct);
                    info = (await _catClient.SendReadOrRefusalAsync("IF;", "MemScan", ct, timeoutMs: 500))?.TrimEnd(';');
                    if (info == null || !info.StartsWith("IF") || info.Length < 10 || info[^5] != '1' || !IsOrdinaryMemoryChannel(info))
                    {
                        // [V/M] recalls the last channel used, which may be a PMS
                        // or 5 MHz channel: press it again to put the VFO back.
                        await _catClient.SendSetAsync("VM;", "MemScan", ct);
                        _logger.LogInformation("[Memories] Memory scan not started: [V/M] went to a channel that isn't 01-99 ({Info}); pressed [V/M] again", info);
                        return Conflict(new { error = NotOrdinaryChannelMessage });
                    }
                }
                else if (!IsOrdinaryMemoryChannel(info))
                {
                    _logger.LogInformation("[Memories] Memory scan not started: the radio is on a channel that isn't 01-99 ({Info})", info);
                    return Conflict(new { error = NotOrdinaryChannelMessage });
                }
                await _catClient.SendSetAsync("SC1;", "MemScan", ct);
                _scanning = true;
                _logger.LogInformation("[Memories] Memory scan started (SC1)");
                return Ok(new { scanning = true });
            }
            catch (CatRejectedException)
            {
                _logger.LogInformation("[Memories] The radio refused the memory scan {Action}", start ? "start" : "stop");
                return Conflict(new { error = start ? "The radio would not start the scan." : "The radio would not stop the scan." });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "[Memories] Memory scan {Action} failed", start ? "start" : "stop");
                return StatusCode(503, new { error = "The radio did not answer. Is it connected?" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AppMemory memory)
        {
            if (string.IsNullOrWhiteSpace(memory.Mode)) memory.Mode = "USB";
            var created = await _memoryService.AddAsync(memory);
            return Ok(created);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] AppMemory memory)
        {
            memory.Id = id;
            if (!await _memoryService.UpdateAsync(memory))
                return NotFound();
            return Ok(memory);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _memoryService.DeleteAsync(id))
                return NotFound();
            return Ok();
        }

        // ── Recall (tune the active VFO to a memory) ────────────────────────

        // vfo ("A" or "B") names the receiver to tune, for a page with
        // receiver tabs of its own (RTTY Contest's MEM); left out, the radio's
        // active VFO, as before.
        [HttpPost("{id:int}/recall")]
        public async Task<IActionResult> Recall(int id, [FromQuery] string? vfo = null)
        {
            var memory = _memoryService.GetById(id);
            if (memory == null) return NotFound();

            var settings = await _settingsService.GetSettingsAsync();
            bool useCf = settings.RadioModel is "FTdx10" or "FT-710" or "FTX-1";
            bool targetB = vfo is "A" or "B"
                ? vfo == "B"
                : RadioCapabilities.VfoIsB(
                    _radioStateService.IsSingleReceiver,
                    _radioStateService.ActiveVfo,
                    "A");
            // P1 for the receive controls below (AN, SH, IS, RF, NB, NL, NR,
            // GT): 1 for SUB on a two-receiver radio, else 0, as the rest of
            // the app sends them. They were all sent with 0, so recalling to
            // SUB changed MAIN's filter, AGC and the rest.
            string p1 = RadioCapabilities.VfoP1(_radioStateService.IsSingleReceiver, targetB ? "B" : "A");

            // Set mode before frequency so the radio applies any pitch/carrier offset
            // (e.g. CW sidetone offset) before the VFO is tuned — prevents ~700 Hz landing error.
            if (ModeToCode.TryGetValue(memory.Mode, out char modeCode))
            {
                char mdP1 = targetB ? '1' : '0';
                await _catClient.SendCommandAsync($"MD{mdP1}{modeCode};", "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.ModeB = memory.Mode;
                else _radioStateService.ModeA = memory.Mode;
                await Task.Delay(50);
            }

            // Set frequency
            string freqStr = memory.FrequencyHz.ToString("D9");
            string freqCmd = targetB ? "FB" : "FA";
            await _catClient.SendCommandAsync($"{freqCmd}{freqStr};", "MemRecall", CancellationToken.None);
            if (targetB) _radioStateService.FrequencyB = memory.FrequencyHz;
            else _radioStateService.FrequencyA = memory.FrequencyHz;

            // Set clarifier
            if (useCf)
            {
                int rxBit = memory.RxClarOn ? 1 : 0;
                int txBit = memory.TxClarOn ? 1 : 0;
                await _catClient.SendCommandAsync($"CF001{rxBit}{txBit}000;", "MemRecall", CancellationToken.None);
                string sign = memory.ClarifierOffsetHz >= 0 ? "+" : "-";
                await _catClient.SendCommandAsync($"CF001{sign}{Math.Abs(memory.ClarifierOffsetHz):D4};", "MemRecall", CancellationToken.None);
            }
            else
            {
                await _catClient.SendCommandAsync($"RT{(memory.RxClarOn ? 1 : 0)};", "MemRecall", CancellationToken.None);
                await _catClient.SendCommandAsync($"XT{(memory.TxClarOn ? 1 : 0)};", "MemRecall", CancellationToken.None);
                await _catClient.SendCommandAsync("RC;", "MemRecall", CancellationToken.None);
                if (memory.ClarifierOffsetHz > 0)
                    await _catClient.SendCommandAsync($"RU{memory.ClarifierOffsetHz:D4};", "MemRecall", CancellationToken.None);
                else if (memory.ClarifierOffsetHz < 0)
                    await _catClient.SendCommandAsync($"RD{Math.Abs(memory.ClarifierOffsetHz):D4};", "MemRecall", CancellationToken.None);
            }

            if (targetB) _radioStateService.ClarifierOffsetB = memory.ClarifierOffsetHz;
            else _radioStateService.ClarifierOffsetA = memory.ClarifierOffsetHz;
            _radioStateService.RxClarOn = memory.RxClarOn;
            _radioStateService.TxClarOn = memory.TxClarOn;

            // ── Apply advanced / optional fields ───────────────────────────────
            // Each field is applied only if non-null. Null = leave radio alone.
            if (!string.IsNullOrEmpty(memory.Antenna))
            {
                await _catClient.SendCommandAsync($"AN{p1}{memory.Antenna};", "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.AntennaB = memory.Antenna;
                else _radioStateService.AntennaA = memory.Antenna;
            }
            if (!string.IsNullOrEmpty(memory.IfWidthCode) && int.TryParse(memory.IfWidthCode, out int ifw))
            {
                await _catClient.SendCommandAsync(CatCommands.FormatIfWidth(settings.RadioModel, p1, ifw, targetB ? _radioStateService.ModeB : _radioStateService.ModeA), "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.IfWidthB = memory.IfWidthCode;
                else _radioStateService.IfWidthA = memory.IfWidthCode;
            }
            if (memory.IfShiftHz.HasValue)
            {
                int shift = memory.IfShiftHz.Value;
                await _catClient.SendCommandAsync(CatCommands.FormatIfShift(settings.RadioModel, p1, shift), "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.IfShiftB = shift;
                else _radioStateService.IfShiftA = shift;
            }
            if (!string.IsNullOrEmpty(memory.RoofingCode))
            {
                // FTdx10/FT-710/FTX-1 have no CAT roofing filter control; skip silently.
                if (settings.RadioModel is not ("FTdx10" or "FT-710" or "FTX-1"))
                {
                    await _catClient.SendCommandAsync($"RF{p1}{memory.RoofingCode};", "MemRecall", CancellationToken.None);
                    if (targetB) _radioStateService.RoofingFilterB = memory.RoofingCode;
                    else _radioStateService.RoofingFilterA = memory.RoofingCode;
                }
            }
            if (memory.NbOn.HasValue)
            {
                await _catClient.SendCommandAsync($"NB{p1}{(memory.NbOn.Value ? 1 : 0)};", "MemRecall", CancellationToken.None);
                string nbVal = memory.NbOn.Value ? "1" : "0";
                if (targetB) _radioStateService.NbB = nbVal;
                else _radioStateService.NbA = nbVal;
            }
            if (memory.NbLevel.HasValue)
            {
                int nbl = Math.Clamp(memory.NbLevel.Value, 1, 20);
                await _catClient.SendCommandAsync($"NL{p1}{nbl:D3};", "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.NbLevelB = nbl;
                else _radioStateService.NbLevelA = nbl;
            }
            if (!string.IsNullOrEmpty(memory.NrLevel))
            {
                await _catClient.SendCommandAsync($"NR{p1}{memory.NrLevel};", "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.NrB = memory.NrLevel;
                else _radioStateService.NrA = memory.NrLevel;
            }
            if (!string.IsNullOrEmpty(memory.AgcMode))
            {
                await _catClient.SendCommandAsync($"GT{p1}{memory.AgcMode};", "MemRecall", CancellationToken.None);
                if (targetB) _radioStateService.AgcB = memory.AgcMode;
                else _radioStateService.AgcA = memory.AgcMode;
            }
            if (memory.PowerWatts.HasValue)
            {
                int pw = Math.Clamp(memory.PowerWatts.Value, 5, 200);
                await _catClient.SendCommandAsync($"PC{pw:D3};", "MemRecall", CancellationToken.None);
                _radioStateService.Power = pw;
            }
            // Notes are app-side only; not sent to the radio.

            return Ok();
        }

        // ── Save current VFO state as a new memory (with advanced fields) ────
        //
        // Reads the live radio state from RadioStateService so we capture
        // every field at the moment the user clicked "Save to Mem", rather
        // than asking the browser to round up scattered DOM values.
        public class SaveVfoRequest
        {
            public string Label { get; set; } = "";
            public string? Notes { get; set; }
        }

        [HttpPost("save-vfo/{vfo}")]
        public async Task<IActionResult> SaveVfo(string vfo, [FromBody] SaveVfoRequest? request)
        {
            var created = await _memoryService.AddAsync(VfoMemory(vfo, request));
            return Ok(created);
        }

        // The Radio panel's M.STORE: the VFO goes straight into a saved bank,
        // with no load and save of the working list around it.
        [HttpPost("save-vfo/{vfo}/to-bank/{bank}")]
        public async Task<IActionResult> SaveVfoToBank(string vfo, string bank, [FromBody] SaveVfoRequest? request)
        {
            var mem = VfoMemory(vfo, request);
            if (!await _bankService.AddToBankAsync(bank, mem))
                return NotFound(new { error = $"There is no bank called {bank}" });
            return Ok(new { bank, mem.FrequencyHz, mem.Mode, inWorkingList = _bankService.LoadedBank == bank });
        }

        private AppMemory VfoMemory(string vfo, SaveVfoRequest? request)
        {
            bool isA = string.Equals(vfo, "A", StringComparison.OrdinalIgnoreCase);
            return new AppMemory
            {
                Label             = string.IsNullOrWhiteSpace(request?.Label) ? "" : request!.Label.Trim(),
                FrequencyHz       = isA ? _radioStateService.FrequencyA : _radioStateService.FrequencyB,
                Mode              = (isA ? _radioStateService.ModeA : _radioStateService.ModeB) ?? "USB",
                ClarifierOffsetHz = isA ? _radioStateService.ClarifierOffsetA : _radioStateService.ClarifierOffsetB,
                RxClarOn          = _radioStateService.RxClarOn,
                TxClarOn          = _radioStateService.TxClarOn,
                Antenna           = isA ? _radioStateService.AntennaA : _radioStateService.AntennaB,
                IfWidthCode       = isA ? _radioStateService.IfWidthA : _radioStateService.IfWidthB,
                IfShiftHz         = isA ? _radioStateService.IfShiftA : _radioStateService.IfShiftB,
                RoofingCode       = isA ? _radioStateService.RoofingFilterA : _radioStateService.RoofingFilterB,
                NbOn              = (isA ? _radioStateService.NbA : _radioStateService.NbB) == "1",
                NbLevel           = isA ? _radioStateService.NbLevelA : _radioStateService.NbLevelB,
                NrLevel           = isA ? _radioStateService.NrA : _radioStateService.NrB,
                AgcMode           = isA ? _radioStateService.AgcA : _radioStateService.AgcB,
                PowerWatts        = _radioStateService.Power > 0 ? _radioStateService.Power : (int?)null,
                Notes             = request?.Notes,
            };
        }

        // ── Import from Radio ────────────────────────────────────────────────

        public class ImportRequest
        {
            public string Mode { get; set; } = "replace"; // "replace" or "merge"
        }

        [HttpPost("import-radio")]
        [RequestSizeLimit(1_000_000)]
        public async Task<IActionResult> ImportFromRadio(
            [FromBody] ImportRequest request,
            CancellationToken cancellationToken)
        {
            var settings = await _settingsService.GetSettingsAsync();
            if (MemoryCatFormat.HasNoMemoryCommands(settings.RadioModel))
                return Conflict(new { error = NoMemoryCommands });
            bool hasMt = MemoryCatFormat.HasTags(settings.RadioModel);

            // Disable Auto-Information so responses are direct query replies,
            // not unsolicited AI updates that would bypass _pendingResponses.
            await _catClient.SendCommandAsync("AI0;", "MemImport", cancellationToken);
            await Task.Delay(50, cancellationToken);

            var imported = new List<AppMemory>();
            var scan = new ScanCounts(settings.RadioModel);
            var started = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                int lastChannel = MemoryChannelPlanner.LastChannelFor(settings.RadioModel);
                for (int ch = 1; ch <= lastChannel; ch++)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    string channel = MemoryChannelPlanner.CatChannel(ch, settings.RadioModel);

                    // MR{ch}; queries memory data without recalling to VFO.
                    // Format: MR{ch3}{freq9}{clardir1}{claroff4}{rx1}{tx1}{mode1}... (27 chars)
                    // Note: MR{ch}0; is the RECALL command (no response); MR{ch}; is the READ command.
                    // An empty channel's "?;" ends the read at once (SendReadOrRefusalAsync).
                    var mrResp = await _catClient.SendReadOrRefusalAsync($"MR{channel};", "MemImport", cancellationToken, timeoutMs: 500);
                    scan.Note(mrResp);
                    var mr = MemoryCatFormat.ParseMr(mrResp, settings.RadioModel);
                    if (mr == null)
                        continue;

                    string mode = "USB";
                    char mrMode = mr.ModeCode;
                    if (mrMode == 'E' && settings.RadioModel == "FT-991A") mode = "C4FM";
                    else CodeToMode.TryGetValue(mrMode, out mode!);
                    mode ??= "USB";

                    imported.Add(new AppMemory
                    {
                        Channel           = ch,
                        Label             = ch < MemoryChannelPlanner.FirstPmsChannel
                                                ? $"CH{channel}"
                                                : MemoryChannelPlanner.ChannelName(ch),   // the tag replaces it below
                        FrequencyHz       = mr.FrequencyHz,
                        Mode              = mode,
                        ClarifierOffsetHz = mr.ClarifierOffsetHz,
                        RxClarOn          = mr.RxClarOn,
                        TxClarOn          = mr.TxClarOn
                    });
                }

                // Tags via MT{ch}; — the FTDX3000 family has no tag command.
                if (hasMt && imported.Count > 0 && !cancellationToken.IsCancellationRequested)
                    await ReadTags(imported,
                        mayPressVm: !RadioCapabilities.IsFtx1(settings.RadioModel), settings.RadioModel, cancellationToken);
            }
            finally
            {
                // Always re-enable Auto-Information, even if import was cancelled or failed
                await _catClient.SendCommandAsync("AI1;", "MemImport", CancellationToken.None);
            }
            _logger.LogInformation("[Memories] Import read the radio's channels in {Seconds:F1} s: {Scan}",
                started.Elapsed.TotalSeconds, scan);

            if (imported.Count == 0)
                return Ok(new { imported = 0, mode = request.Mode, warning = "No channels found on radio — existing app memories were not changed." });

            if (request.Mode == "replace")
            {
                await _memoryService.ReplaceAllAsync(imported);
                _bankService.ForgetLoadedBank();
                return Ok(new { imported = imported.Count, mode = request.Mode, skipped = 0 });
            }

            // Add: a memory already in the list (same frequency and mode) isn't added again.
            int added = await _memoryService.MergeNewAsync(imported);
            return Ok(new { imported = added, mode = request.Mode, skipped = imported.Count - added });
        }

        // ── Export to Radio ──────────────────────────────────────────────────

        [HttpPost("export-radio")]
        public async Task<IActionResult> ExportToRadio(CancellationToken cancellationToken)
        {
            var settings = await _settingsService.GetSettingsAsync();
            if (RadioCapabilities.IsFtx1(settings.RadioModel))
                return Conflict(new { error = Ftx1NoMemoryWrite });
            if (MemoryCatFormat.HasNoMemoryCommands(settings.RadioModel))
                return Conflict(new { error = NoMemoryCommands });
            bool hasMt = MemoryCatFormat.HasTags(settings.RadioModel);

            // Each memory goes back to its own channel (YWC #678); those with
            // none fill the channels nobody claimed.
            var plan = MemoryChannelPlanner.PlanReplace(_memoryService.GetAll().ToList(),
                MemoryChannelPlanner.LastChannelFor(settings.RadioModel));
            var started = System.Diagnostics.Stopwatch.StartNew();
            var (written, refused) = await WriteAll(plan, hasMt, settings.RadioModel, cancellationToken);
            _logger.LogInformation("[Memories] Export wrote {Written} channels in {Seconds:F1} s, {Refused} refused",
                written, started.Elapsed.TotalSeconds, refused.Count);
            return Ok(new { written, noRoom = plan.NoRoom, refused });
        }

        [HttpPost("export-radio-add")]
        public async Task<IActionResult> ExportToRadioAdd(CancellationToken cancellationToken)
        {
            var settings = await _settingsService.GetSettingsAsync();
            if (RadioCapabilities.IsFtx1(settings.RadioModel))
                return Conflict(new { error = Ftx1NoMemoryWrite });
            if (MemoryCatFormat.HasNoMemoryCommands(settings.RadioModel))
                return Conflict(new { error = NoMemoryCommands });
            bool hasMt = MemoryCatFormat.HasTags(settings.RadioModel);

            // Scan the radio for empty channels. MR{ch}; with a three-digit
            // channel is the READ command; until YWC #678 this scan sent
            // MR{ch}0;, which is the RECALL command and gets no reply, so
            // every channel looked empty and channels in use were
            // overwritten. Auto-Information is off during the scan, as in
            // Import, so the replies come back as answers to the query.
            var emptyChannels = new List<int>();
            var onRadio = new List<(long, char)>();   // channels in use: frequency and mode code
            var all = _memoryService.GetAll().ToList();
            List<AppMemory> memories;
            int skipped;
            var scan = new ScanCounts(settings.RadioModel);
            var started = System.Diagnostics.Stopwatch.StartNew();
            MemoryChannelPlanner.Plan plan;
            await _catClient.SendCommandAsync("AI0;", "MemExportAdd", cancellationToken);
            await Task.Delay(50, cancellationToken);
            try
            {
                for (int ch = MemoryChannelPlanner.FirstChannel; ch <= MemoryChannelPlanner.LastChannelFor(settings.RadioModel); ch++)
                {
                    if (cancellationToken.IsCancellationRequested)
                        return Ok(new { written = 0, noRoom = 0, cancelled = true });

                    var mrResp = await _catClient.SendReadOrRefusalAsync($"MR{MemoryChannelPlanner.CatChannel(ch, settings.RadioModel)};", "MemExportAdd", cancellationToken, timeoutMs: 500);
                    scan.Note(mrResp);
                    var used = MemoryCatFormat.ParseMr(mrResp, settings.RadioModel);
                    if (used == null) emptyChannels.Add(ch);
                    else onRadio.Add((used.FrequencyHz, used.ModeCode));
                }

                // The fast scan takes any "?;" for an empty channel. Before a
                // channel is overwritten, read it again the slow way, which
                // only a real MR reply can answer, so a stray "?;" can never
                // cost a memory. Only the channels about to be written are
                // checked, so this adds little.
                var checkedEmpty = new HashSet<int>();
                while (true)
                {
                    // A memory the radio already holds (same frequency and mode)
                    // is not written again.
                    (memories, skipped) = MemoryChannelPlanner.SkipAlreadyOnRadio(all, onRadio, ModeCodeFor);
                    plan = MemoryChannelPlanner.PlanAdd(memories, emptyChannels, MemoryChannelPlanner.LastChannelFor(settings.RadioModel));
                    var toCheck = plan.Writes.Select(w => w.Channel).Where(c => !checkedEmpty.Contains(c)).ToList();
                    if (toCheck.Count == 0) break;
                    foreach (int ch in toCheck)
                    {
                        var again = await _catClient.SendCommandAsync($"MR{MemoryChannelPlanner.CatChannel(ch, settings.RadioModel)};", "MemExportAdd", cancellationToken, timeoutMs: 500);
                        var inUse = MemoryCatFormat.ParseMr(again, settings.RadioModel);
                        if (inUse == null) checkedEmpty.Add(ch);
                        else
                        {
                            emptyChannels.Remove(ch);
                            onRadio.Add((inUse.FrequencyHz, inUse.ModeCode));
                            _logger.LogWarning("[Memories] Channel {Channel} looked empty in the scan but is in use; not overwritten", ch);
                        }
                    }
                }
            }
            finally
            {
                await _catClient.SendCommandAsync("AI1;", "MemExportAdd", CancellationToken.None);
            }

            var (written, refused) = await WriteAll(plan, hasMt, settings.RadioModel, cancellationToken);
            _logger.LogInformation("[Memories] Export (Add) took {Seconds:F1} s: scan {Scan}; wrote {Written}, {Skipped} already on the radio, {Refused} refused",
                started.Elapsed.TotalSeconds, scan, written, skipped, refused.Count);

            return Ok(new { written, skipped, noRoom = plan.NoRoom, totalEmpty = emptyChannels.Count, refused });
        }

        /// <summary>The mode code Export writes for a memory: USB when its mode has none.</summary>
        private static char ModeCodeFor(AppMemory mem)
            => ModeToCode.TryGetValue(mem.Mode, out char mc) ? mc : '2';

        /// <summary>
        /// True when an MR{ch}; reply means the channel holds nothing: no
        /// reply, a malformed one, or a frequency of zero. The same test
        /// Import uses to skip a channel, so the two always agree.
        /// </summary>
        internal static bool IsEmptyChannelReply(string? mrResp, string? radioModel = null)
            => MemoryCatFormat.ParseMr(mrResp, radioModel) == null;

        /// <summary>
        /// Puts each imported channel's tag in its label. The FTdx101MP
        /// answers MT{ch}; with "?;" while in VFO mode and with the tag in
        /// memory mode (found 2026-12-21; both FTDX101 CAT manuals list MT as
        /// readable and say nothing of this). So on the first refusal this
        /// presses [V/M] (VM;, which every CAT manual's command list gives as
        /// the [V/M] key; some detail pages carry the AM page's heading by
        /// mistake), asks again, and presses [V/M] once more at the end to put
        /// the radio back. A radio that answers in VFO mode is never switched.
        /// Never on the FTX-1: there a bare VM; stores the VFO in a memory channel.
        /// </summary>
        private async Task ReadTags(List<AppMemory> memories, bool mayPressVm, string? radioModel, CancellationToken ct)
        {
            bool switched = false, triedSwitch = false;
            try
            {
                foreach (var m in memories)
                {
                    if (ct.IsCancellationRequested) break;
                    string channel = MemoryChannelPlanner.CatChannel(m.Channel!.Value, radioModel);
                    var reply = await _catClient.SendReadOrRefusalAsync($"MT{channel};", "MemImport", ct, timeoutMs: 500);

                    if (reply == "?" && mayPressVm && !triedSwitch)
                    {
                        triedSwitch = true;
                        try
                        {
                            await _catClient.SendSetAsync("VM;", "MemImport", ct);
                            switched = true;
                            _logger.LogInformation("[Memories] The radio would not give tags in this mode; pressed [V/M] to read them");
                            await Task.Delay(200, ct);
                            reply = await _catClient.SendReadOrRefusalAsync($"MT{channel};", "MemImport", ct, timeoutMs: 500);
                        }
                        catch (CatRejectedException)
                        {
                            _logger.LogInformation("[Memories] The radio refused [V/M] too; tags not read");
                        }
                    }

                    var tag = MemoryTag(reply);
                    if (tag != null) m.Label = tag;
                    else if (reply == null || !reply.StartsWith("MT"))
                        _logger.LogInformation("[Memories] Channel {Channel}: the radio would not give its tag (MT answered {Reply})",
                            channel, reply == null ? "nothing" : $"\"{reply}\"");
                }
            }
            finally
            {
                if (switched)
                {
                    try
                    {
                        await _catClient.SendSetAsync("VM;", "MemImport", CancellationToken.None);
                        _logger.LogInformation("[Memories] Pressed [V/M] again to put the radio back");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "[Memories] Could not press [V/M] to put the radio back after reading tags");
                    }
                }
            }
        }

        /// <summary>
        /// The tag in an MT{ch}; reply, or null if it has none. The tag
        /// starts at character 29 (index 28) and is "up to 12 characters"
        /// (FTDX101 CAT manual). Import used to want the reply padded to the
        /// full 40 and took only 11 characters even then, so on the FTdx101MP
        /// channel 2's tag TEST-14MHz came in as CH002 (2026-12-21).
        /// </summary>
        internal static string? MemoryTag(string? mtResp)
        {
            if (string.IsNullOrEmpty(mtResp) || !mtResp.StartsWith("MT") || mtResp.Length <= 28)
                return null;
            var tag = mtResp.Substring(28, Math.Min(12, mtResp.Length - 28)).TrimEnd(';').Trim();
            return tag.Length == 0 ? null : tag;
        }

        /// <summary>What a memory scan's MR{ch}; reads got back, for the log.</summary>
        internal sealed class ScanCounts(string? radioModel)
        {
            public int InUse, Refused, NoReply;
            public void Note(string? reply)
            {
                if (reply == "?") Refused++;
                else if (string.IsNullOrWhiteSpace(reply)) NoReply++;
                else if (!IsEmptyChannelReply(reply, radioModel)) InUse++;
                else Refused++;
            }
            public override string ToString() =>
                $"{InUse} in use, {Refused} answered empty or \"?;\", {NoReply} gave no answer";
        }

        // Writes every planned memory. The channels that the radio refused
        // (answered "?;") are returned so the page can name them; before,
        // a refused write counted as written.
        private async Task<(int Written, List<int> Refused)> WriteAll(
            MemoryChannelPlanner.Plan plan, bool hasMt, string? radioModel, CancellationToken cancellationToken)
        {
            int written = 0;
            var refused = new List<int>();
            var dial = await ReadMainDial(cancellationToken);
            try
            {
                foreach (var (mem, ch) in plan.Writes)
                {
                    if (cancellationToken.IsCancellationRequested) break;
                    try
                    {
                        await WriteMemoryToChannel(mem, ch, hasMt, radioModel, cancellationToken);
                        written++;
                    }
                    catch (CatRejectedException)
                    {
                        refused.Add(ch);
                    }
                }
            }
            finally
            {
                if (dial != null && plan.Writes.Count > 0)
                    await PutMainDialBack(dial.Value);
            }
            return (written, refused);
        }

        // The FTdx101MP moves VFO A to each channel as it is written
        // (2026-12-21: the radio reported FA for channels 1, 2, 5 and 11 in
        // turn), so Export notes MAIN's frequency and mode first and puts
        // them back after. Only in VFO mode: IF's P7, fifth from the end,
        // is 0 for VFO. In memory mode the radio is left as it ends up.
        private async Task<(string Fa, string Md)?> ReadMainDial(CancellationToken ct)
        {
            try
            {
                var info = (await _catClient.SendReadOrRefusalAsync("IF;", "MemExport", ct, timeoutMs: 500))?.TrimEnd(';');
                if (info == null || !info.StartsWith("IF") || info.Length < 10) return null;
                if (info[^5] != '0')
                {
                    _logger.LogInformation("[Memories] The radio is not in VFO mode, so Export won't put the dial back afterwards");
                    return null;
                }
                var fa = (await _catClient.SendReadOrRefusalAsync("FA;", "MemExport", ct, timeoutMs: 500))?.TrimEnd(';');
                var md = (await _catClient.SendReadOrRefusalAsync("MD0;", "MemExport", ct, timeoutMs: 500))?.TrimEnd(';');
                if (fa == null || !fa.StartsWith("FA") || md == null || !md.StartsWith("MD0")) return null;
                return (fa, md);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "[Memories] Could not read VFO A before Export");
                return null;
            }
        }

        private async Task PutMainDialBack((string Fa, string Md) dial)
        {
            try
            {
                await _catClient.SendSetAsync(dial.Fa + ";", "MemExport", CancellationToken.None);
                await _catClient.SendSetAsync(dial.Md + ";", "MemExport", CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Memories] Could not put VFO A back to {Freq} after Export", dial.Fa);
            }
        }

        // MW and MT are sets: the radio gives no reply when it takes one, so
        // they go by SendSetAsync, which doesn't wait out a read timeout
        // (150 ms each before, about 30 s for 99 memories) and throws
        // CatRejectedException if the radio answers "?;".
        private async Task WriteMemoryToChannel(
            AppMemory mem, int channel, bool hasMt, string? radioModel, CancellationToken cancellationToken)
        {
            await SendWithRetry(MwCommand(mem, channel, radioModel), channel, cancellationToken);
            if (hasMt)
                await SendWithRetry(MtCommand(mem, channel, radioModel), channel, cancellationToken);
        }

        // The FTdx101MP sometimes answers "?;" to a write that comes about
        // 60 ms after the last one, then takes the same command later
        // (2026-12-21: MW and MT refused on some channels, accepted on the
        // rest and on the run before). It looks busy storing the last
        // memory, so a refused write waits and is sent again, twice at most.
        // Sending the same data again is harmless.
        private static readonly int[] RetryDelaysMs = [150, 400];

        private async Task SendWithRetry(string command, int channel, CancellationToken ct)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    await _catClient.SendSetAsync(command, "MemExport", ct);
                    if (attempt > 0)
                        _logger.LogInformation("[Memories] Channel {Channel}: the radio took {Cmd} at try {Try}",
                            channel, command[..2], attempt + 1);
                    return;
                }
                catch (CatRejectedException) when (attempt < RetryDelaysMs.Length)
                {
                    await Task.Delay(RetryDelaysMs[attempt], ct);
                }
            }
        }

        // Channel, frequency, clarifier and mode: the part MW and MT share.
        private static string ChannelHead(AppMemory mem, int channel, string? radioModel)
        {
            char modeCode = ModeCodeFor(mem);
            return MemoryCatFormat.Head(MemoryChannelPlanner.CatChannel(channel, radioModel),
                mem.FrequencyHz, mem.ClarifierOffsetHz, mem.RxClarOn, mem.TxClarOn, modeCode, radioModel);
        }

        // MW ends P7 P8 P9 P9 P10 after the mode: tone off, simplex. P7 is
        // two characters on the FT-991A ("00") and one on every other radio
        // (FTdx101, FTdx10, FT-710, FTDX5000/3000/1200 CAT manuals). The
        // FT-991A layout was sent to all of them, and the FTdx101MP refused
        // every channel with "?;" (2026-12-21).
        internal static string MwCommand(AppMemory mem, int channel, string? radioModel) =>
            $"MW{ChannelHead(mem, channel, radioModel)}{MemoryCatFormat.MwTail(radioModel)};";

        // MT ends P7 P8 P9 P9 P10 P11 and then the 12-character tag, the same
        // on every radio that has it (FT-991A and FTdx101 manuals; the
        // FTdx101MP's MT reply has the tag at index 28). An extra "0" here
        // had pushed the tag one place along.
        internal static string MtCommand(AppMemory mem, int channel, string? radioModel = null)
        {
            string tag = mem.Label.Length > 12 ? mem.Label[..12] : mem.Label.PadRight(12);
            return $"MT{ChannelHead(mem, channel, radioModel)}000000{tag};";
        }

        // ── YWC starter bank (bundled with the app) ──────────────────────────
        //
        // The starter bank is a region-specific set of watering-hole memories
        // (FT8/FT4/SSB/CW/RTTY/beacons) shipped in wwwroot/data/starter-bank-*.json.
        // Three load modes are offered so the user can re-load after deleting
        // entries by accident without losing any customisations they've made:
        //
        //   add-missing  Only add entries whose labels aren't already present.
        //                Preserves edits AND restores deleted entries.
        //   append       Add every entry, even if duplicate labels result.
        //   replace      Wipe all existing memories and load the full bank.
        //                Frontend warns the user before invoking this mode.

        public class StarterBankFile
        {
            [JsonPropertyName("name")]        public string Name { get; set; } = "";
            [JsonPropertyName("description")] public string Description { get; set; } = "";
            [JsonPropertyName("entries")]     public List<AppMemory> Entries { get; set; } = new();
        }

        public class LoadStarterRequest
        {
            public string Mode { get; set; } = "add-missing"; // add-missing | append | replace
        }

        [HttpGet("starter-bank")]
        public async Task<IActionResult> GetStarterBank()
        {
            try
            {
                var bank = await LoadStarterBankFromDiskAsync();
                if (bank == null)
                    return NotFound(new { error = "Starter bank file not found for the current region." });
                return Ok(bank);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load starter bank file");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("starter-bank/load")]
        public async Task<IActionResult> LoadStarterBank([FromBody] LoadStarterRequest? request)
        {
            var mode = (request?.Mode ?? "add-missing").Trim().ToLowerInvariant();
            if (mode != "add-missing" && mode != "append" && mode != "replace")
                return BadRequest(new { error = $"Invalid mode '{mode}'. Expected add-missing, append or replace." });

            StarterBankFile? bank;
            try
            {
                bank = await LoadStarterBankFromDiskAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read starter bank file");
                return StatusCode(500, new { error = $"Failed to read starter bank: {ex.Message}" });
            }
            if (bank == null || bank.Entries.Count == 0)
                return NotFound(new { error = "Starter bank file not found or empty for the current region." });

            // Strip any IDs from the bank entries — IDs are assigned by MemoryService on insert.
            foreach (var e in bank.Entries) { e.Id = 0; e.SortOrder = 0; }

            try
            {
                int added;
                if (mode == "replace")
                {
                    await _memoryService.ReplaceAllAsync(new List<AppMemory>(bank.Entries));
                    _bankService.ForgetLoadedBank();
                    added = bank.Entries.Count;
                }
                else if (mode == "append")
                {
                    await _memoryService.MergeAsync(new List<AppMemory>(bank.Entries));
                    added = bank.Entries.Count;
                }
                else // add-missing
                {
                    var existingLabels = new HashSet<string>(
                        _memoryService.GetAll().Select(m => (m.Label ?? "").Trim()),
                        StringComparer.OrdinalIgnoreCase);
                    var toAdd = bank.Entries
                        .Where(e => !existingLabels.Contains((e.Label ?? "").Trim()))
                        .ToList();
                    if (toAdd.Count > 0)
                        await _memoryService.MergeAsync(toAdd);
                    added = toAdd.Count;
                }

                return Ok(new
                {
                    mode,
                    added,
                    total = bank.Entries.Count,
                    bankName = bank.Name,
                    message = mode switch
                    {
                        "replace"     => $"Replaced all memories with {added} starter-bank entries.",
                        "append"      => $"Added {added} starter-bank entries (duplicates allowed).",
                        _             => added == 0
                            ? "No entries added — all starter-bank entries are already present (matched by label)."
                            : $"Added {added} missing starter-bank entries. Existing entries left untouched."
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to apply starter bank in mode {Mode}", mode);
                return StatusCode(500, new { error = $"Failed to apply starter bank: {ex.Message}" });
            }
        }

        // ── Themed starter banks ─────────────────────────────────────────────
        //
        // Split the bundled region starter bank into themed banks (FT8, FT4,
        // CW, SSB, RTTY, FM) and save each non-empty slice via MemoryBankService.
        // The user then sees them appear in the bank dropdown and can Load any
        // one to replace the current memories with that theme.
        //
        // Entries are tagged to exactly one theme — label-based for the data
        // modes (FT8/FT4), mode-based for the rest. Empty themes are skipped.

        public class CreateThemedBanksRequest
        {
            public bool Overwrite { get; set; } = false;
        }

        [HttpPost("starter-bank/create-themed-banks")]
        public async Task<IActionResult> CreateThemedStarterBanks([FromBody] CreateThemedBanksRequest? request)
        {
            var overwrite = request?.Overwrite ?? false;

            StarterBankFile? bank;
            try
            {
                bank = await LoadStarterBankFromDiskAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read starter bank file for themed split");
                return StatusCode(500, new { error = $"Failed to read starter bank: {ex.Message}" });
            }
            if (bank == null || bank.Entries.Count == 0)
                return NotFound(new { error = "Starter bank file not found or empty for the current region." });

            // Partition each entry into at most one themed bucket. Order
            // matters — FT8/FT4 win over generic SSB even though their CAT
            // mode is DATA-U (USB-side data). RTTY beats CW. FM is last.
            var buckets = new Dictionary<string, List<AppMemory>>
            {
                ["FT8"]  = new(),
                ["FT4"]  = new(),
                ["RTTY"] = new(),
                ["CW"]   = new(),
                ["SSB"]  = new(),
                ["FM"]   = new(),
            };
            foreach (var src in bank.Entries)
            {
                // Fresh AppMemory per bucket so the bank store doesn't share
                // references with each other or with MemoryService.
                var e = new AppMemory
                {
                    Label             = src.Label,
                    FrequencyHz       = src.FrequencyHz,
                    Mode              = src.Mode,
                    ClarifierOffsetHz = src.ClarifierOffsetHz,
                    RxClarOn          = src.RxClarOn,
                    TxClarOn          = src.TxClarOn,
                    Antenna           = src.Antenna,
                    IfWidthCode       = src.IfWidthCode,
                    IfShiftHz         = src.IfShiftHz,
                    RoofingCode       = src.RoofingCode,
                    NbOn              = src.NbOn,
                    NbLevel           = src.NbLevel,
                    NrLevel           = src.NrLevel,
                    AgcMode           = src.AgcMode,
                    PowerWatts        = src.PowerWatts,
                    Notes             = src.Notes,
                };

                var label = (e.Label ?? "").ToUpperInvariant();
                var mode  = (e.Mode  ?? "").ToUpperInvariant();
                if (label.Contains("FT8"))            buckets["FT8"].Add(e);
                else if (label.Contains("FT4"))       buckets["FT4"].Add(e);
                else if (mode.StartsWith("RTTY"))     buckets["RTTY"].Add(e);
                else if (mode.StartsWith("CW"))       buckets["CW"].Add(e);
                else if (mode == "FM")                buckets["FM"].Add(e);
                else if (mode == "USB" || mode == "LSB") buckets["SSB"].Add(e);
                // Anything else (e.g. AM beacons) is intentionally dropped —
                // the themes above cover the everyday operating modes.
            }

            var created = new List<string>();
            var skipped = new List<string>();
            var emptyThemes = new List<string>();
            foreach (var (name, entries) in buckets)
            {
                if (entries.Count == 0) { emptyThemes.Add(name); continue; }
                var wasCreated = await _bankService.CreateBankWithEntriesAsync(name, entries, overwrite);
                if (wasCreated) created.Add(name); else skipped.Add(name);
            }

            return Ok(new
            {
                created,
                skipped,
                emptyThemes,
                totalEntries = bank.Entries.Count,
                regionDescription = bank.Description
            });
        }

        private async Task<StarterBankFile?> LoadStarterBankFromDiskAsync()
        {
            var settings = await _settingsService.GetSettingsAsync();
            // Normalise legacy region names. Pages/Index.cshtml.cs does similar mapping.
            var region = settings.BandPlan switch
            {
                "UK"  => "Region1",
                "USA" => "Region2",
                var v => v
            };
            var filename = region switch
            {
                "Region1" => "starter-bank-region1.json",
                "Region2" => "starter-bank-region2.json",
                "Region3" => "starter-bank-region3.json",
                "Japan"   => "starter-bank-japan.json",
                _          => "starter-bank-region1.json"
            };
            var path = Path.Combine(_env.WebRootPath, "data", filename);
            if (!System.IO.File.Exists(path)) return null;
            var json = await System.IO.File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<StarterBankFile>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        // ── ADIF memory import ─────────────────────────────────────────────
        //
        // Read an ADIF file and turn each unique (frequency, mode) pair into
        // a YWC memory. Many operators already have their favourite
        // frequencies in Log4OM or another logger — this saves them retyping.
        //
        // Strategy:
        //  - Parse all QSO records
        //  - Bucket by (frequency-in-Hz, ywc-mode-string) so duplicates from
        //    multiple QSOs on the same frequency collapse into one memory
        //  - Skip entries whose label already exists in the current memory
        //    list (collision-safe; users can re-import without doubling up)
        //  - Default label: "<freq-MHz> <mode>" (e.g. "14.074 DATA-U")
        //
        // No advanced fields are imported — the ADIF format doesn't carry
        // them. AGC / NB / NR etc. stay null so memory recall leaves the
        // radio's current values alone.

        [HttpPost("import-adif")]
        public async Task<IActionResult> ImportAdif(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded." });

            string content;
            try
            {
                using var sr = new StreamReader(file.OpenReadStream());
                content = await sr.ReadToEndAsync();
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = $"Could not read uploaded file: {ex.Message}" });
            }

            var records = AdifParser.Parse(content);
            if (records.Count == 0)
                return BadRequest(new { error = "No ADIF records found in the file." });

            // Deduplicate by (Hz, ywc-mode) so the same frequency appearing in
            // hundreds of QSOs only produces one new memory.
            var seen = new HashSet<(long, string)>();
            var newMemories = new List<AppMemory>();
            int skippedNoFreq = 0;
            foreach (var r in records)
            {
                var hz = AdifParser.FreqMHzToHz(r.Frequency);
                if (!hz.HasValue) { skippedNoFreq++; continue; }
                var mode = AdifParser.AdifModeToRadioMode(r.Mode);
                if (!seen.Add((hz.Value, mode))) continue;
                newMemories.Add(new AppMemory
                {
                    FrequencyHz = hz.Value,
                    Mode        = mode,
                    Label       = $"{(hz.Value / 1e6).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)} {mode}"
                });
            }

            // Skip any whose label collides with an existing memory — keeps
            // repeat imports idempotent. Comparison is case-insensitive and
            // ignores leading/trailing whitespace.
            var existingLabels = new HashSet<string>(
                _memoryService.GetAll().Select(m => (m.Label ?? "").Trim()),
                StringComparer.OrdinalIgnoreCase);
            var toAdd = newMemories.Where(m => !existingLabels.Contains(m.Label.Trim())).ToList();

            if (toAdd.Count == 0)
            {
                return Ok(new
                {
                    parsed     = records.Count,
                    unique     = newMemories.Count,
                    added      = 0,
                    skippedNoFreq,
                    skippedDuplicateLabel = newMemories.Count,
                    message = $"Read {records.Count} record(s); all {newMemories.Count} unique frequency/mode pairs already exist as memories."
                });
            }

            try
            {
                await _memoryService.MergeAsync(toAdd);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to merge ADIF memories");
                return StatusCode(500, new { error = $"Could not save imported memories: {ex.Message}" });
            }

            return Ok(new
            {
                parsed     = records.Count,
                unique     = newMemories.Count,
                added      = toAdd.Count,
                skippedNoFreq,
                skippedDuplicateLabel = newMemories.Count - toAdd.Count,
                message = $"Imported {toAdd.Count} new memor{(toAdd.Count == 1 ? "y" : "ies")} from {records.Count} ADIF record(s)."
            });
        }
    }
}
