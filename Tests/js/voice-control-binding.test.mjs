// voice-control.js binds mic keys that appear after it has run: Experimental
// clones them from templates as its dock mounts, the Radio page builds them in
// its VOICE window. Runs the script against a small fake DOM.
// Run from the repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const SRC = readFileSync(new URL('../../core/js/ui/voice-control.js', import.meta.url), 'utf8');

function el(id) {
    const listeners = {};
    const classes = new Set();
    return {
        id, isConnected: true, dataset: {}, style: { display: 'none' }, title: '', value: '', textContent: '',
        listeners,
        classList: {
            add: (...c) => c.forEach(x => classes.add(x)),
            remove: (...c) => c.forEach(x => classes.delete(x)),
            contains: c => classes.has(c),
        },
        addEventListener(type, fn) { (listeners[type] ??= []).push(fn); },
        fire(type, e = {}) { (listeners[type] ?? []).forEach(fn => fn.call(this, { button: 0, preventDefault() {}, ...e })); },
    };
}

function page() {
    const byId = new Map();
    const docListeners = {};
    const winListeners = {};
    const posts = [];
    const document = {
        readyState: 'complete',
        documentElement: { dataset: { app: 'ywc' } },
        getElementById: id => byId.get(id) ?? null,
        addEventListener(type, fn) { (docListeners[type] ??= []).push(fn); },
    };
    const window = {
        ywcVoiceEnabled: true,
        ywcVoiceNudgeStepHzA: 1000,
        addEventListener(type, fn) { (winListeners[type] ??= []).push(fn); },
    };
    const ctx = {
        window, document, console,
        setTimeout: () => 0,
        fetch: (url, opts) => { posts.push({ url, method: opts?.method ?? 'GET' }); return Promise.resolve({ ok: false, json: async () => null }); },
    };
    vm.createContext(ctx);
    vm.runInContext(SRC, ctx);
    return {
        window, posts,
        addMic(vfo) {
            const parts = { container: el('voiceMicContainer' + vfo), btn: el('voiceMicBtn' + vfo), step: el('voiceNudgeStepSelect' + vfo), heard: el('voiceLastHeard' + vfo) };
            byId.set(parts.container.id, parts.container);
            byId.set(parts.btn.id, parts.btn);
            byId.set(parts.step.id, parts.step);
            byId.set(parts.heard.id, parts.heard);
            return parts;
        },
        removeMic(vfo, parts) {
            parts.btn.isConnected = false;
            for (const k of ['voiceMicContainer', 'voiceMicBtn', 'voiceNudgeStepSelect', 'voiceLastHeard']) byId.delete(k + vfo);
        },
        doc(type) { (docListeners[type] ?? []).forEach(fn => fn({})); },
        win(type, detail) { (winListeners[type] ?? []).forEach(fn => fn({ detail })); },
    };
}

test('a mic added after the script ran is bound when the Experimental panel mounts', () => {
    const p = page();
    const a = p.addMic('A');
    assert.equal(a.container.style.display, 'none');
    p.win('ywc-flex-template-mounted', { component: 'vfoA' });
    assert.equal(a.container.style.display, '');
    assert.equal(a.step.value, '1000');
    a.btn.fire('mousedown');
    assert.ok(p.posts.some(x => x.url === '/api/voice/start?vfo=A'));
    assert.ok(a.btn.classList.contains('voice-mic-listening'));
});

test('window.ywcVoice.scan binds the Radio page mics, and only once', () => {
    const p = page();
    const a = p.addMic('A');
    p.window.ywcVoice.scan();
    p.window.ywcVoice.scan();
    assert.equal(a.btn.listeners.mousedown.length, 1);
    a.btn.fire('mousedown');
    p.doc('mouseup');
    const stops = p.posts.filter(x => x.url === '/api/voice/stop');
    assert.equal(stops.length, 1, 'one release, one stop');
    assert.ok(!a.btn.classList.contains('voice-mic-listening'));
});

test('a panel mounted again gets a working mic, and the old one is let go', () => {
    const p = page();
    const first = p.addMic('B');
    p.window.ywcVoice.scan();
    p.removeMic('B', first);
    const second = p.addMic('B');
    p.win('ywc-flex-template-mounted', { component: 'vfoB' });
    assert.equal(second.container.style.display, '');
    second.btn.fire('mousedown');
    assert.ok(p.posts.some(x => x.url === '/api/voice/start?vfo=B'));
});

test('other Experimental panels do not cause a scan', () => {
    const p = page();
    const a = p.addMic('A');
    p.win('ywc-flex-template-mounted', { component: 'meters' });
    assert.equal(a.container.style.display, 'none');
});

test('voice off: nothing is bound', () => {
    const ctx = { window: { ywcVoiceEnabled: false }, document: { documentElement: { dataset: { app: 'ywc' } } }, console };
    vm.createContext(ctx);
    vm.runInContext(SRC, ctx);
    assert.equal(ctx.window.ywcVoice, undefined);
});
