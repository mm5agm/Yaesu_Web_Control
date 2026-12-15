// sr-announce.js: the words, and what the announcer says as a radio changes.
// Run from core/:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
    spokenFrequency, spokenMode, spokenBand, createRadioAnnouncer, announceInto, describeVfo,
} from '../../js/ui/sr-announce.js';

// Timers the test turns by hand.
function clock() {
    let now = 0, id = 0;
    const jobs = new Map();
    return {
        setTimeout(fn, ms) { jobs.set(++id, { fn, at: now + ms }); return id; },
        clearTimeout(i) { jobs.delete(i); },
        advance(ms) {
            now += ms;
            for (const [i, j] of [...jobs].sort((a, b) => a[1].at - b[1].at))
                if (j.at <= now) { jobs.delete(i); j.fn(); }
        },
    };
}

function rig(names = { A: 'MAIN', B: 'SUB' }) {
    const said = [], urgent = [], t = clock();
    const a = createRadioAnnouncer({ say: s => said.push(s), urgent: s => urgent.push(s), names, timers: t });
    return { a, said, urgent, t };
}

test('frequency words: kHz always, Hz only when not round', () => {
    assert.equal(spokenFrequency(14074000), '14.074 megahertz');
    assert.equal(spokenFrequency(7074500), '7.0745 megahertz');
    assert.equal(spokenFrequency(1840123), '1.840123 megahertz');
    assert.equal(spokenFrequency(50000000), '50.000 megahertz');
    assert.equal(spokenFrequency(0), '');
    assert.equal(spokenFrequency(undefined), '');
});

test('mode and band words match Classic, plus the Icom modes', () => {
    assert.equal(spokenMode('USB'), 'upper sideband');
    assert.equal(spokenMode('data-u'), 'data upper');
    assert.equal(spokenMode('USB-D'), 'upper sideband data');
    assert.equal(spokenMode('RTTY-R'), 'RTTY reverse');
    assert.equal(spokenMode('XYZ'), 'XYZ');
    assert.equal(spokenBand('20m'), '20 metres');
    assert.equal(spokenBand('23cm'), '23 centimetres');
    assert.equal(spokenBand('Unknown'), 'out of band');
});

test('opening the page says nothing: first values are only recorded', () => {
    const { a, said, urgent, t } = rig();
    a.frequency('A', 14074000); a.mode('A', 'USB'); a.tx(false); a.selected('A'); a.split(false);
    t.advance(2000);
    assert.deepEqual(said, []);
    assert.deepEqual(urgent, []);
});

test('a frequency is spoken once the dial stops, not on every step', () => {
    const { a, said, t } = rig();
    a.frequency('A', 14074000);
    for (let i = 1; i <= 10; i++) { a.frequency('A', 14074000 + i * 10); t.advance(100); }
    assert.deepEqual(said, []);
    t.advance(700);
    assert.deepEqual(said, ['MAIN, 14.0741 megahertz']);
});

test('tuned away and back before it settles: nothing to say', () => {
    const { a, said, t } = rig();
    a.frequency('A', 14074000);
    a.frequency('A', 14074100); t.advance(200);
    a.frequency('A', 14074000); t.advance(1000);
    assert.deepEqual(said, []);
});

test('a mode change while the dial moves joins the frequency message', () => {
    const { a, said, t } = rig();
    a.frequency('A', 14074000); a.mode('A', 'USB');
    a.frequency('A', 7074000); a.mode('A', 'LSB');
    t.advance(1000);
    assert.deepEqual(said, ['MAIN, 7.074 megahertz, lower sideband']);
});

test('a mode change on its own is spoken at once', () => {
    const { a, said } = rig();
    a.mode('B', 'USB'); a.mode('B', 'CW-U');
    assert.deepEqual(said, ['SUB, CW upper']);
});

test('single receiver: the VFO is not named', () => {
    const { a, said, t } = rig({ A: '', B: '' });
    a.frequency('A', 14074000); a.frequency('A', 14075000); t.advance(1000);
    a.selected('A'); a.selected('B');
    assert.deepEqual(said, ['14.075 megahertz']);
});

test('TX and RX are assertive, and silent in CW', () => {
    const { a, urgent } = rig();
    a.tx(false); a.tx(true, 'USB'); a.tx(false, 'USB');
    a.tx(true, 'CW-U'); a.tx(false, 'CW-U');
    assert.deepEqual(urgent, ['Transmit', 'Receive']);
});

test('selected, split, out of band and warnings', () => {
    const { a, said, urgent } = rig();
    a.selected('A'); a.selected('B');
    a.split(false); a.split(true);
    a.outOfBand('A', null); a.outOfBand('A', 'Outside every band'); a.outOfBand('A', null);
    a.warning(null); a.warning('Transmit timeout'); a.warning('Transmit timeout');
    assert.deepEqual(said, ['SUB selected', 'Split on', 'MAIN, out of band', 'MAIN, in band']);
    assert.deepEqual(urgent, ['Transmit timeout']);
});

test('announceInto empties, fills next frame, and empties again later', () => {
    const t = clock();
    const el = { textContent: 'old' };
    let frame = null;
    announceInto(el, '14.074 megahertz', { defer: fn => { frame = fn; }, timers: t, clearMs: 4000 });
    assert.equal(el.textContent, '');
    frame();
    assert.equal(el.textContent, '14.074 megahertz');
    t.advance(4000);
    assert.equal(el.textContent, '');
});

test('describeVfo reads like a label', () => {
    assert.equal(describeVfo({ name: 'MAIN', hz: 14074000, mode: 'USB', selected: true }),
        'MAIN, 14.074 megahertz, upper sideband, selected');
    assert.equal(describeVfo({ name: 'SUB' }), 'SUB, no frequency yet');
});
