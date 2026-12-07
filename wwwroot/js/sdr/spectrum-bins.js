// Spectrum frame bins: decoding, reversing, and reducing them to screen columns.

// Precomputed 10^(dB/10) LUT for [-160.0 .. 0.0] dB at 0.1 dB steps (1601 entries).
// Quantized bins sit on the grid (up to float32 rounding); smoothed values are linearly interpolated between
// tenths, which avoids millions of Math.pow calls per second. The interpolation overestimates the power by at most
// (0.1 * ln10 / 10)^2 / 8 = 6.6e-5 (relative), i.e. 0.00029 dB (checked numerically: 0.000288 dB).
const LUT_MIN_DB = -160;
const LUT_STEPS = 1600;
const POW10_LUT = new Float32Array(LUT_STEPS + 1);
for (let i = 0; i <= LUT_STEPS; i++) POW10_LUT[i] = 10 ** ((LUT_MIN_DB + i * 0.1) / 10);

function dbToPower(db) {
    const pos = (db - LUT_MIN_DB) * 10;
    if (pos >= 0 && pos < LUT_STEPS) {
        const i = pos | 0;
        const frac = pos - i;
        return frac === 0 ? POW10_LUT[i] : POW10_LUT[i] + frac * (POW10_LUT[i + 1] - POW10_LUT[i]);
    }
    if (pos === LUT_STEPS) return POW10_LUT[LUT_STEPS];
    return 10 ** (db / 10);
}

// Frames longer than 2048 bins arrive as base64 int16 tenths of a dB (SdrManager.PackBins).
export function decodeBins(bins) {
    if (typeof bins !== 'string') return bins;
    const raw = atob(bins);
    const out = new Float32Array(raw.length >> 1);
    for (let i = 0; i < out.length; i++) {
        const v = raw.charCodeAt(2 * i) | (raw.charCodeAt(2 * i + 1) << 8);
        out[i] = (v << 16 >> 16) * 0.1;
    }
    return out;
}

// Decode a binary /ws/spectrum ArrayBuffer frame:
//   [0] sdrId ('A'/'B'), [1] flags (bit0=rfOrdered), [2..3] reserved,
//   [4..11] centreHz (i64 LE), [12..19] spanHz (i64 LE), [20..] int16 LE tenths-of-dB.
export function decodeBinaryFrame(buf, reusableBins) {
    if (!(buf instanceof ArrayBuffer) || buf.byteLength < 20) return null;
    const dv = new DataView(buf);
    const sdrId = String.fromCharCode(dv.getUint8(0));
    const rfOrdered = (dv.getUint8(1) & 1) !== 0;
    // Safe up to 2^53 Hz (~9 PHz); BigInt avoids 32-bit sign/shift traps.
    const centreHz = Number(dv.getBigInt64(4, true));
    const spanHz = Number(dv.getBigInt64(12, true));
    const count = (buf.byteLength - 20) >> 1;
    const src = new Int16Array(buf, 20, count);
    const bins = (reusableBins instanceof Float32Array && reusableBins.length === count)
        ? reusableBins
        : new Float32Array(count);
    for (let i = 0; i < count; i++) bins[i] = src[i] * 0.1;
    return { sdrId, bins, centreHz, spanHz, rfOrdered };
}

// Copy (and optionally reverse) bins into a Float32Array without boxing into a JS Array.
export function copyBins(src, reverse, dst) {
    const n = src.length;
    const out = (dst instanceof Float32Array && dst.length === n) ? dst : new Float32Array(n);
    if (reverse) {
        for (let i = 0, j = n - 1; i < n; i++, j--) out[i] = src[j];
    } else if (src instanceof Float32Array) {
        out.set(src);
    } else {
        for (let i = 0; i < n; i++) out[i] = src[i];
    }
    return out;
}

// Peak and mean power (dB) of the bins under each of `width` columns; null when there are
// no more bins than columns, which the caller draws bin by bin.
export function columnsOf(bins, width, reuse) {
    const n = bins.length, w = Math.floor(width);
    if (w < 1 || n <= w) return null;
    const peak = (reuse?.peak instanceof Float32Array && reuse.peak.length === w) ? reuse.peak : new Float32Array(w);
    const mean = (reuse?.mean instanceof Float32Array && reuse.mean.length === w) ? reuse.mean : new Float32Array(w);
    const step = n / w;
    for (let c = 0; c < w; c++) {
        const a = Math.floor(c * step), b = Math.floor((c + 1) * step);
        let max = -Infinity, power = 0;
        for (let i = a; i < b; i++) {
            const v = bins[i];
            if (v > max) max = v;
            power += dbToPower(v);
        }
        peak[c] = max;
        mean[c] = 10 * Math.log10(power / (b - a));
    }
    return { peak, mean };
}
