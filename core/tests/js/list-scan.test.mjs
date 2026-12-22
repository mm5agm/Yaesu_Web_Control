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
