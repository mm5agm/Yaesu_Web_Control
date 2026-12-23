// memories.js (the Classic page's floating Memories panel) is shared by YWC
// and IWC. The page passes its names to initMemoriesPanel({ appShort,
// appName }), and a 409 from Import / Export to Radio shows the server's
// reason (for example, the port is busy). Runs against a fake DOM and fetch.

import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { FakeDocument, fakeFetch, settle } from './fake-dom.mjs';

let doc;
let calls;

// The module touches window at load (window.importMemories = …), so the
// globals exist before the import. Each test swaps in a fresh document.
globalThis.window = globalThis;
globalThis.document = new FakeDocument();
globalThis.localStorage = { getItem: () => null, setItem() {} };
globalThis.innerWidth = 1280;
globalThis.innerHeight = 800;
const mem = await import('../../js/ui/memories.js');

// The confirm dialogs are answered OK straight away.
function answerDialogsOk(d) {
    const create = d.createElement.bind(d);
    d.createElement = tag => {
        const el = create(tag);
        if (String(tag).toLowerCase() === 'dialog') {
            const ok = create('button'); ok.dataset.r = '1';
            const cancel = create('button'); cancel.dataset.r = '0';
            el.querySelectorAll = sel => (sel === 'button' ? [cancel, ok] : []);
            el.showModal = () => { el.open = true; setTimeout(() => ok.click(), 0); };
        }
        return el;
    };
}

function page(routes = {}) {
    doc = new FakeDocument();
    globalThis.document = doc;
    answerDialogsOk(doc);
    for (const id of ['memoriesDialog', 'memoriesHeader', 'memBankSelect', 'memoriesTiles', 'memToolbarStatus',
                      'memImportReplaceBtn', 'memImportAddBtn', 'memExportReplaceBtn', 'memExportAddBtn']) {
        doc.add(id === 'memoriesDialog' ? 'dialog' : 'div', id);
    }
    calls = [];
    globalThis.fetch = fakeFetch({
        '/api/memorybank': { body: ['Contest'] },
        '/api/memory': { body: [] },
        ...routes
    }, calls);
}

beforeEach(() => {
    delete globalThis.openMemoriesPanel;
    delete globalThis.closeMemoriesPanel;
});

const options = () => doc.getElementById('memBankSelect').children;
const status = () => doc.getElementById('memToolbarStatus').textContent;

// ---- names from initMemoriesPanel ----

test('the starter bank option carries the app short name', async () => {
    page();
    mem.initMemoriesPanel({ appShort: 'IWC', appName: 'Icom Web Control' });
    mem.openMemoriesPanel();
    await settle();
    const opts = options();
    assert.equal(opts[0].value, '__rwc_starter__');
    assert.equal(opts[0].textContent, '📥 IWC Starter Bank (built-in)');
    assert.equal(opts[1].value, '__rwc_create_themed__');
    assert.equal(opts[2].value, '__rwc_bank_entries__');     // only once there are banks
    assert.equal(opts[3].textContent, 'Contest');
});

test('with no short name the starter bank text has no double space', async () => {
    page();
    mem.initMemoriesPanel();
    mem.openMemoriesPanel();
    await settle();
    assert.equal(options()[0].textContent, '📥 Starter Bank (built-in)');
});

test('server not responding names the app', async () => {
    page({ '/api/memory': new TypeError('Failed to fetch') });
    mem.initMemoriesPanel({ appShort: 'YWC', appName: 'Yaesu Web Control' });
    mem.openMemoriesPanel();
    await settle();
    assert.match(doc.getElementById('memoriesTiles').innerHTML, /is Yaesu Web Control still running\?/);
});

test('init makes the panel reachable from keyboard shortcuts', () => {
    page();
    mem.initMemoriesPanel({ appShort: 'IWC', appName: 'Icom Web Control' });
    assert.equal(typeof window.openMemoriesPanel, 'function');
    assert.equal(typeof window.closeMemoriesPanel, 'function');
    window.openMemoriesPanel();
    assert.equal(doc.getElementById('memoriesDialog').open, true);
    window.closeMemoriesPanel();
    assert.equal(doc.getElementById('memoriesDialog').open, false);
});

// ---- 409 shows the server's reason ----

test('Import: a 409 shows the reason', async () => {
    page({ '/api/memory/import-radio': { status: 409, body: { error: 'COM6 is busy: close the other program.' } } });
    mem.initMemoriesPanel({ appShort: 'IWC', appName: 'Icom Web Control' });
    await window.importMemories('add');
    assert.equal(status(), '✗ COM6 is busy: close the other program.');
    assert.equal(doc.getElementById('memImportAddBtn').disabled, false, 'buttons enabled again');
});

test('Import: a 409 with no JSON body falls back to the usual text', async () => {
    page({ '/api/memory/import-radio': { status: 409, body: 'not json{' } });
    mem.initMemoriesPanel();
    await window.importMemories('replace');
    assert.equal(status(), '✗ Load failed — is the radio connected?');
});

test('Import: other failures keep the usual text', async () => {
    page({ '/api/memory/import-radio': { status: 500, body: { error: 'boom' } } });
    mem.initMemoriesPanel();
    await window.importMemories('add');
    assert.equal(status(), '✗ Load failed — is the radio connected?');
});

test('Export to Radio: a 409 shows the reason', async () => {
    page({ '/api/memory/export-radio': { status: 409, body: { error: 'Port busy' } } });
    mem.initMemoriesPanel();
    await window.exportMemories('replace');
    assert.equal(status(), '✗ Port busy');
});

test('Export to Radio (Add): a 409 shows the reason, other failures the usual text', async () => {
    page({ '/api/memory/export-radio-add': { status: 409, body: { error: 'Port busy' } } });
    mem.initMemoriesPanel();
    await window.exportMemories('add');
    assert.equal(status(), '✗ Port busy');

    page({ '/api/memory/export-radio-add': { status: 503, body: {} } });
    mem.initMemoriesPanel();
    await window.exportMemories('add');
    assert.equal(status(), '✗ Save failed — is the radio connected?');
});

test('Import: success still reports the count', async () => {
    page({ '/api/memory/import-radio': { body: { imported: 4 } } });
    mem.initMemoriesPanel();
    await window.importMemories('add');
    assert.equal(status(), '✓ Loaded 4 from the radio');
});
