// voice-control.js is a classic script shared by YWC and IWC: it names its
// window values from <html data-app> and stays out of the way when voice is off.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { runInThisContext } from 'node:vm';

// A classic script, not a module: run its source afresh for each page.
const SOURCE = readFileSync(new URL('../../js/ui/voice-control.js', import.meta.url), 'utf8');

function setUpPage({ app, gaugeFaces, enabled = true } = {}) {
    const dataset = {};
    if (app) dataset.app = app;
    if (gaugeFaces) dataset.gaugeFaces = gaugeFaces;
    const handlers = {};
    globalThis.window = globalThis;
    globalThis.document = {
        documentElement: { dataset },
        readyState: 'complete',
        getElementById: () => null,
        addEventListener: () => {},
    };
    globalThis.addEventListener = () => {};
    globalThis.fetch = async () => ({ ok: false });
    globalThis.signalRConnection = { on: (name, fn) => { handlers[name] = fn; } };
    for (const p of ['ywc', 'iwc']) {
        delete globalThis[p + 'Voice'];
        delete globalThis[p + 'VoiceEnabled'];
    }
    if (enabled) globalThis[(app ?? (gaugeFaces === 'icom' ? 'iwc' : 'ywc')) + 'VoiceEnabled'] = true;
    return { handlers };
}

async function load() {
    runInThisContext(SOURCE, { filename: 'voice-control.js' });
}

test('IWC gets window.iwcVoice with scan and help', async () => {
    setUpPage({ app: 'iwc' });
    await load();
    assert.equal(typeof window.iwcVoice?.scan, 'function');
    assert.equal(typeof window.iwcVoice?.help, 'function');
    assert.equal(window.ywcVoice, undefined);
});

test('YWC gets window.ywcVoice', async () => {
    setUpPage({ app: 'ywc' });
    await load();
    assert.equal(typeof window.ywcVoice?.scan, 'function');
    assert.equal(window.iwcVoice, undefined);
});

test('falls back on IWC gauge faces when data-app is missing', async () => {
    setUpPage({ gaugeFaces: 'icom' });
    await load();
    assert.equal(typeof window.iwcVoice?.help, 'function');
});

test('does nothing when voice is off for this app', async () => {
    const { handlers } = setUpPage({ app: 'iwc', enabled: false });
    globalThis.ywcVoiceEnabled = true;   // the other app's flag must not count
    await load();
    assert.equal(window.iwcVoice, undefined);
    assert.equal(handlers.VoiceStatusUpdate, undefined);
});

test('a voice "set step" moves the shared tuning step of the right app', async () => {
    const { handlers } = setUpPage({ app: 'iwc' });
    const calls = [];
    globalThis.iwcTuningStep = { set: (...a) => calls.push(a) };
    globalThis.ywcTuningStep = { set: () => assert.fail('wrong app') };
    const select = { value: '' };
    const btn = { dataset: {}, classList: { add() {}, remove() {}, contains() { return false; } },
                  addEventListener() {}, isConnected: true, style: {} };
    const els = { voiceMicContainerA: { style: {}, classList: { remove() {}, add() {} } },
                  voiceMicBtnA: btn, voiceNudgeStepSelectA: Object.assign(select, { addEventListener() {} }) };
    document.getElementById = id => els[id] ?? null;
    await load();
    handlers.RadioStateUpdate?.({ property: 'VoiceNudgeStepHzA', value: '100' });
    assert.equal(select.value, '100');
    assert.deepEqual(calls, [['A', 100, { fromVoice: true }]]);
    delete globalThis.iwcTuningStep;
    delete globalThis.ywcTuningStep;
});
