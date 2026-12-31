// gauges-yaesu.js - the meters a Yaesu has for the Gauges page (core/js/gauges-page),
// and how they read: the same calibration and scales as the Radio page.

import { calibrateNumeric, calibrateSMeterForGauge, loadFromBackend } from '/js/calibration/calibration-engine.js';
import { startGauges } from '/js/gauges-page/gauges-page.js';
import { sMeterText, txMeterFraction } from '/js/radio-panel/panel-math.js';

const S_LABELS = ['S0', 'S1', 'S3', 'S5', 'S7', 'S9', '+20', '+40', '+60'];

/** cfg: { conn, model, dual, limitedCat, maxPowerW, vdd: { min, max }, paTemp } */
export function startYaesuGauges(root, cfg) {
    const sMeter = (id, name, prop) => ({
        id, name, prop, peak: true, labels: S_LABELS, zones: [[0, 'g'], [0.625, 'r']],
        read: raw => ({ f: calibrateSMeterForGauge(raw) / 255, text: sMeterText(calibrateNumeric('SMETER', raw)) }),
    });
    const full = cfg.maxPowerW, { min, max } = cfg.vdd;
    // The PA supply's own voltage: 50 V in the big radios, 13.8 V in the rest.
    const usual = min >= 40 ? 50 : 13.8, along = v => (v - min) / (max - min);
    const main = sMeter('s', cfg.dual ? 'S-meter MAIN' : 'S-meter', 'SMeterA');
    const power = {
        id: 'po', name: 'Power', prop: 'PowerMeter', tx: true, average: 4, rest: '0 W',
        labels: [0, 1, 2, 3, 4].map(i => i * full / 4), zones: [[0, 'g'], [0.75, 'y'], [0.875, 'r']],
        read: raw => { const w = Math.min(full, calibrateNumeric('PWR', raw)); return { f: w / full, text: (full < 100 ? w.toFixed(1) : Math.round(w)) + ' W', value: w }; },
    };
    // Below 1 W the reading means nothing (between CW elements): hold the last.
    const swr = {
        id: 'swr', name: 'SWR', prop: 'SWRMeter', tx: true, average: 3, needs: { id: 'po', min: 1 },
        labels: ['1', '1.5', '2', '3', '∞'], zones: [[0, 'g'], [0.25, 'y'], [0.5, 'r']],
        read: raw => { const x = Math.max(1, calibrateNumeric('SWR', raw)); return { f: txMeterFraction('SWR', x), text: x.toFixed(1) }; },
    };
    const alc = {
        id: 'alc', name: 'ALC', prop: 'ALCMeter', tx: true, rest: '0 %',
        labels: [0, 20, 40, 60, 80, 100], zones: [[0, 'g'], [0.7, 'y'], [0.9, 'r']],
        read: raw => ({ f: raw / 255, text: Math.round(raw / 2.55) + ' %' }),
    };
    const temp = {
        id: 'temp', name: 'PA temp', prop: 'Temperature',
        labels: [0, 20, 40, 60, 80, 100], zones: [[0, 'g'], [0.4, 'y'], [0.6, 'r']],
        read: raw => { if (raw <= 0) return null; const c = calibrateNumeric('TPA', raw); return { f: c / 100, text: Math.round(c) + ' °C' }; },
    };
    const step = max - min > 8 ? 3 : 1, volts = [];
    for (let v = min; v <= max; v += step) volts.push(v);
    // Raw 0 is no reading, and one off the dial is a bad read.
    const vdd = {
        id: 'vdd', name: 'Voltage', prop: 'VDDMeter',
        labels: volts, zones: [[0, 'y'], [along(usual * 0.9), 'g'], [along(usual * 1.04), 'r']],
        read: raw => { const v = calibrateNumeric('VPA', raw); return raw > 0 && v >= min && v <= max ? { f: along(v), text: v.toFixed(1) + ' V' } : null; },
    };
    const id = {
        id: 'id', name: 'Current', prop: 'IDDMeter',
        labels: [0, 5, 10, 15, 20, 25], zones: [[0, 'g'], [0.4, 'y'], [0.8, 'r']],
        read: raw => { const a = Math.max(0, calibrateNumeric('IDD', raw)); return { f: a / 25, text: a.toFixed(1) + ' A' }; },
    };
    const comp = {
        id: 'comp', name: 'Compression', prop: 'CompressionMeter', tx: true, rest: '0 dB',
        labels: [0, 5, 10, 15, 20], zones: [[0, 'g'], [0.25, 'y'], [0.5, 'r']],
        read: raw => { const db = Math.max(0, Math.min(20, calibrateNumeric('Compression', raw))); return { f: db / 20, text: Math.round(db) + ' dB' }; },
    };
    loadFromBackend({ 'S-Meter': ['SMETER', 'SMETER_LABELS'] });
    startGauges(root, {
        conn: cfg.conn,
        keep: 'ywc.gauges',
        title: cfg.model,
        names: cfg.dual ? { A: 'MAIN', B: 'SUB' } : { A: 'A', B: 'B' },
        modeLabel: m => m,
        // The usual ones first. The older CAT reads only signal strength and power.
        gauges: cfg.limitedCat ? [main, power] : [
            main, power, swr, alc, ...(cfg.paTemp ? [temp, vdd] : [vdd]), id, comp,
            ...(cfg.dual ? [sMeter('sub', 'S-meter SUB', 'SMeterB')] : []),
        ],
    });
}
