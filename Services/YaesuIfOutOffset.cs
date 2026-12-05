using Yaesu_Web_Control.Models;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Where the dial frequency actually sits in the radio's IF OUT, in Hz —
    /// the C# side of <c>wwwroot/js/sdr/if-out-offset.js</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The radio does not hold its IF OUT still. On top of the fixed 9.005 /
    /// 8.900 MHz (<see cref="RadioCapabilities.SdrIfOutHz"/>) the FTdx101
    /// slides its LO with the DSP filter width, the IF shift and the CW
    /// pitch, so a signal on the dial moves through the SDR's stream as the
    /// operator works the filter. The browser has always corrected its axis
    /// for this; the software-zoom crop in the worker needs the same number
    /// so that a 1 kHz window is cut around the dial and not around a point
    /// up to 1.4 kHz away from it — which is where a 3.5 kHz CW filter puts
    /// it, and is how the dial marker went missing at 1k and 2k on
    /// 2026-09-12.
    /// </para>
    /// <para>
    /// A straight port of <c>loSlideHz</c> in if-out-offset.js, measured on
    /// Colin's FTdx101MP on 2026-09-11 and again, with the sideband taken
    /// into account, on 2026-09-24 (discussion #172) — see
    /// docs/design/sdr-spectrum-axis-investigation.md. The radio holds the
    /// centre of its filter still in the IF OUT, so the slide is that
    /// centre's RF offset from the dial, and it changes sign in a
    /// lower-sideband mode. The two copies are held together by a test
    /// that parses the constants out of the JavaScript
    /// (YaesuIfOutOffsetTests). Change one, and the test says so.
    /// </para>
    /// </remarks>
    public static class YaesuIfOutOffset
    {
        /// <summary>The Yaesu default CW pitch, used when the radio has not said.</summary>
        private const int DefaultCwPitchHz = 700;

        /// <summary>
        /// Audio frequency the SSB passband is centred on, at every DSP width,
        /// and the DATA SHIFT (SSB) menu's default. In DATA-L/U the radio
        /// centres on whatever that menu says instead (measured at 1000 Hz on
        /// 2026-09-24), so DATA uses the value read from the radio and falls
        /// back to this. Must match SSB_CARRIER_POINT_HZ_101 in if-out-offset.js.
        /// </summary>
        public const int SsbCarrierPointHz101 = 1500;

        /// <summary>
        /// RF offset of the RTTY filter centre (mark + shift/2) from the dial,
        /// the same in RTTY-L and RTTY-U. Must match RTTY_CENTRE_HZ_101.
        /// </summary>
        public const int RttyCentreHz101 = -85;

        /// <summary>
        /// The CW slide stops growing at this width. Must match
        /// CW_MAX_SLIDE_WIDTH_HZ_101.
        /// </summary>
        public const int CwMaxSlideWidthHz101 = 3000;

        /// <summary>
        /// How far the radio has slid its LO for the current filter settings,
        /// relative to the narrow-filter, zero-shift case. Zero for a model
        /// with no measured IF OUT.
        /// </summary>
        /// <param name="model">RadioModel string, e.g. "FTdx101MP".</param>
        /// <param name="mode">The radio's mode string, e.g. "CW-U".</param>
        /// <param name="ifWidthHz">DSP width in Hz, or null when unknown.</param>
        /// <param name="ifShiftHz">IF shift in Hz, signed.</param>
        /// <param name="cwPitchHz">CW pitch in Hz; anything not positive falls back to 700.</param>
        /// <param name="dataShiftHz">The DATA SHIFT (SSB) menu (EX010405) in Hz; DATA-L/U only.</param>
        /// <param name="rttyShiftHz">The radio's RTTY SHIFT FREQ in Hz; FT-991A RTTY only.</param>
        /// <param name="dataOffsetHz">The radio's menu 064 OTHER DISP in OTHERS, 0 in PSK; FT-991A DATA only.</param>
        public static int LoSlideHz(string? model, string? mode, int? ifWidthHz, int ifShiftHz, int cwPitchHz,
                                    int dataShiftHz = SsbCarrierPointHz101, IfModeOffsets? offsets = null,
                                    int rttyShiftHz = RttyShiftDefaultHz991, int dataOffsetHz = 0)
        {
            if (model is null || RadioCapabilities.SdrIfOutHz(model, "A") is null) return 0;

            if (model == "FT-991A") return LoSlideHz991A(mode, offsets, ifShiftHz, rttyShiftHz, dataOffsetHz);

            string m     = (mode ?? "").ToUpperInvariant();
            int    pitch = cwPitchHz > 0 ? cwPitchHz : DefaultCwPitchHz;
            int    side  = m is "LSB" or "DATA-L" or "CW-L" or "RTTY-L" ? -1 : 1;

            if (m is "CW-U" or "CW-L")
            {
                // The radio keeps the CW filter's lower edge at or above half
                // the pitch by moving the LO instead of the passband.
                int w = Math.Min(ifWidthHz ?? 0, CwMaxSlideWidthHz101);
                return side * (ifShiftHz + Math.Max(0, (w - pitch) / 2));
            }
            if (m is "DATA-L" or "DATA-U")
                return side * (dataShiftHz + ifShiftHz);
            if (m is "LSB" or "USB")
                return side * (SsbCarrierPointHz101 + ifShiftHz);
            if (m is "RTTY-L" or "RTTY-U")
                return RttyCentreHz101 + side * ifShiftHz;
            if (m.StartsWith("AM", StringComparison.Ordinal))
                return 0;   // centred on the carrier; IF SHIFT does not move it
            // FM / DATA-FM / PSK: shift only — unmeasured there.
            return ifShiftHz;
        }

        /// <summary>
        /// Where the FT-991A's SSB dial sits from the 69.450 MHz tap, in the raw
        /// (unflipped) IF: a signal at the dial frequency appears at IF OUT + 1500 Hz
        /// in USB and IF OUT - 1500 Hz in LSB, the same signs as the FTdx101 (the tap
        /// is spectrally inverted, so the passband runs down from the dial in USB).
        /// Must match
        /// SSB_CARRIER_POINT_HZ_991 in if-out-offset.js.
        /// </summary>
        public const int SsbCarrierPointHz991 = 1500;

        /// <summary>
        /// The radio's own default RTTY SHIFT FREQ, used until the radio has been
        /// asked. Must match RTTY_SHIFT_DEFAULT_HZ_991 in if-out-offset.js.
        /// </summary>
        public const int RttyShiftDefaultHz991 = 170;

        /// <summary>
        /// RTTY-L/U dial offset from IF OUT, the same in both sidebands:
        /// -(shift / 2), so -85 Hz at the default 170 Hz shift (the FTdx101's RTTY
        /// centre is the same). Read on the spectrum at 170, 200, 425 and 850 Hz
        /// (2026-12-06): -85, -106, -215 and -426 Hz, within 6 Hz of the formula.
        /// The shift is the radio's RTTY SHIFT FREQ (menu 100), which the page reads
        /// when RTTY is entered. A box in Settings still overrides it. Must match
        /// rttyOffset991 in if-out-offset.js.
        /// </summary>
        public static int RttyOffset991(int shiftHz) => -((shiftHz > 0 ? shiftHz : RttyShiftDefaultHz991) / 2);

        /// <summary>
        /// How close the SDR's set centre must be to the FT-991A's 69.450 MHz
        /// tap for YWC to treat the SDR as sitting on it. The stock 991A has
        /// no IF OUT, so an SDR set anywhere else (an RF splitter, another
        /// board) keeps the old behaviour: centred on its own set frequency.
        /// Must match IF_TAP_WINDOW_HZ_991 in if-out-offset.js.
        /// </summary>
        public const int IfTapWindowHz991 = 1000000;

        /// <summary>
        /// False only for an FT-991A whose SDR is set away from the tap; every
        /// other measured model always uses its IF OUT.
        /// </summary>
        public static bool IfOutTapInUse(string? model, string vfo, long sdrCentreHz)
        {
            if (model != "FT-991A") return true;
            if (RadioCapabilities.SdrIfOutHz(model, vfo) is not long ifOut) return false;
            return Math.Abs(sdrCentreHz - ifOut) <= IfTapWindowHz991;
        }

        /// <summary>
        /// FT-991A built-in default for the dial's position from IF OUT, by mode,
        /// measured by the owner on the 69.450 MHz tap as raw IF frequencies (not
        /// flipped; above IF OUT is positive, the same signs as the FTdx101 rows
        /// above). DATA-L/U sit on the dial (0) in PSK (menu 062, the factory
        /// setting) and in OTHERS while menu 064 OTHER DISP is 0, whatever 063 PSK
        /// TONE and 065 OTHER SHIFT say (recorded on the IF OUT 2026-12-05). In
        /// OTHERS, 064 moves them 1:1, + in DATA-U and - in DATA-L; <paramref name="dataOffsetHz"/>
        /// is that value (menu 064 in OTHERS, 0 in PSK), which the page reads from
        /// the radio. A box in Settings (<see cref="IfModeOffsets"/>) still wins. CW
        /// sits on the dial whatever menu 059 or the pitch says. These are the
        /// offsets at IF SHIFT 0; <see cref="LoSlideHz"/> adds the shift.
        /// </summary>
        public static int Default991A(string? mode, int rttyShiftHz = RttyShiftDefaultHz991, int dataOffsetHz = 0) =>
            (mode ?? "").ToUpperInvariant() switch
            {
                "LSB" => -SsbCarrierPointHz991,
                "USB" =>  SsbCarrierPointHz991,
                "RTTY-L" or "RTTY-U" => RttyOffset991(rttyShiftHz),
                "DATA-U" =>  dataOffsetHz,
                "DATA-L" => -dataOffsetHz,
                _ => 0,   // CW, AM, FM
            };

        /// <summary>
        /// The dial's position from IF OUT: the mode's offset at IF SHIFT 0
        /// (Settings, else <see cref="Default991A"/>) plus the radio's IF SHIFT,
        /// which moves it 1:1 in the sideband's direction in SSB, CW, DATA and
        /// RTTY and not at all in AM and FM (recorded on the 5 MHz BPM carrier,
        /// 2026-12-06, at +-500 and +-600 Hz; the IF width and CW pitch do not
        /// matter).
        /// </summary>
        private static int LoSlideHz991A(string? mode, IfModeOffsets? offsets, int ifShiftHz, int rttyShiftHz, int dataOffsetHz)
        {
            string m    = (mode ?? "").ToUpperInvariant();
            int    dial = offsets?.For(mode) ?? Default991A(mode, rttyShiftHz, dataOffsetHz);
            int    side = m is "LSB" or "DATA-L" or "CW-L" or "RTTY-L" ? -1 : 1;
            bool   moves = m is "LSB" or "USB" or "DATA-L" or "DATA-U" or "CW-L" or "CW-U" or "RTTY-L" or "RTTY-U";
            return moves ? dial + side * ifShiftHz : dial;
        }

        /// <summary>
        /// The IF frequency the dial sits at in this receiver's IF OUT, for
        /// the radio's current filter state: <see cref="RadioCapabilities.SdrIfOutHz"/>
        /// plus <see cref="LoSlideHz"/>. Null when the model's IF OUT has not
        /// been measured — the caller then centres on the SDR's own tune
        /// frequency, as before. Takes the raw CAT values the state service
        /// holds (SH width code, KP pitch code) so every caller converts them
        /// the same way.
        /// </summary>
        public static long? DialIfHz(string model, string vfo, string? mode, string? ifWidthCode, int ifShiftHz, int cwPitchCode,
                                     int dataShiftHz = SsbCarrierPointHz101, IfModeOffsets? offsets = null,
                                     int rttyShiftHz = RttyShiftDefaultHz991, int dataOffsetHz = 0)
        {
            if (RadioCapabilities.SdrIfOutHz(model, vfo) is not long ifOut) return null;
            int? widthHz = YaesuIfWidth.HzForCode(model, mode, ifWidthCode);
            int  pitchHz = 300 + Math.Clamp(cwPitchCode, 0, 75) * 10;
            return ifOut + LoSlideHz(model, mode, widthHz, ifShiftHz, pitchHz, dataShiftHz, offsets, rttyShiftHz, dataOffsetHz);
        }

        /// <summary>
        /// The IF frequency the spectrum is centred on: the dial
        /// (<see cref="DialIfHz"/>), except in DATA-L and DATA-U, where it is
        /// the centre of the filter, so the signal being read sits in the
        /// middle and a narrow span still shows it (Bruce VK2RT, Discussion
        /// #250, 2026-10-27). The radio holds its filter centre still at the
        /// IF OUT, so in those modes that is the IF OUT itself. Must match
        /// viewOffsetHz in if-out-offset.js, which draws the panes from the
        /// same point. Null when the model's IF OUT has not been measured.
        /// </summary>
        public static long? ViewIfHz(string model, string vfo, string? mode, string? ifWidthCode, int ifShiftHz, int cwPitchCode,
                                     int dataShiftHz = SsbCarrierPointHz101, IfModeOffsets? offsets = null,
                                     int rttyShiftHz = RttyShiftDefaultHz991, int dataOffsetHz = 0)
        {
            // The FTdx101 holds its DATA filter centre still at the IF OUT. The
            // FT-991A has no such measurement, so it views the dial in every mode.
            if (model != "FT-991A" && (mode ?? "").ToUpperInvariant() is "DATA-L" or "DATA-U")
                return RadioCapabilities.SdrIfOutHz(model, vfo);
            return DialIfHz(model, vfo, mode, ifWidthCode, ifShiftHz, cwPitchCode, dataShiftHz, offsets, rttyShiftHz, dataOffsetHz);
        }
    }
}
