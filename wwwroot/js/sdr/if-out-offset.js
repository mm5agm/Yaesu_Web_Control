// if-out-offset.js — where a signal at the dial frequency actually sits in the
// radio's IF OUT, so the SDR spectrum axis can be drawn in true RF.
//
// The SDR is tuned to a fixed IF centre and the panel labels the bins as RF by
// assuming "centre bin = dial frequency". That is not what the radio does. The
// FTdx101's rear IF OUT is 9.005 MHz for MAIN and 8.900 MHz for SUB, the SDRs
// are parked 5 kHz below each of those so the DC notch stays off the dial,
// and on top of that the radio slides its LO with the DSP filter width, IF
// shift and CW pitch. Measured on Colin's FTdx101MP on 2026-09-11 against
// Radio Scotland's 810 kHz carrier, on both receivers, within 2 Hz at every
// point — see docs/design/sdr-spectrum-axis-investigation.md, "Correction,
// 2026-09-11", and re-measured on 2026-09-24 with the sideband taken
// into account (below).
//
// The result is one number per panel: `true RF = displayed RF + offset`,
// where "displayed" is the naive dial-at-centre reading. The panel adds it to
// every Hz<->pixel mapping and the axis comes out right.
//
// Per-radio numbers, so this stays in this repo and out of core/. Only the
// FTdx101MP is measured; the FTdx101D shares its IF and its manual. Every
// other model returns null, which the panel treats as "no correction".

const IF_OUT_HZ = {
    'FTdx101MP': { A: 9_005_000, B: 8_900_000 },   // operating manual p.17
    'FTdx101D':  { A: 9_005_000, B: 8_900_000 },
    // FT-991A: no IF OUT in stock form; this is the 1st-IF tap of an aftermarket
    // board (FT991A-PAT / PAT-70M), owner-confirmed. Single receiver.
    'FT-991A':   { A: 69_450_000 },
};

// Measured again on 2026-09-24 (discussion #172), with the receiver's own
// audio as ground truth: the 810 kHz carrier's tone in the tap, not its
// expected position. What the radio holds still in its IF OUT is the CENTRE
// OF ITS FILTER, not the dial. So the slide is the RF offset of that centre
// from the dial, and in a lower-sideband mode it is on the other side:
//
//   USB            +(1500 + shift)   the SSB passband is centred on 1500 Hz
//   LSB            -(1500 + shift)   audio at every DSP width, 1100..4000
//   DATA-U / -L    +/-(DS + shift)   DS = the DATA SHIFT (SSB) menu, 1500 default
//   CW-U           +(shift + max(0, (min(width, 3000) - pitch) / 2))
//   CW-L           the mirror of CW-U
//   RTTY-L / -U    -85 -/+ shift     the filter sits on mark + shift/2
//   AM             0                 on the carrier; IF SHIFT does nothing
//
// The 09-11 SSB width table (up to +1650 in both sidebands) is gone: on the
// same radio and the same carrier it no longer describes anything, and its
// single sign is what put LSB signals 2.6 kHz to the right of the dial.
// In DATA-L/U the radio centres on its DATA SHIFT (SSB) menu (EX010405)
// instead of 1500: set to 1000 on 2026-09-24 the slide measured -1003 / +997.
// The page reads it from /api/cat/datashift into the filter state as
// dataShiftHz; 1500 (the menu default) stands in until it arrives.
const SSB_CARRIER_POINT_HZ_101 = 1500;
const RTTY_CENTRE_HZ_101       = -85;
const CW_MAX_SLIDE_WIDTH_HZ_101 = 3000;

// FT-991A, measured by the owner on the 69.450 MHz tap as raw IF frequencies
// (not flipped): a signal at the dial frequency appears at IF OUT +1500 Hz in USB
// and -1500 Hz in LSB, the same signs as the FTdx101 rows above. DATA-U/L are 0 in
// PSK and in OTHERS while menu 064 OTHER DISP is 0, whatever 063 PSK TONE and 065
// OTHER SHIFT say; in OTHERS 064 moves them 1:1, + in DATA-U and - in DATA-L; the
// page reads that value (0 in PSK) from GET /api/cat/datashift as dataOffsetHz.
// CW is 0 whatever menu 059 says, and about
// -(shift / 2) in RTTY-L/U, -85 Hz at the default 170 Hz shift (read on the
// spectrum; the shift is the radio's RTTY SHIFT FREQ, menu 100).
// AM and FM are 0. Must match YaesuIfOutOffset.SsbCarrierPointHz991,
// RttyOffset991 and Default991A. These are the values at IF SHIFT 0: the radio's
// IF SHIFT moves SSB, CW, DATA and RTTY 1:1 in the sideband's direction (slide991A adds it).
const SSB_CARRIER_POINT_HZ_991 = 1500;
// The radio's default RTTY SHIFT FREQ, used until the page has asked the radio.
// Must match YaesuIfOutOffset.RttyShiftDefaultHz991.
const RTTY_SHIFT_DEFAULT_HZ_991 = 170;
// RTTY-L/U dial offset: -(shift / 2). Must match YaesuIfOutOffset.RttyOffset991.
export const rttyOffset991 = shiftHz => -Math.trunc((Number(shiftHz) > 0 ? Number(shiftHz) : RTTY_SHIFT_DEFAULT_HZ_991) / 2);
// An FT-991A SDR more than this far from the 69.450 MHz tap is not on it (the
// stock radio has no IF OUT): no IF correction then. Must match
// YaesuIfOutOffset.IfTapWindowHz991.
const IF_TAP_WINDOW_HZ_991     = 1000000;

// Settings > FT-991A IF OUT offset by mode, as GET /api/sdr/if-mode-offsets
// returns it. Keys: lsb usb dataL dataU rttyL rttyU cwL cwU am fm; null = default.
const OFFSET_KEY_991 = {
    'LSB': 'lsb', 'USB': 'usb', 'DATA-L': 'dataL', 'DATA-U': 'dataU',
    'RTTY-L': 'rttyL', 'RTTY-U': 'rttyU', 'CW-L': 'cwL', 'CW-U': 'cwU',
};

/** The FT-991A dial offset from IF OUT for a mode: the operator's override, else the default. */
export function slide991A(mode, overrides = null, ifShiftHz = 0, rttyShiftHz = RTTY_SHIFT_DEFAULT_HZ_991, dataOffsetHz = 0) {
    const m = (mode || '').toUpperCase();
    const key = OFFSET_KEY_991[m] ?? (m.startsWith('AM') ? 'am' : (m.startsWith('FM') || m === 'DATA-FM') ? 'fm' : null);
    const ov = key ? overrides?.[key] : null;
    let base = 0;
    if (Number.isFinite(ov)) base = ov;
    else if (m === 'LSB') base = -SSB_CARRIER_POINT_HZ_991;
    else if (m === 'USB') base = SSB_CARRIER_POINT_HZ_991;
    else if (m === 'RTTY-L' || m === 'RTTY-U') base = rttyOffset991(rttyShiftHz);
    else if (m === 'DATA-U' || m === 'DATA-L') {
        const d = Number(dataOffsetHz);
        base = Number.isFinite(d) ? (m === 'DATA-U' ? d : -d) : 0;
    }
    // IF SHIFT moves the dial 1:1 in the sideband's direction in SSB, CW, DATA and RTTY; AM and FM ignore it.
    const shift = Number.isFinite(Number(ifShiftHz)) ? Number(ifShiftHz) : 0;
    return IF_SHIFT_MODES_991.has(m) ? base + (LOWER_SIDEBAND.has(m) ? -1 : 1) * shift : base;
}

// Settings > FT-991A IF OUT offsets for the pages whose filter state does not carry
// them (the home page and the Experimental UI read it from the filter scope panel):
// fetched once, the first time an FT-991A slide is asked for. A caller that passes
// its own offsets (the Radio-style page, the spectrum feed) wins.
let pageIfModeOffsets = null;
let pageIfModeOffsetsAsked = false;
function ifModeOffsets991A(given) {
    if (given) return given;
    if (!pageIfModeOffsetsAsked && typeof fetch === 'function') {
        pageIfModeOffsetsAsked = true;
        fetch('/api/sdr/if-mode-offsets')
            .then(x => (x.ok ? x.json() : null))
            .then(d => { if (d && typeof d === 'object') pageIfModeOffsets = d; })
            .catch(() => { /* the built-in defaults stand */ });
    }
    return pageIfModeOffsets;
}

const LOWER_SIDEBAND = new Set(['LSB', 'DATA-L', 'CW-L', 'RTTY-L']);
const IF_SHIFT_MODES_991 = new Set(['LSB', 'USB', 'DATA-L', 'DATA-U', 'CW-L', 'CW-U', 'RTTY-L', 'RTTY-U']);

/**
 * The radio's IF OUT frequency feeding this VFO's SDR, or null when the
 * model has not been measured.
 * @param {string} model  RadioModel string, e.g. "FTdx101MP"
 * @param {string} vfo    "A" or "B"
 * @returns {number|null}
 */
export function ifOutHz(model, vfo) {
    const m = IF_OUT_HZ[model];
    if (!m) return null;
    return m[vfo === 'B' ? 'B' : 'A'] ?? null;
}

/**
 * How far the radio has slid its LO for the current filter settings, in Hz
 * of RF: the offset from the dial of the point the radio holds at its IF
 * OUT frequency. See the table above.
 *
 * FM / DATA-FM / PSK: shift only - unmeasured in those modes.
 *
 * @param {string} model
 * @param {{mode?: string, ifWidthHz?: number, ifShiftHz?: number, cwPitchHz?: number, dataShiftHz?: number, ifModeOffsets?: object, rttyShiftHz?: number, dataOffsetHz?: number}} f
 * @returns {number}
 */
export function loSlideHz(model, f) {
    if (!IF_OUT_HZ[model] || !f) return 0;
    if (model === 'FT-991A') return slide991A(f.mode, ifModeOffsets991A(f.ifModeOffsets), f.ifShiftHz, f.rttyShiftHz, f.dataOffsetHz);
    const mode  = (f.mode || '').toUpperCase();
    const width = Number(f.ifWidthHz);
    const shift = Number.isFinite(Number(f.ifShiftHz)) ? Number(f.ifShiftHz) : 0;
    const pitch = Number(f.cwPitchHz) > 0 ? Number(f.cwPitchHz) : 700;
    const side  = LOWER_SIDEBAND.has(mode) ? -1 : 1;

    if (mode === 'CW-U' || mode === 'CW-L') {
        const w = Number.isFinite(width) ? Math.min(width, CW_MAX_SLIDE_WIDTH_HZ_101) : 0;
        return side * (shift + Math.max(0, (w - pitch) / 2));
    }
    if (mode === 'DATA-L' || mode === 'DATA-U') {
        const ds = Number(f.dataShiftHz);
        return side * ((Number.isFinite(ds) && ds >= 0 ? ds : SSB_CARRIER_POINT_HZ_101) + shift);
    }
    if (mode === 'LSB' || mode === 'USB') {
        return side * (SSB_CARRIER_POINT_HZ_101 + shift);
    }
    if (mode === 'RTTY-L' || mode === 'RTTY-U') {
        return RTTY_CENTRE_HZ_101 + side * shift;
    }
    if (mode.startsWith('AM')) return 0;
    return shift;
}

/**
 * Where the spectrum is centred from the dial, in Hz of RF: the filter's
 * centre in DATA-L and DATA-U, so the signal being read sits in the middle
 * and a narrow span shows it (Bruce VK2RT, Discussion #250, 2026-10-27);
 * 0, the dial, in every other mode and on an unmeasured radio. The SDR's
 * crop is cut round the same point (YaesuIfOutOffset.ViewIfHz).
 *
 * @param {string} model
 * @param {object} filter        see loSlideHz
 * @returns {number}
 */
export function viewOffsetHz(model, filter) {
    const mode = (filter?.mode || '').toUpperCase();
    if (model === 'FT-991A') return 0;   // no held filter centre measured: view the dial
    return mode === 'DATA-L' || mode === 'DATA-U' ? loSlideHz(model, filter) : 0;
}

/**
 * The full axis correction for one panel: `true RF = displayed RF + result`.
 * Null when the radio is unmeasured or the SDR centre is not known yet.
 *
 * @param {string} model
 * @param {string} vfo           "A" or "B"
 * @param {number} sdrCentreHz   the IF frequency the SDR is actually tuned to
 *                               (from the spectrum frame, not the settings —
 *                               the frame says what the worker really did)
 * @param {object} filter        see loSlideHz
 * @returns {number|null}
 */
export function axisOffsetHz(model, vfo, sdrCentreHz, filter) {
    const ifOut = ifOutHz(model, vfo);
    if (ifOut == null) return null;
    const centre = Number(sdrCentreHz);
    if (!(centre > 0)) return null;
    if (model === 'FT-991A' && Math.abs(centre - ifOut) > IF_TAP_WINDOW_HZ_991) return null;
    return (ifOut - centre) + loSlideHz(model, filter);
}
