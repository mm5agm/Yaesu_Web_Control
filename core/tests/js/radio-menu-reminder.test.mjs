// radio-menu-reminder.js is a classic script shared by YWC and IWC. Each app
// gives its own "Saving…" text in data-saving-text on the script tag, and a
// page may word the saved message with window.radioMenuSavedText(data).
// The script runs here in a vm context with a fake DOM and fetch.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
import { FakeDocument, fakeFetch, settle } from './fake-dom.mjs';

const SRC = readFileSync(new URL('../../js/ui/radio-menu-reminder.js', import.meta.url), 'utf8');

const REMINDER = { supported: true, pending: false, show: true, message: 'No save yet.' };

// Run the script; returns the document, the fetch calls and a start() that
// fires its first check (the script waits 3 s for the page to settle).
function load({ savingText, routes, savedHook, path = '/' } = {}) {
    const doc = new FakeDocument();
    doc.add('main', 'main');
    doc.currentScript = doc.createElement('script');
    if (savingText !== undefined) doc.currentScript.dataset.savingText = savingText;
    const timers = [];
    const calls = [];
    const ctx = {
        document: doc,
        location: { pathname: path },
        fetch: fakeFetch({ '/api/radiomenu/reminder': { body: REMINDER }, ...routes }, calls),
        setTimeout: (fn, ms) => { timers.push({ fn, ms }); return timers.length; },
        CustomEvent: class { constructor(type, init) { this.type = type; this.detail = init?.detail; } },
        console
    };
    ctx.window = ctx;
    ctx.self = ctx;
    ctx.top = ctx;
    ctx.opener = null;
    if (savedHook) ctx.radioMenuSavedText = savedHook;
    vm.runInNewContext(SRC, ctx);
    return {
        doc, calls, timers,
        async start() { timers.shift()?.fn(); await settle(); }
    };
}

function parts(doc) {
    const box = doc.getElementById('radioMenuReminder');
    assert.ok(box, 'reminder box shown');
    const [text, , , , status] = box.children;
    return { box, text, status, save: doc.getElementById('radioMenuReminderSave'), later: doc.getElementById('radioMenuReminderLater') };
}

test('shows the reminder with the server message', async () => {
    const r = load();
    await r.start();
    const { text } = parts(r.doc);
    assert.match(text.textContent, /Save your radio settings\? No save yet\./);
});

test('the saving text comes from data-saving-text on the script tag', async () => {
    const r = load({
        savingText: 'Saving: about ten seconds. Nothing on the radio is changed.',
        routes: { '/api/radiomenu/save': () => new Promise(() => {}) }   // never answers
    });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    assert.equal(p.status.textContent, 'Saving: about ten seconds. Nothing on the radio is changed.');
    assert.equal(p.save.disabled, true);
    assert.equal(p.later.disabled, true);
});

test('without data-saving-text a plain saving text is shown', async () => {
    const r = load({ routes: { '/api/radiomenu/save': () => new Promise(() => {}) } });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    assert.equal(p.status.textContent, 'Saving: reading the menu, then the front panel settings.');
});

test('the default saved message gives the count and the file', async () => {
    const r = load({ routes: { '/api/radiomenu/save': { body: { name: 'm.json', path: 'C:\\saves\\m.json', knobs: 12 } } } });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    await settle();
    assert.equal(p.text.textContent, 'Saved the menu and 12 front panel settings to C:\\saves\\m.json.');
    assert.equal(r.doc.getElementById('radioMenuReminderSave'), null, 'Save now removed');
    assert.equal(p.later.textContent, 'Close');
    assert.equal(r.doc.events.at(-1).type, 'radiomenu-saved');
    assert.equal(r.doc.events.at(-1).detail, 'm.json');
});

test('the default saved message says when the front panel pass stopped', async () => {
    const r = load({ routes: { '/api/radiomenu/save': { body: { path: 'p.json', knobs: 3, knobsStopped: 'radio stopped answering' } } } });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    await settle();
    assert.equal(p.text.textContent,
        'Saved the menu and 3 front panel settings to p.json. Front panel settings not all saved: radio stopped answering');
});

test('a missing knob count reads as 0', async () => {
    const r = load({ routes: { '/api/radiomenu/save': { body: { path: 'p.json' } } } });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    await settle();
    assert.equal(p.text.textContent, 'Saved the menu and 0 front panel settings to p.json.');
});

test('window.radioMenuSavedText words the saved message when a page sets it', async () => {
    const seen = [];
    const r = load({
        savedHook: d => { seen.push(d); return `IWC saved ${d.knobs} levels.`; },
        routes: { '/api/radiomenu/save': { body: { path: 'p.json', knobs: 7 } } }
    });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    await settle();
    assert.equal(p.text.textContent, 'IWC saved 7 levels.');
    assert.equal(seen[0].path, 'p.json');
});

test('a failed save shows the reason and lets the user try again', async () => {
    const r = load({ routes: { '/api/radiomenu/save': { status: 409, body: { error: 'COM6 is in use' } } } });
    await r.start();
    const p = parts(r.doc);
    p.save.click();
    await settle();
    assert.equal(p.status.textContent, 'Not saved: COM6 is in use');
    assert.equal(p.save.disabled, false);
    assert.equal(p.later.disabled, false);
});

test('Not now hides it and tells the server', async () => {
    const r = load({ routes: { '/api/radiomenu/reminder/later': { body: {} } } });
    await r.start();
    parts(r.doc).later.click();
    await settle();
    assert.equal(r.doc.getElementById('radioMenuReminder'), null);
    assert.ok(r.calls.some(c => c.url === '/api/radiomenu/reminder/later' && c.method === 'POST'));
});

test('nothing is shown on the exit page', async () => {
    const r = load({ path: '/exit' });
    assert.equal(r.timers.length, 0);
});
