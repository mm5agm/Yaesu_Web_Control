// The CW Reader's All stations list. The server holds the state; what matters
// here is that the page follows it, asks for the line that was clicked, and
// does not move lines about under the pointer.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { FakeDocument, settle } from './fake-dom.mjs';

const store = new Map();
globalThis.localStorage = { getItem: k => store.get(k) ?? null, setItem: (k, v) => store.set(k, String(v)) };
const { CwReaderPanel } = await import('../../js/cw/cw-reader-panel.js');
const { kHz, listText, strength } = await import('../../js/cw/cw-station-list.js');

const station = (id, freqHz, text, more = {}) => ({ id, freqHz, toneHz: 600, snrDb: 12, wpm: 22, text, quiet: false, sending: false, ...more });
const TWO = [station(7, 14024100, 'CQ DE AA9ZZZ K'), station(3, 14025310, 'AA9ZZZ 5NN TU')];

function setUp({ decoder = 'deep', state = 'off', stations = TWO } = {}) {
    store.clear();
    store.set('cwReaderPanel', JSON.stringify({ decoder }));
    const doc = new FakeDocument();
    globalThis.document = doc;
    globalThis.window ??= globalThis;
    for (const id of ['cwReaderDialog', 'cwReaderDecoderRow', 'cwReaderDeepNote', 'cwReaderOut', 'cwReaderStatus',
                      'cwReaderStations', 'cwReaderStationsNone', 'cwReaderStationLines']) doc.add('div', id);
    for (const id of ['cwReaderFastBtn', 'cwReaderDeepBtn', 'cwReaderAllBtn', 'cwReaderModeBtn', 'cwReaderAutoBtn', 'cwZinBtn']) doc.add('button', id);

    const server = { state, stations, limited: false, deep: { problem: null, keepingUp: true }, calls: [], reply: { ok: true, message: 'Done.' } };
    const all = () => server.deep && { state: server.state, limited: server.limited, stations: server.state === 'list' ? server.stations : [] };
    const reply = body => ({ ok: true, status: 200, json: async () => body });
    globalThis.fetch = async url => {
        const u = new URL(url, 'http://x');
        const what = u.pathname.match(/^\/api\/cw\/allstations\/(.*)$/)?.[1];
        if (what) {
            server.calls.push(what + u.search);
            if (server.reply.ok) server.state = { on: 'list', off: 'off', select: 'one' }[what];
            return reply({ ...server.reply, allStations: all() });
        }
        if (u.pathname !== '/api/cw/poll') return { ok: false, status: 404, json: async () => ({}) };
        const body = { running: true, audioDevicesOpen: true, pitchHz: 600, filterWidthHz: 3000, cursor: 0, text: '', deep: server.deep, allStations: all() };
        if (server.hold) await new Promise(r => { server.release = r; });
        return reply(body);
    };
    const panel = new CwReaderPanel();
    panel.init({ standalone: true });
    panel._startPolling = () => {};
    const el = id => doc.getElementById(id);
    return { doc, server, panel, el, lines: () => el('cwReaderStationLines').children };
}

test('the key is DEEP\'s: not shown with FAST, nor in an app without DEEP', async () => {
    const fast = setUp({ decoder: 'fast' });
    await fast.panel._poll();
    assert.equal(fast.el('cwReaderAllBtn').hidden, true);
    const none = setUp();
    none.server.deep = null;
    await none.panel._poll();
    assert.equal(none.el('cwReaderAllBtn').hidden, true);
    const deep = setUp();
    await deep.panel._poll();
    assert.equal(deep.el('cwReaderAllBtn').hidden, false);
});

test('pressing it shows a line for each station, in the server\'s order, in place of the text', async () => {
    const { panel, el, server, lines } = setUp();
    await panel._poll();
    el('cwReaderAllBtn').click();
    await settle();
    assert.deepEqual(server.calls, ['on']);
    assert.equal(el('cwReaderStations').hidden, false);
    assert.equal(el('cwReaderOut').hidden, true);
    assert.equal(el('cwReaderStationsNone').hidden, true);
    assert.deepEqual(lines().map(l => l.textContent), ['14024.1012 dB22 wpmCQ DE AA9ZZZ K', '14025.3112 dB22 wpmAA9ZZZ 5NN TU']);
    for (const id of ['cwReaderModeBtn', 'cwReaderAutoBtn', 'cwZinBtn']) assert.equal(el(id).disabled, true, id);
    await panel._poll();
    assert.match(el('cwReaderStatus').textContent, /Done\..*2 stations.*filter 3000 Hz/);
});

test('a click asks for that station, shows the text again and tells the page once', async () => {
    const { panel, el, server, lines } = setUp({ state: 'list' });
    let told = 0;
    panel.onStationChosen = () => told++;
    await panel._poll();
    lines()[1].click();
    await settle();
    assert.deepEqual(server.calls, ['select?id=3']);
    assert.equal(told, 1);
    assert.equal(el('cwReaderStations').hidden, true);
    assert.equal(el('cwReaderOut').hidden, false);
    assert.equal(el('cwReaderAllBtn').textContent, 'Back to all stations');
    assert.equal(el('cwReaderAutoBtn').disabled, false);
    el('cwReaderAllBtn').click();
    await settle();
    assert.equal(server.calls.at(-1), 'on');
    assert.equal(el('cwReaderAllBtn').textContent, 'All stations');
});

test('a refusal is shown as a problem, and CW Send is not opened', async () => {
    const { panel, el, server, lines } = setUp({ state: 'list' });
    let told = 0;
    panel.onStationChosen = () => told++;
    await panel._poll();
    server.reply = { ok: false, problem: true, message: 'Not while transmitting.' };
    lines()[0].click();
    await settle();
    assert.equal(told, 0);
    assert.match(el('cwReaderStatus').textContent, /Not while transmitting/);
    assert.equal(el('cwReaderStatus').classList.contains('cwr-problem'), true);
    assert.equal(el('cwReaderStations').hidden, false);
});

test('lines are changed in place, go when their station goes, and keep the order', async () => {
    const { panel, server, lines } = setUp({ state: 'list' });
    await panel._poll();
    const [first, second] = lines();
    server.stations = [station(9, 14023000, 'NEW'), station(3, 14025310, 'AA9ZZZ 5NN TU K', { quiet: true })];
    await panel._poll();
    assert.equal(lines().length, 2);
    assert.equal(lines()[1], second);
    assert.equal(lines().includes(first), false);
    assert.match(second.textContent, /TU K$/);
    assert.equal(second.classList.contains('cwr-stn-quiet'), true);
});

test('a station sending now stands out, and its strength is shown', async () => {
    const { panel, server, lines } = setUp({ state: 'list', stations: [station(1, 14020000, 'CQ', { sending: true, snrDb: 20 }), station(2, 14021000, 'CQ')] });
    await panel._poll();
    const [on, off] = lines();
    assert.deepEqual([on, off].map(l => l.classList.contains('cwr-stn-sending')), [true, false]);
    assert.match(on.textContent, /20 dB/);
    server.stations = [station(1, 14020000, 'CQ', { snrDb: 20 }), station(2, 14021000, 'CQ', { sending: true })];
    await panel._poll();
    assert.deepEqual([on, off].map(l => l.classList.contains('cwr-stn-sending')), [false, true]);
    assert.deepEqual([-3, 0, 12, 25, 40].map(strength), [0, 0, 48, 100, 100]);
});

test('nothing moves while a mouse button is down on the list', async () => {
    const { doc, panel, el, server, lines } = setUp({ state: 'list' });
    await panel._poll();
    el('cwReaderStationLines').dispatch('pointerdown');
    server.stations = [station(9, 14023000, 'NEW'), ...TWO];
    await panel._poll();
    assert.equal(lines().length, 2);
    for (const fn of doc.listeners.pointerup) fn({});
    await settle();
    await panel._poll();
    assert.equal(lines().length, 3);
});

test('a poll from before the press does not undo it', async () => {
    const { panel, el, server } = setUp();
    await panel._poll();
    server.hold = true;
    const late = panel._poll();
    await settle();
    el('cwReaderAllBtn').click();
    await settle();
    server.release();
    await late;
    assert.equal(el('cwReaderStations').hidden, false);
});

test('pressing FAST closes the list; a page on FAST leaves the text showing', async () => {
    const { panel, el, server } = setUp({ state: 'list' });
    await panel._poll();
    el('cwReaderFastBtn').click();
    await settle();
    assert.deepEqual(server.calls, ['off']);
    assert.equal(el('cwReaderStations').hidden, true);
    assert.equal(el('cwReaderOut').hidden, false);
    assert.equal(el('cwReaderAutoBtn').disabled, false);
});

test('the list says when it is empty, and when the computer cannot follow them all', async () => {
    const { panel, el, server } = setUp({ state: 'list', stations: [] });
    await panel._poll();
    assert.equal(el('cwReaderStationsNone').hidden, false);
    server.stations = TWO;
    server.limited = true;
    await panel._poll();
    assert.equal(el('cwReaderStationsNone').hidden, true);
    assert.match(el('cwReaderDeepNote').textContent, /weakest are left out/);
});

test('a long line keeps its end, cut at a space', async () => {
    const { panel, lines } = setUp({ state: 'list', stations: [station(1, 14020000, 'START ' + 'AA9ZZZ '.repeat(60) + 'END')] });
    await panel._poll();
    const text = lines()[0].textContent;
    assert.match(text, /END$/);
    assert.doesNotMatch(text, /START/);
    assert.match(text, /wpmAA9ZZZ /);
});

test('the list as text', () => {
    assert.equal(kHz(14025310), '14025.31');
    assert.equal(listText([TWO[0], station(1, 7020000, ' TEST ', { wpm: null })]), '14024.10 kHz  22 wpm  CQ DE AA9ZZZ K\n7020.00 kHz  TEST');
});
