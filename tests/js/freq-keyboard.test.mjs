// freq-keyboard.js is shared: the radio's top frequency comes from YWC's
// #vfoRow data-max-hz or IWC's window._radioMaxHz.

import { test } from 'node:test';
import assert from 'node:assert/strict';

globalThis.window = globalThis;
let row = null;
globalThis.document = { getElementById: id => (id === 'vfoRow' ? row : null), addEventListener() {} };
const { maxFreqHz } = await import('../../js/ui/freq-keyboard.js');

test('YWC: data-max-hz on #vfoRow wins', () => {
    row = { dataset: { maxHz: '470000000' } };
    window._radioMaxHz = 54_000_000;
    assert.equal(maxFreqHz(), 470_000_000);
});

test('IWC: window._radioMaxHz when there is no data-max-hz', () => {
    row = { dataset: {} };
    window._radioMaxHz = 74_800_000;
    assert.equal(maxFreqHz(), 74_800_000);
});

test('neither: 75 MHz', () => {
    row = null;
    delete window._radioMaxHz;
    assert.equal(maxFreqHz(), 75_000_000);
});
