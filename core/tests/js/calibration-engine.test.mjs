// First JS tests in the shared core. calibration-engine.js is a pure-function
// ES module — no DOM, no radio, no I/O in its core path — which is why it and
// AdifParser were chosen as Phase 2's first tenants (see the shared-core plan).
//
// The engine imports its per-radio numbers from a sibling `calibration-tables.js`
// that the core deliberately does NOT ship (each app owns its own). So each test
// stages a fresh copy of the engine next to a fixture tables module in a temp
// dir and imports that — which is exactly how each app composes the shared
// engine with its own tables at runtime. Staging fresh per test also isolates
// the engine's module-level `tables` state, so loadFromBackend mutations in one
// test can't leak into another.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"
// (the bare directory form fails on Node 24 under Windows - it tries to load
//  the directory itself as a module.)

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, copyFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const ENGINE_SRC = new URL('../../js/calibration/calibration-engine.js', import.meta.url);

// A small, predictable set of tables. Values are chosen so interpolation and
// clamping give round numbers the assertions can state exactly.
const FIXTURE_TABLES = `export const defaultTables = {
    PWR:    [ { raw: 0, value: 0 }, { raw: 100, value: 50 }, { raw: 200, value: 100 } ],
    SMETER: [ { raw: 0, value: 0 }, { raw: 120, value: 9  }, { raw: 255, value: 60  } ],
    SMETER_LABELS: [
        { raw: 0,   label: 'S0'  },
        { raw: 120, label: 'S9'  },
        { raw: 255, label: '+60' }
    ]
};
`;

// The engine keeps its live tables on globalThis so every copy of the module
// on a page shares them. Each test starts from the defaults by clearing them.
const SHARED_TABLES = Symbol.for('rwc.calibration.tables');

// Stage a fresh, isolated engine instance next to the fixture tables.
function freshEngine({ keepTables = false } = {}) {
    if (!keepTables) delete globalThis[SHARED_TABLES];
    const dir = mkdtempSync(join(tmpdir(), 'rwc-caleng-'));
    writeFileSync(join(dir, 'package.json'), '{"type":"module"}');
    writeFileSync(join(dir, 'calibration-tables.js'), FIXTURE_TABLES);
    copyFileSync(ENGINE_SRC, join(dir, 'calibration-engine.js'));
    return import(pathToFileURL(join(dir, 'calibration-engine.js')).href);
}

// ---- calibrateNumeric ----

test('calibrateNumeric returns exact table points', async () => {
    const { calibrateNumeric } = await freshEngine();
    assert.equal(calibrateNumeric('PWR', 0), 0);
    assert.equal(calibrateNumeric('PWR', 100), 50);
    assert.equal(calibrateNumeric('PWR', 200), 100);
});

test('calibrateNumeric interpolates between points', async () => {
    const { calibrateNumeric } = await freshEngine();
    assert.equal(calibrateNumeric('PWR', 50), 25);   // halfway 0..100 -> 0..50
    assert.equal(calibrateNumeric('PWR', 150), 75);  // halfway 100..200 -> 50..100
});

test('calibrateNumeric clamps outside the table range', async () => {
    const { calibrateNumeric } = await freshEngine();
    assert.equal(calibrateNumeric('PWR', -10), 0);
    assert.equal(calibrateNumeric('PWR', 999), 100);
});

test('calibrateNumeric falls back to identity for an unknown meter', async () => {
    const { calibrateNumeric } = await freshEngine();
    assert.equal(calibrateNumeric('NOT_A_METER', 42), 42);
});

// ---- calibrateSMeterLabel (snap to nearest lower-or-equal) ----

test('calibrateSMeterLabel snaps down to the nearest label', async () => {
    const { calibrateSMeterLabel } = await freshEngine();
    assert.equal(calibrateSMeterLabel(0), 'S0');
    assert.equal(calibrateSMeterLabel(119), 'S0');  // just below the S9 point
    assert.equal(calibrateSMeterLabel(120), 'S9');
    assert.equal(calibrateSMeterLabel(255), '+60');
});

// ---- above S9 the scale is dB: 9..10 stands for the first 10 dB ----

// The IC-7100's shipped points (Toine, IWC D#318).
const IC7100 = [[0, 'S0'], [13, 'S1'], [40, 'S3'], [67, 'S5'], [93, 'S7'], [120, 'S9'], [161, '+20'], [201, '+40'], [241, '+60']];
async function engineWith(points) {
    const engine = await freshEngine();
    const original = globalThis.fetch;
    globalThis.fetch = async () => ({ ok: true, json: async () => ({ 'S-Meter': points.map(([Raw, Radio]) => ({ Raw, Radio })) }) });
    try { assert.equal(await engine.loadFromBackend({ 'S-Meter': ['SMETER', 'SMETER_LABELS'] }), true); }
    finally { globalThis.fetch = original; }
    return engine;
}
const near = (a, b, msg) => assert.ok(Math.abs(a - b) < 1e-9, `${msg ?? ''} ${a} vs ${b}`);

test('just over S9 reads as a few dB, not eleven', async () => {
    const { calibrateNumeric } = await engineWith(IC7100);
    near(calibrateNumeric('SMETER', 128), 9 + (8 / 41 * 20) / 10);      // S9+3.9
    near(calibrateNumeric('SMETER', 140.5), 10);                        // halfway to +20 is +10
    near(calibrateNumeric('SMETER', 192), 20 + 31 / 40 * 20);           // S9+35.5
    for (const [raw, label] of IC7100)
        near(calibrateNumeric('SMETER', raw), Number(label.replace('S', '')), label);
});

test('the reading never falls as the signal rises, with or without an S9 or +10 point', async () => {
    const has = l => IC7100.filter(([, n]) => n !== l);
    const tables = [IC7100, has('S9'), [...IC7100.slice(0, 6), [138, '+10'], ...IC7100.slice(6)]];
    for (const points of tables) {
        const { calibrateNumeric, calibrateSMeterForGauge } = await engineWith(points);
        for (let raw = 1; raw <= 255; raw++) {
            assert.ok(calibrateNumeric('SMETER', raw) >= calibrateNumeric('SMETER', raw - 1), 'reading at ' + raw);
            assert.ok(calibrateSMeterForGauge(raw) >= calibrateSMeterForGauge(raw - 1), 'needle at ' + raw);
        }
    }
});

test('the Classic needle over S9 is where it was: even in dB', async () => {
    const { calibrateSMeterForGauge } = await engineWith(IC7100);
    near(calibrateSMeterForGauge(140.5), (159.375 + 191.25) / 2);
    near(calibrateSMeterForGauge(161), 191.25);
    near(calibrateSMeterForGauge(181), (191.25 + 223.125) / 2);
});

test('sMeterScalePoints gives each label at its own raw value', async () => {
    const { sMeterScalePoints } = await engineWith(IC7100);
    assert.deepEqual(sMeterScalePoints(), IC7100.map(([raw, label]) => ({ raw, label })));
});

// ---- calibrateSMeterForGauge (S-unit -> static gauge needle position) ----

test('calibrateSMeterForGauge maps calibrated S-units onto the static dial', async () => {
    const { calibrateSMeterForGauge } = await freshEngine();
    // raw 0 -> SMETER 0 -> gauge position 0 (bottom of dial).
    assert.equal(calibrateSMeterForGauge(0), 0);
    // raw 120 -> SMETER 9 -> the S9 static tick at 159.375.
    assert.equal(calibrateSMeterForGauge(120), 159.375);
    // raw 255 -> SMETER 60 -> top of dial.
    assert.equal(calibrateSMeterForGauge(255), 255);
});

// ---- loadFromBackend (the only I/O path; fetch is stubbed) ----

test('loadFromBackend returns false and keeps defaults when fetch fails', async () => {
    const { loadFromBackend, calibrateNumeric } = await freshEngine();
    const original = globalThis.fetch;
    globalThis.fetch = async () => { throw new Error('network down'); };
    try {
        assert.equal(await loadFromBackend(), false);
        assert.equal(calibrateNumeric('PWR', 100), 50); // untouched
    } finally {
        globalThis.fetch = original;
    }
});

test('loadFromBackend replaces a table and parses S-unit labels', async () => {
    const { loadFromBackend, calibrateNumeric } = await freshEngine();
    const original = globalThis.fetch;
    // Backend returns S-meter points as S-unit label strings in the "Radio"
    // field; the engine must translate 'S9' -> numeric 9 for the SMETER scale
    // (the parseSUnitValue branch that fixed Jacek SP3L's #29).
    globalThis.fetch = async () => ({
        ok: true,
        json: async () => ({
            'S-Meter': [
                { Raw: 0,   Radio: 'S0' },
                { Raw: 200, Radio: 'S9' }
            ]
        })
    });
    try {
        const ok = await loadFromBackend({ 'S-Meter': ['SMETER'] });
        assert.equal(ok, true);
        // New table: raw 200 -> S-unit 9, and raw 100 interpolates 0..9 -> 4.5.
        assert.equal(calibrateNumeric('SMETER', 200), 9);
        assert.equal(calibrateNumeric('SMETER', 100), 4.5);
    } finally {
        globalThis.fetch = original;
    }
});

// ---- one set of tables for every copy of the module ----

// Pages import the engine under several URLs (?v=<version>, ?v=1, plain), and
// each URL is its own module. Calibration loaded through one copy must reach
// the others, or a panel on another URL shows default S-meter labels.
test('calibration loaded by one module copy is used by another copy', async () => {
    const pageCopy = await freshEngine();
    const panelCopy = await freshEngine({ keepTables: true });   // a second module instance
    assert.notEqual(pageCopy, panelCopy);
    assert.equal(panelCopy.calibrateSMeterLabel(130), 'S9');      // fixture default

    const realFetch = globalThis.fetch;
    globalThis.fetch = async () => ({
        ok: true,
        json: async () => ({ 'S-Meter': [ { Raw: 0, Radio: 'S0' }, { Raw: 60, Radio: 'S5' }, { Raw: 255, Radio: '+60' } ] })
    });
    try {
        assert.equal(await pageCopy.loadFromBackend({ 'S-Meter': ['SMETER', 'SMETER_LABELS'] }), true);
    } finally {
        globalThis.fetch = realFetch;
    }
    assert.equal(panelCopy.calibrateSMeterLabel(130), 'S5');
    assert.equal(panelCopy.calibrateSMeterLabel(70), 'S5');
});

test('a fresh page starts every copy on the default tables', async () => {
    const a = await freshEngine();
    const b = await freshEngine({ keepTables: true });
    assert.equal(a.calibrateNumeric('PWR', 100), 50);
    assert.equal(b.calibrateNumeric('PWR', 100), 50);
});
