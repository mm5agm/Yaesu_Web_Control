namespace Yaesu_Web_Control.Services;

// Capability lookup for per-model behaviour differences. Currently used for
// the dual- vs single-receiver UI decision (RX/TX selectors, S-meter B,
// dual-receiver active-band highlight, PTT placement), but the pattern
// scales: future per-model variations (4 m band availability, max TX power,
// roofing-filter availability) can hang off this same static class.
//
// See docs/decisions/0003-single-vs-dual-receiver-ui.md for the design
// rationale and Jacek SP3L's #34 report that drove it.
//
// Single-receiver is the safe default for unknown models.
public static class RadioCapabilities
{
    // Hardware revision IDs confirmed to reject VT CAT commands despite the
    // model supporting VC Tune in principle. The physical preselector works
    // from the front panel but is not exposed via CAT on these revisions.
    //
    // Confirmed 2026-07-01 by Colin MM5AGM on FTdx101MP ID0682:
    //   VT VCT 0,1,+,0; → ?;?;  (CAT error)
    //   FA; → correct frequency  (serial link otherwise functional)
    //   Firmware: MAIN V01-28 / DISPLAY V01-51 / DSP V01-20 (current / up to date)
    private static readonly HashSet<string> _vcTuneCatBlockedIds = ["0682"];
    /// <summary>
    /// The frequency range the radio can tune, in Hz, as (MinHz, MaxHz).
    /// Used to reject frequencies the radio cannot reach before they are
    /// written to it or shown in the UI.
    ///
    /// This exists because 30 kHz - 75 MHz was hard-coded in three separate
    /// places (CatController's set-frequency endpoints and RigctldServer's
    /// Min/MaxFrequency constants) while a fourth path — the WSJT-X UDP
    /// listener — had no bound at all. That gap is how an out-of-band WSJT-X
    /// on 2 m put 144.174 MHz into VFO A, displayed with band "Unknown", and
    /// sent FA144174000; to a radio that cannot tune it.
    ///
    /// The default is deliberately the previous hard-coded range, so every
    /// model behaves exactly as before unless it is listed here. Only the
    /// FT-991A deviates, because it genuinely reaches VHF/UHF and would be
    /// wrongly rejected by the HF default the moment it is added to the
    /// Settings dropdown.
    ///
    /// Tighten per model only against a manual, and note the trade-off first:
    /// a bound that is too generous merely lets an impossible frequency
    /// through to a radio that will ignore it, but one that is too tight
    /// silently rejects legitimate tuning. Several models are narrower than
    /// the default in reality (the FTDX3000 and FTDX5000 both stop well short
    /// of 75 MHz) — they are left at the default rather than guessed at.
    /// Note also that this is a range, not a coverage map: the FT-991A's
    /// gap between 56 MHz and 108 MHz is not expressed here.
    /// </summary>
    public static (long MinHz, long MaxHz) FrequencyRangeHz(string radioModel) => radioModel switch
    {
        // RX 30 kHz - 56 MHz, 118 - 164 MHz and 420 - 470 MHz.
        "FT-991A" => (30_000, 470_000_000),
        // FTX-1: the CAT manual gives FA as 000030000 - 470000000.
        "FTX-1" => (30_000, 470_000_000),
        // FT-847 RX 100 kHz - 76 MHz, 108 - 174 MHz and 420 - 512 MHz
        // (FT-847 Operating Manual, Specifications).
        "FT-847" => (100_000, 512_000_000),
        // FT-817ND / FT-818ND / FT-857D / FT-897 RX 100 kHz - 56 MHz,
        // 76 - 154 MHz and 420 - 470 MHz (their Operating Manuals, Specifications).
        "FT-817" or "FT-818" or "FT-857" or "FT-897" => (100_000, 470_000_000),
        // FTDX1200 RX 30 kHz - 56 MHz (Operating Manual, Specifications).
        "FTDX1200" => (30_000, 56_000_000),
        _ => (30_000, 75_000_000)
    };

    /// <summary>
    /// The VFOs that can be put on one of the radio's memory channels by its
    /// number: "AB", "A" or none. MC picks the channel and MA; or MB; copies it
    /// to the VFO; the CAT manuals of the radios left out here have no MB. YWC
    /// sends the FTX-1 no MC (see <see cref="Ftx1Cat"/>).
    /// </summary>
    public static string ChannelNumberVfos(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTDX10" or "FT-710" => "AB",
        "FTX-1" => "",
        _ => HasLimitedCat(radioModel) ? "" : "A",
    };

    /// <summary>
    /// True when the radio has the older Yaesu CAT, which reaches frequency,
    /// mode, the S-meter, the PO meter and PTT, and nothing else: no AGC, DSP,
    /// filters, gains, memories, split or menus. The layouts put the
    /// ywc-limited-cat class on the page body for these radios, and
    /// wwwroot/css/limited-cat.css hides every control they cannot reach.
    /// Hidden, not removed, so the page scripts still find their elements.
    /// </summary>
    public static bool HasLimitedCat(string radioModel) => UsesFiveByteCat(radioModel);

    /// <summary>
    /// True when the radio speaks the older five-byte binary CAT, which
    /// <see cref="Ft847CatTransport"/> translates: the FT-847, and the
    /// FT-817, FT-818, FT-857 and FT-897.
    /// </summary>
    public static bool UsesFiveByteCat(string radioModel) =>
        radioModel is "FT-847" or "FT-817" or "FT-818" or "FT-857" or "FT-897";

    /// <summary>
    /// True when the radio records its voice messages from CAT with LM0n; /
    /// LM00; (FTdx101, FTdx10, FT-991A, FTDX3000, FTDX1200 with DVS-6,
    /// FTDX5000). Not the FT-710 or FTX-1, whose LM command is laid out differently,
    /// and not the five-byte CAT radios, which have no LM.
    /// </summary>
    public static bool HasCatVoiceRecording(string radioModel) =>
        radioModel is not ("FT-710" or "FTX-1") && !UsesFiveByteCat(radioModel);

    /// <summary>
    /// True when the radio has the 2 m and 70 cm bands, so the band keys swap
    /// 4 m for 2 m and 70 cm. The FT-991A (CAT manual, BS table) and the
    /// FT-847 (100 W on 160 - 6 m, 50 W on 2 m and 70 cm, no 4 m), and the
    /// FT-817, FT-818, FT-857 and FT-897, which are HF, 6 m, 2 m and 70 cm too.
    /// </summary>
    public static bool HasTwoMetresAndSeventyCm(string radioModel) =>
        radioModel is "FT-991A" or "FTX-1" || UsesFiveByteCat(radioModel);

    /// <summary>
    /// True for the FTX-1 (FTX-1F, and the Optima with its SPA-1 amplifier).
    /// Its CAT looks like the FTdx101's but several commands are laid out
    /// differently, and a few of the FTdx101's do harm there, so everything to
    /// and from it goes through <see cref="Ftx1CatTransport"/>.
    /// </summary>
    public static bool IsFtx1(string? radioModel) => radioModel == "FTX-1";

    /// <summary>
    /// The mode at MD code E, plus any after F: C4FM on the FT-991A, PSK and
    /// the two C4FM modes (codes H and I) on the FTX-1, PSK on the rest.
    /// </summary>
    public static string[] DigitalModes(string? radioModel) => radioModel switch
    {
        "FT-991A" => ["C4FM"],
        "FTX-1"   => ["PSK", "C4FM-DN", "C4FM-VW"],
        _         => ["PSK"]
    };

    /// <summary>
    /// True when <paramref name="hz"/> is within the model's tunable range.
    /// An unknown or not-yet-initialised model falls back to the default
    /// range, which is the behaviour that was in place before this existed.
    /// </summary>
    public static bool IsTunableFrequency(string radioModel, long hz)
    {
        var (minHz, maxHz) = FrequencyRangeHz(radioModel);
        return hz >= minHz && hz <= maxHz;
    }

    /// <summary>
    /// True when the radio has two independent physical receiver chains
    /// (MAIN + SUB), each with its own set of RX controls addressable
    /// separately via CAT (P1=0 for MAIN, P1=1 for SUB on commands like
    /// PA, GT, RA, RG, NR, etc.).
    /// </summary>
    public static bool IsDualReceiver(string radioModel) => radioModel switch
    {
        // FTDX5000 (all variants — 5000/MP/D share the CAT command set) is a
        // true MAIN+SUB dual-receiver radio addressed by P1=0/1 exactly like
        // the FTdx101MP. See docs/design/ftdx5000-dual-receiver-plan.md.
        "FTdx101MP" or "FTdx101D" or "FTDX5000MP" or "FTDX5000D" or "FTX-1" => true,
        _ => false
    };

    /// <summary>
    /// True when the radio has a single physical receiver. VFO A and VFO B
    /// are frequency-and-mode memory slots through which the single
    /// receiver is steered; the radio stores per-VFO RX-control state but
    /// CAT commands always address whichever VFO is currently active
    /// (no P1 band parameter on the receiver-side commands).
    /// </summary>
    public static bool IsSingleReceiver(string radioModel) => !IsDualReceiver(radioModel);

    /// <summary>
    /// True when the radio's USB audio has MAIN on the left channel and SUB on
    /// the right. Measured on an FTdx101MP on 2026-12-17: turning either
    /// receiver's RF gain to 0 silenced its own channel and left the other
    /// alone. The FTdx101D is the same radio at lower power. The FTX-1 is NOT
    /// measured: it is here so its owners can say whether it's right. The
    /// FTDX5000 has no USB audio.
    /// </summary>
    public static bool HasSplitUsbAudio(string? radioModel) =>
        radioModel is "FTdx101MP" or "FTdx101D" or "FTX-1";

    /// <summary>
    /// The radio's maximum TX power in watts. Drives the RF Power slider's
    /// range, the Power meter's dial scale, and the server-side range check in
    /// CatController.SetPower.
    ///
    /// This exists because the same fact was written down in three places that
    /// disagreed. CatController read "FTdx101MP ? 200 : 100"; site.js carried
    /// its own model table (added for #37, when every 100 W radio was falling
    /// through to a 200 W slider); and the Power gauge was hard-coded 0-200 for
    /// every model, so a 100 W radio's needle never left the left-hand half of
    /// the dial. The disagreement was live: the FTDX5000 pair is a 200 W radio
    /// in README.md and USER_MANUAL.md, but CatController's check rejected
    /// anything above 100 W on it while the slider happily offered 200 W.
    ///
    /// Unlike FrequencyRangeHz above, every supported model is listed here
    /// rather than left to a default, because the two plausible defaults are
    /// both wrong for half the range: 200 W re-creates #37 on an unlisted 100 W
    /// radio, and 100 W silently caps an unlisted 200 W one. The default is the
    /// generous 200 W for the same reason given there — a cap that is too high
    /// lets a command through to a radio that will clamp it itself, while one
    /// that is too low blocks legitimate output with no way for the operator to
    /// override it. Add new models to the list rather than relying on it.
    /// </summary>
    public static int MaxPowerWatts(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTDX5000MP" or "FTDX5000D" => 200,
        "FTdx101D" or "FTdx10" or "FT-710" or "FTDX3000" or "FTDX1200" or "FT-991A" or "FTX-1" or "FT-847" or "FT-857" or "FT-897" => 100,
        "FT-817" => 5,
        "FT-818" => 6,
        _ => 200
    };

    /// <summary>
    /// The highest power the radio will put out at <paramref name="hz"/>.
    /// The same as <see cref="MaxPowerWatts"/> except on the FT-991A, which
    /// is a 100 W radio on HF and 6 m but 50 W on 2 m and 70 cm (FT-991A CAT
    /// manual, EX139 / EX140 "144M / 430M TX MAX POWER", 5 ~ 50) and the
    /// FT-847 (Operating Manual: "2m/70cm: 50 Watts"). PC still
    /// takes watts there, so the slider is capped rather than rescaled.
    /// </summary>
    /// The FT-857 and FT-897 drop again to 20 W on 70 cm.
    /// The FTX-1 is 100 W with its SPA-1 amplifier (50 W on 2 m and 70 cm)
    /// and 10 W without; its transport trims the setting when the amplifier is
    /// not there.
    public static int MaxPowerWattsAt(string radioModel, long hz)
    {
        if (radioModel is "FT-857" or "FT-897" && hz >= 400_000_000) return 20;
        return HasTwoMetresAndSeventyCm(radioModel) && hz >= 100_000_000
            ? Math.Min(50, MaxPowerWatts(radioModel))
            : MaxPowerWatts(radioModel);
    }

    /// <summary>
    /// True when the radio has a PA temperature meter, read with RM9. The
    /// FT-991A's RM list stops at 8 (VDD), so polling RM9 there only earns a
    /// "?;" every two seconds. The FTdx10, FT-710 and FTDX5000 gauges were
    /// already hidden on the main page; their polling is left as it was,
    /// because nobody has checked what those radios answer.
    /// </summary>
    public static bool HasPaTemperatureMeter(string radioModel) => radioModel switch
    {
        // FTDX1200: Hamlib lists no temperature meter for it (FTDX1200_LEVELS).
        "FTdx10" or "FT-710" or "FTDX5000MP" or "FTDX5000D" or "FT-991A" or "FTDX1200" or "FTX-1" => false,
        _ when UsesFiveByteCat(radioModel) => false,
        _ => true
    };

    /// <summary>
    /// True when RM9 should be polled for temperature. Only the FT-991A is
    /// excluded; see <see cref="HasPaTemperatureMeter"/> for why the others
    /// still poll.
    /// </summary>
    public static bool PollsTemperature(string radioModel) => radioModel is not ("FT-991A" or "FTDX1200" or "FTX-1") && !UsesFiveByteCat(radioModel);

    /// <summary>
    /// True when the roofing filter can be chosen over CAT (the RF command).
    /// The FT-710, FT-991A and FTX-1 have no RF command; their radios choose the
    /// roofing filter themselves.
    /// </summary>
    public static bool HasRoofingFilterCat(string radioModel) =>
        radioModel is not ("FT-710" or "FT-991A" or "FTX-1") && !UsesFiveByteCat(radioModel);

    /// <summary>
    /// True when split is driven by FT alone (FT2 = TX on A, FT3 = TX on B),
    /// because the radio has no ST command. The FTDX3000 and FT-991A both
    /// lack ST; the FTDX3000 was confirmed in daily use (#78), the FT-991A
    /// is from its CAT manual's command list. The FTX-1 does have ST, but
    /// ST1 moves and locks its transmitter on SUB, so it is never sent.
    /// </summary>
    public static bool SplitViaFtOnly(string radioModel) =>
        radioModel is "FTDX3000" or "FTDX1200" or "FT-991A" or "FTX-1";

    /// <summary>
    /// False when YWC must not switch split on. The FTX-1 has been reported to
    /// start transmitting by itself when its transmitter and the side in use
    /// are different (see <see cref="Ftx1Cat"/>).
    /// </summary>
    public static bool CanSetSplit(string radioModel) => !IsFtx1(radioModel);

    public const string Ftx1SplitMessage =
        "YWC doesn't switch split on for the FTX-1, because the radio can start transmitting by itself. Set split on the radio.";

    public const string Ftx1SingleReceiveMessage =
        "YWC only changes between MAIN and SUB on the FTX-1 in dual receive, because in single receive the radio can start transmitting by itself. Switch the radio to dual receive, or change sides on the radio.";

    /// <summary>
    /// True when CAT can choose which VFO the receiver listens on. The
    /// FTDX3000 does it with FR0 / FR4, the FTdx10 and FT-710 with VS. The
    /// FT-991A has neither (its CAT command list has no FR and no VS); its
    /// only way to listen on B is to swap the VFOs with SV.
    /// </summary>
    /// The FT-847's five-byte CAT reaches the main VFO only. The FT-817,
    /// FT-818, FT-857 and FT-897 are the exception: their transport reads the VFO
    /// from the radio's EEPROM and swaps it with 81, and answers VS like the
    /// FTdx10 does (Ft847Cat.ReadsVfoFromEeprom).
    public static bool CanSelectRxVfo(string radioModel) =>
        radioModel is not "FT-991A" && (!UsesFiveByteCat(radioModel) || Ft847Cat.ReadsVfoFromEeprom(radioModel));

    /// <summary>
    /// Nominal PA supply voltage — what the radio's own VDD meter is aligned
    /// to read. The FTdx101MP runs its 200 W final from an internal 50 V
    /// supply; the FTdx101D runs from the 13.8 V DC input, and the Technical
    /// Supplement's "VDD Meter Adjustment" sets the TFT reading to 50.0 V on
    /// the MP and 13.8 V on the D. The FTDX3000, FTdx10 and FT-710 are 13.8 V
    /// radios too. The FTDX5000's 200 W final is "MOSFET devices operating at
    /// 50 Volts" (its Operating Manual), so it gets the 50 V dial.
    /// </summary>
    public static double PaSupplyVolts(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTDX5000MP" or "FTDX5000D" => 50.0,
        _           => 13.8
    };

    /// <summary>
    /// The VDD gauge's dial, in whole volts: 40–55 V around a 50 V supply,
    /// 10–16 V around 13.8 V. Until #155 every model drew the FTdx101MP's
    /// 40–55 V dial and the orchestrator dropped any raw reading below 175
    /// (~41 V on the MP's table) — which is every reading a 13.8 V radio can
    /// produce — so the FTdx101D's needle sat pinned at 40 V.
    /// </summary>
    public static (int Min, int Max) VddGaugeRange(string radioModel) =>
        PaSupplyVolts(radioModel) >= 40 ? (40, 55) : (10, 16);

    /// <summary>
    /// The FTDX3000 and the FTDX1200 share one CAT command set (Hamlib's
    /// newcat driver takes the same branch for both, and its FTDX1200 width
    /// tables are "shared with FTDX-3000"): eight-digit FA/FB, the FTDX3000
    /// CO layout, FR0/FR4 RX selection, FT-only split, no ST, SD in ms and
    /// the RF set/read code split. Use this wherever the FTDX3000 path is
    /// really about that command set. Where the radios differ (roofing
    /// filters, ANT 3, the EX menu numbers, AM-N, the 9 MHz IF output) test
    /// the model itself.
    /// </summary>
    public static bool IsFtdx3000Family(string? radioModel) =>
        radioModel is "FTDX3000" or "FTDX1200";

    /// <summary>
    /// False for a mode the radio does not have, so the mode menus can leave
    /// it out. The FTDX1200 has no AM-N, no DATA-FM-N and no PSK (Hamlib
    /// FTDX1200_ALL_RX_MODES: AM, CW, CWR, SSB, RTTY, RTTYR, PKTLSB, PKTUSB,
    /// PKTFM, FM, FMN). Every other model keeps the full list.
    /// </summary>
    public static bool HasMode(string? radioModel, string mode) =>
        !(radioModel == "FTDX1200" && mode is "AM-N" or "DATA-FM-N" or "PSK");

    /// <summary>
    /// The antenna jacks the AN command can choose. The FTDX1200 has ANT 1
    /// and ANT 2 only (its CAT manual, and Hamlib refuses ANT 3 for it).
    /// </summary>
    public static string[] AntennaPorts(string? radioModel) =>
        radioModel == "FTDX1200" ? ["1", "2"] : ["1", "2", "3"];

    /// <summary>
    /// True when the radio has more than one antenna jack and YWC should
    /// expose a per-VFO antenna selector. Single-antenna radios get the
    /// selector hidden (Jacek SP3L #34, FTdx10 has one ANT jack — showing
    /// a selector for a control that does nothing is just visual noise).
    /// The FT-710 has one ANT jack too, and neither its CAT manual nor the
    /// FTdx10's lists an AN command at all, so on these models the antenna
    /// is not polled either (MeterPollingService).
    /// </summary>
    public static bool HasAntennaSelector(string radioModel) => radioModel switch
    {
        // The FT-847 has four antenna jacks, but one per band, chosen by the
        // radio; there is nothing to select.
        "FTdx10" or "FT-710" or "FT-991A" or "FTX-1" => false,
        _ when UsesFiveByteCat(radioModel) => false,
        _                     => true
    };

    /// <summary>
    /// True when the radio has a Quick Memory Bank reachable over CAT via the
    /// QI (store) / QR (recall) opcode pair, so YWC can expose Store/Recall
    /// buttons next to the band selector. Every Yaesu model YWC supports has a
    /// QMB, and QI/QR are common across the modern Yaesu CAT reference (both are
    /// documented in the CAT manuals and are in scripts/probe's command sweep).
    ///
    /// NOTE (bench-gate): the exact store/recall behaviour — stack depth and
    /// whether QR cycles through the slots — differs across the line, so QI/QR
    /// should be confirmed against real hardware per model before we rely on it.
    /// Confirmed on: FTdx101MP (Colin MM5AGM, 2026-08-07 — QI/QR reach the rig
    /// and the display shows "QMB", with VM; returning to VFO). The rest remain
    /// enabled on the strength of the shared Yaesu CAT set but are not yet
    /// hardware-verified; narrow this list if any model rejects QI/QR.
    /// </summary>
    public static bool SupportsQmb(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" or "FT-710"
            or "FTDX3000" or "FTDX1200" or "FTDX5000MP" or "FTDX5000D" or "FT-991A" => true,
        _ => false
    };

    /// <summary>
    /// The highest level the SQ (squelch) command takes. The CAT manuals of
    /// the FTdx101, FTdx10, FT-710 and FT-991A give P2 as 000-100; those of
    /// the FTDX3000, FTDX1200, FTDX5000 and FTX-1 give 000-255.
    /// </summary>
    public static int SquelchMax(string? radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" or "FT-710" or "FT-991A" => 100,
        _ => 255
    };

    /// <summary>
    /// True when each receiver can be switched on or muted with FR P1 P2 (its
    /// RX keys). The FTdx101 only. FR means other things elsewhere: on the
    /// FTDX3000 it picks the receive VFO, and on the FTX-1 FR01 is single
    /// receive, where a change of side has been reported to key the radio.
    /// </summary>
    public static bool CanMuteReceivers(string? radioModel) =>
        radioModel is "FTdx101MP" or "FTdx101D";

    /// <summary>
    /// True when the radio has a MAIN VC Tune preselector that can be
    /// controlled via the VT CAT command. Currently limited to the FTdx101
    /// family; all other supported models lack this hardware.
    /// </summary>
    public static bool SupportsVCTuneMain(string radioModel) =>
        radioModel is "FTdx101MP" or "FTdx101D";

    /// <summary>
    /// True when the radio model can optionally have a SUB VC Tune board
    /// fitted (static capability — hardware presence must still be confirmed
    /// at runtime via the P6 field in the VT CAT response).
    /// Only the FTdx101MP supports the SUB VC Tune option; the FTdx101D SUB
    /// receiver does not have a VC Tune capacitor.
    /// </summary>
    public static bool SupportsVCTuneSubStatic(string radioModel) =>
        radioModel == "FTdx101MP";

    /// <summary>
    /// True when the hardware revision reported by the ID; CAT command supports
    /// VC Tune control over CAT. Returns false for hardware revisions confirmed
    /// to reject VT frames (see <see cref="_vcTuneCatBlockedIds"/>).
    /// Also returns false for a null or empty ID (conservative default — ID is
    /// populated from the ID; response during init; until that arrives treat as
    /// not supported so no VT commands are sent prematurely).
    /// </summary>
    public static bool SupportsVCTuneCat(string? hardwareId) =>
        !string.IsNullOrEmpty(hardwareId) && !_vcTuneCatBlockedIds.Contains(hardwareId);

    /// <summary>
    /// True when the radio's own spectrum scope can be driven over CAT with the
    /// SS command, so YWC can change what the radio's front-panel display shows
    /// (span, 3DSS vs waterfall, fix/centre/cursor, hold, marker).
    ///
    /// This is deliberately not the same question as "does YWC show a spectrum
    /// for this radio" — that is YWC's own SDR panel, which is unrelated
    /// hardware. See docs/design/scope-control-via-cat.md.
    ///
    /// Confirmed on FTdx101MP (Colin MM5AGM, 2026-08-15): all nine SS
    /// sub-commands answered a Read, and Set frames for SPAN, HOLD and MARKER
    /// were written and read back on both MAIN and SUB
    /// (scripts/probe/ss-probe.ps1 and ss-write-probe.ps1).
    ///
    /// FTdx10 is enabled on the strength of the same documented SS table as the
    /// 101 (P1 fixed at 0; HOLD present; L/N/S sizes) so Radio Display can drive
    /// the captured TFT. FT-710 stays gated: its size labels and SPEED STOP are
    /// different, and nobody has run ss-write-probe.ps1 on one yet. Enabling a
    /// model here is a one-line change once that probe has been reported.
    ///
    /// Excluded, and not by oversight: the FTDX3000 has no SS command at all —
    /// its scope lives in EX menu items 124-148, which is writing configuration
    /// rather than operating a control — and the FTDX5000 has only a DP
    /// display-page selector.
    /// </summary>
    public static bool SupportsSpectrumScopeCat(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" => true,
        _ => false
    };

    /// <summary>
    /// True when the scope supports HOLD (freeze the trace) via SS P2=8.
    /// The FT-710's SS sub-command list genuinely stops at 7 — it has fewer
    /// functions, not a gap in its manual — so the Hold button is hidden there
    /// rather than sent and silently ignored.
    ///
    /// The FT-710 row stays listed here even though SupportsSpectrumScopeCat
    /// gates it off today. That is not an inconsistency to tidy up: this table
    /// is manual-derived knowledge worth keeping, and it is never consulted
    /// unless the gate above lets the model through.
    /// </summary>
    public static bool SupportsScopeHold(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" => true,
        _ => false
    };

    /// <summary>
    /// True when the radio has two independently-configurable scopes addressed
    /// by SS P1 (0 = MAIN, 1 = SUB), so the UI needs a MAIN/SUB selector.
    /// Proven on the FTdx101MP by reading both at once: MAIN answered span=1 MHz
    /// mode=W/F CURSOR (L) while SUB answered span=500 kHz mode=3DSS FIX.
    /// On every other model SS P1 is documented as "0: (Fixed)".
    /// </summary>
    public static bool HasPerReceiverScopes(string radioModel) =>
        radioModel is "FTdx101MP" or "FTdx101D";

    /// <summary>
    /// True when the scope has a second colour palette drawn across the IF
    /// filter passband, set by SS P2=3 P4 (palette 1-7) and P5 (on/off).
    ///
    /// Only the FTdx101 has it. The FTDX10 CAT manual documents SS P2=3 as
    /// P3 = "0: COLOR-1 - A: COLOR-11 (DIRECT SAMPLING)" with "P4 - P7: 0:
    /// Fixed", and its operating manual describes COLOR as choosing from 11
    /// types for the direct sampling trace only. Fabio Valente confirmed on
    /// his own FtdX10 that the radio shows no narrow-band region at all
    /// (#120). So on an FtdX10 the NB Col row would be writing non-zero into
    /// two parameters the manual fixes at zero -- which is why this is gated
    /// rather than sent and left to be ignored.
    ///
    /// _sendColor falls back to '0' for both axes when the row is hidden, so
    /// the plain Color buttons still emit exactly what the manual specifies.
    /// </summary>
    public static bool SupportsScopeNarrowBandColor(string radioModel) =>
        radioModel is "FTdx101MP" or "FTdx101D";

    /// <summary>
    /// The size variants of the waterfall scope modes, in SS P2=6 value order.
    ///
    /// The FTdx101 and FTdx10 offer three (Large / Normal / Small); the FT-710
    /// offers two, and calls them something else entirely (Expand / Normal).
    /// Same command, same value positions, different vocabulary and different
    /// length — so this must stay a per-model list. Do not be tempted to
    /// collapse it into one shared enum: on the FT-710 the third slot of each
    /// group (values 5, 8 and the one after B) is documented as "-", i.e. it
    /// does not exist, and sending it would be a guess.
    ///
    /// Returns an empty array for models with no CAT scope control.
    /// The FT-710 row is retained while SupportsSpectrumScopeCat gates that
    /// model off — see the note there before deleting it.
    /// </summary>
    public static string[] ScopeSizeLabels(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" => ["L", "N", "S"],
        "FT-710"                              => ["Expand", "Normal"],
        _                                     => []
    };

    /// <summary>
    /// FFT SPEED labels for SS P2=0, in value order. The FT-710 adds STOP (5);
    /// FTdx101 and FTdx10 stop at FAST3 (4). Empty when the model has no CAT
    /// scope control.
    /// </summary>
    public static string[] ScopeSpeedLabels(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" => ["SLOW1", "SLOW2", "FAST1", "FAST2", "FAST3"],
        "FT-710"                              => ["SLOW1", "SLOW2", "FAST1", "FAST2", "FAST3", "STOP"],
        _                                     => []
    };

    /// <summary>
    /// True when SS P2=7 (AF-FFT ATT, OSC ATT, OSC timebase) is documented.
    /// This does not toggle MULTI — it only sets the attenuators/timebase that
    /// apply while MULTI is already showing on the TFT.
    /// </summary>
    public static bool SupportsScopeAfFft(string radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D" or "FTdx10" or "FT-710" => true,
        _ => false
    };

    /// <summary>
    /// False when the radio ignores SS reads. The FTDX10 sends nothing back
    /// for any of SS00; to SS08;, not even "?;", though SS writes work
    /// (Eugene YO9VA, ACC #83). Asking costs a timeout and a retry for every
    /// setting, so YWC doesn't ask.
    /// </summary>
    public static bool AnswersScopeReads(string radioModel) => radioModel != "FTdx10";

    /// <summary>
    /// True when CAT can toggle the radio's MULTI layout (scope + oscilloscope
    /// + AF-FFT). No supported model exposes this: searched CAT manuals, EX
    /// DISPLAY/SCOPE menus, Hamlib, and this repo's mnemonic sweep. Kept as a
    /// flag so a later probe that finds a real frame can enable the button
    /// without a UI rewrite.
    /// </summary>
    public static bool SupportsScopeMulti(string radioModel)
    {
        _ = radioModel;
        return false;
    }

    /// <summary>
    /// Returns the P1 character for a per-VFO CAT command, given the
    /// user's (or voice command's) targeted receiver ("A" or "B"). On
    /// single-receiver radios always "0" -- the firmware hard-codes that
    /// position and rejects P1=1; on dual-receiver "0" for A, "1" for B.
    /// Shared by CatController (mouse/keyboard input) and IntentDispatcher
    /// (voice input) so the routing rule lives in exactly one place.
    ///
    /// Do not use this for MD (operating mode). Mode is per-VFO at CAT
    /// level on every supported model — see <see cref="ModeP1"/>.
    /// </summary>
    public static string VfoP1(bool isSingleReceiver, string receiver) =>
        isSingleReceiver
            ? "0"
            : (receiver.Equals("B", StringComparison.OrdinalIgnoreCase) ? "1" : "0");

    /// <summary>
    /// P1 for the MD (operating mode) command. Unlike receive-controls
    /// (GT, PA, SH, CO, …) whose P1 is 0-Fixed on single-receiver radios,
    /// MD is documented on the FTdx10 (and the rest of the family) as
    /// 0 = MAIN / VFO-A, 1 = SUB / VFO-B. VFO A and VFO B are
    /// frequency-and-mode memory slots even when there is only one
    /// physical receiver, so the inactive VFO's mode is independently
    /// addressable — the same way FA/FB address frequency.
    ///
    /// Using <see cref="VfoP1"/> here would send MD0 for both panels on
    /// an FTdx10 and change the active VFO's mode when the operator
    /// edited the inactive one.
    /// </summary>
    public static string ModeP1(string receiver) =>
        receiver.Equals("B", StringComparison.OrdinalIgnoreCase) ? "1" : "0";

    /// <summary>
    /// True where MD has no VFO-B form: the FTDX3000, FTDX1200 and FT-991A
    /// CAT manuals give MD's P1 as "0: Fixed" / "0: MAIN RX". MD0 there
    /// reads and sets the VFO the radio is receiving on, and MD1 is refused,
    /// so the other VFO's mode comes from OI (P6). On these models a mode
    /// change for the VFO the radio is not receiving on cannot be sent
    /// (D#673: "Switch VFO B to CW" answered HTTP 502 on an FTDX3000).
    /// </summary>
    public static bool ModeIsReceivingVfoOnly(string? radioModel) =>
        radioModel is "FTDX3000" or "FTDX1200" or "FT-991A";

    /// <summary>
    /// Returns true if the per-VFO state write should target *B (vs *A) for
    /// a targeted receiver. On single-receiver radios the change always
    /// applies to whichever VFO is currently active -- the targeted panel
    /// is a hint, not an addressable target -- so this mirrors
    /// <paramref name="activeVfo"/> (0 = A, 1 = B). On dual-receiver radios
    /// the target wins outright.
    ///
    /// Do not use this for MD state writes. Mode follows the requested
    /// VFO, not the active one — see <see cref="ModeP1"/>.
    /// </summary>
    public static bool VfoIsB(bool isSingleReceiver, int activeVfo, string receiver) =>
        isSingleReceiver
            ? activeVfo == 1
            : receiver.Equals("B", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The frequency the VFO A / VFO B SDR should be tuned to by default,
    /// i.e. where the radio's IF OUT for that receiver actually sits.
    ///
    /// The FTdx101's two IF OUT jacks are on different frequencies. The
    /// operating manual (p.17) gives MAIN as 9.005 MHz and SUB as 8.900 MHz,
    /// and I measured both on 2026-09-11 with a 100 kW MW carrier as the
    /// ruler: with the SDR at 9.000 MHz the MAIN trace reads 5.06 kHz low
    /// and the SUB trace reads 100 kHz high. A single shared setting had the
    /// VFO B SDR showing a slice of band 100 kHz above the SUB dial.
    ///
    /// The defaults sit 5 kHz BELOW each IF centre, not on it. That is what
    /// the long-standing 9,000,000 MAIN value always did, and it keeps the
    /// SDR's DC notch off the dial; the remaining 5 kHz is corrected in the
    /// browser, not here. Both receivers get the same gap so the two panels
    /// behave identically. See docs/design/sdr-spectrum-axis-investigation.md.
    ///
    /// Only the FTdx101MP has been measured. Every other model falls back to
    /// 9 MHz for both VFOs, which is what they had before this existed.
    /// </summary>
    public static long DefaultSdrCentreHz(string radioModel, string vfo) => (radioModel, vfo.ToUpperInvariant()) switch
    {
        ("FTdx101MP" or "FTdx101D", "B") => 8_895_000,   // IF OUT (SUB) 8.900 MHz
        ("FT-991A", _)                   => 69_445_000,  // 69.450 MHz tap (FT991A-PAT / PAT-70M), 5 kHz below as above
        _                                => 9_000_000,   // IF OUT (MAIN) 9.005 MHz, and the pre-split default
    };

    /// <summary>
    /// The frequency in the SDR's stream that corresponds to the dial — the
    /// radio's IF OUT centre for this receiver — or null where it has not
    /// been measured. The narrow software-zoom spans crop the SDR's stream
    /// around this point rather than around the SDR's own tune frequency:
    /// the two differ by 5 kHz on the FTdx101 (see
    /// <see cref="DefaultSdrCentreHz"/>), which is twice a 2.5 kHz span, so
    /// centring the crop on the SDR would put the dial off the picture.
    /// Null makes the caller fall back to the SDR's tune frequency, which is
    /// what an unmeasured model always displayed.
    /// </summary>
    public static long? SdrIfOutHz(string radioModel, string vfo) => (radioModel, vfo.ToUpperInvariant()) switch
    {
        ("FTdx101MP" or "FTdx101D", "B") => 8_900_000,   // IF OUT (SUB), measured 2026-09-11
        ("FTdx101MP" or "FTdx101D", _)   => 9_005_000,   // IF OUT (MAIN), measured 2026-09-11
        // The stock FT-991A has no IF OUT. This is the 1st-IF tap added by an
        // aftermarket board (FT991A-PAT / PAT-70M); the owner confirmed 69.450 MHz.
        ("FT-991A", _)                   => 69_450_000,
        _                                => null,
    };
}
