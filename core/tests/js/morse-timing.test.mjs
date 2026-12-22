// morse-timing.js is the clock CW Send waits on between pieces in both
// apps, so a wrong length there is heard on air as pieces running into
// each other. These pin the textbook units and the dash length (the
// keyer's WEIGHT or dot/dash ratio, YWC D#686).

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { charUnits, textUnits, durationMs, charTimeline, dashUnits } from '../../js/cw/morse-timing.js';

test('textbook units: PARIS plus its word gap is 50', () => {
    assert.equal(textUnits('PARIS') + 7, 50);
    assert.equal(durationMs('PARIS', 20), 43 * 60);
});

test('a dash of 3 is the default', () => {
    assert.equal(charUnits('T'), 3);
    assert.equal(charUnits('T', 3), 3);
    assert.equal(textUnits('TEST'), textUnits('TEST', 3));
});

test('weight lengthens dashes only', () => {
    // K is -.- : two dashes, one dot, two gaps.
    assert.equal(charUnits('K', 3), 3 + 1 + 3 + 2);
    assert.equal(charUnits('K', 3.5), 3.5 + 1 + 3.5 + 2);
    assert.equal(charUnits('E', 4.5), 1);          // no dash, no change
    assert.equal(charUnits('5', 4.5), charUnits('5', 3));
});

test('weight 3.5 adds half a unit per dash to the piece', () => {
    // CQ = -.-. --.- : five dashes.
    assert.equal(textUnits('CQ', 3.5) - textUnits('CQ', 3), 2.5);
    // 25 wpm is 48 ms a unit.
    assert.equal(durationMs('CQ', 25, 3.5) - durationMs('CQ', 25, 3), 120);
});

test('a missing or silly dash length is taken as 3', () => {
    for (const bad of [undefined, null, NaN, 'x', 0, -2, 50])
        assert.equal(dashUnits(bad), 3);
    assert.equal(dashUnits(2.5), 2.5);
    assert.equal(dashUnits('4.5'), 4.5);
    assert.equal(durationMs('TEST', 20, null), durationMs('TEST', 20));
});

test('the timeline ends where durationMs does, at any weight', () => {
    for (const dash of [2.5, 3, 3.5, 4.5]) {
        const tl = charTimeline('CQ TEST DE AA9ZZZ', 22, dash);
        assert.equal(Math.max(...tl.map(e => e.end)), durationMs('CQ TEST DE AA9ZZZ', 22, dash));
    }
});
