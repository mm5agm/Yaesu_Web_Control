// bank-picker.js: making and changing a memory bank by ticking channels
// (IWC #318). Runs against the fake DOM; the real dialogs are checked in a
// browser. The key guard is a safety matter: Space may be the transmit key.

import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { FakeDocument, settle } from './fake-dom.mjs';

const listeners = [];
globalThis.window = {
    addEventListener: (t, fn, cap) => listeners.push({ t, fn, cap }),
    removeEventListener: (t, fn) => { const i = listeners.findIndex(l => l.t === t && l.fn === fn); if (i >= 0) listeners.splice(i, 1); },
};
globalThis.document = new FakeDocument();
const { pickBank, pickerRows, pickerChanges, pickedText } = await import('../../js/ui/bank-picker.js');

const MEMS = [
    { id: 1, label: 'Net', frequencyHz: 3_700_000, mode: 'LSB' },
    { id: 2, label: 'FT8', frequencyHz: 14_074_000, mode: 'DATA-U' },
    { id: 3, label: '', frequencyHz: 145_500_000, mode: 'FM' },
];
let sent, answers;

beforeEach(() => {
    globalThis.document = new FakeDocument();
    listeners.length = 0;
    sent = [];
    answers = [];
    globalThis.fetch = async (url, opts) => {
        const reply = (body, status = 200) => ({ ok: status < 300, status, json: async () => body });
        if (url === '/api/memory') return reply(MEMS);
        if (url === '/api/memorybank/Scan/entries') return reply([{ id: 7, label: 'FT8', frequencyHz: 14_074_000, mode: 'DATA-U' }]);
        if (url === '/api/memorybank/Scan' && opts?.method === 'DELETE') { sent.push('DELETE'); return reply({}); }
        if (url === '/api/memorybank/pick') {
            sent.push(JSON.parse(opts.body));
            const a = answers.shift() ?? { body: { name: sent.at(-1).name, count: 1 } };
            return reply(a.body, a.status);
        }
        return reply(null, 404);
    };
});

const byId = id => document.getElementById(id);
const boxes = () => [...document.body.walk()].filter(e => e.type === 'checkbox');
const tick = (i, on = true) => { boxes()[i].checked = on; boxes()[i].dispatch('change'); };

test('a bank\'s entries come first, ticked, and are not offered twice', () => {
    const rows = pickerRows([{ id: 7, label: 'FT8', frequencyHz: 14_074_000, mode: 'DATA-U' }], MEMS);
    assert.deepEqual(rows.map(r => [r.kind, r.id, r.ticked]), [['entry', 7, true], ['memory', 1, false], ['memory', 3, false]]);
    rows[0].ticked = false;
    rows[2].ticked = true;
    assert.deepEqual(pickerChanges(rows), { add: [3], remove: [7] });
});

test('new bank: needs a name and a tick, then sends the ticked memories', async () => {
    const done = pickBank();
    await settle();
    byId('bankPickerSave').click();
    assert.match(byId('bankPickerMsg').textContent, /Type a name/);
    byId('bankPickerName').value = ' Mine ';
    byId('bankPickerSave').click();
    assert.match(byId('bankPickerMsg').textContent, /Tick at least one/);
    tick(0); tick(2);
    assert.equal(byId('bankPickerCount').textContent, '2 of 3 ticked');
    byId('bankPickerSave').click();
    assert.deepEqual(await done, { name: 'Mine', count: 1 });
    assert.deepEqual(sent, [{ name: 'Mine', create: true, overwrite: false, add: [1, 3], remove: [] }]);
    assert.equal(byId('bankPicker'), null);
});

test('a name already used is replaced only on a second press', async () => {
    answers = [{ status: 409, body: { exists: true, error: 'x' } }];
    const done = pickBank();
    await settle();
    byId('bankPickerName').value = 'Scan';
    tick(1);
    byId('bankPickerSave').click();
    await settle();
    assert.equal(byId('bankPickerSave').textContent, 'Replace it');
    assert.match(byId('bankPickerMsg').textContent, /already a bank called Scan/);
    // Typing another name takes the "Replace it" back.
    byId('bankPickerName').dispatch('input');
    assert.equal(byId('bankPickerSave').textContent, 'Save');
    answers = [{ status: 409, body: { exists: true } }];
    byId('bankPickerSave').click();
    await settle();
    byId('bankPickerSave').click();
    await done;
    assert.deepEqual(sent.map(s => s.overwrite), [false, false, true]);
});

test('edit: unticking sends the entry to take out; cancel sends nothing', async () => {
    let done = pickBank({ bank: 'Scan' });
    await settle();
    assert.equal(byId('bankPickerName').value, 'Scan');
    tick(0, false); tick(1);
    byId('bankPickerSave').click();
    await done;
    assert.deepEqual(sent, [{ name: 'Scan', create: false, overwrite: false, add: [1], remove: [7] }]);

    done = pickBank({ bank: 'Scan' });
    await settle();
    byId('bankPickerCancel').click();
    assert.equal(await done, null);
    assert.equal(sent.length, 1);
});

test('edit: a new name renames, and the list scan\'s remembered bank follows', async () => {
    const store = new Map([['rwc.listScan.bank', 'Scan']]);
    globalThis.localStorage = { getItem: k => store.get(k) ?? null, setItem: (k, v) => store.set(k, v) };
    answers = [{ status: 409, body: { error: 'There is already a bank called HF. Type another name.' } }, { body: { name: '6 m', count: 1 } }];
    const done = pickBank({ bank: 'Scan' });
    await settle();
    byId('bankPickerName').value = 'HF';
    byId('bankPickerSave').click();
    await settle();
    assert.match(byId('bankPickerMsg').textContent, /already a bank called HF/);
    assert.equal(byId('bankPickerSave').textContent, 'Save', 'a rename never offers to replace another bank');
    assert.equal(store.get('rwc.listScan.bank'), 'Scan');
    byId('bankPickerName').value = ' 6 m ';
    byId('bankPickerOrder').checked = true;
    byId('bankPickerSave').click();
    const saved = await done;
    assert.deepEqual(sent[1], { name: 'Scan', create: false, overwrite: false, add: [], remove: [], newName: '6 m', byFrequency: true });
    assert.equal(store.get('rwc.listScan.bank'), '6 m');
    assert.equal(pickedText(saved), 'Renamed Scan to 6 m: 1 memory.');
    delete globalThis.localStorage;
});

test('edit: delete takes two presses, and any change takes the first one back', async () => {
    const done = pickBank({ bank: 'Scan' });
    await settle();
    byId('bankPickerDelete').click();
    assert.equal(byId('bankPickerDelete').textContent, 'Yes, delete it');
    tick(1);
    assert.equal(byId('bankPickerDelete').textContent, 'Delete bank');
    byId('bankPickerDelete').click();
    assert.deepEqual(sent, []);
    byId('bankPickerDelete').click();
    const saved = await done;
    assert.deepEqual(sent, ['DELETE']);
    assert.match(pickedText(saved), /^Deleted the bank Scan/);
});

test('a new bank has no Delete', async () => {
    const done = pickBank();
    await settle();
    assert.equal(byId('bankPickerDelete'), null);
    byId('bankPickerCancel').click();
    await done;
});

test('a bank that can\'t be read can\'t be saved over', async () => {
    const done = pickBank({ bank: 'Gone' });
    await settle();
    assert.match(byId('bankPickerMsg').textContent, /could not be read/);
    assert.equal(byId('bankPickerSave').disabled, true);
    byId('bankPickerCancel').click();
    await done;
});

test('SAFETY: key presses never reach the page\'s shortcuts while it is open', async () => {
    const done = pickBank();
    await settle();
    for (const type of ['keydown', 'keyup']) {
        const l = listeners.find(x => x.t === type);
        assert.equal(l.cap, true, 'capture phase, before every document listener');
        let stopped = false, prevented = false;
        l.fn({ key: ' ', stopImmediatePropagation() { stopped = true; }, preventDefault() { prevented = true; } });
        assert.equal(stopped, true);
        assert.equal(prevented, false, 'Space still ticks the box');
    }
    listeners.find(x => x.t === 'keydown').fn({ key: 'Escape', stopImmediatePropagation() {}, preventDefault() {} });
    assert.equal(await done, null);
    assert.equal(listeners.length, 0, 'the shortcuts are back once it closes');
});
