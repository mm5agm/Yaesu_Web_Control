import test from 'node:test';
import assert from 'node:assert/strict';
import { columnsOf, copyBins, decodeBinaryFrame, decodeBins } from '../../wwwroot/js/sdr/spectrum-bins.js';

test('decodeBinaryFrame parses 20-byte header and int16 tenths-of-dB', () => {
    const bins = [-1234, -855, 0, -1600, -421];
    const buf = new ArrayBuffer(20 + bins.length * 2);
    const dv = new DataView(buf);
    dv.setUint8(0, 'B'.charCodeAt(0));
    dv.setUint8(1, 1); // rfOrdered = true
    dv.setBigInt64(4, 69_450_000n, true);
    dv.setBigInt64(12, 8_000_000n, true);
    for (let i = 0; i < bins.length; i++) dv.setInt16(20 + i * 2, bins[i], true);

    const frame = decodeBinaryFrame(buf);
    assert.equal(frame.sdrId, 'B');
    assert.equal(frame.rfOrdered, true);
    assert.equal(frame.centreHz, 69_450_000);
    assert.equal(frame.spanHz, 8_000_000);
    assert.ok(frame.bins instanceof Float32Array);
    assert.equal(frame.bins.length, bins.length);
    for (let i = 0; i < bins.length; i++) {
        assert.ok(Math.abs(frame.bins[i] - bins[i] * 0.1) < 1e-5);
    }

    // Reusing the Float32Array buffer preserves the instance
    const again = decodeBinaryFrame(buf, frame.bins);
    assert.equal(again.bins, frame.bins);
});

test('copyBins matches Array slice/reverse without boxing', () => {
    const src = new Float32Array([1.5, -20.2, -95.0, -140.4]);
    const rev = copyBins(src, true);
    assert.ok(rev instanceof Float32Array);
    assert.deepEqual(Array.from(rev), Array.from(src).reverse());

    const fwd = copyBins(src, false, rev);
    assert.equal(fwd, rev);
    assert.deepEqual(Array.from(fwd), Array.from(src));
});

test('columnsOf LUT matches exact 10^(dB/10) power mean within 0.0003 dB (bound 0.00029 dB)', () => {
    const n = 4096;
    const bins = new Float32Array(n);
    for (let i = 0; i < n; i++) {
        // Mix of quantized tenths and arbitrary smoothed fractional values across [-155, -2]
        bins[i] = -155 + (i * 0.0373) % 153;
    }
    const width = 512;
    const res = columnsOf(bins, width);
    assert.ok(res);
    assert.equal(res.peak.length, width);
    assert.equal(res.mean.length, width);

    for (let c = 0; c < width; c++) {
        const a = Math.floor(c * n / width), b = Math.floor((c + 1) * n / width);
        let max = -Infinity, power = 0;
        for (let i = a; i < b; i++) {
            if (bins[i] > max) max = bins[i];
            power += 10 ** (bins[i] / 10);
        }
        const expectedMean = 10 * Math.log10(power / (b - a));
        assert.equal(res.peak[c], max);
        assert.ok(Math.abs(res.mean[c] - expectedMean) < 0.0003,
            `col ${c}: got ${res.mean[c]}, expected ${expectedMean}`);
    }

    // Reusing output buffers preserves both Float32Array instances
    const res2 = columnsOf(bins, width, res);
    assert.equal(res2.peak, res.peak);
    assert.equal(res2.mean, res.mean);
});

test('decodeBins handles base64 int16 payload', () => {
    const bytes = new Uint8Array(4);
    const dv = new DataView(bytes.buffer);
    dv.setInt16(0, -1005, true);
    dv.setInt16(2, -55, true);
    const b64 = Buffer.from(bytes).toString('base64');
    const out = decodeBins(b64);
    assert.ok(Math.abs(out[0] - (-100.5)) < 1e-4);
    assert.ok(Math.abs(out[1] - (-5.5)) < 1e-4);
});

test('narrowband single-bin carrier preserves exact column and peak level after reversal and columnsOf', () => {
    const n = 65536, w = 1865;
    const raw = new Float32Array(n).fill(-110.0);
    const bin = 12345;
    raw[bin] = -35.2;
    const rev = copyBins(raw, true);
    const revBin = n - 1 - bin;
    assert.equal(rev[revBin], raw[bin]);

    const cols = columnsOf(rev, w);
    const expectedCol = Math.floor(revBin * w / n);
    assert.ok(Math.abs(cols.peak[expectedCol] - (-35.2)) < 1e-4);
    // Adjacent columns remain at noise floor
    assert.ok(cols.peak[expectedCol - 1] < -109.9);
    assert.ok(cols.peak[expectedCol + 1] < -109.9);
});
