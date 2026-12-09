// updateGaugeValue cancels a running canvas-gauges animation before setting
// the new value, so a run of overlapping animations ends on the last value
// sent, not the first (the power needle left on 15 W after an over).
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { updateGaugeValue, updateMultipleGauges } from '../../js/guages/update-engine.js';

function fakeGauge({ animating = false } = {}) {
    const g = { value: 0, _value: 15, cancelled: 0 };
    g.animation = { frame: animating ? 1 : 0, cancel() { g.cancelled++; } };
    return { gauge: g };
}

test('a running animation is cancelled and the new value set', () => {
    const w = fakeGauge({ animating: true });
    updateGaugeValue(w, 0);
    assert.equal(w.gauge.cancelled, 1);
    assert.equal('_value' in w.gauge, false);
    assert.equal(w.gauge.value, 0);
});

test('no animation running: nothing cancelled', () => {
    const w = fakeGauge();
    updateGaugeValue(w, 30);
    assert.equal(w.gauge.cancelled, 0);
    assert.equal(w.gauge.value, 30);
});

test('min and max clamp only when both are given', () => {
    const w = fakeGauge();
    updateGaugeValue(w, 250, { min: 0, max: 200 });
    assert.equal(w.gauge.value, 200);
    updateGaugeValue(w, 250, { max: 200 });
    assert.equal(w.gauge.value, 250);
});

test('missing gauges are ignored', () => {
    assert.doesNotThrow(() => updateGaugeValue(null, 1));
    assert.doesNotThrow(() => updateGaugeValue({}, 1));
});

test('bulk update skips unknown keys and non-numbers', () => {
    const a = fakeGauge(), b = fakeGauge();
    updateMultipleGauges({ a, b }, { a: 5, b: 'x', c: 9 }, { a: { min: 0, max: 3 } });
    assert.equal(a.gauge.value, 3);
    assert.equal(b.gauge.value, 0);
});
