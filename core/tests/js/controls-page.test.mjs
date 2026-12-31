// The Controls page's dial and its writes: a turn must end on the same number of
// notches however fast the finger goes, a drag must not queue writes, and
// nothing on the page may key the radio.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { angleAt, dialTurn } from '../../js/controls-page/dial-turn.js';
import { foldedSend } from '../../js/controls-page/folded-send.js';
import { dialText } from '../../js/controls-page/controls-view.js';

const wrap = a => ((a + 180) % 360 + 360) % 360 - 180;
/** Go `total` degrees round in `by` degree moves; the notches that came out. */
function spin(t, from, total, by) {
    let sum = 0, a = from;
    const n = Math.round(Math.abs(total) / by);
    for (let i = 0; i < n; i++) { a += Math.sign(total) * by; sum += t.move(wrap(a)).notches; }
    return sum;
}

test('a full turn is the same number of notches, slow or fast, from anywhere', () => {
    for (const perTurn of [30, 60, 120]) for (const by of [1, 7.5, 40, 120]) for (const from of [0, 90, 179, -135]) {
        const t = dialTurn(() => perTurn);
        t.start(from);
        assert.equal(spin(t, from, 360, by), perTurn, `${perTurn} a turn, ${by} degrees at a time from ${from}`);
    }
});

test('there and back comes back to the start', () => {
    const t = dialTurn(() => 60);
    t.start(10);
    assert.equal(spin(t, 10, 720, 5) + spin(t, 730, -720, 5), 0);
});

test('lifting the finger and putting it down elsewhere does not tune', () => {
    const t = dialTurn(() => 60);
    t.start(0);
    t.move(30);
    t.stop();
    t.start(-150);
    assert.deepEqual(t.move(-150), { deg: 0, notches: 0 });
});

test('crossing the centre does not jump', () => {
    assert.equal(angleAt(1, 1, 400), null);
    assert.equal(angleAt(100, 0, 400), 0);
    const t = dialTurn(() => 60);
    t.start(0);
    assert.equal(t.move(null).notches, 0);
    assert.equal(t.move(180).notches, 0);
    assert.equal(t.move(-174).notches, 1);
});

test('values that come while one is being sent fold into the last', async () => {
    const send = foldedSend(), got = [], waiting = [];
    const write = v => { got.push(v); return new Promise(res => waiting.push(res)); };
    const done = send('af', 1, write);
    for (const v of [2, 3, 4]) send('af', v, write);
    send('sql', 9, write);
    assert.deepEqual(got, [1, 9]);
    while (waiting.length) { waiting.shift()(); await new Promise(r => setTimeout(r, 0)); }
    await done;
    assert.deepEqual(got, [1, 9, 4]);
});

test('frequencies read as on the radio', () => {
    assert.equal(dialText(14_200_000), '14.200.000');
    assert.equal(dialText(472_500), '0.472.500');
    assert.equal(dialText(0), '--.---.---');
});

test('the page can only reach the settings it shows, none of which transmit', () => {
    const dir = new URL('../../js/controls-page/', import.meta.url);
    const src = readdirSync(dir).map(f => readFileSync(new URL(f, dir), 'utf8')).join('\n');
    const allowed = ['band', 'mode', 'frequency', 'active-vfo', 'nr', '${path}'];
    const used = [...src.matchAll(/\/api\/cat\/([^/`']+)/g)].map(m => m[1]);
    assert.ok(used.length >= allowed.length);
    for (const u of used) assert.ok(allowed.includes(u), `/api/cat/${u} is not on the list`);
    assert.match(src, /\{ af: 'afgain', rf: 'rfgain', sql: 'squelch', nrLevel: 'nrlevel' \}/);
});
