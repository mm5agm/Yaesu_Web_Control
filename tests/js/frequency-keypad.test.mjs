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

function keypad(answer) {
    const body = new FakeElement('div', document), posts = [];
    let open = false;
    const windows = {
        slot: () => body, isOpen: () => open, setSubtitle() {},
        open() { open = true; }, close() { open = false; },
    };
    const w = frequencyEntryWindow({ windows }, {
        post: (url, b) => { posts.push([url, b]); return answer(); },
        freq: () => 7_100_000, dual: false, maxHz: 470_000_000,
    });
    const all = [...body.walk()];
    const press = label => all.find(e => e.tagName === 'BUTTON' && e.textContent === label).click();
    return {
        w, posts, press, isOpen: () => open,
        type: s => [...s].forEach(press),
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
