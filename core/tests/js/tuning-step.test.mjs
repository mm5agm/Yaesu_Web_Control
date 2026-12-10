// tuning-step.js picks its app from <html data-app>, keeps one store per page on
// window, and reconciles the voice nudge step once on load.

import { test } from 'node:test';
import assert from 'node:assert/strict';

let loadCount = 0;

function setUpPage({ app, gaugeFaces, saved = {}, server = {} } = {}) {
    const store = new Map(Object.entries(saved));
    const posts = [];
    const els = {};
    const dataset = {};
    if (app) dataset.app = app;
    if (gaugeFaces) dataset.gaugeFaces = gaugeFaces;
    globalThis.window = globalThis;
    globalThis.document = {
        documentElement: { dataset },
        getElementById: id => els[id] ?? null,
    };
    globalThis.localStorage = {
        getItem: k => (store.has(k) ? store.get(k) : null),
        setItem: (k, v) => store.set(k, String(v)),
        removeItem: k => store.delete(k),
    };
    globalThis.fetch = async (url, init) => { posts.push({ url, body: JSON.parse(init.body) }); return { ok: true }; };
    globalThis.requestAnimationFrame = fn => fn();
    for (const p of ['ywc', 'iwc']) {
        for (const k of ['TuningStep', 'TuningSteps', 'FormatTuningStep', 'TuningStepWired',
                         'VoiceNudgeStepHzA', 'VoiceNudgeStepHzB']) delete globalThis[p + k];
    }
    for (const [k, v] of Object.entries(server)) globalThis[k] = v;
    return { store, posts, els };
}

async function load() {
    loadCount += 1;
    return import(`../../js/ui/tuning-step.js?t=${loadCount}`);
}

test('appPrefix reads data-app, then IWC gauge faces, then defaults to ywc', async () => {
    setUpPage({ app: 'iwc' });
    const { appPrefix } = await load();
    assert.equal(appPrefix({ documentElement: { dataset: { app: 'ywc' } } }), 'ywc');
    assert.equal(appPrefix({ documentElement: { dataset: { app: 'iwc' } } }), 'iwc');
    assert.equal(appPrefix({ documentElement: { dataset: { gaugeFaces: 'icom' } } }), 'iwc');
    assert.equal(appPrefix({ documentElement: { dataset: {} } }), 'ywc');
});

test('IWC keeps its own window names and storage prefix', async () => {
    const { store } = setUpPage({ app: 'iwc' });
    const { tuningStep } = await load();
    assert.equal(window.iwcTuningStep, tuningStep);
    assert.equal(window.ywcTuningStep, undefined);
    assert.equal(typeof window.iwcFormatTuningStep, 'function');
    tuningStep.set('A', 100);
    assert.ok([...store.keys()].some(k => k.startsWith('iwc.tuningStep.')));
});

test('YWC keeps its own window names and storage prefix', async () => {
    const { store } = setUpPage({ app: 'ywc' });
    const { tuningStep } = await load();
    assert.equal(window.ywcTuningStep, tuningStep);
    assert.equal(window.iwcTuningStep, undefined);
    tuningStep.set('B', 10);
    assert.ok([...store.keys()].some(k => k.startsWith('ywc.tuningStep.')));
});

test('a second copy of the module reuses the first store and does not wire twice', async () => {
    const { posts } = setUpPage({ app: 'ywc' });
    const first = await load();
    const second = await load();
    assert.equal(first.tuningStep, second.tuningStep);
    first.tuningStep.set('A', 100);
    assert.equal(posts.length, 1, 'one voice POST per change, not one per copy');
});

test('announces into vfoStatusAnnounce, else _sr_live', async () => {
    const page = setUpPage({ app: 'iwc' });
    page.els._sr_live = { textContent: '' };
    const { tuningStep } = await load();
    tuningStep.set('A', 100);
    assert.match(page.els._sr_live.textContent, /VFO A tuning step/);

    const ywc = setUpPage({ app: 'ywc' });
    ywc.els.vfoStatusAnnounce = { textContent: '' };
    ywc.els._sr_live = { textContent: '' };
    const again = await load();
    again.tuningStep.set('B', 10);
    assert.match(ywc.els.vfoStatusAnnounce.textContent, /VFO B tuning step/);
    assert.equal(ywc.els._sr_live.textContent, '');
});

test('reconciles the voice nudge step on load only when it differs', async () => {
    const page = setUpPage({ app: 'iwc', server: { iwcVoiceNudgeStepHzA: 10_000, iwcVoiceNudgeStepHzB: 1_000 } });
    await load();
    await Promise.resolve();
    // Wheel default is 1 kHz: A differs (10 kHz server) and is sent, B agrees.
    assert.deepEqual(page.posts.map(p => p.body), [{ stepHz: 1_000, vfo: 'A' }]);
});

test('a change from the voice dropdown is not echoed back, and big steps are not sent', async () => {
    const page = setUpPage({ app: 'ywc' });
    const { tuningStep } = await load();
    tuningStep.set('A', 100, { fromVoice: true });
    tuningStep.set('B', 1_000_000);
    assert.equal(page.posts.length, 0);
});
