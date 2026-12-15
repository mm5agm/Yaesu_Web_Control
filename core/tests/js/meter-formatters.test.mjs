// meter-formatters.js: pure text formatting for the meter gauges, shared by
// YWC and IWC. Gauge overlays return the bare number (the gauge adds the unit);
// freestanding labels include the unit.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { MeterFormatters as F } from '../../js/ui/meter-formatters.js';

test('power: overlay is the bare rounded number, label has a spaced unit (#36)', () => {
    assert.equal(F.powerOverlay(47.6), '48');
    assert.equal(F.powerLabel(100), '100 W');
    assert.equal(F.powerLabel(4.4), '4 W');
});

test('SWR up to the 3.0 full scale reads plainly', () => {
    assert.equal(F.SWR_GAUGE_FULL_SCALE, 3.0);
    assert.equal(F.swr(1.04), '1.0:1');
    assert.equal(F.swr(3.0), '3.0:1');
    assert.equal(F.swrIsOffScale(3.0), false);
    assert.equal(F.swrAnnouncement(2.5), '2.5:1');
});

test('SWR above full scale is marked on the badge and spoken in words (#128)', () => {
    assert.equal(F.swrIsOffScale(3.01), true);
    assert.equal(F.swr(10), '10.0:1 ▲');
    assert.equal(F.swrAnnouncement(10), '10.0:1 — off scale');
});

test('ALC volts, compression, IDD, VDD and PA temperature overlays', () => {
    assert.equal(F.alcVolts(2.6), '3V');
    assert.equal(F.compressionOverlay(7.25), '7.3');
    assert.equal(F.iddOverlay(18), '18.0');
    assert.equal(F.vddOverlay(13.84), '13.8');
    assert.equal(F.tempOverlay(41.5), '42');
});

test('percent rounds and adds the sign', () => {
    assert.equal(F.percent(35.4), '35%');
    assert.equal(F.percent(0), '0%');
});
