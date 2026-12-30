// The typed-frequency keypad closes only when the radio took the frequency
// (Toine, IWC D#318: it closed and nothing had changed).
import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { FakeElement } from './fake-dom.mjs';

let frequencyEntryWindow;
before(async () => {
    const doc = new FakeElement('document', null);
    doc.createElement = t => new FakeElement(t, doc);
    globalThis.document = doc;
    ({ frequencyEntryWindow } = await import('../../js/radio-panel/window-kit.js'));
});

const settle = () => new Promise(r => setTimeout(r, 0));

function keypad(answer, channel, open = false) {
    const body = new FakeElement('div', document), posts = [];
    const windows = {
        slot: () => body, isOpen: () => open, setSubtitle() {},
        open() { open = true; }, close() { open = false; },
    };
    const w = frequencyEntryWindow({ windows }, {
        post: (url, b) => { posts.push([url, b]); return answer(); },
        freq: () => 7_100_000, dual: false, maxHz: 470_000_000, channel,
    });
    const all = [...body.walk()];
    const press = label => all.find(e => e.tagName === 'BUTTON' && e.textContent === label).click();
    return {
        w, posts, press, isOpen: () => open,
        type: s => [...s].forEach(press),
        shown: () => all.find(e => e.className.includes('rp-wentry')).textContent,
        choice: () => all.find(e => e.tagName === 'BUTTON' && e.textContent === 'CHANNEL').parent.style.display !== 'none',
        lit: () => all.filter(e => e.attributes['aria-pressed'] === 'true').map(e => e.textContent),
        note: () => all.find(e => e.className.includes('rp-wnote')).textContent,
    };
}

test('taken: it closes', async () => {
    const k = keypad(async () => ({ ok: true, status: 200 }));
    k.w.open('A'); k.type('145.5'); k.press('ENTER');
    assert.ok(k.isOpen(), 'open until the answer comes');
    await settle();
    assert.deepEqual(k.posts, [['/api/cat/frequency/a', { frequencyHz: 145_500_000 }]]);
    assert.ok(!k.isOpen());
});

test('refused: it stays open and gives the reason', async () => {
    const k = keypad(async () => ({ ok: false, status: 409, json: async () => ({ error: 'Press VFO first.' }) }));
    k.w.open('A'); k.type('145.5'); k.press('ENTER');
    await settle();
    assert.ok(k.isOpen());
    assert.equal(k.note(), 'Not set. Press VFO first.');
    k.press('ENTER');                       // what was typed is still there
    await settle();
    assert.equal(k.posts.length, 2);
    k.w.open('A');
    assert.match(k.note(), /^Type MHz/);
});

test('no answer, or one with no reason, is said too', async () => {
    for (const [answer, says] of [
        [async () => undefined, /No answer from the program/],
        [async () => { throw new Error('down'); }, /No answer from the program/],
        [async () => ({ ok: false, status: 500, json: async () => { throw new Error('not JSON'); } }), /radio didn't take it/],
    ]) {
        const k = keypad(answer);
        k.w.open('A'); k.type('7'); k.press('ENTER');
        await settle();
        assert.ok(k.isOpen());
        assert.match(k.note(), says);
    }
});

test('a late answer does not close a keypad opened again', async () => {
    let reply;
    const k = keypad(() => new Promise(r => { reply = r; }));
    k.w.open('A'); k.type('7'); k.press('ENTER'); k.press('ENTER');
    assert.equal(k.posts.length, 1, 'one request while waiting');
    k.w.open('B');
    reply({ ok: true, status: 200 });
    await settle();
    assert.ok(k.isOpen());
});

// ---- memory channels (Toine, IWC D#318) ----------------------------------------
const channels = (state, answer = async () => ({ ok: true })) => {
    const went = [];
    return { went, state: () => state, go: (vfo, n) => { went.push([vfo, n]); return answer(); } };
};

test('no channel choice where the program gives none, or this VFO has none', () => {
    const k = keypad();
    k.w.open('A');
    assert.ok(!k.choice());
    const one = keypad(undefined, { ...channels({ on: true }), can: v => v === 'A' });
    one.w.open('A');
    assert.ok(one.choice());
    one.w.open('B');
    assert.ok(!one.choice());
    assert.match(one.note(), /^Type MHz/);
});

test('on a memory channel it opens on CHANNEL, and 14 is channel 14', async () => {
    const c = channels({ on: true, now: 'B-05', bank: 'B' }), k = keypad(undefined, c);
    k.w.open('A');
    assert.deepEqual(k.lit(), ['CHANNEL']);
    assert.equal(k.shown(), 'B-05');
    assert.equal(k.note(), 'Type a memory channel in bank B, 1 to 99.');
    k.type('1.4');
    assert.equal(k.shown(), 'CH 14');
    k.press('ENTER');
    await settle();
    assert.deepEqual(c.went, [['A', 14]]);
    assert.equal(k.posts.length, 0, 'no frequency is sent');
    assert.ok(!k.isOpen());
});

test('otherwise it opens on FREQ, and CHANNEL can be chosen', async () => {
    const c = channels({ on: false }), k = keypad(async () => ({ ok: true }), c);
    k.w.open('B');
    assert.deepEqual(k.lit(), ['FREQ']);
    k.type('14'); k.press('CHANNEL');
    assert.equal(k.shown(), 'CH --', 'what was typed as a frequency is dropped');
    k.type('7'); k.press('ENTER');
    await settle();
    assert.deepEqual(c.went, [['B', 7]]);
});

test('no channel 0, and an empty channel keeps it open', async () => {
    const c = channels({ on: true }, async () => ({ ok: false, status: 409, json: async () => ({ error: 'Channel 14 is empty.' }) }));
    const k = keypad(undefined, c);
    k.w.open('A');
    k.press('ENTER'); k.type('00'); k.press('ENTER');
    assert.equal(c.went.length, 0);
    k.press('CLR'); k.type('14'); k.press('ENTER');
    await settle();
    assert.ok(k.isOpen());
    assert.equal(k.note(), 'Not set. Channel 14 is empty.');
});

test('left open when the page was closed: it comes back with the choice', async () => {
    const c = channels({ on: true }), k = keypad(undefined, c, true);
    await settle();
    assert.ok(k.choice());
    assert.deepEqual(k.lit(), ['CHANNEL']);
    let asked = 0;
    keypad(undefined, { ...channels(), state: () => { asked++; return {}; } });
    await settle();
    assert.equal(asked, 0, 'a closed one asks the radio nothing');
});

test('a radio that has to be asked: the answer moves an untouched keypad only', async () => {
    let reply;
    const c = { ...channels(), state: () => new Promise(r => { reply = r; }) }, k = keypad(async () => ({ ok: true }), c);
    k.w.open('A');
    assert.deepEqual(k.lit(), ['FREQ']);
    reply({ on: true, now: 'M-05' });
    await settle();
    assert.deepEqual(k.lit(), ['CHANNEL']);
    assert.equal(k.shown(), 'M-05');
    k.w.open('A'); k.type('14');
    reply({ on: true, now: 'M-05' });
    await settle();
    assert.deepEqual(k.lit(), ['FREQ']);
    assert.equal(k.shown(), '14');
    k.w.open('A'); k.press('FREQ');
    reply({ on: true, now: 'M-05' });
    await settle();
    assert.deepEqual(k.lit(), ['FREQ']);
});

test('M▸SCAN in use: the number is a place in its list', async () => {
    const went = [], scan = { name: 'bank Scan 6m', count: 120 };
    let reply;
    const c = { state: () => ({ on: false, bank: 'B', later: new Promise(r => { reply = r; }) }),
        go: async (...a) => { went.push(a); return { ok: true }; } };
    const k = keypad(async () => ({ ok: true }), c);
    k.w.open('A');
    reply({ on: true, now: '3 · GB3XX', scan });
    await settle();
    assert.deepEqual(k.lit(), ['CHANNEL']);
    assert.equal(k.shown(), '3 · GB3XX');
    assert.equal(k.note(), 'M▸SCAN is using bank Scan 6m. Type a place in it, 1 to 120.');
    k.type('121'); k.press('ENTER');
    assert.equal(went.length, 0);
    k.press('CLR'); k.type('5'); k.press('ENTER');
    await settle();
    assert.deepEqual(went, [['A', 5, scan]]);
});

test('M▸SCAN not in use, or the answer too late: the radio\'s own channels', async () => {
    let reply;
    const c = { ...channels(), state: () => ({ on: true, bank: 'B', later: new Promise(r => { reply = r; }) }) };
    const k = keypad(undefined, c);
    k.w.open('A');
    reply(null);
    await settle();
    assert.equal(k.note(), 'Type a memory channel in bank B, 1 to 99.');
    k.w.open('A'); k.type('5');
    reply({ on: true, now: '', scan: { name: 'your memory list', count: 9 } });
    await settle();
    assert.equal(k.note(), 'Type a memory channel in bank B, 1 to 99.');
});
