// list-scan.js is shared by YWC and IWC: the scan choice offers the list
// scan's stop levels and the radio's own scans that radio-support names,
// and remembers which one was picked.

import { test } from 'node:test';
import assert from 'node:assert/strict';

const store = new Map();
globalThis.localStorage = { getItem: k => store.get(k) ?? null, setItem: (k, v) => store.set(k, String(v)) };
// Just enough of a <select> and <optgroup> for fillChoices.
class El {
    constructor() { this.children = []; this.dataset = {}; this.value = ''; this.length = 0; }
    appendChild(c) { this.children.push(c); return c; }
    set textContent(_) { this.children = []; }
    addEventListener() {}
}
globalThis.document = { createElement: () => new El() };
globalThis.Option = class { constructor(text, value) { this.text = text; this.value = value; } };

const ls = await import('../../js/ui/list-scan.js');

test('radioKinds takes radioScans, or the memory scan from canRadioScan', () => {
    assert.deepEqual(ls.radioKinds({ radioScans: ['memory', 'df-10k', 'nonsense'] }), ['memory', 'df-10k']);
    assert.deepEqual(ls.radioKinds({ canRadioScan: true }), ['memory']);
    assert.deepEqual(ls.radioKinds({ canRadioScan: false }), []);
    assert.deepEqual(ls.radioKinds(true), ['memory']);
    assert.deepEqual(ls.radioKinds(false), []);
});

test('every radio scan and resume choice has a label', () => {
    for (const k of ['memory', 'select', 'mode-select', 'vfo-up', 'vfo-down', 'pms', 'programmed',
        'fine-programmed', 'df-5k', 'df-1m', 'fine-df']) assert.notEqual(ls.radioLabel(k), k);
    for (const k of ['off', 'on', 'pause', 'time']) assert.ok(ls.RESUME_CHOICES[k]);
});

test('a radio scan choice is remembered, and dropped where the radio lacks it', () => {
    const sel = new El();
    ls.fillChoices(sel, { radioScans: ['memory', 'select'] });
    assert.equal(sel.children.length, 2);                   // two groups
    assert.equal(sel.children[1].children.length, 2);
    ls.choose('radio:select');
    assert.equal(ls.radioChosen(), 'select');
    ls.fillChoices(sel, { radioScans: ['memory'] });
    assert.equal(ls.radioChosen(), 'memory');
    ls.choose('7');
    assert.equal(ls.radioChosen(), null);
    assert.equal(ls.getLevel(), 7);
    ls.fillChoices(sel, false);
    assert.equal(sel.children.length, 1);                   // stop levels only
});

test('scan banks: the chosen bank is kept, sent with the start, and dropped once deleted', async () => {
    assert.equal(ls.bankChoice(['HF', '6m'], '6m'), '6m');
    assert.equal(ls.bankChoice(['HF'], '6m'), '');
    assert.equal(ls.bankChoice(null, '6m'), '');

    const sent = [];
    let names = ['HF', '6m'];
    globalThis.fetch = async (url, init) => {
        if (url === '/api/memorybank') return { ok: true, json: async () => names };
        sent.push(JSON.parse(init.body));
        return { ok: true, json: async () => ({}) };
    };
    const sel = new El();
    ls.setBank('6m');
    await ls.fillSources(sel);
    assert.equal(sel.children.length, 3);                    // the list and two banks
    assert.equal(sel.value, '6m');
    assert.equal(sel.hidden, false);
    ls.choose('5');                                          // the list scan, not a radio scan
    await ls.startScan();
    assert.equal(sent.at(-1).bank, '6m');

    names = ['HF'];                                          // 6m was deleted
    await ls.fillSources(sel);
    assert.equal(sel.value, '');
    await ls.startScan();
    assert.equal(sent.at(-1).bank, undefined);

    names = [];                                              // none saved: it says so
    await ls.fillSources(sel);
    assert.equal(sel.hidden, false);
    assert.equal(sel.children.length, 2);
    assert.equal(sel.children[1].text, ls.NO_BANKS);
    assert.equal(sel.children[1].disabled, true);
    assert.equal(sel.value, '');
    sel.dataset.noScan = '1';                                // a radio with no scan
    await ls.fillSources(sel);
    assert.equal(sel.hidden, true);
    delete sel.dataset.noScan;
    ls.setBank('HF');
    names = null;                                            // the banks could not be read
    await ls.fillSources(sel);
    assert.equal(sel.hidden, true);
    assert.equal(ls.getBank(), 'HF');
    assert.equal(ls.statusText({ source: 'list', scanning: true, bank: 'HF', label: 'X', frequencyHz: 7100000 }),
        'Scanning bank HF… X (7.1 MHz)');
    delete globalThis.fetch;
});

test('stepPlace steps the list in use, goes round at the ends, and sends nothing otherwise', async () => {
    let st, sent = [];
    globalThis.fetch = async (url, init) => {
        if (init?.method === 'POST') { sent.push(url); return { ok: true }; }
        return { ok: true, json: async () => st };
    };
    const step = async (dir, o) => {
        st = { source: 'list', inUse: true, number: 3, count: 7, ...o };
        sent = [];
        const r = await ls.stepPlace(dir);
        return [r?.n ?? null, ...sent];
    };
    assert.deepEqual(await step(1), [4, '/api/memory/scan/go/4']);
    assert.deepEqual(await step(-1), [2, '/api/memory/scan/go/2']);
    assert.deepEqual(await step(1, { number: 7 }), [1, '/api/memory/scan/go/1']);
    assert.deepEqual(await step(-1, { number: 1 }), [7, '/api/memory/scan/go/7']);
    assert.deepEqual(await step(1, { number: 0 }), [1, '/api/memory/scan/go/1']);
    assert.deepEqual(await step(-1, { number: 0 }), [7, '/api/memory/scan/go/7']);
    assert.deepEqual(await step(1, { inUse: false, number: 0, count: 0 }), [null]);
    assert.deepEqual(await step(1, { source: 'radio' }), [null]);
    delete globalThis.fetch;
});

test('stop when the squelch opens: only offered, kept and sent where the app can read it', async () => {
    let sent;
    globalThis.fetch = async (url, init) => { sent = JSON.parse(init.body); return { ok: true, json: async () => ({}) }; };
    ls.setBank('');
    const sel = new El();
    ls.fillChoices(sel, { squelchStop: true });
    assert.equal(sel.children[0].children.at(-1).text, 'Stop when the squelch opens');
    ls.choose(sel.children[0].children.at(-1).value);
    assert.equal(ls.stopChoice().short, 'SQL');
    await ls.startScan();
    assert.deepEqual(sent, { action: 'start', source: 'list', squelch: true });

    ls.fillChoices(sel, {});                                // an app that can't
    assert.equal(sel.children[0].children.length, ls.LEVELS.length);
    assert.equal(sel.value, '5');
    await ls.startScan();
    assert.equal(sent.squelch, undefined);
    assert.ok(sent.thresholdRaw > 0);

    ls.fillChoices(sel, { squelchStop: true });             // the first fill, before radio-support answers, doesn't lose it
    assert.equal(sel.value, ls.SQUELCH);
    ls.choose('7');
    assert.equal(ls.getLevel(), 7);
});
