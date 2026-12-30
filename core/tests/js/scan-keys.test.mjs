// The M▸SCAN key says why a scan stopped, unless the operator stopped it
// (Toine, IWC D#318: a bank scan stopped and the key said nothing).
import { test } from 'node:test';
import assert from 'node:assert/strict';

const store = new Map([['rwc.listScan.source', 'list']]);
globalThis.localStorage = { getItem: k => store.get(k) ?? null, setItem: (k, v) => store.set(k, String(v)) };
globalThis.document = { createElement: () => ({ dataset: {}, appendChild() {}, addEventListener() {} }) };
globalThis.Option = class {};
const { scanKeys, scanKeyDefs } = await import('../../js/radio-panel/scan-keys.js');

async function subAfter(stoppedBy) {
    const answer = { scanning: true };
    globalThis.fetch = async url => ({
        ok: true,
        json: async () => String(url).includes('radio-support') ? { scanning: true }
            : answer.scanning ? { scanning: true, source: 'list' } : { scanning: false, source: 'list', stoppedBy },
    });
    let sub;
    const panel = { setKey: (id, s) => { if (id === 'scan' && 'sub' in s) sub = s.sub; } };
    await new Promise(done => {
        scanKeys(panel, { onStart: () => { answer.scanning = false; }, onStop: done });
    });
    return sub;
}

for (const [why, text] of [['signal', 'SIGNAL'], ['tuned', 'TUNED'], ['transmit', 'TX'],
    ['disconnected', 'NO RADIO'], ['error', 'FAILED'], ['radio', 'ENDED'], ['operator', '']]) {
    test(`stopped by ${why}: "${text}"`, async () => assert.equal(await subAfter(why), text));
}

// A scan started from the Memories window lights M▸SCAN too, and its reason
// shows there (Toine, IWC D#318).
const listScan = await import('../../js/ui/list-scan.js');
function idlePanel() {
    const answer = { scanning: false, stoppedBy: 'none' }, seen = [];
    globalThis.fetch = async (url, opts) => {
        if (opts?.method === 'POST') answer.scanning = JSON.parse(opts.body).action === 'start';
        return { ok: true, json: async () => String(url).includes('radio-support') ? {} : { source: 'list', ...answer } };
    };
    const panel = { setKey: (id, s) => { if (id === 'scan' && 'sub' in s) seen.push(s); }, openKeyList() {} };
    return { answer, seen, panel };
}

test('a scan started by the Memories window lights M▸SCAN and shows why it stopped', async () => {
    const { answer, seen, panel } = idlePanel();
    let starts = 0;
    const done = new Promise(res => scanKeys(panel, { onStart: () => starts++, onStop: res }));
    await listScan.startScan();
    assert.equal(seen.at(-1).on, true);
    answer.scanning = false; answer.stoppedBy = 'signal';
    await done;
    assert.equal(starts, 1);
    assert.deepEqual(seen.at(-1), { on: false, sub: 'SIGNAL' });
});

test('a scan started on another page is picked up', async () => {
    const { answer, seen, panel } = idlePanel();
    const lit = new Promise(res => scanKeys(panel, { onStart: res }));
    answer.scanning = true;
    const keep = setTimeout(() => {}, 5000);   // the follower's timer doesn't keep Node alive
    await lit;
    clearTimeout(keep);
    assert.equal(seen.at(-1).on, true);
    answer.scanning = false;
});

test("a scan the keys start themselves is counted once, on its own key", async () => {
    const { answer, panel } = idlePanel();
    const lit = [];
    panel.setKey = (id, s) => { if (s.on) lit.push(id); };
    let starts = 0;
    const keys = scanKeys(panel, { onStart: () => starts++ });
    await keys.startRadio('select', 'sscan');
    assert.equal(starts, 1);
    assert.deepEqual(lit, ['sscan']);
    await keys.stop();
});

test('RADIO SCAN is only on a radio with scans of its own', () => {
    assert.deepEqual(scanKeyDefs({ radioScan: true }).map(k => k.label), ['M▸SCAN', 'RADIO SCAN']);
    assert.deepEqual(scanKeyDefs({ radioScan: false }).map(k => k.label), ['M▸SCAN']);
});

test("a radio's own scan started elsewhere lights RADIO SCAN, not M▸SCAN", async () => {
    const { answer, panel } = idlePanel();
    const idle = globalThis.fetch, lit = [];
    globalThis.fetch = async (url, opts) => {
        const r = await idle(url, opts), d = await r.json();
        return { ok: true, json: async () => (answer.scanning ? { ...d, scanning: true, source: 'radio', kind: 'vfo-up' } : d) };
    };
    panel.setKey = (id, s) => { if (s.on) lit.push(id + ' ' + s.sub); };
    answer.scanning = true;
    await new Promise(res => scanKeys(panel, { onStart: res }));
    assert.deepEqual(lit, ['rscan VFO ▴']);
    answer.scanning = false;
});

// Toine, IWC D#318: M▸SCAN starts at once with the settings chosen in the
// Memories window, even when the Memory Panel last used a radio scan.
test('M▸SCAN sends the settings chosen in the Memories window', async () => {
    const { answer, seen, panel } = idlePanel();
    const idle = globalThis.fetch;
    let sent, refuse = null;
    globalThis.fetch = async (url, opts) => {
        if (opts?.method === 'POST') sent = JSON.parse(opts.body);
        if (refuse && opts?.method === 'POST') return { ok: false, json: async () => ({ error: refuse }) };
        if (String(url).includes('radio-support')) return { ok: true, json: async () => ({ squelchStop: true, listResume: true, listListen: true, radioScans: ['memory'] }) };
        return idle(url, opts);
    };
    listScan.setBank('6m');
    listScan.setLevel('squelch');
    await listScan.setListen(3);
    await listScan.setListResume('time');
    listScan.choose('radio:memory');
    const keys = scanKeys(panel);
    const rest = ms => new Promise(res => setTimeout(res, ms));
    keys.press('scan');
    await rest(30);
    assert.deepEqual(sent, { action: 'start', source: 'list', squelch: true, bank: '6m', resume: 'time', listen: 3 });
    assert.deepEqual(seen.at(-1), { on: true, sub: 'SQL' });
    answer.waiting = true;                                  // staying on a signal: still lit
    await rest(900);
    assert.deepEqual(seen.at(-1), { on: true, sub: 'SIGNAL' });
    answer.waiting = false;
    await rest(900);
    assert.deepEqual(seen.at(-1), { on: true, sub: 'SQL' });
    keys.press('scan');                                     // a second press stops it
    await rest(30);
    assert.equal(sent.action, 'stop');
    refuse = 'There is no bank called 6m.';
    keys.press('scan');
    await rest(30);
    assert.deepEqual([seen.at(-1).on, seen.at(-1).sub], [false, 'NO BANK']);
    listScan.setBank(''); listScan.choose('5');
    localStorage.setItem('rwc.listScan.resume', 'off');
    localStorage.setItem('rwc.listScan.listen', '1');
});

// Half a second is offered, but anyone who has never chosen keeps 1 second.
test('the listening time starts at 1 s and half a second can be chosen', async () => {
    const idle = globalThis.fetch;
    const sent = [];
    globalThis.fetch = async (url, opts) => { sent.push(JSON.parse(opts.body)); return { ok: true, json: async () => ({}) }; };
    try {
        for (const kept of ['', '4', 'x']) {
            localStorage.setItem('rwc.listScan.listen', kept);
            assert.equal(listScan.getListen(), 1);
        }
        await listScan.startListScan();
        assert.equal('listen' in sent.at(-1), false);
        await listScan.setListen('0.5');
        assert.deepEqual(sent.at(-1), { action: 'listen', listen: 0.5 });
        await listScan.startListScan();
        assert.equal(sent.at(-1).listen, 0.5);
    } finally {
        localStorage.setItem('rwc.listScan.listen', '1');
        globalThis.fetch = idle;
    }
});

test("RADIO SCAN lists the radio's scans and what they do on a signal", async () => {
    const { panel } = idlePanel();
    const sent = [];
    globalThis.fetch = async (url, opts) => {
        if (opts?.method === 'POST') sent.push(JSON.parse(opts.body));
        return { ok: true, json: async () => String(url).includes('radio-support') ? { radioScans: ['memory', 'vfo-up'], scanResume: ['pause', 'time'] }
            : String(url).includes('scan-resume') ? { value: 'pause' } : { source: 'radio', scanning: false } };
    };
    const keys = scanKeys(panel);
    const items = await new Promise(res => { panel.openKeyList = (id, i) => res(i); keys.press('rscan'); });
    assert.deepEqual(items.map(i => i.group ?? i.label), ["START THE RADIO'S OWN SCAN", 'Memory scan', 'VFO scan up',
        'WHEN IT FINDS A SIGNAL', '✓ Resume: pause while the signal lasts', 'Resume: go on after 5 s']);
    await items[5].run();
    items[2].run();
    await new Promise(res => setTimeout(res, 20));
    assert.deepEqual(sent, [{ value: 'time' }, { action: 'start', source: 'radio', kind: 'vfo-up' }]);
    await keys.stop();
});

// Which memory the list scan is on, or stopped on (Toine, IWC D#318).
test('the panel is told the place in the list, and when it is left', async () => {
    const { answer, panel } = idlePanel();
    const seen = [];
    const keys = scanKeys(panel, { onPlace: p => seen.push(p && p.text) });
    Object.assign(answer, { scanning: true, inUse: true, number: 4, count: 7, frequencyHz: 14_074_000 });
    await keys.look();
    const until = async n => { for (let i = 0; i < 60 && seen.length < n; i++) await new Promise(r => setTimeout(r, 50)); };
    await until(1);
    Object.assign(answer, { number: 5, frequencyHz: 14_080_000 });
    await until(2);
    Object.assign(answer, { scanning: false, stoppedBy: 'signal' });
    for (let i = 0; i < 40 && keys.running; i++) await new Promise(r => setTimeout(r, 50));
    assert.equal(keys.running, '');
    assert.deepEqual(seen, ['SCAN 4', 'SCAN 5'], 'the number stays when it stops');
    Object.assign(answer, { inUse: false, number: 0, count: 0 });
    await keys.look();
    assert.deepEqual(seen, ['SCAN 4', 'SCAN 5', null]);
});

test('a place counts only on its own frequency', () => {
    const p = listScan.placeOf({ source: 'list', inUse: true, number: 3, count: 7, frequencyHz: 14_074_000 });
    assert.equal(listScan.samePlace(p, 14_074_010), true);
    assert.equal(listScan.samePlace(p, 14_075_000), false);
    assert.equal(listScan.samePlace(null, 0), false);
    assert.equal(listScan.placeOf({ source: 'list', inUse: true, number: 0, frequencyHz: 1 }), null);
    assert.equal(listScan.placeOf({ source: 'radio', scanning: true, frequencyHz: 1 }), null);
});
