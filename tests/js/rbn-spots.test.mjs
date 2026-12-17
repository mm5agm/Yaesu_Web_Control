// node --test tests/js/rbn-spots.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { forSpectrum, capSpots, setRbnOnSpectrum, SpectrumSpotList } from '../../js/dx/rbn-spots.js';
import { rbnStatusText } from '../../js/dx/rbn-bar.js';

const now = () => new Date().toISOString();
const spot = (callsign, frequencyHz, isRbn = false) => ({ callsign, frequencyHz, isRbn, receivedUtc: now() });

test('RBN spots on the spectrum: on, off, and not twice where the cluster has the station', () => {
    const spots = [spot('AA9ZZZ', 14021000, true), spot('AA9YYY', 14030000), spot('AA9YYY', 14030100, true), spot('AA9YYY', 7010000, true)];
    setRbnOnSpectrum(true);
    assert.deepEqual(forSpectrum(spots).map(s => s.frequencyHz), [14021000, 14030000, 7010000]);
    setRbnOnSpectrum(false);
    assert.deepEqual(forSpectrum(spots).map(s => s.frequencyHz), [14030000]);
    setRbnOnSpectrum(true);
});

test('each kind is kept to its own limit', () => {
    const spots = [...Array(5)].map((_, i) => spot('R' + i, 1, true)).concat([...Array(3)].map((_, i) => spot('C' + i, 1)));
    capSpots(spots, 3);
    assert.deepEqual(spots.map(s => s.callsign), ['R0', 'R1', 'R2', 'C0', 'C1', 'C2']);
});

test('a station stays its cluster spot when the RBN hears it elsewhere', () => {
    let shown = [];
    const list = new SpectrumSpotList(l => { shown = l; }, { maxAgeMs: 60000, keep: 10 });
    list.add(spot('AA9ZZZ', 14021000));
    list.add(spot('AA9ZZZ', 7010000, true));
    list.publish();
    assert.deepEqual(shown.map(s => s.hz).sort(), [14021000, 7010000]);
    list.add({ callsign: '', frequencyHz: 1 });
    assert.equal(shown.length, 2);
});

test('status text says what is missing', () => {
    const s = { enabled: true, callsign: 'AA9ZZZ', status: 'connected', nearMiles: 0 };
    assert.equal(rbnStatusText({ enabled: false }), '');
    assert.equal(rbnStatusText(s), 'Connected');
    assert.match(rbnStatusText({ ...s, callsign: '' }), /callsign/);
    assert.match(rbnStatusText({ ...s, nearMiles: 50 }), /grid square/);
    assert.match(rbnStatusText({ ...s, nearMiles: 50, grid: 'EN50', knownSkimmers: 200, nearSkimmers: 0 }), /larger distance/);
    assert.equal(rbnStatusText({ ...s, nearMiles: 50, grid: 'EN50', knownSkimmers: 200, nearSkimmers: 1 }), 'Connected, 1 receiver near you');
});
