// a11y-labels.js reads /i18n/labels.json and sets aria-label (and title, where
// the element already has one) on every element carrying data-a11y-key.
//
// The key rule under test: split at the FIRST dot only. labels.json is section
// then key, and a key may contain dots ("vfo" -> "a.frequency"). Labels.cshtml.cs
// in both apps splits the same way. YWC's old copy walked every dot, so every
// vfo.* label was silently never applied; these tests pin the fixed rule.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';

class El {
    constructor(key, attrs = {}) {
        this.dataset = { a11yKey: key };
        this.attrs = { ...attrs };
    }
    hasAttribute(n) { return n in this.attrs; }
    setAttribute(n, v) { this.attrs[n] = String(v); }
    getAttribute(n) { return this.attrs[n] ?? null; }
}

let elements = [];
globalThis.document = { querySelectorAll: sel => (sel === '[data-a11y-key]' ? elements : []) };

let labelsJson = null;
let fetchFails = false;
const fetched = [];
globalThis.fetch = async (url, opts) => {
    fetched.push({ url, opts });
    if (fetchFails) throw new Error('offline');
    if (labelsJson === null) return { ok: false, json: async () => ({}) };
    return { ok: true, json: async () => labelsJson };
};

let n = 0;
// A fresh module copy per test, so the module-level _labels never leaks.
const load = () => import(`../../js/ui/a11y-labels.js?t=${n++}`);

test('fetches /i18n/labels.json without the HTTP cache', async () => {
    fetched.length = 0; elements = []; labelsJson = {};
    await (await load()).loadLabels();
    assert.equal(fetched[0].url, '/i18n/labels.json');
    assert.equal(fetched[0].opts.cache, 'no-cache');
});

test('a key with dots after the section applies (vfo.a.frequency)', async () => {
    labelsJson = { vfo: { 'a.frequency': 'VFO A frequency in megahertz' } };
    const el = new El('vfo.a.frequency');
    elements = [el];
    await (await load()).loadLabels();
    assert.equal(el.getAttribute('aria-label'), 'VFO A frequency in megahertz');
});

test('a plain section.key applies', async () => {
    labelsJson = { buttons: { ptt: 'Push to talk' } };
    const el = new El('buttons.ptt');
    elements = [el];
    await (await load()).loadLabels();
    assert.equal(el.getAttribute('aria-label'), 'Push to talk');
});

test('title is synced only on elements that already have one', async () => {
    labelsJson = { buttons: { tune: 'Tune' } };
    const withTitle = new El('buttons.tune', { title: 'old' });
    const without = new El('buttons.tune');
    elements = [withTitle, without];
    await (await load()).loadLabels();
    assert.equal(withTitle.getAttribute('title'), 'Tune');
    assert.equal(without.hasAttribute('title'), false);
    assert.equal(without.getAttribute('aria-label'), 'Tune');
});

test('nested objects are not walked: only section then one key', async () => {
    labelsJson = { vfo: { a: { frequency: 'nested form' } } };
    const el = new El('vfo.a.frequency', { 'aria-label': 'built in' });
    elements = [el];
    await (await load()).loadLabels();
    assert.equal(el.getAttribute('aria-label'), 'built in');
});

test('missing section, missing key, no dot and non-string values leave the built-in label', async () => {
    labelsJson = { buttons: { count: 3, obj: {} } };
    const els = ['nosuch.key', 'buttons.absent', 'buttons', 'buttons.count', 'buttons.obj']
        .map(k => new El(k, { 'aria-label': 'built in' }));
    elements = els;
    await (await load()).loadLabels();
    for (const el of els) assert.equal(el.getAttribute('aria-label'), 'built in', el.dataset.a11yKey);
});

test('a failed or refused fetch is non-fatal and changes nothing', async () => {
    const el = new El('buttons.ptt', { 'aria-label': 'built in' });
    elements = [el];
    fetchFails = true;
    await (await load()).loadLabels();
    fetchFails = false;
    labelsJson = null;
    await (await load()).loadLabels();
    assert.equal(el.getAttribute('aria-label'), 'built in');
});
