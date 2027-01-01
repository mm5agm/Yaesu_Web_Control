// The Controls page's Listen key: it only listens, says plainly why it can't, and
// leaves nothing running behind it.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { soundKey } from '../../js/controls-page/sound-key.js';

const settle = () => new Promise(r => setTimeout(r, 5));
function rig(o = {}) {
    const t = { shown: [], outs: [], sessions: [] };
    t.key = soundKey({
        jitter: { maxFrames: 16, prefillFrames: 8 },
        show: (state, problem) => t.shown.push([state, problem]),
        secure: () => o.secure ?? true,
        isOn: o.isOn ?? (async () => true),
        output: () => {
            const out = { state: 'running', resumed: 0, close: async () => { out.state = 'closed'; }, resume: async () => { out.resumed++; } };
            t.outs.push(out);
            return out;
        },
        session: handlers => {
            const s = { handlers, stops: 0, start: async opts => { s.opts = opts; await o.starting?.(); }, stop: async () => { s.stops++; } };
            t.sessions.push(s);
            return s;
        },
    });
    return t;
}

test('a press listens without a microphone, and another stops everything', async () => {
    const t = rig();
    await t.key.press();
    const [s] = t.sessions, [out] = t.outs;
    assert.equal(s.opts.listenOnly, true);
    assert.equal(s.opts.context, out);
    assert.deepEqual(s.opts.jitter, { maxFrames: 16, prefillFrames: 8 });
    assert.deepEqual(t.shown, [['starting', ''], ['on', '']]);
    t.key.press();
    await settle();
    assert.deepEqual(t.shown.at(-1), ['off', '']);
    assert.equal(s.stops, 1);
    assert.equal(out.state, 'closed');
});

test('the output is made at the tap, before anything is waited for', () => {
    const t = rig({ isOn: () => new Promise(() => { }) });
    t.key.press();
    assert.equal(t.outs.length, 1);
});

test('a page that is not secure, or Remote Audio switched off, says what to do', async () => {
    const a = rig({ secure: false });
    await a.key.press();
    assert.match(a.shown.at(-1)[1], /https/);
    assert.equal(a.outs.length, 0);
    const b = rig({ isOn: async () => false });
    await b.key.press();
    await settle();
    assert.match(b.shown.at(-1)[1], /Remote Audio is off/);
    assert.equal(b.sessions.length, 0);
    assert.equal(b.outs[0].state, 'closed');
});

test("the server's own words are shown when another browser has the sound", async () => {
    const t = rig({ starting: async () => { throw new Error('already open in another window'); } });
    await t.key.press();
    await settle();
    assert.deepEqual(t.shown.at(-1), ['off', 'already open in another window']);
    assert.equal(t.sessions[0].stops, 1);
    assert.equal(t.outs[0].state, 'closed');
});

test('pressed again while starting, it does not come on afterwards', async () => {
    let go;
    const t = rig({ starting: () => new Promise(r => { go = r; }) });
    const begun = t.key.press();
    await settle();
    t.key.press();
    go();
    await begun;
    await settle();
    assert.deepEqual(t.shown.at(-1), ['off', '']);
    assert.ok(t.sessions[0].stops >= 1);
});

test('a lost connection puts the key out and says so; an old one is ignored', async () => {
    const t = rig();
    await t.key.press();
    t.sessions[0].handlers.onStatus('disconnected');
    assert.equal(t.shown.at(-1)[0], 'off');
    assert.match(t.shown.at(-1)[1], /connection was lost/);
    await t.key.press();
    t.sessions[0].handlers.onStatus('disconnected');
    assert.deepEqual(t.shown.at(-1), ['on', '']);
});

test('coming back to the page restarts an output the phone paused', async () => {
    const t = rig();
    t.key.wake();
    await t.key.press();
    t.key.wake();
    assert.equal(t.outs[0].resumed, 0);
    t.outs[0].state = 'interrupted';
    t.key.wake();
    assert.equal(t.outs[0].resumed, 1);
});
