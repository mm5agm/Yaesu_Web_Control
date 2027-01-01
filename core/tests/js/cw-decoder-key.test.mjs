// The CW Reader's FAST / DEEP key. Each decoder on the server has its own text
// and its own cursor, so what matters is that the page never mixes them: no
// text twice, none lost, none from the decoder just left.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { FakeDocument, settle } from './fake-dom.mjs';

const store = new Map();
globalThis.localStorage = {
    getItem: k => store.get(k) ?? null,
    setItem: (k, v) => store.set(k, String(v)),
};
const { CwReaderPanel } = await import('../../js/cw/cw-reader-panel.js');
const { chosenDecoder } = await import('../../js/cw/cw-decoder-choice.js');

const OK = { problem: null, keepingUp: true, onlyWhenChosen: false };

/** A server with two texts, and a panel on it. Polls are made by hand. */
function setUp({ deep = OK, saved = null, hold = false } = {}) {
    store.clear();
    if (saved) store.set('cwReaderPanel', JSON.stringify({ decoder: saved }));
    const doc = new FakeDocument();
    globalThis.document = doc;
    globalThis.window ??= globalThis;
    for (const id of ['cwReaderDialog', 'cwReaderDecoderRow', 'cwReaderDeepNote', 'cwReaderOut', 'cwReaderStatus']) doc.add('div', id);
    for (const id of ['cwReaderFastBtn', 'cwReaderDeepBtn', 'cwReaderStartBtn', 'cwReaderClearBtn']) doc.add('button', id);

    const server = { text: { fast: '', deep: '' }, recent: { fast: '', deep: '' }, deep, urls: [], held: [] };
    globalThis.fetch = async url => {
        const u = new URL(url, 'http://x');
        if (!/^\/api\/cw\/(start|stop|clear|poll)$/.test(u.pathname)) return { ok: false, status: 404, json: async () => ({}) };
        server.urls.push(url);
        const which = u.searchParams.get('decoder'), all = server.text[which];
        const since = Number(u.searchParams.get('since') ?? Infinity);
        const body = {
            running: true, cursor: all.length, decoder: which, deep: server.deep,
            text: u.searchParams.has('recent') ? server.recent[which] : all.slice(since),
        };
        if (server.hold) await new Promise(r => server.held.push(r));
        return { ok: true, status: 200, json: async () => body };
    };
    const panel = new CwReaderPanel();
    panel.init({ standalone: true });
    panel._startPolling = () => {};
    return { doc, server, panel, el: id => doc.getElementById(id) };
}

test('FAST is the normal choice, and the key says which is in use', async () => {
    const { panel, el, server } = setUp();
    await panel._poll();
    assert.match(server.urls[0], /decoder=fast/);
    assert.equal(el('cwReaderFastBtn').getAttribute('aria-pressed'), 'true');
    assert.equal(el('cwReaderDeepBtn').getAttribute('aria-pressed'), 'false');
    assert.equal(el('cwReaderDecoderRow').hidden, false);
});

test('a change of decoder marks the place, shows the last half minute, then carries on', async () => {
    const { panel, el, server } = setUp();
    server.text.fast = 'CQ DE AA9';
    await panel._poll();
    server.text.deep = 'OLD COPY CQ DE AA9ZZZ';
    server.recent.deep = 'CQ DE AA9ZZZ';
    el('cwReaderDeepBtn').click();
    await panel._poll();
    assert.match(server.urls.at(-1), /decoder=deep.*recent=30/);
    assert.equal(panel._text, 'CQ DE AA9\n── DEEP ──\nCQ DE AA9ZZZ');
    server.text.deep += ' K';
    await panel._poll();
    assert.doesNotMatch(server.urls.at(-1), /recent/);
    assert.equal(panel._text, 'CQ DE AA9\n── DEEP ──\nCQ DE AA9ZZZ K');
    assert.equal(el('cwReaderDeepBtn').getAttribute('aria-pressed'), 'true');
    assert.match(el('cwReaderDeepNote').textContent, /2 to 3 seconds/);
});

test('the choice is remembered', () => {
    const { el } = setUp();
    el('cwReaderDeepBtn').click();
    assert.equal(chosenDecoder(), 'deep');
    el('cwReaderFastBtn').click();
    assert.equal(chosenDecoder(), 'fast');
});

test('a reply on its way when the key is pressed is not printed', async () => {
    const { panel, el, server } = setUp();
    server.text.fast = 'ONE';
    await panel._poll();
    server.hold = true;
    server.text.fast = 'ONE TWO';
    const late = panel._poll();
    await settle();
    el('cwReaderDeepBtn').click();
    server.held.forEach(r => r());
    await late;
    assert.equal(panel._text, 'ONE\n── DEEP ──\n');
});

test('replies slower than the polling print once, and do print', async () => {
    const { panel, server } = setUp();
    server.hold = true;
    server.text.fast = 'CQ';
    const polls = [panel._poll(), panel._poll(), panel._poll()];
    await settle();
    server.held.forEach(r => r());
    await Promise.all(polls);
    assert.equal(panel._text, 'CQ');
});

test('pressing Start or Stop loses no text', async () => {
    const { panel, server } = setUp();
    server.text.fast = 'CQ';
    await panel._toggleRunning();
    await settle();
    await panel._poll();
    assert.equal(panel._text, 'CQ');
});

test('if DEEP cannot run, FAST is shown, with the reason, and the choice is kept', async () => {
    const { panel, el, server } = setUp({ saved: 'deep', deep: { ...OK, problem: 'DEEP needs something.' } });
    server.text.fast = 'CQ DE AA9ZZZ';
    await panel._poll();
    await panel._poll();
    assert.equal(panel._text, 'CQ DE AA9ZZZ');
    assert.equal(el('cwReaderDeepBtn').disabled, true);
    assert.equal(el('cwReaderDeepNote').textContent, 'DEEP needs something.');
    assert.equal(chosenDecoder(), 'deep');
    server.deep = OK;
    await panel._poll();
    assert.equal(el('cwReaderDeepBtn').getAttribute('aria-pressed'), 'true');
});

test('an app with no DEEP shows no key', async () => {
    const { panel, el } = setUp({ deep: null });
    await panel._poll();
    assert.equal(el('cwReaderDecoderRow').hidden, true);
});

test('a computer that cannot keep up is told so', async () => {
    const { panel, el } = setUp({ saved: 'deep', deep: { ...OK, keepingUp: false } });
    await panel._poll();
    assert.match(el('cwReaderDeepNote').textContent, /too slow/);
});

test('saving the other settings keeps the choice', () => {
    const { panel } = setUp({ saved: 'deep' });
    panel._saveSettings();
    assert.equal(chosenDecoder(), 'deep');
});
