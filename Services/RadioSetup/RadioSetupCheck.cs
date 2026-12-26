using Yaesu_Web_Control.Services.RadioMenu;
using Yaesu_Web_Control.Services.VoiceKeyer;

namespace Yaesu_Web_Control.Services.RadioSetup
{
    /// <summary>
    /// One line of the Radio setup check, as the page shows it.
    /// State: ok, fix (wrong for WSJT-X), optional (YWC can't tell, or only some
    /// people need it), manual (can't be read just now; Note says why) or unread
    /// (no answer). Want is what "Set it for me" would set.
    /// </summary>
    public sealed record RadioSetupItem(string Id, string Title, string Why, string? Now, string? Want,
        string State, string? Note = null, string? Caution = null);

    /// <summary>What happened to one "Set it for me": the item read again, and the error if it wasn't set.</summary>
    public sealed record RadioSetupResult(RadioSetupItem? Item, string? Error);

    /// <summary>
    /// Reads the few radio menu settings WSJT-X needs, says which are wrong, and
    /// sets one when asked, so nobody has to hunt for them in the radio's menus.
    /// Checking only reads. The same check as Icom Web Control's.
    ///
    /// The items are fixed here and the page only sends an item's name, never a
    /// value. None of them keys the radio, and nothing is set while it is
    /// transmitting. The keying menus (PC KEYING, RPTT SELECT, DATA PTT SELECT)
    /// are left out on purpose: a wrong one can make the radio transmit when a
    /// program opens the port. So are the SSB, AM and FM sound sources: the
    /// Voice Keyer sets those itself for each message and puts them back
    /// (<see cref="PcVoiceModRoute"/>). Every setting is read back after it is set.
    /// </summary>
    public sealed class RadioSetupCheck
    {
        public const string DataSource = "data-source";
        public const string DataPort = "data-port";
        public const string DataFilter = "data-filter";

        /// <summary>FT8 fills about 200 to 3000 Hz of sound. A 2400 Hz filter is usable; narrower than that and WSJT-X misses many stations.</summary>
        public const int EnoughWidthHz = 2400;
        public const int WantWidthHz = 3000;

        private const string ClientId = "RadioSetup";
        private const int Attempts = 3;
        private const int TimeoutMs = 300;
        private const int SetTimeoutMs = 50;

        private readonly ICatClient _cat;
        private readonly RadioStateService _state;
        private readonly string _model;
        private readonly RadioMenuItem? _source;
        private readonly RadioMenuItem? _port;

        public RadioSetupCheck(ICatClient cat, RadioStateService state, string? model)
        {
            _cat = cat;
            _state = state;
            _model = model ?? "";
            var table = RadioMenuCat.TableFor(model);
            // FTdx101, FTdx10: DATA MOD SOURCE and REAR SELECT. FT-710: MOD SOURCE.
            // FT-991A: DATA IN SELECT and DATA PORT SELECT.
            _source = table?.FirstOrDefault(i => i.Group == "MODE PSK/DATA" && i.Function.EndsWith("MOD SOURCE", StringComparison.Ordinal))
                   ?? table?.FirstOrDefault(i => i.Function == "DATA IN SELECT");
            _port = table?.FirstOrDefault(i => i.Group == "MODE PSK/DATA" && i.Function == "REAR SELECT")
                 ?? table?.FirstOrDefault(i => i.Function == "DATA PORT SELECT");
        }

        /// <summary>The items this radio has, in the order they are shown. Empty for a radio YWC can check nothing on.</summary>
        public IReadOnlyList<string> Ids
        {
            get
            {
                var ids = new List<string>();
                if (_source is not null) ids.Add(DataSource);
                if (_port is not null) ids.Add(DataPort);
                if (WidthCode() is not null) ids.Add(DataFilter);
                return ids;
            }
        }

        /// <summary>What was left out, and why. Null when nothing was.</summary>
        public string? LeftOut => _source is null
            ? $"YWC can't read the {_model}'s sound menus, so check on the radio that its data modes take their sound from USB, if it has USB sound."
            : null;

        public async Task<IReadOnlyList<RadioSetupItem>> ReadAllAsync(CancellationToken ct = default)
        {
            var items = new List<RadioSetupItem>();
            foreach (var id in Ids) items.Add(await ReadAsync(id, ct));
            return items;
        }

        private async Task<RadioSetupItem> ReadAsync(string id, CancellationToken ct) => id switch
        {
            DataSource => SourceItem(await ReadMenuAsync(_source!, ct)),
            DataPort => PortItem(await ReadMenuAsync(_port!, ct)),
            _ => await ReadFilterAsync(ct),
        };

        /// <summary>Sets one item to what the check wants, and reads it back.</summary>
        public async Task<RadioSetupResult> SetAsync(string id, CancellationToken ct = default)
        {
            if (!Ids.Contains(id)) return new(null, "That isn't a setting YWC sets on this radio.");
            if (_state.IsTransmitting) return new(null, "The radio is transmitting. Try again when it has stopped.");

            var before = await ReadAsync(id, ct);
            if (before.State == "ok") return new(before, null);
            if (id == DataFilter && before.State == "manual") return await SetFilterFromAnotherModeAsync(before, ct);
            if (before.State is not ("fix" or "optional"))
                return new(before, before.Note ?? "The radio didn't answer, so nothing was sent.");

            try
            {
                if (id == DataFilter)
                {
                    await SendWidthAsync(Mode, ct);
                    await _cat.SendCommandAndDispatchAsync($"SH{P1};", ClientId, ct);   // so the pages show it
                }
                else
                    await SetMenuAsync(id == DataSource ? _source! : _port!, before.Want!, ct);
            }
            catch (CatRejectedException)
            {
                return new(await ReadAsync(id, ct), "The radio refused it.");
            }

            var after = await ReadAsync(id, ct);
            return new(after, Problem(after));
        }

        /// <summary>What to say about an item read back after it was sent. Null when it is right.</summary>
        private static string? Problem(RadioSetupItem after) => after.State switch
        {
            "ok" => null,
            "unread" => "It was sent, but the radio didn't answer when YWC read it back.",
            _ => $"The radio still has {after.Now}.",
        };

        // ── The sound menus ──────────────────────────────────────────────────

        /// <summary>USB where the radio has it as a choice of its own (FT-710); otherwise REAR, and the port item chooses USB.</summary>
        private string SourceWant => PcVoiceModRoute.Wanted(_source!, "USB") is null ? "REAR" : "USB";

        private RadioSetupItem SourceItem(string? raw)
        {
            var now = raw is null ? null : _source!.Decode(raw);
            // The FT-710's AUTO takes the sound from USB when the radio is keyed
            // by CAT, RTS or DTR (its operating manual, MOD SOURCE), which is
            // how WSJT-X keys it.
            bool ok = now == SourceWant || now == "AUTO";
            return SourceWant == "USB"
                ? new(DataSource, _source!.Function,
                    "Where the transmit sound comes from in the data modes. WSJT-X needs USB or AUTO; with MIC the radio transmits no power.",
                    now, "USB", now is null ? "unread" : ok ? "ok" : "fix",
                    Caution: "Leave it if your computer's sound goes in through the radio's RTTY/DATA socket.")
                : new(DataSource, _source!.Function,
                    $"Where the transmit sound comes from in the data modes. WSJT-X needs REAR, the back of the radio; with MIC the radio transmits no power. {_port?.Function} then says which socket.",
                    now, "REAR", now is null ? "unread" : ok ? "ok" : "fix");
        }

        private RadioSetupItem PortItem(string? raw)
        {
            var now = raw is null ? null : _port!.Decode(raw);
            return new(DataPort, _port!.Function,
                "Which socket on the back the data modes take their sound from. WSJT-X through the USB cable needs USB; with DATA the radio transmits no power.",
                now, "USB", now is null ? "unread" : now == "USB" ? "ok" : "fix",
                Caution: "Leave it if your computer's sound goes in through the radio's RTTY/DATA socket, for example from an SCU-17.");
        }

        private async Task<string?> ReadMenuAsync(RadioMenuItem item, CancellationToken ct)
        {
            for (int i = 0; i < Attempts; i++)
            {
                var value = RadioMenuCat.ParseAnswer(item.Address,
                    await _cat.SendCommandAsync(RadioMenuCat.ReadCommand(item.Address), ClientId, ct, TimeoutMs));
                if (value is not null) return value;
            }
            return null;
        }

        private async Task SetMenuAsync(RadioMenuItem item, string want, CancellationToken ct)
        {
            // Read again for the width of the radio's own answer. No answer: nothing is sent.
            if (await ReadMenuAsync(item, ct) is not { } current) return;
            if (PcVoiceModRoute.Wanted(item, want) is not { } step) return;
            if (PcVoiceModRoute.RawFor(item, step.Want, current) is not { } raw) return;
            await _cat.SendCommandAsync(RadioMenuCat.SetCommand(item.Address, raw), ClientId, ct, SetTimeoutMs);
        }

        // ── The filter ───────────────────────────────────────────────────────

        private bool Single => RadioCapabilities.IsSingleReceiver(_model);
        // The receiver in use: on a radio with two, the one the operator has selected.
        private string Receiver => _state.ActiveVfo == 1 ? "B" : "A";
        private string P1 => RadioCapabilities.VfoP1(Single, Receiver);
        private bool IsB => RadioCapabilities.VfoIsB(Single, _state.ActiveVfo, Receiver);
        private string? Mode => IsB ? _state.ModeB : _state.ModeA;

        /// <summary>
        /// The narrowest width in the data modes that is 3000 Hz or more, or the
        /// radio's widest if it has none (2400 Hz on the FTDX3000 family). Null
        /// for a radio whose widths YWC doesn't know.
        /// </summary>
        private int? WidthCode()
        {
            var widths = Enumerable.Range(1, 30)
                .Select(c => (Code: c, Hz: YaesuIfWidth.HzFor(_model, "DATA-U", c)))
                .Where(w => w.Hz is not null).OrderBy(w => w.Hz).ToList();
            if (widths.Count == 0) return null;
            var enough = widths.Where(w => w.Hz >= WantWidthHz).ToList();
            return enough.Count > 0 ? enough[0].Code : widths[^1].Code;
        }

        /// <summary>
        /// The width code from the radio's own answer, SH0018; or SH017; on the
        /// models with no fixed 0. Not from RadioStateService: on a radio with
        /// one receiver that gets it 0.3 s later, so it would be the old width.
        /// </summary>
        private async Task<string?> ReadWidthCodeAsync(CancellationToken ct)
        {
            for (int i = 0; i < Attempts; i++)
            {
                var answer = (await _cat.SendCommandAsync($"SH{P1};", ClientId, ct, TimeoutMs))?.Trim().TrimEnd(';') ?? "";
                if (answer.Length >= 5 && answer.StartsWith("SH" + P1, StringComparison.Ordinal)
                    && int.TryParse(answer[^2..], out var code))
                    return code.ToString();
            }
            return null;
        }

        private async Task<RadioSetupItem> ReadFilterAsync(CancellationToken ct)
        {
            if (Mode is "DATA-U" or "DATA-L") return await ReadFilterInAsync(Mode, ct);
            var want = $"{YaesuIfWidth.HzFor(_model, DataMode, WidthCode()!.Value)} Hz";
            return new(DataFilter, FilterTitle, FilterWhy, null, want, "manual",
                $"The radio is in {(string.IsNullOrEmpty(Mode) ? "another mode" : Mode)}, so YWC can't see the {DataMode} filter yet. Set it for me changes the radio to {DataMode} for a moment, opens the filter if it is too narrow, and changes back. Nothing is transmitted.");
        }

        private const string FilterTitle = "Filter width in the data mode";
        private const string FilterWhy = "WSJT-X decodes everything in about 3000 Hz at once. A narrow filter hides most of the stations. The radio remembers a width for each mode.";

        /// <summary>The filter, with the radio in this data mode now.</summary>
        private async Task<RadioSetupItem> ReadFilterInAsync(string mode, CancellationToken ct)
        {
            const string caution = "This changes the filter of the receiver you are using now, in this mode only.";
            var code = await ReadWidthCodeAsync(ct);
            var want = $"{YaesuIfWidth.HzFor(_model, "DATA-U", WidthCode()!.Value)} Hz";
            if (YaesuIfWidth.HzForCode(_model, mode, code) is int hz)
                return new(DataFilter, FilterTitle, FilterWhy, $"{hz} Hz", want, hz >= EnoughWidthHz ? "ok" : "fix", Caution: caution);
            // Code 0 is the radio's own default for the mode; it doesn't say how wide that is.
            return int.TryParse(code, out var c) && c == 0
                ? new(DataFilter, FilterTitle, FilterWhy, "the radio's default width", want, "optional",
                    "The radio doesn't say how wide its default is, so YWC can't tell if it is wide enough.", caution)
                : new(DataFilter, FilterTitle, FilterWhy, null, want, "unread", Caution: caution);
        }

        private Task SendWidthAsync(string? mode, CancellationToken ct) =>
            _cat.SendSetAsync(CatCommands.FormatIfWidth(_model, P1, WidthCode()!.Value, mode), ClientId, ct);

        // ── The filter, when the radio is in another mode ────────────────────

        private const string DataMode = "DATA-U";
        private const char DataModeCode = 'C';

        /// <summary>MD's P1. On the models with no MD1, MD0 is the VFO the radio is receiving on.</summary>
        private string ModeP1 => RadioCapabilities.ModeIsReceivingVfoOnly(_model) ? "0" : RadioCapabilities.ModeP1(Receiver);

        /// <summary>
        /// The radio keeps a width for each mode, and answers only for the mode
        /// it is in (measured on the FTdx101MP, 2026-12-26). So: DATA-U, look,
        /// open the filter if it is narrow, and back to the operator's mode
        /// whatever happened in between. Once the mode is changed the page
        /// closing doesn't stop it, or the radio would be left in DATA-U.
        /// </summary>
        private async Task<RadioSetupResult> SetFilterFromAnotherModeAsync(RadioSetupItem before, CancellationToken ct)
        {
            string p1 = ModeP1;   // one receiver throughout, even if the operator changes VFO
            var answer = await _cat.SendCommandAsync($"MD{p1};", ClientId, ct, TimeoutMs);
            CatCommands.CheckModeReadback(DataModeCode, answer, _model, out var was);
            if (was is null) return new(before, "The radio didn't say which mode it is in, so nothing was sent.");
            char wasCode = answer![3];

            RadioSetupItem item = before;
            string? error;
            bool back = false;
            try
            {
                if (!await ChangeModeAsync(p1, DataModeCode))
                    error = $"The radio didn't change to {DataMode}.";
                else
                {
                    item = await ReadFilterInAsync(DataMode, CancellationToken.None);
                    if (item.State is "fix" or "optional")
                    {
                        await SendWidthAsync(DataMode, CancellationToken.None);
                        item = await ReadFilterInAsync(DataMode, CancellationToken.None);
                        error = Problem(item);
                    }
                    else error = item.State == "ok" ? null : "The radio didn't answer, so the filter was left as it was.";
                }
            }
            catch (CatRejectedException)
            {
                error = "The radio refused it.";
            }
            finally
            {
                for (int i = 0; i < Attempts && !back; i++) back = await ChangeModeAsync(p1, wasCode);
                // So the pages show the radio's mode and that mode's width.
                await _cat.SendCommandAndDispatchAsync($"MD{p1};", ClientId, CancellationToken.None);
                await _cat.SendCommandAndDispatchAsync($"SH{P1};", ClientId, CancellationToken.None);
            }

            if (!back)
                error = $"{error} The radio didn't go back to {was}: choose {was} again.".TrimStart();
            // Read in DATA-U, so it says so: the radio is in another mode now.
            if (item.Now is not null)
                item = item with { Now = $"{item.Now} in {DataMode}", Note = back ? $"The radio is back in {was}." : null };
            return new(item.State == "ok" ? item : item with { State = "manual", Want = before.Want }, error);
        }

        /// <summary>
        /// Sets the mode and reads it back. The FTdx101MP can answer "?;" and
        /// change all the same (CatController.SetMode), so only the mode read
        /// back counts.
        /// </summary>
        private async Task<bool> ChangeModeAsync(string p1, char code)
        {
            try { await _cat.SendSetAsync($"MD{p1}{code};", ClientId, CancellationToken.None); }
            catch (CatRejectedException) { /* the read-back decides */ }
            for (int i = 0; i < Attempts; i++)
            {
                var answer = await _cat.SendCommandAsync($"MD{p1};", ClientId, CancellationToken.None, TimeoutMs);
                if (CatCommands.CheckModeReadback(code, answer, _model, out _) == CatCommands.ModeWriteOutcome.Applied) return true;
            }
            return false;
        }
    }
}
