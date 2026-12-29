// The Classic keypad closes only when the radio has taken the frequency.

import { test } from 'node:test';
import assert from 'node:assert/strict';

const els = {};
function el() {
    const on = {};
    return {
        style: {}, dataset: {}, textContent: '', innerHTML: '', open: false,
        addEventListener: (t, f) => { on[t] = f; }, fire: t => on[t]?.({ target: null }),
        setAttribute() {}, querySelector: () => null, querySelectorAll: () => [],
        show() { this.open = true; }, close() { this.open = false; },
    };
}
globalThis.window = globalThis;
globalThis.localStorage = { getItem: () => null, setItem() {} };
globalThis.addEventListener ??= () => {};
globalThis.document = {
    getElementById: id => (id === 'vfoRow' ? null : (els[id] ??= el())),
    querySelectorAll: () => [], addEventListener() {},
};
const { initFreqKeyboard, openKeyboard } = await import('../../js/ui/freq-keyboard.js');
initFreqKeyboard();
const dialog = els.freqKeyboardDialog, error = els.freqKeyboardError;
let said = [];
window.voiceAnnounce = { sayFrequencyEntered: hz => said.push(hz) };
const settle = () => new Promise(r => setTimeout(r));

function open(setFrequency) {
    said = [];
    window.radioControl = { setFrequency, _state: { lastBackendFreq: { A: 14_074_000 } } };
    openKeyboard('A');
}

test('taken: it is announced and the keypad closes', async () => {
    open(async () => undefined);
    els.freqKbEnter.fire('click');
    await settle();
    assert.equal(dialog.open, false);
    assert.deepEqual(said, [14_074_000]);
});

test('refused: the keypad stays open with the reason and nothing is announced', async () => {
    open(async () => 'Press VFO first.');
    els.freqKbEnter.fire('click');
    await settle();
    assert.equal(dialog.open, true);
    assert.equal(error.textContent, 'Not set. Press VFO first.');
    assert.deepEqual(said, []);
});

test('ENTER again while waiting sends nothing more', async () => {
    let sent = 0, answer;
    open(() => { sent++; return new Promise(r => { answer = r; }); });
    els.freqKbEnter.fire('click');
    els.freqKbEnter.fire('click');
    assert.equal(sent, 1);
    answer();
    await settle();
    assert.equal(dialog.open, false);
});

test('a late answer does not close a keypad opened again', async () => {
    let answer;
    open(() => new Promise(r => { answer = r; }));
    els.freqKbEnter.fire('click');
    openKeyboard('A');
    answer();
    await settle();
    assert.equal(dialog.open, true);
});
