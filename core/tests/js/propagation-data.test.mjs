// propagation-data.js turns the hamqsl.com figures into words for the
// Propagation page. A wrong word here reads as advice, so pin the edges.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { conditionClass, kIndexWords, fluxWords, xrayWords, vhfLabel, ageWords, summaryLine } from '../../js/propagation/propagation-data.js';

test('condition words map to classes, unknown open words count as open', () => {
    assert.equal(conditionClass('Good'), 'good');
    assert.equal(conditionClass(' fair '), 'fair');
    assert.equal(conditionClass('Poor'), 'poor');
    assert.equal(conditionClass('Band Closed'), 'closed');
    assert.equal(conditionClass('50MHz ES'), 'open');
    assert.equal(conditionClass(''), 'none');
    assert.equal(conditionClass(null), 'none');
});

test('K index words follow the G scale', () => {
    assert.equal(kIndexWords(null), null);
    assert.equal(kIndexWords(0), 'quiet');
    assert.equal(kIndexWords(3), 'unsettled');
    assert.equal(kIndexWords(4), 'active');
    assert.equal(kIndexWords(5), 'minor storm (G1)');
    assert.equal(kIndexWords(9), 'extreme storm (G5)');
});

test('flux and X-ray words', () => {
    assert.equal(fluxWords(null), null);
    assert.match(fluxWords(70), /^low/);
    assert.match(fluxWords(114), /^moderate/);
    assert.match(fluxWords(150), /^good/);
    assert.match(fluxWords(200), /^very good/);
    assert.equal(xrayWords('B6.2'), 'quiet');
    assert.match(xrayWords('M1.0'), /flare/);
    assert.match(xrayWords('x2'), /blackout/);
    assert.equal(xrayWords(''), null);
});

test('VHF labels are readable', () => {
    assert.equal(vhfLabel('E-Skip', 'europe_6m'), 'Sporadic E, Europe, 6 m');
    assert.equal(vhfLabel('vhf-aurora', 'northern_hemi'), 'Aurora, northern hemisphere');
    assert.equal(vhfLabel('Other', 'some_place'), 'Other, some place');
});

test('age words', () => {
    const now = Date.parse('2026-12-03T10:30:00Z');
    assert.equal(ageWords('2026-12-03T10:30:00Z', now), 'just now');
    assert.equal(ageWords('2026-12-03T10:29:00Z', now), '1 minute ago');
    assert.equal(ageWords('2026-12-03T10:00:00Z', now), '30 minutes ago');
    assert.equal(ageWords('2026-12-03T06:30:00Z', now), '4 hours ago');
    assert.equal(ageWords('nonsense', now), '');
});

test('summary line', () => {
    assert.equal(summaryLine(null), 'No propagation figures yet.');
    assert.equal(summaryLine({ solarFlux: 114, kIndex: 1, aIndex: 5, xRay: 'B6.2' }),
        'Solar flux 114, K 1 (quiet), A 5, X-ray B6.2.');
});
