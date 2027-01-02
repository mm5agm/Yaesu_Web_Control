// Yaesu Web Control - browser checks for the pages and pop-outs
//
//   node Tests/ui/ywc-ui.mjs [--base http://localhost:8080] [--headed] [--only text]
//
// The app must already be running. Nothing here reaches the radio: every
// write is stubbed and recorded, and the mode / frequency the pages see comes
// from the test, not from the radio (see core/tests/ui/browser-harness.mjs).
// So it is safe to run with the radio connected, but it does not prove
// anything about CAT itself - only that the pages do the right thing with
// what the radio reports.

import { Browser, Suite, expect, sleep } from '../../core/tests/ui/browser-harness.mjs';

const args = process.argv.slice(2);
const arg = (name, fallback) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : fallback; };
const BASE = arg('--base', 'http://localhost:8080').replace(/\/$/, '');
const ONLY = arg('--only', '');
const SETTLE = 2000 + 700; // core's MODE_SETTLE_MS, plus margin

const PAGES = [
    '/', '/About', '/feedback', '/ApplicationSetup', '/AudioFilter', '/Calibrations',
    '/Calibration/MeterCalibration', '/MeterCalibration',
    '/CwReader', '/CwSend', '/Diagnostics', '/DxSpots', '/Labels', '/Memories',
    '/Ports', '/RadioDisplay', '/RemoteAudio', '/RttyTuner', '/Settings', '/UserManual', '/radio-s', '/controls', '/gauges',
    '/rtty-contest/window?p=both', '/rtty-contest/window?p=waterfall', '/rtty-contest/window?p=wheel', '/RttyTuner?contest=true', '/RttyTuner?contest=true&decode=true',
];

const suite = new Suite(`Yaesu Web Control UI checks against ${BASE}`);
const test = (name, fn) => { if (!ONLY || name.toLowerCase().includes(ONLY.toLowerCase())) suite.test(name, fn); };

let browser;
const open = (path, opts) => browser.open(BASE + path, opts);
const modeA = (page, mode) => page.state('ModeA', mode);
const visible = (page, sel) => page.eval(`(() => { const e = document.querySelector(${JSON.stringify(sel)}); return !!e && !e.hidden && e.getClientRects().length > 0; })()`);
const text = (page, sel) => page.eval(`document.querySelector(${JSON.stringify(sel)})?.textContent ?? null`);

// Same-origin requests a page made that failed, minus ones that are about the
// radio's state rather than the page (a disconnected radio 5xx's some reads).
// KNOWN are faults that predate the pop-out work, reported as notes so a new
// one still fails. Remove a line when its fault is fixed.
const KNOWN = [
    // e.g. /^404 \/some\/old\.js/,   // why, and where it is tracked
];
const pageFaults = page => page.failed.filter(f => !/^5\d\d \/api\//.test(f) && !KNOWN.some(k => k.test(f)));
const knownFaults = page => [...new Set(page.failed.filter(f => KNOWN.some(k => k.test(f))))];

// ---------------------------------------------------------------- preflight

test('build serves the core modules and not the deleted local copies', async () => {
    const status = async p => (await fetch(BASE + p)).status;
    for (const p of ['/js/hub/hub-connection.js', '/js/dx/dx-spots-panel.js', '/js/popout/popout-mode-pause.js', '/js/modes/mode-panel-guard.js', '/js/dialogs/feature-setup.js']) {
        expect(await status(p) === 200, `${p} is not served - is the app built from this branch?`);
    }
    for (const p of ['/js/ui/hub-connection.js', '/js/ui/dx-spots-panel.js', '/js/ui/feature-setup.js']) {
        expect(await status(p) === 404, `${p} is still served - the app is running an older build`);
    }
});

// ------------------------------------------------------- feature set-up pop-outs
// core/js/dialogs/feature-setup.js, shared with IWC. The state is faked, so
// no test reads or writes the real settings.
const FS_STATE = {
    dxCluster: { enabled: false, host: '', port: 7300, callsign: '' },
    cwAudio: { rxDevice: 'Line (USB AUDIO  CODEC) [Windows WASAPI]', devices: [
        { key: 'Microphone (Webcam) [Windows WASAPI]', name: 'Microphone (Webcam) [Windows WASAPI]', likelyRadio: false },
        { key: 'Line (USB AUDIO  CODEC) [Windows WASAPI]', name: 'Line (USB AUDIO  CODEC) [Windows WASAPI]', likelyRadio: true },
    ] },
};
const fsOpen = path => open(path, { settleMs: 1500, before: `__rwcTest.getOverrides['/api/feature-setup/state'] = ${JSON.stringify(FS_STATE)};` });

for (const path of ['/', '/flexui'])
    test(`${path}: provides the CW audio and DX cluster set-up pop-outs`, async () => {
        const page = await fsOpen(path);
        try {
            await page.waitFor(`!!window.radioFeatureSetup`, { timeoutMs: 8000, what: 'window.radioFeatureSetup' });
            expect(await page.eval(`radioFeatureSetup.provides('cw-audio') && radioFeatureSetup.provides('dx-cluster')`), 'a pop-out is missing');
        } finally { await page.close(); }
    });

test('CW audio pop-out: lists the devices from /state, saves only the one picked', async () => {
    const page = await fsOpen('/');
    try {
        await page.waitFor(`!!window.radioFeatureSetup`, { timeoutMs: 8000, what: 'window.radioFeatureSetup' });
        await page.eval(`radioFeatureSetup.open('cw-audio')`);
        await page.waitFor(`document.getElementById('featureSetupDialog')?.open`, { what: 'the dialog' });
        const sel = await page.eval(`(() => { const s = document.getElementById('fsCwRx'); return { v: s.value, opts: [...s.options].map(o => o.textContent) }; })()`);
        expect(sel.v === 'Line (USB AUDIO  CODEC) [Windows WASAPI]', `selected "${sel.v}"`);
        expect(sel.opts.some(t => /CODEC\) \[Windows WASAPI\] \(looks like the radio\)/.test(t)), `options ${JSON.stringify(sel.opts)}`);
        await page.eval(`(() => { const s = document.getElementById('fsCwRx'); s.value = 'Microphone (Webcam) [Windows WASAPI]'; document.getElementById('featureSetupSave').click(); })()`);
        // The page also posts the voice nudge steps as it loads: count only the set-up saves.
        await page.waitFor(`__rwcTest.writes.some(w => w.path.startsWith('/api/feature-setup/'))`, { what: 'the save' });
        const w = (await page.writes()).filter(x => x.path.startsWith('/api/feature-setup/'));
        expect(w.length === 1 && w[0].path === '/api/feature-setup/audio-rx' && w[0].body.device === 'Microphone (Webcam) [Windows WASAPI]', `wrote ${JSON.stringify(w)}`);
    } finally { await page.close(); }
});

test('DX cluster pop-out: saves the four cluster fields', async () => {
    const page = await fsOpen('/');
    try {
        await page.waitFor(`!!window.radioFeatureSetup`, { timeoutMs: 8000, what: 'window.radioFeatureSetup' });
        await page.eval(`radioFeatureSetup.open('dx-cluster')`);
        await page.waitFor(`document.getElementById('featureSetupDialog')?.open`, { what: 'the dialog' });
        await page.eval(`(() => {
            document.getElementById('fsDxHost').value = 'dx.example.org';
            document.getElementById('fsDxCall').value = 'n0call';
            document.getElementById('featureSetupSave').click();
        })()`);
        await page.waitFor(`__rwcTest.writes.some(w => w.path.startsWith('/api/feature-setup/'))`, { what: 'the save' });
        const w = (await page.writes()).filter(x => x.path.startsWith('/api/feature-setup/'));
        expect(w.length === 1 && w[0].path === '/api/feature-setup/dx-cluster'
            && JSON.stringify(w[0].body) === JSON.stringify({ enabled: true, host: 'dx.example.org', port: 7300, callsign: 'n0call' }),
            `wrote ${JSON.stringify(w)}`);
    } finally { await page.close(); }
});

test('/CwSend: the Break-in list sets the radio, follows it, and never sends', async () => {
    const page = await open('/CwSend');
    try {
        const value = () => page.eval(`document.getElementById('cwSendBreakInSelect').value`);
        await page.state('CwBreakIn', '0');
        expect(await value() === '0', 'does not follow the radio');
        await page.clearWrites();
        await page.eval(`(() => { const s = document.getElementById('cwSendBreakInSelect'); s.value = '1'; s.dispatchEvent(new Event('change')); })()`);
        await page.waitFor(`document.getElementById('cwSendBanner').hidden`, { what: 'the break-in-off banner going' });
        const ws = await page.writes();
        expect(ws.length === 1 && ws[0].path === '/api/cat/cw/breakin' && ws[0].body.mode === '1', `wrote ${JSON.stringify(ws)}`);
        expect(await value() === '1', 'the list went back');
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- every page

for (const path of PAGES) {
    test(`page loads cleanly: ${path}`, async note => {
        const page = await open(path, { settleMs: 2500 });
        try {
            const faults = pageFaults(page);
            for (const k of knownFaults(page)) note(`known, older than this branch: ${k}`);
            expect(faults.length === 0, `failed requests:\n${faults.join('\n')}`);
            expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
            const hub = await page.eval('({ started: __rwcTest.started, errors: __rwcTest.startErrors, handlers: __rwcTest.handlers.length })');
            expect(hub.errors.length === 0, `hub failed to start: ${hub.errors.join('; ')}`);
            if (hub.handlers && !hub.started) note('registered hub handlers but the hub had not connected after 2.5 s');
            const writes = await page.writes();
            if (writes.length) note(`writes on load (stubbed): ${writes.map(w => `${w.method} ${w.path}`).join(', ')}`);
            if (page.consoleErrors.length) note(`console errors: ${page.consoleErrors.slice(0, 3).join(' | ')}`);
        } finally { await page.close(); }
    });
}

test('Calibrations page shows the tables, not its loading text', async () => {
    const page = await open('/Calibrations');
    try {
        await page.waitFor(`!document.getElementById('calibration-app').textContent.includes('Loading')`,
            { timeoutMs: 5000, what: 'calibration-editor.js to replace the loading text' });
        const t = await text(page, '#calibration-app');
        expect(!t.includes('Failed'), `the page says: ${t.slice(0, 120)}`);
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- pop-outs

// Layout = null, so no site.js: radio-window-yaesu.js has to start the hub
// itself, and before 7097f86c it never did - the window loaded and stayed dead.
test('/RadioWindow?g=mem: the window draws and its hub connects', async () => {
    const page = await open('/RadioWindow?g=mem', { settleMs: 2500 });
    try {
        const r = await page.eval(`({ started: __rwcTest.started, panels: [...document.querySelectorAll('.rp-wpanel')].length, text: document.body.textContent })`);
        expect(!/No such window/.test(r.text), 'window group not found');
        expect(r.panels > 0, 'no panels drawn');
        expect(r.started, 'hub never started');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// CW's panels each pop out alone (Rick W2JAZ, 2026-11-24): keyer and memories
// at /RadioWindow?g=cw&p=..., showing that panel and nothing else.
test('/RadioWindow?g=cw&p=keyer and p=cwMem: one panel alone; a bad panel says so', async () => {
    for (const [p, title] of [['keyer', 'KEYER'], ['cwMem', 'MEMORIES']]) {
        const page = await open('/RadioWindow?g=cw&p=' + p, { settleMs: 2500 });
        try {
            const r = await page.eval(`({ ids: [...document.querySelectorAll('.rp-wpanel')].map(b => b.dataset.panel), title: document.title, started: __rwcTest.started })`);
            expect(r.ids.join() === p, `panels drawn: ${r.ids.join()}`);
            expect(r.title.startsWith('CW · ' + title), `title: ${r.title}`);
            expect(r.started, 'hub never started');
            expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
        } finally { await page.close(); }
    }
    // The whole CW window keeps a ⇱ on each panel (Colin, 2026-11-25).
    const whole = await open('/RadioWindow?g=cw', { settleMs: 2500 });
    try {
        const keys = await whole.eval(`[...document.querySelectorAll('.rp-wpanel-head button')].filter(b => b.textContent === '⇱').map(b => b.closest('.rp-wpanel').dataset.panel).join()`);
        expect(keys === 'keyer,cwMem,cwReader,cwSend', `⇱ keys in the whole window: ${keys}`);
    } finally { await whole.close(); }
    const bad = await open('/RadioWindow?g=cw&p=nope', { settleMs: 1500 });
    try { expect(/No such panel/.test(await bad.eval('document.body.textContent')), 'a bad panel id drew something'); } finally { await bad.close(); }
});

// Classic's Memory Keyer on /radio: the CW window's MEMORIES panel. Writes are
// stubbed, so M1 here never reaches the radio.
test('/RadioWindow?g=cw: MEMORIES shows M1-M5, saves, and a key sends its slot', async () => {
    const page = await open('/RadioWindow?g=cw', { settleMs: 2500 });
    try {
        await page.eval(`__rwcTest.getOverrides['/api/cat/cw/playing'] = { playing: false }`);
        const r = await page.eval(`(() => {
            const box = [...document.querySelectorAll('.rp-wpanel')].find(p => p.dataset.panel === 'cwMem');
            return box ? { keys: [...box.querySelectorAll('.rp-wkey')].map(k => k.textContent), boxes: box.querySelectorAll('input').length } : null;
        })()`);
        expect(r, 'no MEMORIES panel in the CW window');
        expect(r.boxes === 5, `expected 5 message boxes, got ${r.boxes}`);
        expect(['M1', 'M2', 'M3', 'M4', 'M5', 'SAVE'].every(k => r.keys.includes(k)), `keys: ${r.keys.join(', ')}`);

        await page.clearWrites();
        await page.eval(`(() => {
            const box = document.querySelector('.rp-wpanel[data-panel="cwMem"]');
            const inputs = box.querySelectorAll('input');
            inputs[0].value = 'CQ TEST';
            [...box.querySelectorAll('.rp-wkey')].find(k => k.textContent === 'SAVE').click();
        })()`);
        await sleep(300);
        let w = await page.writes();
        const save = w.find(x => x.path === '/api/cat/cw/messages');
        expect(save && Array.isArray(save.body) && save.body.length === 5 && save.body[0] === 'CQ TEST', `save write: ${JSON.stringify(w)}`);

        await page.clearWrites();
        await page.eval(`[...document.querySelectorAll('.rp-wpanel[data-panel="cwMem"] .rp-wkey')].find(k => k.textContent === 'M1').click()`);
        await sleep(300);
        w = await page.writes();
        const send = w.find(x => x.path === '/api/cat/cw/send');
        expect(send && send.body?.slot === 1 && send.body?.message === 'CQ TEST', `send write: ${JSON.stringify(w)}`);
        const keys = await page.eval(`[...document.querySelectorAll('.rp-wpanel[data-panel="cwMem"] .rp-wkey')].slice(0, 5).map(k => ({ t: k.textContent, d: k.disabled }))`);
        expect(keys[0].t.startsWith('▶') && keys.slice(1).every(k => k.d), `while playing: ${JSON.stringify(keys)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/RadioWindow?g=cw: BREAK-IN click steps it, the wheel steps SPEED', async () => {
    const page = await open('/RadioWindow?g=cw', { settleMs: 2500 });
    try {
        const vals = `[...document.querySelectorAll('.rp-wpanel[data-panel="keyer"] .rp-wval')]`;
        await page.eval(`__rwcTest.state('CwSpeed', 22); __rwcTest.state('CwPitch', 30); __rwcTest.state('CwBreakIn', '1')`);
        await sleep(200);
        const shown = await page.eval(`(() => {
            const k = ${vals}.find(k => /^(OFF|SEMI|FULL|--)$/.test(k.textContent));
            return k ? k.textContent : null;
        })()`);
        expect(shown, 'no BREAK-IN value in the KEYER panel');
        const next = { OFF: '1', SEMI: '2', FULL: '0', '--': '0' }[shown];
        await page.clearWrites();
        await page.eval(`${vals}.find(k => k.textContent === ${JSON.stringify(shown)}).click()`);
        await sleep(300);
        let w = (await page.writes()).filter(x => x.path === '/api/cat/cw/breakin');
        expect(w.length === 1 && w[0].body?.mode === next, `shown ${shown}, writes: ${JSON.stringify(w)}`);

        // The wheel over SPEED steps it: up one notch is +1 wpm.
        const wpm = await page.eval(`parseInt(${vals}[0].textContent, 10)`);
        await page.clearWrites();
        await page.eval(`${vals}[0].parentElement.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, bubbles: true, cancelable: true }))`);
        await sleep(300);
        w = (await page.writes()).filter(x => x.path === '/api/cat/cw/speed');
        expect(Number.isFinite(wpm) && w.length === 1 && w[0].body?.speed === wpm + 1, `speed ${wpm}, writes: ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

async function modePopoutChecks({ path, pausedSel, announceSel, name, good, bad, note }) {
    const page = await open(path);
    try {
        await modeA(page, good);
        await page.waitFor(`document.querySelector(${JSON.stringify(pausedSel)}).hidden`, { what: `${name} running in ${good}` });

        // A blip out and straight back never pauses it.
        await modeA(page, bad);
        await sleep(400);
        await modeA(page, good);
        await sleep(SETTLE);
        expect(!(await visible(page, pausedSel)), `${name} paused after a 400 ms blip to ${bad}`);

        // Settled in the wrong mode: pauses, says why, and says so aloud.
        await page.clearWrites();
        await modeA(page, bad);
        await sleep(1000);
        expect(!(await visible(page, pausedSel)), `${name} paused before the settle time`);
        await sleep(SETTLE - 1000);
        expect(await visible(page, pausedSel), `${name} did not pause after ${bad} settled`);
        const why = await text(page, pausedSel);
        expect(why.includes(bad), `paused text does not name ${bad}: "${why}"`);
        await page.waitFor(`document.querySelector(${JSON.stringify(announceSel)}).textContent === ${JSON.stringify(`${name} paused, mode is now ${bad}`)}`,
            { timeoutMs: 2000, what: 'pause announcement' });
        const onPause = await page.writes();

        // Back in its mode: running again at once, no settle wait.
        await page.clearWrites();
        await modeA(page, good);
        await sleep(300);
        expect(!(await visible(page, pausedSel)), `${name} did not resume at once on ${good}`);
        await page.waitFor(`document.querySelector(${JSON.stringify(announceSel)}).textContent === ${JSON.stringify(`${name} running again`)}`,
            { timeoutMs: 2000, what: 'resume announcement' });
        const onResume = await page.writes();

        expect(page.exceptions.length === 0, `exceptions: ${page.exceptions.join('; ')}`);
        return { onPause, onResume };
    } finally { await page.close(); }
}

test('CW Reader pop-out pauses outside CW and resumes in CW', async note => {
    await modePopoutChecks({ path: '/CwReader', pausedSel: '#cwReaderPaused', announceSel: '#cwReaderAnnounce',
        name: 'CW reader', good: 'CW-U', bad: 'USB', note });
});

test('RTTY Tuner pop-out pauses outside RTTY/DATA/SSB and resumes', async note => {
    const { onPause, onResume } = await modePopoutChecks({ path: '/RttyTuner', pausedSel: '#rttyTunerPaused', announceSel: '#rttyTunerAnnounce',
        name: 'RTTY panel', good: 'RTTY-L', bad: 'CW-U', note });
    expect(onPause.some(w => /\/api\/rtty\/tuner\/stop/.test(w.path)), `no tuner stop sent on pause (sent: ${onPause.map(w => w.path).join(', ') || 'nothing'})`);
    expect(onResume.some(w => /\/api\/rtty\/tuner\/start/.test(w.path)), `no tuner start sent on resume (sent: ${onResume.map(w => w.path).join(', ') || 'nothing'})`);
});

test('RTTY Tuner pop-out stays running in every mode it belongs to', async () => {
    const page = await open('/RttyTuner');
    try {
        for (const m of ['RTTY-L', 'RTTY-U', 'DATA-L', 'DATA-U', 'PSK', 'LSB', 'USB']) {
            await modeA(page, m);
        }
        await sleep(SETTLE);
        expect(!(await visible(page, '#rttyTunerPaused')), 'paused in one of its own modes');
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- main page dialogs

// DEEP's list of every station in the passband. The server is faked, so this
// is about the page: a line is asked for by its id, the list gives way to the
// text, and CW Send opens beside it without taking the keyboard or sending.
const fakeStations = state => `(() => {
    const line = (id, freqHz, text) => ({ id, freqHz, toneHz: 600, snrDb: 12, wpm: 22, text, quiet: false, sending: id === 7 });
    __rwcTest.getOverrides['/api/cw/poll'] = {
        running: true, audioDevicesOpen: true, cursor: 0, text: '', pitchHz: 600, filterWidthHz: 3000, mode: 'CW-U',
        decoder: 'deep', deep: { problem: null, keepingUp: true },
        allStations: { state: '${state}', limited: false, stations: '${state}' !== 'list' ? [] : [
            line(7, 14024100, 'CQ CQ DE AA9ZZZ AA9ZZZ K '.repeat(12)), line(3, 14025310, 'TU 5NN')] } };
})()`;

test('Index: a station chosen from the CW reader\'s list opens CW Send beside it, and sends nothing', async () => {
    const page = await open('/', { settleMs: 2500 });
    try {
        await modeA(page, 'CW-U');
        await sleep(SETTLE);
        await page.eval(fakeStations('list'));
        await page.eval(`document.getElementById('cwReaderDialog').open || window.cwReaderPanel.toggle()`);
        await page.eval(`document.getElementById('cwReaderDeepBtn').click()`);
        await page.waitFor(`document.querySelectorAll('#cwReaderStationLines .cwr-stn').length === 2`, { what: 'two station lines' });
        const box = await page.eval(`(() => {
            const r = s => { const b = document.querySelector(s).getBoundingClientRect(); return { l: b.left, r: b.right, h: b.height }; };
            const stn = '#cwReaderStationLines .cwr-stn';
            return { long: r(stn + ':nth-child(1)'), short: r(stn + ':nth-child(2)'), tail: r(stn + ':nth-child(1) .cwr-stn-tail'),
                     longText: r(stn + ':nth-child(1) .cwr-stn-tail > span'), shortTail: r(stn + ':nth-child(2) .cwr-stn-tail'),
                     shortText: r(stn + ':nth-child(2) .cwr-stn-tail > span') };
        })()`);
        expect(Math.abs(box.long.h - box.short.h) < 1, `a long line is taller: ${JSON.stringify(box)}`);
        expect(Math.abs(box.longText.r - box.tail.r) < 2, `the newest text is out of sight: ${JSON.stringify(box)}`);
        expect(Math.abs(box.shortText.l - box.shortTail.l) < 2, `short text is not at the left: ${JSON.stringify(box)}`);

        const look = await page.eval(`[...document.querySelectorAll('#cwReaderStationLines .cwr-stn')].map(b => ({
            dot: getComputedStyle(b.querySelector('.cwr-stn-now')).backgroundColor, dim: +getComputedStyle(b).opacity,
            snr: b.querySelector('.cwr-stn-snr').textContent, bar: getComputedStyle(b.querySelector('.cwr-stn-snr')).backgroundSize }))`);
        expect(look[0].dot === 'rgb(61, 220, 106)' && look[0].dim === 1 && look[1].dot !== look[0].dot && look[1].dim < 1,
            `the station sending does not stand out: ${JSON.stringify(look)}`);
        expect(look[0].snr === '12 dB' && look[0].bar.startsWith('48%'), `no strength: ${JSON.stringify(look)}`);

        // The harness answers a write with {}; this one needs the server's yes.
        await page.eval(`(() => { const f = window.fetch; window.fetch = async (u, i) => {
            const r = await f(u, i);
            return String(u).startsWith('/api/cw/allstations/select') ? new Response(JSON.stringify({ ok: true, message: 'Tuned.',
                allStations: { state: 'one', limited: false, stations: [] } })) : r; }; })()`);
        await page.clearWrites();
        await page.eval(fakeStations('one'));
        await page.eval(`(() => { const b = document.querySelectorAll('#cwReaderStationLines .cwr-stn')[1]; b.focus(); b.click(); })()`);
        await page.waitFor(`document.getElementById('cwReaderStations').hidden && !document.getElementById('cwReaderOut').hidden`, { what: 'the text back' });
        await page.waitFor(`document.getElementById('cwReaderAllBtn').textContent === 'Back to all stations'`, { what: 'the way back' });
        const asked = (await page.writes()).filter(w => w.path.startsWith('/api/cw/allstations/')).map(w => w.path);
        expect(asked.join() === '/api/cw/allstations/select?id=3', `asked: ${asked}`);
        const send = `document.getElementById('cwSendDialog')`;
        await page.waitFor(`${send}.open`, { what: 'CW Send open' });
        expect(await page.eval(`document.activeElement.id`) === 'cwReaderOut', 'the keyboard is not on the text');
        // Beside it, not over it: both have to be read at once.
        const at = await page.eval(`['cwReaderDialog', 'cwSendDialog'].map(id => { const b = document.getElementById(id).getBoundingClientRect();
            return { l: b.left, r: b.right, t: b.top, b: b.bottom }; }).concat({ w: innerWidth, h: innerHeight })`);
        const [rd, sd, win] = at;
        expect(sd.l >= rd.r || sd.r <= rd.l || sd.t >= rd.b || sd.b <= rd.t, `CW Send covers the reader: ${JSON.stringify(at)}`);
        expect(await page.eval(`(() => { const d = document.getElementById('cwReaderDialog'); return d.scrollWidth <= d.clientWidth; })()`), 'the reader is wider than its box');
        expect([rd, sd].every(b => b.l >= 0 && b.t >= 0 && b.r <= win.w), `a box is off the window: ${JSON.stringify(at)}`);

        // The same from the reader's own window, which tells this page.
        await page.eval(`${send}.close()`);
        await page.eval(`new BroadcastChannel('ywc-cw-station').postMessage({})`);
        await page.waitFor(`${send}.open`, { what: 'CW Send open for the pop-out' });
        const sent = (await page.writes()).filter(w => /\/cw\/send|\/tx|ptt|keyer/i.test(w.path));
        expect(sent.length === 0, `something was sent: ${JSON.stringify(sent)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('Index: M1 to M5 in CW Send send their text once, with the callsign filled in', async () => {
    const page = await open('/', { settleMs: 2500 });
    try {
        await modeA(page, 'CW-U');
        await sleep(SETTLE);
        await page.eval(`__rwcTest.getOverrides['/api/cat/cw/memories'] = { messages: ['CQ DE {CALL} K', 'TU 73', '', 'UR 5NN', 'DE {CALL}'], callsign: 'AA9ZZZ' }`);
        await page.eval(`window.cwSendPanel.show()`);
        await page.waitFor(`document.getElementById('cwSendMem1').textContent === 'M1 CQ DE AA9ZZZ K'`, { what: 'M1 with its text' });
        expect(await page.eval(`document.getElementById('cwSendMem3').disabled`), 'an empty message can be pressed');
        const wide = await page.eval(`(() => { const d = document.getElementById('cwSendDialog').getBoundingClientRect();
            return [1, 2, 3, 4, 5].every(n => { const b = document.getElementById('cwSendMem' + n).getBoundingClientRect(); return b.width > 60 && b.right <= d.right; }); })()`);
        expect(wide, 'the five keys do not fit the panel');
        await page.clearWrites();
        // Every write is held back by the harness: nothing reaches a radio.
        await page.eval(`document.getElementById('cwSendMem5').click()`);
        await page.waitFor(`document.querySelectorAll('#cwSendLog .cws-line').length === 1`, { what: 'the line in the log' });
        await page.waitFor(`__rwcTest.writes.some(w => w.path === '/api/cat/cw/send')`, { what: 'the text handed to the server' });
        const text = await page.eval(`document.querySelector('#cwSendLog .cws-text').textContent`);
        expect(text === 'DE AA9ZZZ', `sent: ${text}`);
        const writes = await page.writes();
        expect(writes.some(w => JSON.stringify(w).includes('AA9ZZZ')), `nothing asked to be sent: ${JSON.stringify(writes)}`);
        expect(!JSON.stringify(writes).includes('CALL'), `the placeholder went out: ${JSON.stringify(writes)}`);
        await page.eval(`window.cwSendPanel.stop()`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('Index: CW reader dialog closes when the mode settles outside CW, not on a blip', async () => {
    const page = await open('/', { settleMs: 2500 });
    try {
        await modeA(page, 'CW-U');
        await sleep(SETTLE);
        await page.eval(`document.getElementById('cwReaderDialog').open || window.cwReaderPanel.toggle()`);
        await page.waitFor(`document.getElementById('cwReaderDialog').open`, { what: 'CW reader dialog open' });

        await modeA(page, 'USB'); await sleep(400); await modeA(page, 'CW-U');
        await sleep(SETTLE);
        expect(await page.eval(`document.getElementById('cwReaderDialog').open`), 'closed on a 400 ms blip');

        await modeA(page, 'USB');
        await sleep(SETTLE);
        expect(!(await page.eval(`document.getElementById('cwReaderDialog').open`)), 'still open after USB settled');
    } finally { await page.close(); }
});

test('Index: RTTY tuner dialog closes when the mode settles in CW, stays in USB', async () => {
    const page = await open('/', { settleMs: 2500 });
    try {
        await modeA(page, 'RTTY-L');
        await sleep(SETTLE);
        await page.eval(`document.getElementById('rttyTunerDialog').open || window.rttyTuner.toggle()`);
        await page.waitFor(`document.getElementById('rttyTunerDialog').open`, { what: 'RTTY tuner dialog open' });

        await modeA(page, 'USB');
        await sleep(SETTLE);
        expect(await page.eval(`document.getElementById('rttyTunerDialog').open`), 'closed in USB, where it belongs');

        await modeA(page, 'CW-U');
        await sleep(SETTLE);
        expect(!(await page.eval(`document.getElementById('rttyTunerDialog').open`)), 'still open after CW settled');
    } finally { await page.close(); }
});

// ------------------------------------------------------- front-panel state

// #228: the radio pushes MG over auto-information, the hub rebroadcasts it as
// "MicGain", and the slider used to sit still because no branch handled it.
test('Index: a MicGain broadcast moves the MIC Gain slider (#228)', async () => {
    const page = await open('/', { settleMs: 2500 });
    try {
        await page.state('MicGain', 33);
        await page.waitFor(`document.getElementById('micGainSlider')?.value === '33'`, { what: 'MIC Gain slider at 33' });
        expect(await text(page, '#micGainValue') === '33', `label shows ${await text(page, '#micGainValue')}`);
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- DX spots

const SPOT_HZ = 14_025_000;    // CW in every region's band plan
const SPOT = { callsign: 'T3ST', frequencyHz: SPOT_HZ, spotter: 'MM5AGM', comment: 'ui test', receivedUtc: new Date().toISOString(), isWatched: false };
const freqWrites = ws => ws.filter(w => w.path.startsWith('/api/cat/frequency/a'));
const modeWrites = ws => ws.filter(w => w.path.startsWith('/api/cat/mode/a'));

async function indexWithSpot() {
    const page = await open('/', { settleMs: 2500, before: `try { localStorage.setItem('dxOnlyWatched', '0'); } catch {}` });
    await page.eval(`(() => {
        window.dxOnlyWatched = false;
        window.dxSpotsPanel.setVfoFrequency(14_200_000);
        window.dxSpotsPanel.addSpot(${JSON.stringify(SPOT)});
        window.dxSpotsPanel.show();
    })()`);
    await page.waitFor(`document.getElementById('dxSpotsDialog').open && document.querySelector('#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]')`, { what: 'test spot row' });
    return page;
}

for (const auto of [true, false]) {
    test(`Index: clicking a DX spot ${auto ? 'changes' : 'does not change'} mode with auto-mode ${auto ? 'ON' : 'OFF'}`, async () => {
        const page = await indexWithSpot();
        try {
            await page.eval(`window.ywcAutoModeChangeOnTune = ${auto}`);
            await page.clearWrites();
            await page.click(`#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]`);
            await sleep(500);
            const ws = await page.writes();
            const f = freqWrites(ws);
            expect(f.length === 1 && f[0].body.frequencyHz === SPOT_HZ, `expected one frequency write of ${SPOT_HZ}, got ${JSON.stringify(f)}`);
            const m = modeWrites(ws);
            if (auto) expect(m.length === 1 && m[0].body.mode === '3', `expected one mode write of CW-U ("3"), got ${JSON.stringify(m)}`);
            else expect(m.length === 0, `mode written with auto-mode off: ${JSON.stringify(m)}`);
        } finally { await page.close(); }
    });
}

for (const auto of [true, false]) {
    test(`DxSpots pop-out: clicking a spot ${auto ? 'changes' : 'does not change'} mode with auto-mode ${auto ? 'ON' : 'OFF'}`, async () => {
        const before = `
            try { localStorage.setItem('dxOnlyWatched', '0'); } catch {}
            __rwcTest.getOverrides['/api/dxcluster/spots'] = [${JSON.stringify(SPOT)}];
            __rwcTest.getOverrides['/DxSpots?handler=AutoMode'] = { autoModeChangeOnTune: ${auto} };`;
        const page = await open('/DxSpots', { before });
        try {
            await page.state('FrequencyA', 14_200_000);
            await page.waitFor(`document.querySelector('#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]')`, { what: 'test spot row' });
            await page.clearWrites();
            await page.click(`#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]`);
            await sleep(800);
            const ws = await page.writes();
            const f = freqWrites(ws);
            expect(f.length === 1 && f[0].body.frequencyHz === SPOT_HZ, `expected one frequency write of ${SPOT_HZ}, got ${JSON.stringify(f)}`);
            const m = modeWrites(ws);
            if (auto) expect(m.length === 1 && m[0].body.mode === '3', `expected one mode write of CW-U ("3"), got ${JSON.stringify(m)}`);
            else expect(m.length === 0, `mode written with auto-mode off: ${JSON.stringify(m)}`);
        } finally { await page.close(); }
    });
}

test('DxSpots pop-out shows a spot pushed over the hub', async () => {
    const page = await open('/DxSpots', { before: `__rwcTest.getOverrides['/api/dxcluster/spots'] = [];` });
    try {
        await page.state('FrequencyA', 14_200_000);
        await page.state('DxSpot', { ...SPOT, callsign: 'T3ST2', frequencyHz: 14_030_000 });
        await page.waitFor(`document.querySelector('#dxSpotsTbody tr[data-hz="14030000"]')`, { timeoutMs: 3000, what: 'pushed spot row' });
    } finally { await page.close(); }
});

// Reverse Beacon Network strip (core/js/dx/rbn-bar.js). The state is faked and
// the save is stubbed, so the app never connects to the network here.
const RBN_STATE = { enabled: true, continent: '', continentOfSkimmer: false, wwaOnly: false, nearMiles: 0, grid: '',
    callsign: 'AA9ZZZ', suggestedGrid: 'AB12', status: 'connected', detail: '', nearSkimmers: 0, knownSkimmers: 0 };
const rbnOpen = (path, state = {}) => open(path, { settleMs: 1500, before: `
    try { localStorage.setItem('dxOnlyWatched', '0'); localStorage.removeItem('rbnOnSpectrum'); } catch {}
    __rwcTest.getOverrides['/api/dxcluster/spots'] = [];
    __rwcTest.getOverrides['/api/dxcluster/rbn'] = ${JSON.stringify({ ...RBN_STATE, ...state })};` });

test('DxSpots pop-out: the RBN filters show only with RBN spots on', async () => {
    for (const enabled of [false, true]) {
        const page = await rbnOpen('/DxSpots', { enabled });
        try {
            await page.waitFor(`document.getElementById('rbnEnabledChk')?.checked === ${enabled}`, { what: 'the RBN switch' });
            const shown = await page.eval(`document.getElementById('rbnFilters').getClientRects().length > 0`);
            expect(shown === enabled, `switch ${enabled}, filters shown ${shown}`);
        } finally { await page.close(); }
    }
});

test('DxSpots pop-out: Near me saves the distance and the grid square WSJT-X gave', async () => {
    const page = await rbnOpen('/DxSpots');
    try {
        await page.waitFor(`document.getElementById('rbnEnabledChk')?.checked`, { what: 'the RBN switch' });
        await page.clearWrites();
        await page.click('#rbnNearChk');
        await page.waitFor(`__rwcTest.writes.length > 0`, { what: 'the save' });
        const w = (await page.writes()).filter(x => x.path === '/api/dxcluster/rbn');
        expect(w.length === 1 && w[0].method === 'PUT' && w[0].body.enabled && w[0].body.nearMiles === 100 && w[0].body.grid === 'AB12',
            `saved ${JSON.stringify(w)}`);
    } finally { await page.close(); }
});

test('DxSpots pop-out marks an RBN spot and keeps it apart from a cluster one', async () => {
    const page = await rbnOpen('/DxSpots');
    try {
        await page.state('FrequencyA', 14_200_000);
        await page.state('DxSpot', SPOT);
        await page.state('DxSpot', { ...SPOT, isRbn: true, spotter: 'AA9YYY-#' });
        await page.waitFor(`document.querySelectorAll('#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]').length === 2`, { timeoutMs: 3000, what: 'both spots' });
        const tags = await page.eval(`[...document.querySelectorAll('#dxSpotsTbody tr[data-hz="${SPOT_HZ}"]')].filter(r => /RBN/.test(r.textContent)).length`);
        expect(tags === 1, `${tags} rows say RBN`);
    } finally { await page.close(); }
});

// Classic draws its labels on a canvas, the pop-out as elements: read both.
for (const path of ['/', '/RadioSpectrum'])
    test(`${path}: RBN spots are drawn on the spectrum, and go when switched off`, async () => {
        const spot = (call, hz, extra) => ({ ...SPOT, callsign: call, frequencyHz: hz, ...extra });
        const page = await open(path, { settleMs: path === '/' ? 2500 : 1500, before: `
            try { localStorage.setItem('dxOnlyWatched', '0'); localStorage.removeItem('rbnOnSpectrum'); } catch {}
            __rwcTest.getOverrides['/api/dxcluster/spots'] = ${JSON.stringify([spot('T3ST1', 14_070_000), spot('T3ST2', 14_080_000, { isRbn: true })])};
            window.__text = new Set();
            const ft = CanvasRenderingContext2D.prototype.fillText;
            CanvasRenderingContext2D.prototype.fillText = function (t, ...a) { window.__text.add(String(t)); return ft.call(this, t, ...a); };` });
        try {
            await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the spectrum hub handler' });
            await page.state('FrequencyA', 14_074_000);
            const seen = async () => {
                await page.eval(`window.__text.clear()`);
                await page.state('SdrStatus', { sdrId: 'A', status: 'streaming' });
                await page.state('SpectrumUpdate', { sdrId: 'A', bins: Array.from({ length: 475 }, () => -110), centreHz: 14_074_000, spanHz: 50_000, rfOrdered: true });
                await sleep(400);
                return page.eval(`['T3ST1', 'T3ST2'].filter(c => window.__text.has(c) || [...document.querySelectorAll('.rp-spectrum *')].some(e => e.textContent.trim().startsWith(c))).join()`);
            };
            const on = await seen();
            expect(on === 'T3ST1,T3ST2', `with RBN on the spectrum it drew "${on}"`);
            await page.eval(`import('/js/dx/rbn-spots.js').then(m => m.setRbnOnSpectrum(false))`);
            const off = await seen();
            expect(off === 'T3ST1', `switched off, it drew "${off}"`);
        } finally { await page.close(); }
    });

const dialogPos = page => page.eval(`(() => { const r = document.getElementById('dxSpotsDialog').getBoundingClientRect(); return { x: r.left, y: r.top }; })()`);
const allBands = page => page.eval(`document.getElementById('dxSpotsAllBandsChk').checked`);

test('Index: All bands switch toggles from its input and its label', async () => {
    const page = await indexWithSpot();
    try {
        const was = await allBands(page);
        await page.click('#dxSpotsAllBandsChk');
        expect(await allBands(page) === !was, 'clicking the switch itself did not toggle it');
        await page.click('label[for="dxSpotsAllBandsChk"]');
        expect(await allBands(page) === was, 'clicking the label did not toggle it');
    } finally { await page.close(); }
});

test('Index: a click on the All bands switch padding toggles it and does not drag', async note => {
    const page = await indexWithSpot();
    try {
        // A point inside the switch's div that is the div itself, not the
        // input or the label - the gap the README "Fixed since" row is about.
        const pt = await page.eval(`(() => {
            const div = document.getElementById('dxSpotsAllBandsChk').closest('.form-switch');
            const r = div.getBoundingClientRect();
            for (let y = r.top + 1; y < r.bottom; y += 2)
                for (let x = r.left + 1; x < r.right; x += 2)
                    if (document.elementFromPoint(x, y) === div) return { x, y };
            return null;
        })()`);
        if (!pt) { note('the switch div has no bare padding to click - every point is the input or label'); return; }
        const pos0 = await dialogPos(page);
        const was = await allBands(page);
        await page.drag(pt, { x: pt.x + 3, y: pt.y + 2 }, 2);   // a click with the slight wobble a real hand has
        const pos1 = await dialogPos(page);
        expect(Math.abs(pos1.x - pos0.x) < 1 && Math.abs(pos1.y - pos0.y) < 1, `the dialog moved by ${pos1.x - pos0.x}, ${pos1.y - pos0.y}`);
        expect(await allBands(page) === !was, `a click at (${pt.x}, ${pt.y}) on the switch padding did not toggle it`);
    } finally { await page.close(); }
});

test('Index: dragging the DX Spots title still moves the dialog', async () => {
    const page = await indexWithSpot();
    try {
        const from = await page.pointOf('#dxSpotsTitle');
        const pos0 = await dialogPos(page);
        await page.drag(from, { x: from.x + 120, y: from.y + 60 });
        const pos1 = await dialogPos(page);
        expect(Math.abs(pos1.x - pos0.x - 120) < 4 && Math.abs(pos1.y - pos0.y - 60) < 4,
            `expected a move of 120, 60; got ${pos1.x - pos0.x}, ${pos1.y - pos0.y}`);
    } finally { await page.close(); }
});

// The TX toggle key is site.js's. A shortcut on the same letter (u = USB)
// must not act too, held or not, and the ? list must say the key is taken.
const press = (page, key, code, extra = {}) => page.eval(`document.dispatchEvent(new KeyboardEvent('keydown',
    ${JSON.stringify({ key, code, bubbles: true, cancelable: true, ...extra })}))`);
for (const path of ['/', '/flexui']) test(`Keys: the TX key is not also a shortcut (${path})`, async () => {
    const page = await open(path, { settleMs: 2500 });
    try {
        for (const [p, v] of [['IsConnected', true], ['ActiveVfo', 0], ['FrequencyA', 14_074_000], ['ModeA', 'LSB']]) await page.state(p, v);
        // Control: with no TX key, u is USB, so the check below can fail.
        await page.eval(`window.ywcTxToggleKey = ''`);
        await page.clearWrites();
        await press(page, 'u', 'KeyU');
        expect(modeWrites(await page.writes()).length === 1, 'u did not set a mode with no TX key');

        await page.eval(`window.ywcTxToggleKey = 'u'`);
        await page.clearWrites();
        await press(page, 'u', 'KeyU');
        await press(page, 'u', 'KeyU', { repeat: true });
        const ws = await page.writes();
        expect(modeWrites(ws).length === 0, `the TX key also set the mode: ${JSON.stringify(modeWrites(ws))}`);
        const tx = ws.filter(w => w.path.startsWith('/api/cat/tx'));
        expect(tx.length === 1, `TX toggled ${tx.length} times for one press and one repeat`);

        // A held key: site.js ignores its repeats, so they reached the
        // shortcuts unmarked, and j (tune down) acted on every one.
        await page.eval(`window.ywcTxToggleKey = 'j'`);
        await page.clearWrites();
        await press(page, 'j', 'KeyJ', { repeat: true });
        await press(page, 'j', 'KeyJ', { repeat: true });
        await new Promise(r => setTimeout(r, 800));
        const held = freqWrites(await page.writes());
        expect(held.length === 0, `holding the TX key tuned: ${JSON.stringify(held)}`);

        await page.eval(`window.ywcTxToggleKey = 'u'`);
        await press(page, '?', 'Slash', { shiftKey: true });
        const help = await text(page, '#keyboardShortcutsDialog');
        expect(/no shortcut acts on this key/.test(help ?? ''), 'the ? list does not name the TX key');
    } finally { await page.close(); }
});

test('/RadioSpectrum: a click tunes there, and the readout names it first', async () => {
    const page = await open('/RadioSpectrum', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the spectrum hub handler' });
        await page.state('FrequencyA', 14_074_000);
        await page.state('ModeA', 'USB');
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_074_000, spanHz: 10_000, rfOrdered: true });
        // Three quarters of the way across a 10 kHz span on 14.074 is 14.0765.
        const read = await page.eval(`(() => {
            const el = document.querySelector('[data-pane="A"] .rp-spectrum');
            const rc = el.getBoundingClientRect(), x = rc.left + rc.width * 0.75, y = rc.top + rc.height / 2;
            el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: x, clientY: y }));
            const t = el.querySelector('.rp-xread').textContent;
            el.dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: x, clientY: y }));
            return t;
        })()`);
        expect(read === '14.076.500', `the readout said "${read}"`);
        await sleep(300);
        const w = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(w.length === 1 && w[0].body?.frequencyHz === 14_076_500, `frequency wrote ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio: the arrows at the scope edges move the dial one span', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        await page.state('FrequencyA', 14_100_000);
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_100_000, spanHz: 50_000, rfOrdered: true });
        const press = dir => page.eval(`document.querySelector('.rp-specpane-A .rp-jump-${dir}').click()`);
        const wrote = async () => (await page.writes()).filter(x => x.path === '/api/cat/frequency/a').map(x => x.body?.frequencyHz);
        await press('up');
        await sleep(300);
        expect(JSON.stringify(await wrote()) === '[14150000]', `▶ wrote ${JSON.stringify(await wrote())}`);
        await press('dn');
        await press('dn');
        await sleep(300);
        expect((await wrote()).at(-1) === 14_050_000, `◀ twice wrote ${JSON.stringify(await wrote())}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/RadioSpectrum: the arrows move the dial one span', async () => {
    const page = await open('/RadioSpectrum', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the spectrum hub handler' });
        await page.state('FrequencyA', 14_100_000);
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_100_000, spanHz: 50_000, rfOrdered: true });
        await page.eval(`document.querySelector('[data-pane="A"] .rp-jump-up').click()`);
        await sleep(300);
        const w = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(w.length === 1 && w[0].body?.frequencyHz === 14_150_000, `▶ wrote ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/rtty-contest: CAT has EDIT and ⇱ WINDOW, and REATTACH brings it back', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500, before: `
        window.__opened = [];
        window.open = (url, name) => { window.__opened.push([url, name]); return { closed: false, focus() {} }; };` });
    try {
        await page.eval(`document.querySelector('.rc-cat-key').click()`);
        const isOpen = () => page.eval(`!!document.querySelector('.rc-cat')?.open`);
        expect(await isOpen(), 'CAT did not open the buttons');
        await page.eval(`document.querySelector('.rc-cat-edit').click()`);
        await page.eval(`document.querySelector('.rc-cat-window').click()`);
        const opened = await page.eval(`JSON.stringify(window.__opened)`);
        expect(opened === '[["/Settings#catButtonsCard","_blank"],["/RadioWindow?g=catb","rwc-popout-radio-win-catb"]]', `opened ${opened}`);
        expect(!(await isOpen()), 'the pop-up stayed open with its window out');
        await page.eval(`(() => { const c = new BroadcastChannel('rwc-popout-radio-win-catb'); c.postMessage({ type: 'reattach' }); })()`);
        await sleep(300);
        expect(await isOpen(), 'REATTACH did not bring the pop-up back');
        expect(!(await page.eval(`document.querySelector('.rc-cat-key').classList.contains('on')`)), 'the CAT key stayed lit');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// GET /api/cat-buttons answers with these; everything else goes on as usual.
const catButtonsStub = `
    window.__cat = { band: '20m', max: 34, banks: ['RTTY', 'SSB'], buttons: [
        { n: 1, name: 'Wide', commands: 'NR00;', second: '', banks: ['SSB'], hasSecond: false, forBand: false, sendable: true },
        { n: 2, name: 'Narrow', commands: 'NR01;', second: 'NR00;', banks: ['RTTY', 'SSB'], hasSecond: true, forBand: false, sendable: true },
        { n: 3, name: 'Loose', commands: 'RF01;', second: '', banks: [], hasSecond: false, forBand: false, sendable: true }] };
    window.__puts = [];
    const catWas = window.fetch;
    window.fetch = (input, init = {}) => {
        const url = String(input?.url ?? input);
        if (url !== '/api/cat-buttons') return catWas(input, init);
        if (init.method === 'PUT') {
            const sent = JSON.parse(init.body);
            window.__puts.push(sent);
            const kept = sent.filter(b => b.name).map((b, i) => ({ ...b, n: i + 1 }));
            window.__cat = { ...window.__cat, buttons: kept, banks: [...new Set(kept.flatMap(b => b.banks))].sort() };
        }
        return Promise.resolve(new Response(JSON.stringify(window.__cat), { status: 200, headers: { 'Content-Type': 'application/json' } }));
    };`;

test('CAT buttons: BANK shows one bank, and is remembered', async () => {
    const page = await open('/RadioWindow?g=catb', { settleMs: 1500, before: catButtonsStub });
    try {
        const names = () => page.eval(`JSON.stringify([...document.querySelectorAll('button')].map(b => b.firstChild?.textContent).filter(t => ['Wide', 'Narrow', 'Loose'].includes(t)))`);
        await page.waitFor(`!!document.querySelector('.rwc-cat-bank select option[value="SSB"]')`, { what: 'the BANK list' });
        expect(await visible(page, '.rwc-cat-bank'), 'BANK is not shown');
        expect(await names() === '["Wide","Narrow","Loose"]', `All shows ${await names()}`);
        const pick = v => page.eval(`(() => { const s = document.querySelector('.rwc-cat-bank select'); s.value = ${JSON.stringify(v)}; s.dispatchEvent(new Event('change')); })()`);
        await pick('RTTY');
        expect(await names() === '["Narrow"]', `RTTY shows ${await names()}`);
        expect(await page.eval(`localStorage.getItem('rwc.catButtons.bank')`) === 'RTTY', 'the bank was not kept');
        await pick('');
        expect(await names() === '["Wide","Narrow","Loose"]', `All again shows ${await names()}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/Settings: CAT button banks are made, renamed, deleted and saved', async () => {
    const page = await open('/Settings#catButtonsCard', { settleMs: 1500, before: catButtonsStub });
    try {
        await page.eval(`localStorage.setItem('rwc.catButtons.bank', 'SSB')`);
        const click = id => page.eval(`document.getElementById('${id}').click()`);
        const type = v => page.eval(`document.getElementById('catButtonsBankName').value = ${JSON.stringify(v)}`);
        const pick = v => page.eval(`(() => { const s = document.getElementById('catButtonsBank'); s.value = ${JSON.stringify(v)}; s.dispatchEvent(new Event('change')); })()`);
        const ticks = () => page.eval(`[...document.querySelectorAll('#catButtonsRows input[type=checkbox]')].slice(0, 4).map(c => c.checked ? 1 : 0).join('')`);
        const tickShown = () => visible(page, '#catButtonsRows input[type=checkbox]');
        const rowCount = await page.eval(`document.querySelectorAll('#catButtonsRows > .row').length`);
        expect(rowCount === 34, `${rowCount} rows`);
        expect(!(await tickShown()), 'ticks show with no bank chosen');
        await pick('SSB');
        expect(await tickShown(), 'no ticks with a bank chosen');
        expect(await ticks() === '1100', `SSB ticks ${await ticks()}`);
        await type('Phone');
        await click('catButtonsBankRename');
        await type('rtty');
        await click('catButtonsBankNew');
        expect(await page.eval(`document.getElementById('catButtonsBank').options.length`) === 3, 'a second bank called RTTY was made');
        await type('VarAC');
        await click('catButtonsBankNew');
        await page.eval(`document.querySelectorAll('#catButtonsRows input[type=checkbox]')[2].click()`);
        await type('Empty');
        await click('catButtonsBankNew');
        await pick('RTTY');
        await click('catButtonsBankDelete');
        await click('catButtonsSave');
        await sleep(300);
        const sent = await page.eval(`JSON.stringify(window.__puts.map(p => p.slice(0, 3).map(b => b.banks)))`);
        expect(sent === '[[["Phone"],["Phone"],["VarAC"]]]', `saved ${sent}`);
        const said = await text(page, '#catButtonsStatus');
        expect(/saved/.test(said) && /Empty/.test(said), `said ${said}`);
        expect(await page.eval(`localStorage.getItem('rwc.catButtons.bank')`) === 'Phone', 'the window did not follow the new name');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/RadioSpectrum: the mouse wheel steps the dial by the board STEP', async () => {
    const page = await open('/RadioSpectrum', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the spectrum hub handler' });
        await page.state('FrequencyA', 12_000_550);
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 12_000_550, spanHz: 10_000, rfOrdered: true });
        await page.eval(`localStorage.setItem('ywc.radioPanel.stepHz', '1000')`);
        // Off the bands, so no DX spot is near to snap to. The pointer stays
        // mid-pane: the readout follows the trace as it slides.
        const reads = await page.eval(`(() => {
            const el = document.querySelector('[data-pane="A"] .rp-spectrum');
            const rc = el.getBoundingClientRect(), x = rc.left + rc.width / 2, y = rc.top + rc.height / 2;
            el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: x, clientY: y }));
            const before = el.querySelector('.rp-xread').textContent;
            el.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, clientX: x, clientY: y, deltaY: -100 }));
            return [before, el.querySelector('.rp-xread').textContent];
        })()`);
        expect(reads[0] === '12.000.550' && reads[1] === '12.001.000', `the readout said ${JSON.stringify(reads)}`);
        await sleep(300);
        let w = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(w.length === 1 && w[0].body?.frequencyHz === 12_001_000, `a notch up wrote ${JSON.stringify(w)}`);
        await page.eval(`(() => {
            const el = document.querySelector('[data-pane="A"] .rp-waterfall');
            el.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaY: 100 }));
        })()`);
        await sleep(300);
        w = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(w.length === 2 && w[1].body?.frequencyHz === 12_000_000, `a notch down wrote ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.radioPanel.stepHz')`).catch(() => {}); await page.close(); }
});

test('/rtty-contest: the tuner is docked, the strip follows the radio, and a click never changes the mode (#169)', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        const docked = await page.eval(`!!document.querySelector('.rc-tuner > #rttyTunerDialog[open]')`);
        expect(docked, 'the RTTY tuner is not open in the side slot');
        // 14.030 in USB: the band plan says CW there, which this page must not write.
        await page.state('FrequencyA', 14_030_000);
        await page.state('ModeA', 'USB');
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_030_000, spanHz: 10_000, rfOrdered: true });
        const strip = await page.eval(`document.querySelector('.rc-freq').textContent + ' ' + document.querySelector('.rc-top .rc-mode').selectedOptions[0]?.textContent`);
        expect(strip === '14.030.000 USB', `the strip said "${strip}"`);
        await page.eval(`(() => {
            const el = document.querySelector('.rc-holder:not([hidden]) .rp-spectrum');
            const rc = el.getBoundingClientRect(), x = rc.left + rc.width * 0.75, y = rc.top + rc.height / 2;
            el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: x, clientY: y }));
            el.dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: x, clientY: y }));
        })()`);
        await sleep(300);
        const all = await page.writes();
        const f = all.filter(x => x.path === '/api/cat/frequency/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 14_032_500, `frequency wrote ${JSON.stringify(f)}`);
        const m = all.filter(x => x.path.startsWith('/api/cat/mode'));
        expect(m.length === 0, `a mode was written: ${JSON.stringify(m)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/rtty-contest: a typed frequency tunes, and DX SPOTS hides the spot tags', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.eval(`(() => {
            document.querySelector('.rc-freq').click();
            const i = document.querySelector('.rc-freq-in');
            i.value = '7.0405';
            i.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
        })()`);
        await sleep(300);
        const f = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 7_040_500, `frequency wrote ${JSON.stringify(f)}`);

        await page.eval(`localStorage.setItem('ywc.rttyContest.spots', '1')`);
        await page.state('FrequencyA', 14_080_000);
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await page.state('DxSpot', { callsign: 'T3ST', frequencyHz: 14_081_000, receivedUtc: new Date().toISOString() });
        // The live cluster may add its own spots near 14.080, so look for ours.
        const tags = () => page.eval(`[...document.querySelectorAll('.rc-holder:not([hidden]) .rp-spot')].map(t => t.textContent)`);
        const before = await tags();
        await page.eval(`[...document.querySelectorAll('.rc-top button')].find(b => b.textContent === 'DX SPOTS').click()`);
        const after = await tags();
        expect(before.includes('T3ST') && after.length === 0, `spot tags before/after the switch: ${before}/${after}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.rttyContest.spots')`).catch(() => {}); await page.close(); }
});

// Bruce VK2RT, #250 2026-11-14: a SPOTS window, a 15 kHz span, and a
// brightness control for the waterfall.
// The SDR's span list. Without this the list follows the app's own setup: an ACC
// scope has only the radio's spans, so no 15 kHz (spectrum-refine.js).
const SDR_SOURCE = `__rwcTest.getOverrides['/api/sdr/refine'] = { available: true, source: 'SDRplay RSP1B', level: 0, max: 8 };`;

test('/rtty-contest: SPOTS opens the spots window, SPAN has 15 kHz, and WF BRIGHT is kept', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500, before: SDR_SOURCE });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        const saved = await page.eval(`localStorage.getItem('ywc.rttyContest.levels.A')`);
        await page.eval(`(() => { window.__opened = []; window.open = (u, n) => { window.__opened.push([u, n]); return null; }; window.alert = () => {}; })()`);
        await page.eval(`document.querySelector('.rc-top .rc-spots-win').click()`);
        const opened = await page.eval('window.__opened');
        expect(opened.length === 1 && opened[0][0] === '/DxSpots', `SPOTS opened ${JSON.stringify(opened)}`);

        const spans = await page.eval(`[...document.querySelectorAll('.rc-holder:not([hidden]) select option')].map(o => o.textContent)`);
        expect(spans.includes('SPAN 15 kHz'), `the SPAN list is ${JSON.stringify(spans)}`);

        await page.eval(`localStorage.setItem('ywc.rttyContest.levels.A', JSON.stringify({ auto: true, ref: null, range: null, bright: 0 }))`);
        await page.close();
        const p2 = await open('/rtty-contest', { settleMs: 1500 });
        try {
            const s = () => p2.eval(`document.querySelector('.rc-bright .rc-num').textContent`);
            expect(await s() === 'OFF', `WF BRIGHT starts at ${await s()}`);
            await p2.eval(`document.querySelector('.rc-bright-up').click(); document.querySelector('.rc-bright-up').click()`);
            const kept = JSON.parse(await p2.eval(`localStorage.getItem('ywc.rttyContest.levels.A')`));
            expect(await s() === '+12' && kept.bright === 12, `after two + it shows ${await s()} and keeps ${JSON.stringify(kept)}`);
            await p2.eval(`document.querySelector('.rc-bright-dn').click()`);
            expect(await s() === '+6', `after one - it shows ${await s()}`);
            expect(p2.exceptions.length === 0, `uncaught exceptions:\n${p2.exceptions.join('\n')}`);
        } finally {
            await p2.eval(saved == null ? `localStorage.removeItem('ywc.rttyContest.levels.A')`
                : `localStorage.setItem('ywc.rttyContest.levels.A', ${JSON.stringify(saved)})`).catch(() => {});
            await p2.close();
        }
    } catch (e) { await page.close().catch(() => {}); throw e; }
});

test('/rtty-contest: a span the server keeps from changing does not stay showing in SPAN', async () => {
    // Colin 2026-11-14: 15 kHz picked on the ACC scope, which kept 10 kHz,
    // still read "SPAN 15 kHz". The span write is stubbed, so the frames stay at 10 kHz.
    const page = await open('/rtty-contest', { settleMs: 1500, before: SDR_SOURCE });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 14_080_000);
        const bins = Array.from({ length: 475 }, () => -110);
        const frame = () => page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await frame();
        const sel = `document.querySelector('.rc-holder:not([hidden]) .rp-pane-span')`;
        expect(await page.eval(`${sel}.value`) === '10000', `SPAN starts at ${await page.eval(`${sel}.value`)}`);
        await page.eval(`(() => { const s = ${sel}; s.focus(); s.value = '15000'; s.dispatchEvent(new Event('change')); })()`);
        await sleep(200);
        const w = (await page.writes()).filter(x => x.path.startsWith('/api/sdr/span'));
        expect(w.length === 1 && w[0].path.includes('hz=15000'), `span wrote ${JSON.stringify(w)}`);
        await frame();
        expect(await page.eval(`${sel}.value`) === '10000', `after a 10 kHz frame SPAN shows ${await page.eval(`${sel}.value`)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('ACC scope panels list only the radio spans on RTTY Contest, the Radio panel and its pop-out', async () => {
    const acc = `__rwcTest.getOverrides['/api/sdr/refine'] = { available: true, source: 'ACC scope', level: 1, max: 8 };`;
    const views = [
        ['/rtty-contest', '.rc-holder:not([hidden]) .rp-pane-span'],
        ['/radio', '.rp-spec-tools select.rp-spec-span:not(.rwc-refine)'],
        ['/RadioSpectrum', '.rp-spop-span'],
    ];
    for (const [path, css] of views) {
        const page = await open(path, { settleMs: 1500, before: acc });
        try {
            const spans = await page.eval(`(() => { const s = document.querySelector(${JSON.stringify(css)}); return s ? [...s.options].map(o => o.value).filter(Boolean) : null; })()`);
            expect(spans && spans.length === 10 && !spans.includes('15000') && !spans.includes('2000000') && spans.includes('10000'),
                `${path}: the span list is ${JSON.stringify(spans)}`);
            expect(page.exceptions.length === 0, `${path}: uncaught exceptions:\n${page.exceptions.join('\n')}`);
        } finally { await page.close(); }
    }
});

test('/rtty-contest: a band key goes to the RTTY spot in RTTY-L, 60 m to the band memory, and the wheel over a digit tunes', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        const keys = await page.eval(`[...document.querySelectorAll('.rc-brow-A .rc-band')].map(b => b.dataset.band)`);
        expect(keys.includes('160m') && keys.includes('6m') && keys.includes('60m'), `MAIN band keys: ${keys}`);
        // The page starts in the RTTY mode saved in Settings, which may not be
        // RTTY-L on this PC. Pick it on the MODE list (the save is stubbed).
        await page.eval(`(() => { const s = document.querySelector('.rc-top .rc-mode'); s.value = 'RTTY-L'; s.dispatchEvent(new Event('change')); })()`);
        await sleep(400);
        await page.clearWrites();
        const band = b => page.eval(`document.querySelector('.rc-brow-A .rc-band[data-band="${b}"]').click()`);
        await band('20m');
        await sleep(400);
        let all = await page.writes();
        const f = all.filter(x => x.path === '/api/cat/frequency/a');
        const m = all.filter(x => x.path === '/api/cat/mode/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 14_080_000, `20m wrote ${JSON.stringify(f)}`);
        expect(m.length === 1 && m[0].body?.mode === '6', `20m mode wrote ${JSON.stringify(m)}`);
        await band('60m');
        await sleep(400);
        all = await page.writes();
        const b = all.filter(x => x.path === '/api/cat/band/a');
        expect(b.length === 1 && b[0].body?.band === '60m', `60m wrote ${JSON.stringify(b)}`);
        expect(all.filter(x => x.path === '/api/cat/mode/a').length === 2, 'no RTTY-L after the 60m band memory');

        // The key lit follows the frequency, however it got there.
        await page.state('FrequencyA', 7_040_000);
        const lit = await page.eval(`[...document.querySelectorAll('.rc-brow-A .rc-band.on')].map(b => b.dataset.band).join()`);
        expect(lit === '40m', `lit: "${lit}"`);

        // The wheel up over the kHz digit: one kHz up.
        await page.eval(`(() => {
            const d = document.querySelector('.rc-freq span[data-step="1000"]');
            d.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, bubbles: true, cancelable: true }));
        })()`);
        await sleep(400);
        const w = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a').slice(1);
        expect(w.length === 1 && w[0].body?.frequencyHz === 7_041_000, `the wheel wrote ${JSON.stringify(w)}`);
        const strip = await page.eval(`document.querySelector('.rc-freq').textContent`);
        expect(strip === '7.041.000', `the strip said "${strip}"`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Bruce VK2RT, 2026-10-26: he runs AFSK in DATA-L, so the band keys and
// the tuner must not keep putting the radio in RTTY-L. The MODE list shows
// the receiver's mode and keeps what is picked as the RTTY mode.
test('/rtty-contest: MODE shows the mode, a pick is kept before it is written, and the band keys use it', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        const shown = () => page.eval(`(() => { const s = document.querySelector('.rc-top .rc-mode'); return s.value + '|' + s.selectedOptions[0]?.textContent; })()`);
        const opts = await page.eval(`[...document.querySelectorAll('.rc-top .rc-mode option:not([disabled])')].map(o => o.value).join()`);
        expect(opts === 'RTTY-L,RTTY-U,DATA-L,DATA-U', `MODE offers ${opts}`);
        await page.state('ModeA', 'RTTY-U');
        let s = await shown();
        expect(s === 'RTTY-U|RTTY-U', `in RTTY-U MODE shows ${s}`);
        await page.state('ModeA', 'CW-U');
        s = await shown();
        expect(s === '|CW-U', `in CW-U MODE shows ${s}`);

        await page.eval(`(() => { const s = document.querySelector('.rc-top .rc-mode'); s.value = 'DATA-L'; s.dispatchEvent(new Event('change')); })()`);
        await sleep(400);
        let all = (await page.writes()).filter(x => x.path === '/api/rtty/mode' || x.path.startsWith('/api/cat/mode'));
        expect(all.length === 2 && all[0].path === '/api/rtty/mode' && all[0].body?.mode === 'DATA-L'
            && all[1].path === '/api/cat/mode/a' && all[1].body?.mode === '8', `the pick wrote ${JSON.stringify(all)}`);

        await page.eval(`document.querySelector('.rc-brow-A .rc-band[data-band="20m"]').click()`);
        await sleep(400);
        const m = (await page.writes()).filter(x => x.path === '/api/cat/mode/a');
        expect(m.length === 2 && m[1].body?.mode === '8', `the 20m key wrote ${JSON.stringify(m)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Bruce VK2RT, 2026-10-26: power, bandwidth and shift were the controls he
// wanted most. They sit in a box under the tuner.
test('/rtty-contest: PWR, WIDTH and SHIFT show the radio and write what is picked', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        for (const [p, v] of [['ModeA', 'RTTY-L'], ['IfWidthA', '11'], ['IfShiftA', 120], ['Power', 50]]) await page.state(p, v);
        await sleep(200);
        const shown = await page.eval(`['power', 'width', 'shift'].map(id => { const r = document.querySelector('.rc-ctl .rc-c-' + id); return r.querySelector('input,select').value + '|' + (r.querySelector('.rc-num')?.textContent ?? ''); }).join(' ')`);
        expect(shown === '50|50 W 11| 120|+120 Hz', `the box showed "${shown}"`);
        const widths = await page.eval(`document.querySelectorAll('.rc-ctl .rc-c-width option').length`);
        expect(widths > 5, `WIDTH offers ${widths} widths in RTTY-L`);
        await page.state('ModeA', 'FM');
        expect(await page.eval(`document.querySelector('.rc-ctl .rc-c-width select').disabled`), 'WIDTH is not greyed in FM');
        await page.state('ModeA', 'RTTY-L');

        await page.clearWrites();
        await page.eval(`(() => {
            const w = document.querySelector('.rc-ctl .rc-c-width select'); w.value = '9'; w.dispatchEvent(new Event('change'));
            const p = document.querySelector('.rc-ctl .rc-c-power input'); p.value = '30'; p.dispatchEvent(new Event('input')); p.dispatchEvent(new Event('change'));
            document.querySelector('.rc-ctl .rc-c-shift input').dispatchEvent(new MouseEvent('dblclick', { bubbles: true }));
        })()`);
        await sleep(400);
        const w = (await page.writes()).map(x => `${x.path} ${JSON.stringify(x.body)}`);
        expect(w.includes('/api/cat/ifwidth/a {"code":"9"}') && w.includes('/api/cat/power/a {"Watts":30}') && w.includes('/api/cat/ifshift/a {"shiftHz":0}') && w.length === 3,
            `the box wrote ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Bruce VK2RT, 2026-10-26: he never uses SUB, and wants only the bands he
// works. BANDS hides band keys per row, and SUB with its tab and its row.
test('/rtty-contest: BANDS hides band keys per row, and SUB with its tab and band row', async note => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    const clear = `['hiddenReceivers', 'hiddenBands.A', 'hiddenBands.B', 'receiver'].forEach(k => localStorage.removeItem('ywc.rttyContest.' + k))`;
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        if (!await page.eval(`!!document.querySelector('.rc-brow-B') && !!document.querySelector('.rp-spop-tab:nth-child(2)')`)) {
            note('needs a radio with SUB and an SDR B set in Settings (the MAIN / SUB tabs come with SDR B)'); return;
        }
        const seen = sel => page.eval(`[...document.querySelectorAll('${sel}')].filter(e => e.offsetParent !== null).length`);
        await page.eval(`document.querySelector('.rc-bandset-key').click()`);
        expect(await page.eval(`document.querySelector('.rc-bandset').open`), 'BANDS did not open its dialog');
        // Untick 60 m on MAIN: gone from MAIN only.
        const untick = (row, band) => page.eval(`(() => { const l = [...document.querySelectorAll('.rc-bandrow-${row} label')].find(l => l.textContent === '${band}'); const c = l.querySelector('input'); c.checked = false; c.dispatchEvent(new Event('change')); })()`);
        await untick('A', '60m');
        expect(await seen('.rc-brow-A .rc-band[data-band="60m"]') === 0, '60m still shows on MAIN');
        expect(await seen('.rc-brow-B .rc-band[data-band="60m"]') === 1, '60m went from SUB too');

        // Put the page on SUB, then hide SUB: the page goes back to MAIN.
        await page.eval(`document.querySelector('.rp-spop-tab:nth-child(2)').click()`);
        await page.eval(`(() => { const c = document.querySelector('.rc-tick-rx-B input'); c.checked = false; c.dispatchEvent(new Event('change')); })()`);
        await page.eval(`document.querySelector('.rc-bandset').close()`);
        expect(await seen('.rc-brow-B') === 0 && await seen('.rp-spop-tabs') === 0, 'the SUB row or the tabs still show');
        const rx = await page.eval(`localStorage.getItem('ywc.rttyContest.receiver')`);
        expect(rx === 'A', `the page is on ${rx} with SUB hidden`);

        // The choices last.
        await page.eval(`location.reload()`);
        await sleep(1500);
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler after a reload' });
        expect(await seen('.rc-brow-B') === 0 && await seen('.rc-brow-A .rc-band[data-band="60m"]') === 0 && await seen('.rc-brow-A .rc-band[data-band="20m"]') === 1,
            'the choices did not last a reload');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(clear).catch(() => {}); await page.close(); }
});

// Bruce VK2RT, 2026-10-26: arrows on the spectrum that move one span, to
// look along the band. With the waterfall on top they go to the waterfall.
test('/rtty-contest: the arrows move the dial one span down or up, and go with the part on top', async () => {
    const page = await open('/rtty-contest', { settleMs: 2500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 14_080_000);
        const bins = Array.from({ length: 400 }, () => 40);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await sleep(300);
        const where = () => page.eval(`[...document.querySelectorAll('.rc-holder:not([hidden]) .rp-jump')].map(b => b.parentElement.className.split(' ')[0] + ':' + b.className.split(' ')[1]).join()`);
        let w = await where();
        expect(w === 'rp-spectrum:rp-jump-dn,rp-spectrum:rp-jump-up', `the arrows are on ${w}`);
        await page.clearWrites();
        await page.eval(`document.querySelector('.rc-holder:not([hidden]) .rp-jump-up').click()`);
        await sleep(300);
        await page.state('FrequencyA', 14_080_000);
        await page.eval(`document.querySelector('.rc-holder:not([hidden]) .rp-jump-dn').click()`);
        await sleep(300);
        const all = await page.writes();
        const f = all.filter(x => x.path === '/api/cat/frequency/a').map(x => x.body?.frequencyHz);
        expect(f.length === 2 && f[0] === 14_090_000 && f[1] === 14_070_000, `the arrows wrote ${JSON.stringify(f)}`);
        const cat = all.filter(x => x.path.startsWith('/api/cat/'));
        expect(cat.length === 2, `the arrows wrote more than the frequency: ${JSON.stringify(cat)}`);

        await page.eval(`document.querySelector('.rc-swap').click()`);
        w = await where();
        expect(w === 'rp-waterfall:rp-jump-dn,rp-waterfall:rp-jump-up', `with the waterfall on top the arrows are on ${w}`);
        await page.eval(`document.querySelector('.rc-swap').click()`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.rttyContest.wfFirst')`).catch(() => {}); await page.close(); }
});

// Colin, 2026-10-26: SPAN belongs with the frequency in the pane's label,
// not on the top strip. It follows the SDR's span and sets it.
test('/rtty-contest: SPAN is a list in the pane label that follows the SDR and sets its span', async () => {
    const page = await open('/rtty-contest', { settleMs: 2500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        expect(await page.eval(`!document.querySelector('.rc-top select.rp-spop-span, .rc-top .rp-pane-span')`), 'SPAN is still on the top strip');
        await page.state('FrequencyA', 14_080_000);
        const bins = Array.from({ length: 400 }, () => 40);
        // A frame's span is whole bins: 20 kHz arrives a little short.
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 19_989, rfOrdered: true });
        await sleep(300);
        const shown = () => page.eval(`(() => { const s = document.querySelector('.rc-holder:not([hidden]) .rp-pane-bar .rp-pane-span'); return s ? s.value + '|' + s.selectedOptions[0]?.textContent : 'none'; })()`);
        let s = await shown();
        expect(s === '20000|SPAN 20 kHz', `the label's SPAN showed ${s}`);
        const label = await page.eval(`document.querySelector('.rc-holder:not([hidden]) .rp-pane-label').textContent`);
        expect(label.includes('14.080.000') && !label.includes('SPAN'), `the label said "${label}"`);

        await page.clearWrites();
        await page.eval(`(() => { const s = document.querySelector('.rc-holder:not([hidden]) .rp-pane-span'); s.value = '5000'; s.dispatchEvent(new Event('change')); })()`);
        await sleep(300);
        const w = (await page.writes()).filter(x => x.path.startsWith('/api/sdr/span'));
        expect(w.length === 1 && /hz=5000\b/.test(w[0].path) && /sdrId=A\b/i.test(w[0].path), `the pick wrote ${JSON.stringify(w)}`);

        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 3_000, rfOrdered: true });
        await sleep(300);
        s = await shown();
        expect(s === '3000|SPAN 3 kHz', `a span not on the list showed ${s}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Bruce VK2RT, 2026-10-26: the trace was too heavy. TRACE starts at 0.8 px
// here, and what is picked is kept.
test('/rtty-contest: TRACE starts thin and keeps what is picked', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.eval(`localStorage.removeItem('ywc.rttyContest.trace')`);
        await page.eval(`location.reload()`);
        await sleep(1500);
        const opts = await page.eval(`[...document.querySelectorAll('.rc-scope .rc-trace option')].map(o => o.value).join()`);
        expect(opts === '0.5,0.8,1.2,2', `TRACE offers ${opts}`);
        let v = await page.eval(`document.querySelector('.rc-scope .rc-trace').value`);
        expect(v === '0.8', `TRACE starts at ${v}`);
        await page.eval(`(() => { const s = document.querySelector('.rc-scope .rc-trace'); s.value = '2'; s.dispatchEvent(new Event('change')); })()`);
        await page.eval(`location.reload()`);
        await sleep(1500);
        v = await page.eval(`document.querySelector('.rc-scope .rc-trace').value`);
        expect(v === '2', `after a reload TRACE is ${v}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.rttyContest.trace')`).catch(() => {}); await page.close(); }
});

// Readings come only when they change, so the strip repeats the last one. The
// transmitting here is only the page being told so: nothing is sent.
test('/RadioWindow?g=meters: S-METER HISTORY moves on with a steady signal, and stops while transmitting', async () => {
    const page = await open('/RadioWindow?g=meters', { settleMs: 2500 });
    try {
        // The trace's own green, right of the middle: only there if readings are drawn.
        const green = `(() => { const c = document.getElementById('rpWinSMeterHistory'), x = Math.floor(c.width * 0.6);
            const d = c.getContext('2d').getImageData(x, 0, c.width - x, c.height).data;
            let n = 0; for (let i = 0; i < d.length; i += 4) if (d[i] < 120 && d[i + 1] > 200 && d[i + 2] < 190) n++;
            return n; })()`;
        for (const [p, v] of [['IsConnected', true], ['IsTransmitting', false], ['ActiveVfo', 0], ['SMeterA', 40], ['SMeterA', 180]]) await page.state(p, v);
        await page.waitFor(`${green} > 0`, { what: 'the trace' });
        const was = await page.eval(green);
        await page.waitFor(`${green} > ${was} + 5`, { what: 'the trace to move on with a steady signal', timeoutMs: 8000 });
        await page.state('IsTransmitting', true);
        await sleep(300);
        const held = await page.eval(green);
        await sleep(2500);
        expect(await page.eval(green) === held, 'the trace ran on while transmitting');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio-s: has every control /radio has, none hidden or cut off', async () => {
    const controls = async path => {
        const page = await open(path, { settleMs: 1500 });
        try {
            await sleep(800);
            return await page.eval(`(() => {
                const board = document.querySelector('.rp-group').parentElement.parentElement.getBoundingClientRect();
                return [...document.querySelectorAll('button, select, input, a[href], [role=slider]')]
                    .filter(e => !e.closest('.rp-cknob, .rp-slider, .rp-clar svg') && e.getClientRects().length)
                    .map(e => {
                        const c = e.getBoundingClientRect();
                        const cut = e.closest('.rp-groups') && (c.bottom > board.bottom + 1 || c.right > board.right + 1);
                        return (e.getAttribute('aria-label') || e.querySelector('.rp-skey-label')?.textContent || e.textContent.trim() || e.title) + (cut ? ' (cut off)' : '');
                    });
            })()`);
        } finally { await page.close(); }
    };
    const radio = await controls('/radio'), left = await controls('/radio-s');
    expect(radio.length > 40, `only ${radio.length} controls found on /radio`);
    expect(!left.some(n => n.endsWith('(cut off)')), `cut off: ${left.filter(n => n.endsWith('(cut off)')).join(', ')}`);
    const missing = radio.filter(n => { const i = left.indexOf(n); if (i >= 0) left.splice(i, 1); return i < 0; });
    expect(missing.length === 0, `not on /radio-s: ${missing.join(', ')}`);
});

for (const path of ['/radio', '/radio-s']) test(`${path}: the MAIN / SUB (VFO A / B) lamp is lit only while connected`, async () => {
    const page = await open(path, { settleMs: 1500 });
    try {
        const lit = () => page.eval(`[...document.querySelectorAll('button')].find(b => /^(MAIN \\/ SUB|VFO A \\/ B)/.test(b.textContent.trim()))?.getAttribute('aria-pressed') === 'true'`);
        for (const want of [true, false, true]) {
            await page.state('IsConnected', want);
            await sleep(200);
            expect(await lit() === want, `connected ${want}: the lamp is ${await lit()}`);
        }
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

for (const path of ['/radio', '/radio-s']) test(`${path}: the RX key mutes one receiver, and says so (FTdx101)`, async () => {
    const page = await open(path, { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        for (const [p, v] of [['RfGainA', 255], ['RfGainB', 255], ['SquelchA', 0], ['SquelchB', 0], ['ReceiverOnA', true], ['ReceiverOnB', true]]) await page.state(p, v);
        const key = g => `[...document.querySelectorAll('.rp-group-${g} button')].find(b => b.querySelector('.rp-skey-label')?.textContent === 'RX')`;
        const note = g => page.eval(`document.querySelector('.rp-group-${g} .rp-group-note').textContent`);
        await page.waitFor(`!!${key('A')} && !!${key('B')}`, { what: 'an RX key for each receiver' });
        expect(await note('A') === '' && await note('B') === '', 'a badge shows with both receivers on');
        await page.clearWrites();
        await page.eval(`${key('B')}.click()`);
        await sleep(150);
        const sent = (await page.writes()).map(w => w.path.toLowerCase() + ' ' + JSON.stringify(w.body ?? null));
        expect(sent.length === 1 && sent[0] === '/api/cat/receiver/b {"on":false}', `RX sent ${JSON.stringify(sent)}`);
        await page.state('ReceiverOnB', false);
        expect(await note('B') === 'MUTED' && await note('A') === '', `the badges say "${await note('A')}" and "${await note('B')}"`);
        await page.state('SquelchB', 8);
        expect(await note('B') === 'MUTED · SQL 8', `muted with squelch, the badge says ${await note('B')}`);
        await page.state('ReceiverOnB', true);
        expect(await note('B') === 'SQL 8', `on again, the badge says ${await note('B')}`);
    } finally { await page.close(); }
});

test('Classic: the page has an RX button and MUTED badge for each receiver (FTdx101)', async () => {
    const page = await open('/', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        const badge = v => page.eval(`document.getElementById('rxMutedBadge${v}').textContent`);
        await page.state('ReceiverOnA', true);
        await page.state('ReceiverOnB', true);
        expect(await badge('A') === '' && await badge('B') === '', 'a badge shows with both receivers on');
        await page.clearWrites();
        await page.eval(`document.getElementById('rxOnBtnB').click()`);
        await sleep(150);
        const sent = (await page.writes()).map(w => w.path.toLowerCase() + ' ' + JSON.stringify(w.body ?? null));
        expect(sent.length === 1 && sent[0] === '/api/cat/receiver/b {"on":false}', `RX sent ${JSON.stringify(sent)}`);
        await page.state('ReceiverOnB', false);
        expect(await badge('B') === 'MUTED' && await badge('A') === '', `the badges say "${await badge('A')}" and "${await badge('B')}"`);
    } finally { await page.close(); }
});

test('/radio: volume, RF gain and squelch are separate, and low RF gain shows a badge', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        for (const [p, v] of [['AfGainA', 100], ['RfGainA', 255], ['SquelchA', 0]]) await page.state(p, v);
        await sleep(800);
        const names = await page.eval(`[...document.querySelectorAll('.rp-group-A .rp-sl-name')].map(e => e.textContent).join('|')`);
        expect(names === 'RF GAIN|SQUELCH', `the sliders are ${names}`);
        const note = () => page.eval(`document.querySelector('.rp-group-A .rp-group-note').textContent`);
        expect(await note() === '', `RF gain full and squelch open, the badge says ${await note()}`);
        const press = async (el, key, sent) => {
            await page.clearWrites();
            await page.eval(`${el}.dispatchEvent(new KeyboardEvent('keydown', { key: '${key}', bubbles: true, cancelable: true }))`);
            await sleep(120);
            const got = (await page.writes()).map(w => w.path.toLowerCase() + ' ' + JSON.stringify(w.body ?? null));
            expect(got.length === 1 && got[0] === sent, `${el} sent ${JSON.stringify(got)}, expected ${sent}`);
        };
        const track = n => `document.querySelector('.rp-group-A .rp-sl-track[aria-label="${n}"]')`;
        await press(`[...document.querySelectorAll('.rp-group-A .rp-cknob')].find(k => /AF GAIN/.test(k.textContent))`, 'ArrowUp', '/api/cat/afgain/a 105');
        await press(track('RF GAIN'), 'ArrowLeft', '/api/cat/rfgain/a {"value":250}');
        await press(track('SQUELCH'), 'ArrowRight', '/api/cat/squelch/a {"value":1}');
        expect(await note() === 'SQL 1', `squelch on, the badge says ${await note()}`);
        await sleep(800);
        await page.state('SquelchA', 0);
        await page.state('RfGainA', 51);
        expect(await note() === 'RF 20%', `RF gain at 20%, the badge says ${await note()}`);
        await page.state('RfGainA', 128);
        expect(await note() === '', `RF gain at half, the badge says ${await note()}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio-s: a slider for each small knob, and each sends its own setting', async () => {
    const page = await open('/radio-s', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        for (const [p, v] of [['ModeA', 'USB'], ['AfGainA', 100], ['RfGainA', 200], ['SquelchA', 0], ['IfShiftA', 0], ['IfWidthA', '10'], ['ManualNotchFreqA', 1000], ['ContourFreqA', 1000],
            ['MicGain', 50], ['ProcLevel', 30], ['ProcType', 0], ['ProcEnabled', true], ['AmcLevel', 40], ['Power', 50], ['MonitorLevelA', 20], ['CwSpeed', 20], ['CwPitch', 30], ['ClarifierOffsetA', 0]])
            await page.state(p, v);
        expect(await page.eval(`document.querySelectorAll('.rp-cknob').length`) === 0, 'the two-part knobs are still there');
        await sleep(800);
        const track = name => `[...document.querySelectorAll('.rp-sl-track')].find(t => t.getAttribute('aria-label') === ${JSON.stringify(name)})`;
        const press = async (name, key) => {
            await page.clearWrites();
            await page.eval(`${track(name)}.dispatchEvent(new KeyboardEvent('keydown', { key: ${JSON.stringify(key)}, bubbles: true, cancelable: true }))`);
            await sleep(120);
            return (await page.writes()).map(w => w.path.toLowerCase() + ' ' + JSON.stringify(w.body ?? null));
        };
        const up = async (name, sent) => {
            const got = await press(name, 'ArrowRight');
            expect(got.length === 1 && got[0] === sent, `${name} sent ${JSON.stringify(got)}, expected ${sent}`);
        };
        await up('AF GAIN', '/api/cat/afgain/a 105');
        await up('RF GAIN', '/api/cat/rfgain/a {"value":205}');
        const note = () => page.eval(`document.querySelector('.rp-group-A .rp-group-note').textContent`);
        expect(await note() === '', `squelch open, the badge says ${await note()}`);
        await up('SQUELCH', '/api/cat/squelch/a {"value":1}');
        expect(await note() === 'SQL 1', `squelch at 1, the badge says ${await note()}`);
        await up('IF SHIFT', '/api/cat/ifshift/a {"shiftHz":20}');
        await up('IF WIDTH', '/api/cat/ifwidth/a {"code":"11"}');
        await up('NOTCH', '/api/cat/manualnotchfreq/a {"frequencyHz":1010}');
        await up('CONTOUR', '/api/cat/contour/a {"on":false,"freqHz":1010}');
        await up('MIC GAIN', '/api/cat/micgain {"value":51}');
        await up('PROC LEVEL', '/api/cat/proclevel {"value":31}');
        await up('RF POWER', '/api/cat/power/a {"Watts":51}');
        await up('MONITOR', '/api/cat/monitorlevel/a {"level":21}');
        await up('CW SPEED', '/api/cat/cw/speed {"speed":21}');
        await up('CW PITCH', '/api/cat/cwpitch {"code":31}');
        await up('CLARIFIER', '/api/cat/clarifier {"vfo":"A","rxOn":false,"txOn":false,"offsetHz":10}');
        // With the processor off, that slider is the AMC level, as the radio's knob is.
        await page.state('ProcEnabled', false);
        await up('AMC LEVEL', '/api/cat/amclevel {"value":41}');
        // AM has no widths: the slider dims and sends nothing.
        await sleep(800);
        await page.state('ModeA', 'AM');
        expect(await page.eval(`${track('IF WIDTH')}.closest('.rp-slider').classList.contains('idle')`), 'IF WIDTH is not dimmed in AM');
        expect((await press('IF WIDTH', 'ArrowRight')).length === 0, 'IF WIDTH sent something in AM');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio-s: a press on a track does nothing, and /radio keeps its knobs', async () => {
    const page = await open('/radio-s', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the radio hub handler' });
        await page.state('MicGain', 50);
        await page.clearWrites();
        const box = await page.eval(`(() => { const r = [...document.querySelectorAll('.rp-sl-track')].find(t => t.getAttribute('aria-label') === 'MIC GAIN').getBoundingClientRect(); return { x: r.left, y: r.top + r.height / 2, w: r.width }; })()`);
        const at = f => ({ x: box.x + box.w * f, y: box.y });
        await page.drag(at(0.9), at(0.9), 1);
        await sleep(200);
        expect((await page.writes()).length === 0, 'pressing the track moved the mic gain');
        await page.drag(at(0.5), at(0.7), 6);
        await sleep(300);
        const last = (await page.writes()).filter(w => w.path === '/api/cat/micgain').at(-1)?.body.value;
        expect(Math.abs(last - 70) <= 2, `dragged from 50 a fifth of the way along, mic gain is ${last}`);
    } finally { await page.close(); }
    const radio = await open('/radio', { settleMs: 1000 });
    try {
        const n = await radio.eval(`[document.querySelectorAll('.rp-cknob').length, document.querySelectorAll('.rp-slider').length, document.querySelectorAll('.rp-levels .rp-slider').length]`);
        expect(n[0] > 0 && n[1] === n[2], `/radio has ${n[0]} knobs, and ${n[1]} sliders of which ${n[2]} are RF gain or squelch`);
    } finally { await radio.close(); }
});

// Bruce VK2RT, 2026-10-26: the Radio panel's mode keys had no DATA-L.
test('/radio: on a memory channel the ENT keypad opens on CHANNEL and takes its number', async () => {
    const page = await open('/radio', { settleMs: 1500, before: `__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: true };` });
    try {
        await page.click('.rp-vfo-head .rp-chip.ent:not(.hidden)');
        await page.waitFor(`document.querySelector('.rp-wentry')?.textContent === 'M-05'`, { what: 'the channel the radio is on' });
        await page.clearWrites();
        await page.eval(`(() => { const k = t => [...document.querySelectorAll('.rp-wpad button, .rp-wbtns button')].find(b => b.textContent === t).click(); k('1'); k('4'); k('ENTER'); })()`);
        await page.waitFor(`__rwcTest.writes.some(w => /memchannel/.test(w.path))`, { what: 'the channel' });
        const w = (await page.writes()).map(x => x.path).filter(x => /memchannel|frequency/.test(x));
        expect(JSON.stringify(w) === JSON.stringify(['/api/cat/memchannel/a/14']), `wrote ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// IWC D#318.
test('/radio: while M▸SCAN is in use the ENT keypad counts in its list', async () => {
    const scan = { source: 'list', scanning: false, stoppedBy: 'signal', label: 'GB3XX', frequencyHz: 14_074_000, bank: 'Scan 6m', inUse: true, number: 3, count: 7 };
    const page = await open('/radio', { settleMs: 1500, before: `__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: false }; __rwcTest.getOverrides['/api/memory/scan'] = ${JSON.stringify(scan)};` });
    const pad = async want => {
        await page.click('.rp-vfo-head .rp-chip.ent:not(.hidden)');
        await page.waitFor(`document.querySelector('.rp-wentry')?.textContent === '${want}'`, { what: `the keypad to show ${want}` });
    };
    try {
        await pad('3 · GB3XX');
        expect(/bank Scan 6m.*1 to 7/.test(await page.eval(`[...document.querySelectorAll('.rp-wnote')].map(n => n.textContent).join('|')`)), 'the list is not named');
        await page.clearWrites();
        await page.eval(`(() => { const k = t => [...document.querySelectorAll('.rp-wpad button, .rp-wbtns button')].find(b => b.textContent === t).click(); k('5'); k('ENTER'); })()`);
        await page.waitFor(`__rwcTest.writes.some(w => /scan.go/.test(w.path))`, { what: 'the place in the list' });
        const w = (await page.writes()).map(x => x.path).filter(x => /memchannel|frequency|scan.go/.test(x));
        expect(JSON.stringify(w) === JSON.stringify(['/api/memory/scan/go/5']), `wrote ${JSON.stringify(w)}`);
        // V/M pressed since: the radio's own channels again.
        await page.eval(`__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: true }`);
        await pad('M-05');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// IWC D#318.
test('/radio: while M▸SCAN is in use the M.CH keys step through its list', async () => {
    const page = await open('/radio', { settleMs: 1500, before: `__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: false };` });
    try {
        const place = o => page.eval(`__rwcTest.getOverrides['/api/memory/scan'] = ${JSON.stringify({ source: 'list', scanning: false, stoppedBy: 'signal', label: 'GB3XX', frequencyHz: 14_074_000, bank: 'Scan 6m', inUse: true, number: 7, count: 7, ...o })}`);
        const sent = `__rwcTest.writes.map(w => w.path).filter(x => /memstep|scan.go/.test(x))`;
        const press = async (label, want) => {
            await page.clearWrites();
            await page.eval(`[...document.querySelectorAll('.rp-mem-keys button')].find(b => b.textContent.startsWith(${JSON.stringify(label)})).click()`);
            await page.waitFor(`${sent}.length > 0`, { what: want });
            await sleep(200);
            const w = await page.eval(sent);
            expect(JSON.stringify(w) === JSON.stringify([want]), `wrote ${JSON.stringify(w)}, not ${want}`);
        };
        await page.state('ActiveVfo', 0);
        await place({});
        await press('M.CH\u25B8', '/api/memory/scan/go/1');
        await press('\u25C2M.CH', '/api/memory/scan/go/6');
        // V/M pressed since: the radio's own channels again.
        await page.eval(`__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: true }`);
        await press('M.CH\u25B8', '/api/cat/memstep/up-a');
        await page.eval(`__rwcTest.getOverrides['/api/cat/memchannel'] = { channel: '005', memoryMode: false }`);
        await place({ inUse: false, number: 0, count: 0 });
        await press('M.CH\u25B8', '/api/cat/memstep/up-a');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio: the VFO box shows which place M▸SCAN is on, until the VFO leaves it', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    const at = (hz, n) => page.eval(`__rwcTest.getOverrides['/api/memory/scan'] = ${JSON.stringify({ source: 'list', scanning: true, stoppedBy: 'none', label: 'GB3XX', frequencyHz: hz, bank: 'Bank A', inUse: true, number: n, count: 7 })}`);
    const shown = vfo => `(document.querySelectorAll('.rp-chips')[${vfo}].textContent.match(/SCAN \\d+/) ?? [''])[0]`;
    try {
        await page.state('ActiveVfo', 0);
        await page.state('FrequencyA', 14_074_000);
        await page.state('FrequencyB', 7_074_000);
        await at(14_074_000, 3);
        await page.eval(`[...document.querySelectorAll('.rp-mem-keys button')].find(b => b.textContent.startsWith('M▸SCAN')).click()`);
        await page.waitFor(`${shown(0)} === 'SCAN 3' && ${shown(1)} === ''`, { what: 'SCAN 3 in the box of VFO-A only' });
        await at(7_074_000, 4);
        await page.waitFor(`${shown(0)} === '' && ${shown(1)} === 'SCAN 4'`, { what: 'SCAN 4 in the box of VFO-B, where the scan is now' });
        await page.state('FrequencyB', 7_100_000);
        await page.waitFor(`${shown(0)} === '' && ${shown(1)} === ''`, { what: 'the number to go when the VFO is retuned' });
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Toine, IWC D#318: a touchpad user had to press through every size.
for (const path of ['/radio', '/radio-s']) test(`${path}: STEP opens a list of the steps, and + tunes by the one chosen`, async () => {
    const page = await open(path, { settleMs: 1500 });
    const items = `[...document.querySelectorAll('.rp-keylist:not([hidden]) .rp-menu-item')]`;
    const stepKey = `document.querySelectorAll('.rp-step .rp-key')[1]`;
    try {
        await page.state('ActiveVfo', 0);
        await page.state('FrequencyA', 14_074_000);
        await page.eval(`${stepKey}.scrollIntoView({ block: 'nearest' })`);
        await page.eval(`${stepKey}.click()`);
        await page.waitFor(`${items}.length === 7`, { what: 'the seven steps' });
        const seen = await page.eval(`${items}.map(b => { const c = b.getBoundingClientRect(); return b.textContent + (document.elementFromPoint(c.left + c.width / 2, c.top + c.height / 2) === b ? '' : ' (covered)'); }).join('|')`);
        expect(seen.replace('✓ ', '') === '10 Hz|50 Hz|100 Hz|500 Hz|1 kHz|5 kHz|10 kHz', `the list is ${seen}`);
        await page.clearWrites();
        await page.eval(`${items}.find(b => b.textContent.endsWith('50 Hz')).click()`);
        await page.waitFor(`${items}.length === 0 && /50 Hz/.test(${stepKey}.textContent)`, { what: '50 Hz on the key and the list closed' });
        await page.eval(`document.querySelectorAll('.rp-step .rp-key')[2].click()`);
        await page.waitFor(`__rwcTest.writes.some(w => /frequency/.test(w.path))`, { what: 'the frequency' });
        const w = (await page.writes()).filter(x => /frequency/.test(x.path));
        expect(w.length === 1 && w[0].body.frequencyHz === 14_074_050, `+ sent ${JSON.stringify(w)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.eval(`localStorage.removeItem('ywc.radioPanel.stepHz')`);
        await page.close();
    }
});

test('/radio: the mode keys include RTTY-U and DATA-L, and write MD 9 and 8', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    try {
        const keys = await page.eval(`[...document.querySelectorAll('.rp-modes .rp-soft')].map(b => b.textContent).join()`);
        expect(keys === 'LSB,USB,CW-U,CW-L,AM,FM,RTTY-L,RTTY-U,DATA-L,DATA-U', `the mode keys are ${keys}`);
        await page.clearWrites();
        for (const m of ['DATA-L', 'RTTY-U']) {
            await page.eval(`[...document.querySelectorAll('.rp-modes .rp-soft')].find(b => b.textContent === '${m}').click()`);
            await sleep(300);
        }
        const w = (await page.writes()).filter(x => x.path.startsWith('/api/cat/mode/')).map(x => x.body?.mode).join();
        expect(w === '8,9', `the keys wrote ${w}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/radio: the dial spun fast runs on when let go, but not while transmitting', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the hub handler' });
        await page.state('FrequencyA', 14_080_000);
        await page.eval(`document.querySelector('.rp-dial').setPointerCapture = () => {}`);
        const last = async () => (await page.writes()).filter(x => x.path === '/api/cat/frequency/a').at(-1)?.body?.frequencyHz ?? 0;
        // A turn of the outer ring in about a fifth of a second, let go; returns
        // the frequency last written at the release and 900 ms later.
        const spin = async () => {
            await page.clearWrites();
            await page.eval(`(async () => {
                const d = document.querySelector('.rp-dial'), rc = d.getBoundingClientRect(), k = d.querySelector('.rp-dial-knob')?.getBoundingClientRect();
                const cx = rc.left + rc.width / 2, cy = rc.top + rc.height / 2, r = (rc.width / 2 + (k ? k.width / 2 : 0)) / 2;
                const at = (type, a) => d.dispatchEvent(new PointerEvent(type, { pointerId: 7, button: 0, bubbles: true, cancelable: true,
                    clientX: cx + r * Math.cos(a * Math.PI / 180), clientY: cy + r * Math.sin(a * Math.PI / 180) }));
                at('pointerdown', 0);
                for (let i = 1; i <= 12; i++) { await new Promise(f => setTimeout(f, 16)); at('pointermove', i * 30); }
                at('pointerup', 360);
            })()`);
            const atRelease = await last();
            await sleep(900);
            return [atRelease, await last()];
        };
        const [end, later] = await spin();
        expect(end > 14_080_000 && later > end, `receiving, a fast spin went ${end} -> ${later}`);
        await page.state('IsTransmitting', true);
        const [txEnd, txLater] = await spin();
        expect(txEnd > 0 && txLater === txEnd, `transmitting, a fast spin ran on: ${txEnd} -> ${txLater}`);
        await page.state('IsTransmitting', false);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

// Bruce's set-up (#169): AFSK in DATA-L with the software on Mark 1415 / 170.
// The pair's midpoint is 1500 Hz of audio, so a click on a signal puts the
// dial 1500 Hz above it, and the mark lands on 1415.
// VK2RT, 2026-10-27: in DATA-L the passband was drawn just under the dial,
// 1.5 kHz from the signal the radio was actually listening to.
test('/rtty-contest: in DATA-L the passband is drawn DATA SHIFT below the dial, and in DATA-U above it', async () => {
    const page = await open('/rtty-contest', {
        settleMs: 1500,
        before: `__rwcTest.getOverrides['/api/rtty/tuner?'] = { running: false, hostRunning: false, points: [] };`,
    });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 7_051_000);
        await page.state('ModeA', 'DATA-L');
        await page.state('IfWidthA', '6');
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 7_051_000, spanHz: 10_000, rfOrdered: true });
        await sleep(700);
        const mid = () => page.eval(`(() => {
            const pb = document.querySelector('.rc-holder:not([hidden]) .rp-passband');
            if (!pb || pb.style.display === 'none') return null;
            return parseFloat(pb.style.left) + parseFloat(pb.style.width) / 2;
        })()`);
        const lo = await mid();
        expect(lo != null && Math.abs(lo - 35) < 0.5, `DATA-L passband middle at ${lo}% of a 10 kHz span, wanted 35%`);
        await page.state('ModeA', 'DATA-U');
        await sleep(300);
        const hi = await mid();
        expect(hi != null && Math.abs(hi - 65) < 0.5, `DATA-U passband middle at ${hi}%, wanted 65%`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/rtty-contest: in DATA-L with Mark 1415 / 170 a click puts the dial 1500 Hz above the signal', async () => {
    const page = await open('/rtty-contest', {
        settleMs: 1500,
        // The tuner's status is faked too: a page left open on the real app
        // runs the shared tuner host, and this page would join it on its tones.
        // The tones the server holds come first, over this browser's own.
        before: `try { localStorage.setItem('rttyTuner', JSON.stringify({ markHz: 1415, shiftHz: 170, reverse: false })); } catch {}
            __rwcTest.getOverrides['/api/rtty/tuner/tones'] = { markHz: 1415, shiftHz: 170, reverse: false, baud: 45.45 };
            __rwcTest.getOverrides['/api/rtty/tuner?'] = { running: false, hostRunning: false, points: [] };`,
    });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 14_080_000);
        await page.state('ModeA', 'DATA-L');
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await sleep(700);
        const tones = await page.eval(`[...document.querySelectorAll('.rc-top .rc-chip')].map(c => c.textContent).join(' | ')`);
        expect(tones.includes('MARK 1415 / 170'), `the strip said "${tones}"`);
        await page.eval(`(() => {
            const el = document.querySelector('.rc-holder:not([hidden]) .rp-spectrum');
            const rc = el.getBoundingClientRect(), x = rc.left + rc.width * 0.75, y = rc.top + rc.height / 2;
            el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: x, clientY: y }));
            el.dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: x, clientY: y }));
        })()`);
        await sleep(300);
        const all = await page.writes();
        const f = all.filter(x => x.path === '/api/cat/frequency/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 14_082_500 + 1500, `frequency wrote ${JSON.stringify(f)}`);
        expect(!all.some(x => x.path.startsWith('/api/cat/mode')), 'a mode was written');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('rttyTuner')`).catch(() => {}); await page.close(); }
});

// DATA-U here is RTTY, not FT8: the radio hears above the dial, so the dial
// goes the tones' midpoint below the signal (Colin, 2026-10-27: a click put
// the dial on the signal and the tones fell outside the passband).
test('/rtty-contest: in DATA-U with Mark 2125 / 200 a click puts the dial 2225 Hz below the signal', async () => {
    const page = await open('/rtty-contest', {
        settleMs: 1500,
        before: `try { localStorage.setItem('rttyTuner', JSON.stringify({ markHz: 2125, shiftHz: 200, reverse: false })); } catch {}
            __rwcTest.getOverrides['/api/rtty/tuner/tones'] = { markHz: 2125, shiftHz: 200, reverse: false, baud: 45.45 };
            __rwcTest.getOverrides['/api/rtty/tuner?'] = { running: false, hostRunning: false, points: [] };`,
    });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 14_080_000);
        await page.state('ModeA', 'DATA-U');
        const bins = Array.from({ length: 475 }, () => -110);
        await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await sleep(700);
        await page.eval(`(() => {
            const el = document.querySelector('.rc-holder:not([hidden]) .rp-spectrum');
            const rc = el.getBoundingClientRect(), x = rc.left + rc.width * 0.75, y = rc.top + rc.height / 2;
            el.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: x, clientY: y }));
            el.dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: x, clientY: y }));
        })()`);
        await sleep(300);
        const all = await page.writes();
        const f = all.filter(x => x.path === '/api/cat/frequency/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 14_082_500 - 2225, `frequency wrote ${JSON.stringify(f)}`);
        expect(!all.some(x => x.path.startsWith('/api/cat/mode')), 'a mode was written');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('rttyTuner')`).catch(() => {}); await page.close(); }
});

test('/rtty-contest: the scope row swaps the waterfall on top, steps the wheel 1 Hz, and keeps REF and AUTO', async () => {
    const clean = `['wfFirst', 'step', 'levels.A'].forEach(k => localStorage.removeItem('ywc.rttyContest.' + k))`;
    const page = await open('/rtty-contest', { settleMs: 1500, before: `try { ${clean}; } catch {}` });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await page.state('FrequencyA', 14_080_000);
        await page.state('ModeA', 'USB');
        const bins = Array.from({ length: 475 }, (_, i) => (i === 300 ? -60 : -110));
        for (let i = 0; i < 3; i++) await page.state('SpectrumUpdate', { sdrId: 'A', bins, centreHz: 14_080_000, spanHz: 10_000, rfOrdered: true });
        await sleep(700);

        const order = () => page.eval(`(() => {
            const p = document.querySelector('.rc-holder:not([hidden]) .rp-pane');
            const kids = [...p.children];
            return kids.indexOf(p.querySelector('.rp-waterfall')) < kids.indexOf(p.querySelector('.rp-spectrum')) ? 'wf' : 'spec';
        })()`);
        expect(await order() === 'spec', 'the spectrum is not on top by default');
        await page.eval(`document.querySelector('.rc-swap').click()`);
        expect(await order() === 'wf', 'WF ON TOP did not move the waterfall up');
        expect(await page.eval(`localStorage.getItem('ywc.rttyContest.wfFirst')`) === '1', 'the swap was not kept');

        const ref = () => page.eval(`document.querySelector('.rc-scope .rc-num').textContent`);
        const r0 = await ref();
        await page.eval(`document.querySelector('.rc-ref-up').click()`);
        const r1 = await ref();
        expect(r0 === '-6' && r1 === '-4', `REF went ${r0} -> ${r1}`);
        await page.eval(`document.querySelector('.rc-auto').click()`);
        const kept = JSON.parse(await page.eval(`localStorage.getItem('ywc.rttyContest.levels.A')`));
        expect(kept?.ref === -4 && kept?.auto === false, `levels kept as ${JSON.stringify(kept)}`);

        await page.eval(`document.querySelector('.rc-fit').click()`);
        const range = await page.eval(`document.querySelectorAll('.rc-scope .rc-num')[1].textContent`);
        expect(range !== '60', `FIT left the range at ${range}`);

        await page.eval(`(() => { const s = document.querySelector('.rc-step'); s.value = '1'; s.dispatchEvent(new Event('change')); })()`);
        await page.eval(`document.querySelector('.rc-holder:not([hidden]) .rp-spectrum').dispatchEvent(new WheelEvent('wheel', { deltaY: -100, bubbles: true, cancelable: true }))`);
        await sleep(400);
        const f = (await page.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(f.length === 1 && f[0].body?.frequencyHz === 14_080_001, `a notch up wrote ${JSON.stringify(f)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(clean).catch(() => {}); await page.close(); }
});

test('/rtty-contest: a part in its own window leaves the page, and comes back when the window goes', async () => {
    // The windows are opened as tabs here: they find the main page over the
    // same BroadcastChannel a POP OUT window does.
    const main = await open('/rtty-contest', { settleMs: 1500 });
    const wins = [];
    try {
        // The docked tuner runs only in an RTTY or data mode, and the radio
        // behind the app may be in another.
        await main.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the contest hub handler' });
        await modeA(main, 'RTTY-L');
        await main.waitFor(`__rwcTest.writes.some(w => w.path.startsWith('/api/rtty/tuner/start'))`, { what: 'the docked tuner to start' });
        const shown = async () => (await main.eval(`[...document.querySelectorAll('.rp-pane')].map(p => p.hidden ? 'hidden' : p.classList.contains('no-wf') ? 'spectrum' : p.classList.contains('no-spec') ? 'waterfall' : 'both').join(',')`)).split(',');
        expect((await shown()).every(x => x === 'both'), `at the start the panes are ${await shown()}`);

        wins.push(await open('/rtty-contest/window?p=both', { settleMs: 1500 }));
        await main.waitFor(`!document.querySelector('.rc-out').hidden`, { what: 'the note for both parts out' });
        expect((await shown()).every(x => x === 'hidden'), `with BOTH out the panes are ${await shown()}`);
        expect(await wins[0].eval(`!!document.querySelector('.rc-dock') && !document.querySelector('.rc-pop-both')`), 'the window has no DOCK key, or has the pop-out keys');

        // A single part takes BOTH back (the recalled tab goes to /rtty-contest).
        wins.push(await open('/rtty-contest/window?p=waterfall', { settleMs: 1500 }));
        await main.waitFor(`document.querySelector('.rc-out').hidden`, { what: 'BOTH to be taken back', timeoutMs: 5000 });
        await sleep(1200);
        expect((await shown())[0] === 'spectrum', `with the waterfall out the page shows ${await shown()}`);
        expect(await wins[1].eval(`[...document.querySelectorAll('.rp-pane')].some(p => p.classList.contains('no-spec') && !p.hidden)`), 'the waterfall window does not show the waterfall alone');

        await wins.pop().close();
        await main.waitFor(`[...document.querySelectorAll('.rp-pane')].every(p => !p.classList.contains('no-wf'))`, { what: 'the waterfall to come back', timeoutMs: 5000 });

        // The tuner: hidden here, and stopped, while its window is out. The
        // window is the tuner pop-out every GUI uses, Tune section only.
        wins.push(await open('/RttyTuner?contest=true', { settleMs: 1500 }));
        await main.waitFor(`!document.querySelector('.rc-tnote').hidden`, { what: 'the tuner note' });
        expect(await main.eval(`document.getElementById('rttyTunerDialog').hidden`), 'the docked tuner is still showing');
        // Out, the page keeps no DOCK of its own: the tuner's POP OUT hides and
        // the window has the DOCK (Bruce VK2RT, #250 2026-11-01).
        expect(!(await visible(main, '.rc-pop-tuner')), 'the POP OUT key of the tuner still shows while the tuner is out');
        expect(await wins.at(-1).eval(`document.getElementById('rttyTunerDialog').classList.contains('rtty-contest')`), 'the tuner window shows more than the Tune section');
        const w = await main.writes();
        expect(w.some(x => x.path.startsWith('/api/rtty/tuner/stop')), `the docked tuner was not stopped: ${JSON.stringify(w.map(x => x.path))}`);
        for (const p of [main, ...wins]) expect(p.exceptions.length === 0, `uncaught exceptions:\n${p.exceptions.join('\n')}`);
    } finally {
        for (const p of wins) await p.close().catch(() => {});
        await main.close();
    }
});

test('/rtty-contest: grabs size the spectrum and the tuner, the tuner scope stays square, LAYOUT saves and puts back', async () => {
    const API = '/api/rttycontestlayouts';
    const before = `
        __rwcTest.getOverrides['${API}/abc'] = { id: 'abc', name: 'Test', layout: { stackHeight: 400, tunerWidth: 500, tunerHeight: 450, wfFirst: true, step: 100 } };
        __rwcTest.getOverrides['${API}'] = { activeId: '__default__', layouts: [{ id: 'abc', name: 'Test' }] };
        try { for (const k of ['stackWidth', 'stackHeight', 'tunerWidth', 'tunerHeight']) localStorage.removeItem('ywc.rttyContest.' + k); } catch {}
        window.prompt = () => 'Mine';`;
    const page = await open('/rtty-contest', { before, settleMs: 1500 });
    try {
        // Tall enough for the tuner to grow: its height stops where the VFO
        // wheel and the controls under it begin, and since the wheel gained
        // its heading a 900-high page leaves it no room to grow into.
        await page.cdp.send('Emulation.setDeviceMetricsOverride', { width: 1600, height: 1300, deviceScaleFactor: 1, mobile: false });
        await sleep(400);
        expect(await page.eval(`!document.querySelector('.rc-strip')`), 'STRIP is still there');
        const box = sel => page.eval(`(r => ({ x: Math.round(r.left), w: Math.round(r.width), h: Math.round(r.height) }))(document.querySelector(${JSON.stringify(sel)}).getBoundingClientRect())`);
        const stack = () => box('.rc-stack');
        const tuner = () => box('#rttyTunerDialog');
        // A drag with the button held, as a hand does it.
        async function drag(sel, dx, dy) {
            const g = await page.pointOf(sel);
            const mouse = (type, x, y, buttons) => page.cdp.send('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons, clickCount: 1 });
            await mouse('mousePressed', g.x, g.y, 1);
            for (let i = 1; i <= 8; i++) await mouse('mouseMoved', g.x + dx * i / 8, g.y + dy * i / 8, 1);
            await mouse('mouseReleased', g.x + dx, g.y + dy, 0);
            await sleep(300);
        }

        const s0 = await stack(), t0 = await tuner();
        await drag('.rc-stack > .rc-grab-r', -300, 0);
        const s1 = await stack(), t1 = await tuner();
        expect(s1.w === s0.w - 300, `the spectrum went from ${s0.w} to ${s1.w} wide, not ${s0.w - 300}`);
        expect(t1.x === t0.x - 300 && t1.w === t0.w, `the tuner did not move along with the spectrum's edge: ${JSON.stringify([t0, t1])}`);
        expect(await page.eval(`localStorage.getItem('ywc.rttyContest.stackWidth')`) === String(s1.w), 'the spectrum width was not kept');

        await drag('.rc-stack > .rc-grab-b', 0, -200);
        const s2 = await stack();
        expect(s2.h === s1.h - 200 && s2.w === s1.w, `the spectrum went from ${s1.h} to ${s2.h} high, not ${s1.h - 200}`);

        // The tuner starts as small as its scope and readouts (Bruce VK2RT,
        // 2026-10-26), so the corner makes it bigger here.
        await drag('.rc-tuner > .rc-grab-rb', 150, 60);
        const t2 = await tuner();
        expect(t2.w === t1.w + 150, `the tuner went from ${t1.w} to ${t2.w} wide by its corner, not ${t1.w + 150}`);
        expect(t2.h === t1.h + 60, `the tuner went from ${t1.h} to ${t2.h} high by its corner, not ${t1.h + 60}`);
        const sc = await box('#rttyTunerCanvas');
        expect(sc.w === sc.h && sc.w > 300, `the tuner scope is ${sc.w} x ${sc.h}, not a square`);

        await page.eval(`document.querySelector('.rc-stack > .rc-grab-r').dispatchEvent(new MouseEvent('dblclick', { bubbles: true }))`);
        await sleep(200);
        expect(await page.eval(`document.querySelector('.rc-stack').style.width === ''`), 'a double-click did not put the spectrum back to filling its room');

        const pick = v => page.eval(`(s => { s.value = ${JSON.stringify(v)}; s.dispatchEvent(new Event('change')); })(document.querySelector('.rc-layouts'))`);
        await page.clearWrites();
        await pick('use:abc');
        await sleep(600);
        const s3 = await stack(), t3 = await tuner();
        expect(s3.h === 400 && t3.w === 500, `the layout's sizes did not come back: ${JSON.stringify([s3, t3])}`);
        expect(await page.eval(`document.querySelector('.rc-tuner').style.height === '450px' && document.querySelector('.rc-stack').style.width === ''`),
            "the layout's tuner height, or its unsized spectrum width, did not come back");
        expect(await page.eval(`localStorage.getItem('ywc.rttyContest.wfFirst') === '1' && document.querySelector('.rc-step').value === '100'`), "the layout's swap and step did not come back");
        expect((await page.writes()).some(x => x.method === 'PUT' && x.path === API + '/active' && x.body?.id === 'abc'), 'the layout was not made the active one');

        await page.clearWrites();
        await pick('save-new');
        await sleep(400);
        const post = (await page.writes()).find(x => x.method === 'POST' && x.path === API);
        const l = post?.body?.layout;
        expect(post?.body?.name === 'Mine' && l?.stackWidth === null && l?.stackHeight === 400 && l?.tunerWidth === 500 && l?.tunerHeight === 450,
            `the save did not send this page: ${JSON.stringify(post)}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        // The sizes, swap and step this left would carry into the next test.
        await page.eval(`['stackWidth', 'stackHeight', 'tunerWidth', 'tunerHeight', 'wfFirst', 'step'].forEach(k => localStorage.removeItem('ywc.rttyContest.' + k))`).catch(() => {});
        await page.close();
    }
});

test('/rtty-contest: DECODE swaps the VFO wheel for the decoded text and starts the decoder; the text pops out by itself and stays out; VFO WHEEL swaps back', async () => {
    const before = `try { localStorage.removeItem('ywc.rttyContest.decode'); } catch {}`;
    const page = await open('/rtty-contest', { before, settleMs: 1500 });
    const wins = [];
    try {
        const shown = () => page.eval(`(e => !!e && e.offsetParent !== null)(document.getElementById('rttyReaderOut'))`);
        const posts = async what => (await page.writes()).filter(x => x.method === 'POST' && x.path === '/api/rtty/reader/' + what).length;
        const wheel = () => visible(page, '.rc-wbox .rp-dial');
        expect(!(await shown()), 'the decoded text shows before DECODE');
        expect(await wheel(), 'the VFO wheel does not show before DECODE');
        expect(await text(page, '.rc-whead') === 'VFO WHEEL' && await text(page, '.rc-decode') === 'DECODE', 'the wheel has no heading, or the key does not say DECODE');
        expect(await posts('stop') >= 1, 'a decoder left running was not stopped at the start');
        expect(await page.eval(`(e => !!e && e.offsetParent === null)(document.getElementById('rttySendInput'))`), 'Send shows');

        await page.clearWrites();
        await page.click('.rc-decode');
        await sleep(300);
        expect(await shown(), 'DECODE did not show the decoded text');
        expect(await posts('start') === 1, 'DECODE did not start the decoder');
        expect(!(await wheel()), 'the VFO wheel still shows with the decoded text');
        expect(await text(page, '.rc-decode') === 'VFO WHEEL' && await page.eval(`localStorage.getItem('ywc.rttyContest.decode') === '1'`),
            'the key does not say VFO WHEEL, or the choice is not kept');
        expect(await page.eval(`(e => !!e && e.offsetParent === null)(document.getElementById('rttySendInput'))`), 'Send shows with DECODE on');
        expect(await page.eval(`!!document.querySelector('.rc-side > .rc-dbox > .rtty-decode #rttyReaderOut') && !document.querySelector('#rttyTunerDialog #rttyReaderOut')`),
            'the decoded text is not in a box of its own');
        expect(await page.eval(`(t => { const d = document.querySelector('.rc-dbox').getBoundingClientRect(); return d.top >= t.bottom && d.height > 100; })(document.getElementById('rttyTunerDialog').getBoundingClientRect())`),
            'the decoded text is not under the tuner');
        const sc = await page.eval(`(r => [Math.round(r.width), Math.round(r.height)])(document.getElementById('rttyTunerCanvas').getBoundingClientRect())`);
        expect(sc[0] === sc[1] && sc[0] > 200, `the tuner scope is ${sc} with the text under it`);

        // The text pops out by itself: the tuner stays, the window has the
        // text and no tuner.
        wins.push(await open('/RttyTuner?contest=true&decode=true', { settleMs: 1500 }));
        await page.waitFor(`document.querySelector('.rc-pop-decode').hidden`, { what: 'the decode POP OUT key to hide' });
        expect(await page.eval(`document.querySelector('.rtty-decode').hidden && !document.querySelector('.rc-dbox .rc-tnote').hidden && !document.getElementById('rttyTunerDialog').hidden`),
            'with the text out the page still shows it, has no note, or lost the tuner');
        expect(await visible(page, '.rc-pop-tuner'), 'the tuner went out with the text');
        expect(await wins[0].eval(`(e => !!e && e.offsetParent !== null)(document.getElementById('rttyReaderOut')) && document.getElementById('rttyTunerCanvas').offsetParent === null`),
            'the decode window does not show the text alone');
        expect(!(await wins[0].writes()).some(x => x.path.startsWith('/api/rtty/tuner/start')), 'the decode window started a tuner');
        await wins.pop().close();
        await page.waitFor(`!document.querySelector('.rc-pop-decode').hidden`, { what: 'the text to come back', timeoutMs: 5000 });
        expect(await shown(), 'the text did not come back when its window went');

        await page.clearWrites();
        await page.click('.rc-decode');
        await sleep(300);
        expect(!(await shown()), 'VFO WHEEL did not hide the decoded text');
        expect(await wheel() && await text(page, '.rc-decode') === 'DECODE', 'VFO WHEEL did not bring the wheel back');
        expect(await page.eval(`document.querySelector('.rc-dbox').hidden`), 'VFO WHEEL left the decode box');
        expect(await posts('stop') === 1, 'VFO WHEEL did not stop the decoder');

        // Out, the text stays out with the wheel here, and the decoder runs
        // until its window goes.
        await page.click('.rc-decode');
        wins.push(await open('/RttyTuner?contest=true&decode=true', { settleMs: 1500 }));
        await page.waitFor(`document.querySelector('.rc-pop-decode').hidden`, { what: 'the decode POP OUT key to hide' });
        await page.clearWrites();
        await page.click('.rc-decode');
        await sleep(300);
        expect(await wheel(), 'VFO WHEEL with the text out did not show the wheel');
        expect(await posts('stop') === 0, 'VFO WHEEL stopped the decoder with the text in its window');
        expect(await wins[0].eval(`(e => !!e && e.offsetParent !== null)(document.getElementById('rttyReaderOut'))`), 'the decode window went with VFO WHEEL');
        await wins.pop().close();
        await page.waitFor(`!document.querySelector('.rc-pop-decode').hidden`, { what: 'the decode window to close', timeoutMs: 5000 });
        await sleep(300);
        expect(await posts('stop') === 1, 'the decoder did not stop when its window went with the wheel showing');
        expect(!(await shown()) && await wheel(), 'closing the decode window did not leave the wheel');
        for (const p of [page, ...wins]) expect(p.exceptions.length === 0, `uncaught exceptions:\n${p.exceptions.join('\n')}`);
    } finally {
        for (const p of wins) await p.close().catch(() => {});
        await page.close();
    }
});

test('/rtty-contest: the VFO wheel pops out to a window of its own that tunes, and stays out while DECODE has its place', async () => {
    const before = `try { localStorage.removeItem('ywc.rttyContest.decode'); } catch {}`;
    const page = await open('/rtty-contest', { before, settleMs: 1500 });
    const wins = [];
    try {
        wins.push(await open('/rtty-contest/window?p=wheel', { settleMs: 1500 }));
        const win = wins[0];
        await page.waitFor(`document.querySelector('.rc-pop-wheel').hidden`, { what: 'the wheel POP OUT key to hide' });
        expect(!(await visible(page, '.rc-wbox .rp-dial')) && await visible(page, '.rc-wnote'), 'with the wheel out the page still shows it, or has no note');
        expect(await visible(win, '.rc-wbox .rp-dial') && !(await visible(win, '.rc-stack')) && !(await visible(win, '.rc-scope')),
            'the wheel window does not show the wheel alone');
        expect(await visible(win, '.rc-dock'), 'the wheel window has no DOCK');
        // A notch over the inner knob in the window tunes.
        await win.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the window hub handler' });
        await win.state('FrequencyA', 14_080_000);
        await win.clearWrites();
        await win.eval(`(d => { const k = d.querySelector('.rp-dial-knob').getBoundingClientRect();
            d.dispatchEvent(new WheelEvent('wheel', { deltaY: -100, bubbles: true, cancelable: true, clientX: k.left + k.width / 2, clientY: k.top + k.height / 2 })); })(document.querySelector('.rc-wbox .rp-dial'))`);
        await sleep(600);
        const w = (await win.writes()).filter(x => x.path === '/api/cat/frequency/a');
        expect(w.length === 1 && w[0].body?.frequencyHz > 14_080_000, `a notch in the wheel window wrote ${JSON.stringify(w)}`);

        // DECODE takes the wheel's place here; the window stays.
        await page.click('.rc-decode');
        await sleep(300);
        expect(await page.eval(`document.querySelector('.rc-wbox').hidden`), 'DECODE did not take the wheel box away');
        expect(await visible(win, '.rc-wbox .rp-dial'), 'the wheel window went with DECODE');
        await page.click('.rc-decode');
        await sleep(300);
        expect(await visible(page, '.rc-wnote'), 'VFO WHEEL with the wheel out has no note');
        await wins.pop().close();
        await page.waitFor(`!document.querySelector('.rc-pop-wheel').hidden`, { what: 'the wheel to come back', timeoutMs: 5000 });
        expect(await visible(page, '.rc-wbox .rp-dial'), 'the wheel did not come back when its window went');
        for (const p of [page, ...wins]) expect(p.exceptions.length === 0, `uncaught exceptions:\n${p.exceptions.join('\n')}`);
    } finally {
        for (const p of wins) await p.close().catch(() => {});
        await page.close();
    }
});

test('/rtty-contest: the VFO wheel is one step per 10 degrees turned slowly, more spun fast, and runs on when let go mid-spin', async () => {
    const page = await open('/rtty-contest', { settleMs: 1500 });
    try {
        await page.waitFor('__rwcTest.handlers.some(h => h.name === "radiostateupdate")', { what: 'the hub handler' });
        await page.state('FrequencyA', 14_080_000);
        await page.eval(`(s => { s.value = '10'; s.dispatchEvent(new Event('change')); })(document.querySelectorAll('.rc-dialsteps .rc-step')[1])`);
        // The test's pointers aren't real ones, so the browser won't capture them.
        await page.eval(`document.querySelector('.rc-wbox .rp-dial').setPointerCapture = () => {}`);
        // Drags the inner knob round by `step` degrees every `ms`, `n` times, and
        // lets go; returns the frequency shown at the release and `afterMs` later.
        const spin = (step, ms, n, afterMs) => page.eval(`(async () => {
            const d = document.querySelector('.rc-wbox .rp-dial'), k = d.querySelector('.rp-dial-knob').getBoundingClientRect();
            const cx = k.left + k.width / 2, cy = k.top + k.height / 2, r = k.width / 4;
            const shown = () => Number(document.querySelector('.rc-freq').textContent.replace(/[^0-9]/g, ''));
            const at = (type, a) => d.dispatchEvent(new PointerEvent(type, { pointerId: 7, button: 0, bubbles: true, cancelable: true,
                clientX: cx + r * Math.cos(a * Math.PI / 180), clientY: cy + r * Math.sin(a * Math.PI / 180) }));
            const wait = t => new Promise(f => setTimeout(f, t));
            at('pointerdown', 0);
            for (let i = 1; i <= ${n}; i++) { await wait(${ms}); at('pointermove', i * ${step}); }
            at('pointerup', ${n} * ${step});
            const atRelease = shown();
            await wait(${afterMs});
            return [atRelease, shown()];
        })()`);
        const start = Number((await page.eval(`document.querySelector('.rc-freq').textContent`)).replace(/\D/g, ''));
        // A quarter turn in a second: nine 10 Hz steps, and it stops dead.
        const [slowEnd, slowLater] = await spin(9, 100, 10, 600);
        expect(slowEnd - start === 90 && slowLater === slowEnd, `a slow quarter turn went ${start} -> ${slowEnd} -> ${slowLater}`);
        // A turn in about a fifth of a second goes well past 36 steps, and runs on.
        const [fastEnd, fastLater] = await spin(30, 16, 12, 900);
        expect(fastEnd - slowLater > 720, `a fast turn moved only ${fastEnd - slowLater} Hz`);
        expect(fastLater > fastEnd, `it did not run on when let go mid-spin: ${fastEnd} -> ${fastLater}`);
        // A click stops a run-on.
        const [, ranTo] = await spin(30, 16, 12, 0);
        await page.eval(`(d => d.dispatchEvent(new PointerEvent('pointerdown', { pointerId: 8, button: 0, bubbles: true, clientX: 1, clientY: 1 })))(document.querySelector('.rc-wbox .rp-dial'))`);
        const held = Number((await page.eval(`document.querySelector('.rc-freq').textContent`)).replace(/\D/g, ''));
        await sleep(500);
        const still = Number((await page.eval(`document.querySelector('.rc-freq').textContent`)).replace(/\D/g, ''));
        expect(held >= ranTo && still === held, `a click did not stop the run-on: ${held} -> ${still}`);
        await page.eval(`document.querySelector('.rc-wbox .rp-dial').dispatchEvent(new PointerEvent('pointerup', { pointerId: 8, bubbles: true }))`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.close();
    }
});

// Settings search. Nothing here posts the form or changes a setting.
const typeSearch = (page, q) => page.eval(`(i => { i.value = ${JSON.stringify(q)}; i.dispatchEvent(new Event('input')); })(document.getElementById('settingsSearchInput'))`);
const resultNames = page => page.eval(`JSON.stringify(Array.from(document.querySelectorAll('#settingsSearchResults button')).map(b => b.dataset.target))`).then(JSON.parse);
const sectionState = (page, name) => page.eval(`(s => s.open + ' ' + getComputedStyle(s).display)(document.querySelector('details[data-setting="${name}"]'))`);

test('The built-in voice phrases show no duplicate warning ("off" is fine in several commands)', async note => {
    const page = await open('/Settings');
    try {
        if (!(await page.eval(`typeof ywcResetPhrases === 'function' && !!document.getElementById('voicePhrasesEditor')`))) {
            note('no Voice Phrases editor on this build (Voice Control is Windows-only)');
            return;
        }
        // Loads the defaults into the editor only; nothing is saved without Save phrases.
        await page.eval(`(async () => { window.confirm = () => true; await ywcResetPhrases(); })()`);
        await sleep(500);
        const warn = await page.eval(`(document.getElementById('phrasesDuplicateWarning') || {}).textContent || ''`);
        expect(warn.trim() === '', `the defaults are flagged: ${warn}`);
        expect(await page.eval(`document.querySelectorAll('#voicePhrasesEditor input[data-path*=".vocab."]').length`) > 0, 'the editor shows no value words');
        expect(page.exceptions.length === 0, `uncaught exceptions: ${page.exceptions.join(' / ')}`);
    } finally {
        await page.close();
    }
});

test('Settings search finds a setting by a word that is not on the page', async note => {
    const page = await open('/Settings');
    try {
        expect(await page.eval(`JSON.stringify(window.SettingsSearch.unknownKeywords())`) === '[]', `keywords for settings that have gone: ${await page.eval(`JSON.stringify(window.SettingsSearch.unknownKeywords())`)}`);
        expect(await page.eval(`!document.getElementById('settingsSearchInput').name && !document.getElementById('settingsSearchInput').form`), 'the search box must not be part of the settings form');

        const before = await page.eval(`JSON.stringify(Array.from(document.querySelectorAll('details.settings-section')).map(s => s.open))`);
        await typeSearch(page, 'debug');
        const names = await resultNames(page);
        expect(names[0] === 'detailed-logging', `"debug" found ${names.join(', ')}`);
        expect((await sectionState(page, 'web-http')).startsWith('true'), 'the section with the result did not open');
        expect((await sectionState(page, 'radio-cat')).endsWith('none'), 'a section with no result is still showing');
        expect(await page.eval(`document.querySelector('[data-setting="detailed-logging"]').classList.contains('settings-search-match')`), 'the match is not marked');
        note(`"debug" -> ${names.join(', ')}`);

        const ptt = (await typeSearch(page, 'PTT'), await resultNames(page));
        expect(ptt.includes('tx-toggle-key') && ptt.includes('voice-control-enabled'), `"PTT" found ${ptt.join(', ')}`);

        // Dry run is inside the Test this pack window, which the search can't index.
        const dry = (await typeSearch(page, 'dry run'), await resultNames(page));
        expect(dry[0] === 'voice-test-pack', `"dry run" found ${dry.join(', ')}`);

        await typeSearch(page, 'zzzqqq');
        expect((await resultNames(page)).length === 0, 'nonsense found something');
        expect(await page.eval(`document.getElementById('settingsSearchResults').textContent.includes('No settings match')`), 'no message for no results');

        await typeSearch(page, '');
        expect(await page.eval(`JSON.stringify(Array.from(document.querySelectorAll('details.settings-section')).map(s => s.open))`) === before, 'clearing did not restore the open sections');
        expect(await page.eval(`document.querySelectorAll('.settings-search-filtered, .settings-search-match').length`) === 0, 'clearing left sections hidden or marked');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.close();
    }
});

test('Settings search result and deep link open the setting', async () => {
    let page = await open('/Settings');
    try {
        await typeSearch(page, 'debug');
        await page.eval(`document.querySelector('#settingsSearchResults button[data-target="detailed-logging"]').click()`);
        expect(await page.eval(`document.getElementById('settingsSearchResults').hidden`), 'the list stayed open');
        expect(await page.eval(`document.activeElement.id`) === 'Settings_DetailedLogging', `focus went to ${await page.eval(`document.activeElement.id`)}`);
        expect(await page.eval(`location.hash`) === '#detailed-logging', 'the address did not become a link to the setting');
    } finally {
        await page.close();
    }
    page = await open('/Settings#detailed-logging');
    try {
        expect((await sectionState(page, 'web-http')).startsWith('true'), 'the deep link did not open the section');
        expect(await page.eval(`document.querySelector('[data-setting="detailed-logging"]').classList.contains('settings-search-flash')`), 'the deep link did not highlight the setting');
        expect(await page.eval(`document.activeElement.id`) === 'Settings_DetailedLogging', 'the deep link did not focus the setting');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.close();
    }
});

test('Radio RX and TX device boxes mark the sound card inside the Yaesu, choosing nothing', async () => {
    const page = await open('/Settings');
    try {
        // A canned device list, so the test is the same on every PC; no device is opened.
        await page.eval(`(() => {
            const real = window.fetch;
            const dev = (name, likely, mine) => ({ name, displayName: name + ' [Windows WASAPI]', key: name + ' [Windows WASAPI]', hostApiName: 'Windows WASAPI', likelyRadio: likely, inYaesu: mine });
            window.fetch = (url, opts) => String(url).endsWith('/api/audio/devices')
                ? Promise.resolve(new Response(JSON.stringify({
                    inputs: [dev('Microphone (USB Audio Device)', true, false), dev('Line (USB AUDIO  CODEC)', true, true), dev('Microphone (Realtek Audio)', false, false)],
                    outputs: [dev('Speakers (Realtek Audio)', false, false), dev('Speakers (USB AUDIO  CODEC)', true, true)],
                }), { headers: { 'Content-Type': 'application/json' } }))
                : real(url, opts);
            document.getElementById('audioRadioRxDevice').setAttribute('data-selected', '');
            document.getElementById('audioRadioTxDevice').setAttribute('data-selected', 'Speakers (Realtek Audio) [Windows WASAPI]');
        })()`);
        await page.eval(`document.getElementById('btnRefreshAudioDevices').click()`);
        await sleep(300);
        const rx = JSON.parse(await page.eval(`JSON.stringify(Array.from(document.getElementById('audioRadioRxDevice').options).map(o => o.textContent))`));
        const tx = JSON.parse(await page.eval(`JSON.stringify(Array.from(document.getElementById('audioRadioTxDevice').options).map(o => o.textContent))`));
        expect(/^★ Line \(USB AUDIO  CODEC\)/.test(rx[1] || ''), `the Yaesu's RX device is not first and starred: ${rx.join(' | ')}`);
        expect(rx.filter(t => t.startsWith('★')).length === 1, `more than one RX device starred: ${rx.join(' | ')}`);
        expect(rx.some(t => t.startsWith('📻 Microphone (USB Audio Device)')), 'the other USB codec lost its 📻 mark');
        expect(/^★ Speakers \(USB AUDIO  CODEC\)/.test(tx[1] || ''), `the Yaesu's TX device is not first and starred: ${tx.join(' | ')}`);
        expect(await page.eval(`document.getElementById('audioRadioRxDevice').value`) === '', 'an RX device was chosen for the user');
        expect(await page.eval(`document.getElementById('audioRadioTxDevice').value`) === 'Speakers (Realtek Audio) [Windows WASAPI]', 'the saved TX device was changed for the user');
        expect(/Line \(USB AUDIO  CODEC\).*sound from the radio/.test(await page.eval(`document.getElementById('audioRxHint').textContent`)), 'no pointer to the RX device');
        expect(/Speakers \(USB AUDIO  CODEC\).*sound to the radio/.test(await page.eval(`document.getElementById('audioTxHint').textContent`)), 'no pointer to the TX device');
        expect(await page.eval(`!!document.getElementById('audioDeviceHelp')`), 'no "Which do I pick?" help');
        await page.eval(`(s => { s.value = 'Speakers (USB AUDIO  CODEC) [Windows WASAPI]'; s.dispatchEvent(new Event('change')); })(document.getElementById('audioRadioTxDevice'))`);
        expect(await page.eval(`document.getElementById('audioTxHint').hidden`), 'the pointer stays up once the Yaesu device is chosen');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.close();
    }
});

test('The Settings window has one Save Settings button, always in view', async () => {
    const page = await open('/Settings?window=settings');
    try {
        const n = await page.eval(`document.querySelectorAll('#settingsForm button[type=submit], button[type=submit][form=settingsForm]').length`);
        expect(n === 1, `expected one Save Settings button, found ${n}`);
        expect(await page.eval(`getComputedStyle(document.getElementById('settingsActions')).position`) === 'sticky', 'the Save bar does not stay at the bottom');
    } finally {
        await page.close();
    }
});

test('Serial Port box names each port and marks the Yaesu CAT port, choosing nothing', async () => {
    const page = await open('/Settings');
    try {
        // A canned port list, so the test is the same on every PC; no port is opened.
        await page.eval(`(() => {
            const real = window.fetch;
            window.fetch = (url, opts) => String(url).endsWith('/api/ports')
                ? Promise.resolve(new Response(JSON.stringify({ ports: ['COM1', 'COM3', 'COM4', 'COM8'], com6Present: false, details: [
                    { port: 'COM1', description: 'Communications Port (COM1)', role: null },
                    { port: 'COM3', description: 'Silicon Labs Dual CP2105 USB to UART Bridge: Standard COM Port (COM3)', role: 'yaesu-standard' },
                    { port: 'COM4', description: 'Silicon Labs Dual CP2105 USB to UART Bridge: Enhanced COM Port (COM4)', role: 'yaesu-cat' },
                    { port: 'COM8', description: 'IC-7300MK2 Serial Port A (CI-V) (COM8)', role: null },
                ] }), { headers: { 'Content-Type': 'application/json' } }))
                : real(url, opts);
            const s = document.getElementById('Settings_SerialPort');
            if (!Array.from(s.options).some(o => o.value === 'COM1')) s.add(new Option('COM1', 'COM1'));
            s.value = 'COM1';
        })()`);
        await page.eval(`document.getElementById('btnRefreshSerialPorts').click()`);
        await sleep(300);
        const opts = JSON.parse(await page.eval(`JSON.stringify(Array.from(document.getElementById('Settings_SerialPort').options).map(o => [o.value, o.textContent]))`));
        const label = v => (opts.find(o => o[0] === v) || [])[1] || '';
        expect(/★/.test(label('COM4')) && /CAT/.test(label('COM4')), `COM4 is not marked as the CAT port: ${label('COM4')}`);
        expect(/Standard/.test(label('COM3')) && !/★/.test(label('COM3')), `COM3 is not shown as the Standard port: ${label('COM3')}`);
        expect(/IC-7300MK2/.test(label('COM8')) && !/\(COM8\)/.test(label('COM8')), `COM8 does not carry its Windows name: ${label('COM8')}`);
        expect(await page.eval(`document.getElementById('Settings_SerialPort').value`) === 'COM1', 'the saved port was changed for the user');
        expect(/COM4 looks like your Yaesu/.test(await page.eval(`document.getElementById('serialPortHint').textContent`)), 'no pointer to the CAT port');
        await page.eval(`(s => { s.value = 'COM3'; s.dispatchEvent(new Event('change')); })(document.getElementById('Settings_SerialPort'))`);
        expect(/Standard port.*COM4/.test(await page.eval(`document.getElementById('serialPortHint').textContent`)), 'choosing the Standard port gives no warning');
        await page.eval(`(s => { s.value = 'COM4'; s.dispatchEvent(new Event('change')); })(document.getElementById('Settings_SerialPort'))`);
        expect(await page.eval(`document.getElementById('serialPortHint').hidden`), 'the pointer stays up once the CAT port is chosen');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.close();
    }
});

test('Application Setup, Accessibility Labels, Meter Calibration and Diagnostics open from the Settings window, not the menu bar', async () => {
    let page = await open('/');
    try {
        const inBar = await page.eval(`Array.from(document.querySelectorAll('body > header a')).map(a => a.getAttribute('href') || '').filter(h => /ApplicationSetup|Labels|MeterCalibration|Diagnostics/i.test(h)).join(', ')`);
        expect(inBar === '', `the menu bar still links to: ${inBar}`);
    } finally {
        await page.close();
    }
    page = await open('/Settings?window=settings');
    try {
        for (const href of ['/ApplicationSetup', '/Labels', '/MeterCalibration', '/Diagnostics']) {
            expect(await page.eval(`!!document.querySelector('a.settings-link-tile[href="${href}"]')`), `the Settings window has no tile for ${href}`);
        }
    } finally {
        await page.close();
    }
});

test('Saving during a settings search shows every section again', async () => {
    const page = await open('/Settings');
    try {
        await typeSearch(page, 'PTT');
        // Stopped after the search's own listener, so the form is never posted.
        await page.eval(`(() => {
            document.addEventListener('submit', e => { e.preventDefault(); e.stopPropagation(); }, true);
            document.getElementById('settingsForm').dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
        })()`);
        expect(await page.eval(`document.querySelectorAll('.settings-search-filtered').length`) === 0, 'sections stayed hidden, so validation could not reach them');
    } finally {
        await page.close();
    }
});

// Nothing is saved.
test('Settings: Show and Hide beside every password box', async () => {
    const page = await open('/Settings');
    try {
        for (const id of ['webAccessPassword', 'webAccessPassword2', 'DxClusterPasswordInput']) {
            const state = () => page.eval(`(i => i.type + ' ' + i.value + ' ' + document.getElementById('${id}Show').textContent)(document.getElementById('${id}'))`);
            await page.eval(`document.getElementById('${id}').value = 'typed-here'`);
            expect(await state() === 'password typed-here Show', `${id} did not start hidden`);
            await page.eval(`document.getElementById('${id}Show').click()`);
            expect(await state() === 'text typed-here Hide', `${id} was not shown`);
            await page.eval(`document.getElementById('${id}Show').click()`);
            expect(await state() === 'password typed-here Show', `${id} was not hidden again`);
        }
    } finally {
        await page.close();
    }
});

// Settings tabs (core/js/settings/settings-tabs.js). Nothing here posts the form.
const tabNow = page => page.eval(`window.SettingsTabs.current()`);
const shownEl = (page, sel) => page.eval(`(e => !!e && e.getClientRects().length > 0)(document.querySelector(${JSON.stringify(sel)}))`);
const sectionTitled = text => `Array.from(document.querySelectorAll('details.settings-section')).find(d => d.querySelector('summary').textContent.includes(${JSON.stringify(text)}))`;

test('Settings tabs show one group at a time and keep every setting in the form', async () => {
    const page = await open('/Settings');
    try {
        await page.eval(`localStorage.removeItem('rwc.settings.tab')`);
        await page.goto(BASE + '/Settings');
        expect(!(await page.eval(`document.getElementById('settingsTabs').hidden`)), 'the tiles are hidden');
        expect(await tabNow(page) === 'overview', `first visit opened ${await tabNow(page)}, not Overview`);
        const orphans = await page.eval(`JSON.stringify(Array.from(document.querySelectorAll('details.settings-section'))
            .filter(d => !(d.dataset.tab || '').split(' ').some(t => document.querySelector('#settingsTabs [data-show-tab="' + t + '"]:not([hidden])')))
            .map(d => d.querySelector('summary').textContent.trim()))`);
        expect(orphans === '[]', `sections under no tile: ${orphans}`);
        expect(await page.eval(`document.querySelector('[data-show-tab="developer"]').hidden === !document.getElementById('developerSection')`), 'the Developer tile does not follow the Developer section');
        const fields = `new FormData(document.getElementById('settingsForm')).getAll ? Array.from(new FormData(document.getElementById('settingsForm')).keys()).length : 0`;
        const before = await page.eval(fields);

        await page.click('[data-show-tab="radio"]');
        expect(await tabNow(page) === 'radio', 'the Radio tile did not select Radio');
        expect(await page.eval(`(${sectionTitled('Radio & CAT')}).getClientRects().length > 0 && (${sectionTitled('Radio & CAT')}).open`), 'Radio & CAT is not shown open');
        expect(!(await page.eval(`(${sectionTitled('Voice Control')}).getClientRects().length > 0`)), 'Voice Control shows under Radio');
        expect(await page.eval(`location.hash`) === '#tab-radio', `the address says ${await page.eval('location.hash')}`);
        expect(await page.eval(`localStorage.getItem('rwc.settings.tab')`) === 'radio', 'the tab was not remembered');
        expect(await shownEl(page, '#saveSettingsBtn'), 'Save Settings is hidden');
        expect(await page.eval(fields) === before, 'hiding a tab changed what the form would save');

        for (const tab of await page.eval(`JSON.stringify(Array.from(document.querySelectorAll('#settingsTabs [data-show-tab]:not([hidden])')).map(b => b.dataset.showTab))`).then(JSON.parse)) {
            await page.click(`[data-show-tab="${tab}"]`);
            const n = await page.eval(`Array.from(document.querySelectorAll('[data-tab]')).filter(e => e.getClientRects().length > 0).length`);
            expect(n > 0, `the ${tab} tile shows nothing`);
        }
        await page.click('[data-show-tab="all"]');
        expect(await page.eval(`Array.from(document.querySelectorAll('details.settings-section')).every(d => d.getClientRects().length > 0)`), 'All settings does not show every section');

        await page.click('[data-show-tab="cw"]');
        await page.goto(BASE + '/Settings');
        expect(await tabNow(page) === 'cw', `a reload opened ${await tabNow(page)}, not the tab last used`);
    } finally {
        await page.close();
    }
});

test('Settings search looks in every tab, and a result or a link opens its tab', async () => {
    let page = await open('/Settings');
    try {
        await page.eval(`window.SettingsTabs.select('cw')`);
        await typeSearch(page, 'debug');
        expect((await resultNames(page)).includes('detailed-logging'), 'a search on the CW tile did not find a setting under another tile');
        await page.eval(`document.querySelector('#settingsSearchResults button[data-target="detailed-logging"]').click()`);
        expect(await tabNow(page) !== 'cw', 'choosing a result left the CW tile showing');
        expect(await shownEl(page, '[data-setting="detailed-logging"]'), 'the setting chosen is not on view');
        await typeSearch(page, 'PTT');
        // The results list covers the tiles while it is open, so press the tile as the keyboard would.
        await page.eval(`document.querySelector('[data-show-tab="voice"]').click()`);
        expect(await page.eval(`document.getElementById('settingsSearchInput').value`) === '', 'choosing a tile did not end the search');
        expect(await page.eval(`document.querySelectorAll('.settings-search-filtered').length`) === 0, 'choosing a tile left sections filtered');

        // A value the browser rejects, under a tile out of view, brings its tile up.
        const port = `document.querySelector('#settingsForm [data-tab="network"] input[type="number"]')`;
        expect(await page.eval(`!!${port}`), 'no number box under Network to test with');
        await page.eval(`${port}.dispatchEvent(new Event('invalid', { cancelable: true }))`);
        expect(await tabNow(page) === 'network', 'a rejected value did not bring up its tile');

        // Arrow keys move along the tiles: ArrowLeft goes to the one before Network.
        const before = await page.eval(`(() => { let b = document.querySelector('[data-show-tab="network"]').previousElementSibling; while (b && b.hidden) b = b.previousElementSibling; return b?.dataset.showTab; })()`);
        await page.eval(`document.querySelector('[data-show-tab="network"]').focus()`);
        await page.eval(`document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }))`);
        expect(await tabNow(page) === before, `ArrowLeft went to ${await tabNow(page)}, want ${before}`);
    } finally {
        await page.close();
    }
    page = await open('/Settings#tab-network');
    try {
        expect(await tabNow(page) === 'network', `#tab-network opened ${await tabNow(page)}`);
    } finally {
        await page.close();
    }
});

test('Settings opens in a window of its own, with the tabs along the top and Save in view', async () => {
    let page = await open('/');
    try {
        // Stub window.open so the test sees what the menu link asks for.
        await page.eval(`window.__opened = []; window.open = (u, n, f) => { window.__opened.push([u, n, f]); return { location: { href: 'about:blank' }, focus() {} }; }`);
        await page.eval(`document.querySelector('a[data-settings-window]').click()`);
        const opened = JSON.parse(await page.eval(`JSON.stringify(window.__opened)`));
        expect(opened.length === 1 && opened[0][1] === 'ywc-settings' && /popup/.test(opened[0][2]), `the Settings link did not open the Settings window: ${JSON.stringify(opened)}`);
        expect(!(await page.eval(`location.pathname`)).startsWith('/Settings'), 'the main window went to Settings as well');
    } finally {
        await page.close();
    }
    page = await open('/Settings?window=settings');
    try {
        expect(!(await page.eval(`document.querySelector('body > header').getClientRects().length > 0`)), 'the Settings window shows the menu bar');
        expect(await visible(page, '#settingsTabs'), 'the Settings window has no tabs');
        expect(await visible(page, '#settingsCloseBtn'), 'the Settings window has no Close button');
        const tabsTop = await page.eval(`document.getElementById('settingsTabs').getBoundingClientRect().top`);
        const searchTop = await page.eval(`document.getElementById('settingsSearchInput').getBoundingClientRect().top`);
        expect(tabsTop < searchTop, 'the tabs are not the top row');
        await page.eval(`window.SettingsTabs.select('all'); window.scrollTo(0, document.body.scrollHeight / 2)`);
        await sleep(300);
        expect(await page.eval(`(r => r.top >= 0 && r.top < 20)(document.getElementById('settingsTabs').getBoundingClientRect())`), 'the tabs scrolled away');
        expect(await page.eval(`(r => r.bottom <= innerHeight + 1 && r.top > 0)(document.getElementById('saveSettingsBtn').getBoundingClientRect())`), 'Save scrolled out of view');
        expect(await page.eval(`document.getElementById('settingsForm').getAttribute('action') === null`), 'the form no longer posts back to the Settings window');
    } finally {
        await page.close();
    }
});

test('Test this pack: holding the button starts a dry run, letting go stops it', async () => {
    const page = await open('/Settings');
    try {
        await page.eval(`bootstrap.Modal.getOrCreateInstance(document.getElementById('voiceTestPackModal')).show()`);
        await page.waitFor(`document.getElementById('voiceTestPackModal').classList.contains('show')`, { what: 'the test window to open' });
        await sleep(500);
        expect(await page.eval(`document.getElementById('voiceTestDryRun').checked`), 'dry run should be on when the window opens');

        await page.clearWrites();
        const { x, y } = await page.pointOf('#voiceTestHoldBtn');
        await page.mouse('mouseMoved', x, y);
        await page.mouse('mousePressed', x, y);
        await page.waitFor(`document.getElementById('voiceTestTrace').textContent.includes('Listening')`, { what: 'the Trace to say Listening' });
        await page.mouse('mouseReleased', x, y);
        await sleep(300);

        const paths = (await page.writes()).map(w => w.path);
        expect(paths.some(p => p.includes('/api/voice/start?dryRun=true')), `no dry run start in: ${paths.join(', ')}`);
        expect(paths.some(p => p.includes('/api/voice/stop')), `no stop in: ${paths.join(', ')}`);
        expect(!paths.some(p => p.includes('dryRun=false')), `a live start was sent: ${paths.join(', ')}`);
    } finally {
        await page.close();
    }
});

test('Every view says when there is a new release', async () => {
    // Answers as GitHub would, so this needs no network and no real release.
    const release = `{ tag_name: 'v99.0.0', html_url: 'https://example.invalid/', body: '', prerelease: false }`;
    const before = `{
        const real = window.fetch;
        window.fetch = (url, opts) => String(url).includes('api.github.com')
            ? Promise.resolve(new Response(JSON.stringify(String(url).includes('per_page') ? [${release}] : ${release}), { status: 200 }))
            : real(url, opts);
    }`;
    for (const path of ['/', '/flexui', '/radio', '/rtty-contest']) {
        const page = await open(path, { before });
        try {
            await page.waitFor(`!!document.getElementById('updateBanner')`, { what: `the update banner on ${path}`, timeoutMs: 10000 });
            const text = await page.eval(`document.getElementById('updateBanner').textContent`);
            expect(text.includes('v99.0.0'), `banner on ${path} says: ${text}`);
        } finally {
            await page.close();
        }
    }
});

test('Test this pack: the Trace says what happened to each phrase', async () => {
    const page = await open('/Settings');
    try {
        await page.eval(`bootstrap.Modal.getOrCreateInstance(document.getElementById('voiceTestPackModal')).show()`);
        await page.waitFor(`document.getElementById('voiceTestPackModal').classList.contains('show')`, { what: 'the test window to open' });
        await sleep(500);

        const { x, y } = await page.pointOf('#voiceTestHoldBtn');
        await page.mouse('mouseMoved', x, y);
        await page.mouse('mousePressed', x, y);
        await page.waitFor(`document.getElementById('voiceTestTrace').textContent.includes('Listening')`, { what: 'the test to start' });

        // What the service sends, played straight into the Trace's own handler.
        const trace = await page.eval(`(() => {
            const el = document.getElementById('voiceTestTrace');
            const lineFor = status => { window.voiceTestShowStatus(status); return el.lastElementChild.textContent; };
            return {
                heard: lineFor({ state: 'Heard', lastHeard: 'band up', lastIntent: 'BandUp', confidence: 0.91, dryRun: true }),
                ask: lineFor({ state: 'ConfirmNeeded', lastHeard: 'transmit on', lastIntent: 'TxOn', confidence: 0.92, dryRun: true }),
                refused: lineFor({ state: 'Unrecognised', lastHeard: 'transmit on', confidence: 0.57, dryRun: true, errorMessage: 'Not transmitting: needs 0.85' }),
                rejected: lineFor({ state: 'Unrecognised', dryRun: true }),
            };
        })()`);
        await page.mouse('mouseReleased', x, y);

        expect(trace.heard.includes('Heard \u201Cband up\u201D \u2192 BandUp (confidence 0.91)'), `heard line: ${trace.heard}`);
        expect(!/heard heard/i.test(trace.heard), `doubled word: ${trace.heard}`);
        expect(trace.ask.includes('Say confirm \u201Ctransmit on\u201D \u2192 TxOn'), `waiting line: ${trace.ask}`);
        expect(trace.refused.includes('Not transmitting: needs 0.85') && !trace.refused.includes('\u2192'), `refused line: ${trace.refused}`);
        expect(!trace.rejected.includes('\u2192') && !trace.rejected.includes('confidence') && !trace.rejected.includes('\u201C'), `rejected line: ${trace.rejected}`);
    } finally {
        await page.close();
    }
});

// Toine, IWC D#318: the scan settings have a panel of their own in the
// Memories window, and the M▸SCAN key on the main display uses them.
test('/radio: the M▸SCAN key uses the Memories window settings, RADIO SCAN lists the radio scans', async () => {
    const page = await open('/radio', { settleMs: 1500 });
    const box = `[...document.querySelectorAll('.rp-wpanel')].find(b => b.querySelector('.rp-wpanel-title')?.textContent === 'M▸SCAN')`;
    const press = label => page.eval(`[...document.querySelectorAll('.rp-mem-keys .rp-skey')].find(k => k.querySelector('.rp-skey-label').textContent === '${label}').click()`);
    const scans = async () => (await page.writes()).filter(w => w.path === '/api/memory/scan')
        .map(w => typeof w.body === 'string' ? JSON.parse(w.body) : w.body);
    const written = (n, what) => page.waitFor(`__rwcTest.writes.filter(w => w.path === '/api/memory/scan').length >= ${n}`, { what });
    try {
        await page.eval(`__rwcTest.getOverrides['/api/memorybank'] = ['Bank A', 'Bank B']`);
        await page.eval(`document.querySelector('.rp-pop-keys [data-group="mem"]').click()`);
        await page.waitFor(`${box}?.querySelectorAll('.rp-wchoice:not([hidden]) select').length === 4`, { what: 'the four scan settings' });
        for (const [label, value] of [['WHAT TO SCAN', 'Bank B'], ['WHEN TO STOP', '7'], ['ON A SIGNAL', 'time']]) {
            const got = await page.eval(`(() => { const s = [...${box}.querySelectorAll('.rp-wchoice')]
                .find(c => c.firstChild.textContent === '${label}').querySelector('select');
                s.value = '${value}'; s.dispatchEvent(new Event('change')); return s.value; })()`);
            expect(got === value, `${label} has no ${value}`);
        }
        await written(1, 'the resume choice');
        await page.eval(`__rwcTest.getOverrides['/api/memory/scan'] = { source: 'list', scanning: true, stoppedBy: 'none', bank: 'Bank B' }`);
        await press('M▸SCAN');
        await written(2, 'the scan start');
        await page.waitFor(`${box}.textContent.includes('STOP SCAN')`, { what: 'STOP SCAN in the window' });
        await page.eval(`__rwcTest.getOverrides['/api/memory/scan'] = { source: 'list', scanning: false, stoppedBy: 'operator' }`);
        await press('M▸SCAN');
        await written(3, 'the scan stop');
        const w = await scans();
        expect(w[1].source === 'list' && w[1].bank === 'Bank B' && w[1].resume === 'time' && w[1].thresholdRaw > 0, `start ${JSON.stringify(w[1])}`);
        expect(w[2].action === 'stop', `stop ${JSON.stringify(w[2])}`);
        await press('RADIO SCAN');
        await page.waitFor(`document.querySelector('.rp-keylist:not([hidden])')?.textContent.includes('VFO scan up')`, { what: "the radio's scans" });
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.eval(`['bank', 'level', 'resume'].forEach(k => localStorage.removeItem('rwc.listScan.' + k))`).catch(() => {});
        await page.close();
    }
});

// ------------------------------------------------------ remote audio, listen only
// The sound link and the microphone are faked, and nothing here presses TX. The
// fake host is as strict as YWC: a second session while one is open is "busy".

const listenPage = ticked => open('/RemoteAudio', { settleMs: 1200, before: `
    __rwcTest.getOverrides['/api/audio/status'] = { enabled: true, rxGain: 1, txGain: 1 };
    localStorage.${ticked ? `setItem('ywc.remoteAudio.listenOnly', '1')` : `removeItem('ywc.remoteAudio.listenOnly')`};
    window.__mic = 0; window.__alerts = []; window.__hellos = []; window.__sessions = 0;
    window.alert = m => { window.__alerts.push(String(m)); };
    navigator.mediaDevices.getUserMedia = async () => { window.__mic++; throw new DOMException('no', 'NotAllowedError'); };
    const Real = window.WebSocket;
    window.WebSocket = class extends EventTarget {
        static CONNECTING = 0; static OPEN = 1; static CLOSING = 2; static CLOSED = 3;
        constructor(url, ...rest) {
            if (!/\\/audio$/.test(String(url))) return new Real(url, ...rest);
            super(); this.readyState = 0;
            setTimeout(() => { this.readyState = 1; this.onopen?.({}); }, 20);
        }
        send(data) {
            const m = new Uint8Array(data); if (m[4] !== 0x10) return;
            const o = JSON.parse(new TextDecoder().decode(m.slice(9)));
            if (o.cmd !== 'hello') return;
            window.__hellos.push(o);
            const busy = window.__sessions > 0;
            if (!busy) { window.__sessions++; this.mine = true; }
            const p = new TextEncoder().encode(JSON.stringify(busy ? { cmd: 'busy', message: 'busy' } : { cmd: 'ready', codec: 'pcm16', sampleRate: 48000 }));
            const b = new ArrayBuffer(9 + p.length), v = new DataView(b);
            v.setUint32(0, 5 + p.length); v.setUint8(4, 0x10); new Uint8Array(b, 9).set(p);
            setTimeout(() => this.onmessage?.({ data: b }), 20);
        }
        close() { if (this.mine) { this.mine = false; window.__sessions--; } this.readyState = 3; this.onclose?.({}); }
    };` });
const raDisabled = (page, id) => page.eval(`document.getElementById('${id}').disabled`);

test('Remote Audio listens without a microphone when Listen only is ticked', async () => {
    const page = await listenPage(true);
    try {
        expect(await page.eval(`document.getElementById('remoteAudioListenOnly').checked`), 'the choice was not remembered');
        await page.eval(`document.getElementById('remoteAudioStartBtn').click()`);
        await page.waitFor(`document.getElementById('remoteAudioStartBtn').disabled && !document.getElementById('remoteAudioStopBtn').disabled`, { what: 'the sound to connect' });
        expect(await page.eval('__hellos.length === 1 && __hellos[0].listenOnly === true'), 'YWC was not told it is listening only');
        expect(await page.eval('__mic') === 0, 'the browser was asked for the microphone');
        for (const id of ['remoteAudioMicMute', 'remoteAudioMicSelect', 'remoteAudioTxGain', 'remoteAudioListenOnly'])
            expect(await raDisabled(page, id), `${id} can be used while only listening`);
        expect(!(await raDisabled(page, 'remoteAudioRxMute')), 'the sound cannot be muted');
        await page.eval(`document.getElementById('remoteAudioStopBtn').click()`);
        await page.waitFor(`!document.getElementById('remoteAudioListenOnly').disabled`, { what: 'Listen only to be free again after stopping' });
        expect(await page.eval('__alerts.length') === 0, 'a message popped up');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.eval(`localStorage.removeItem('ywc.remoteAudio.listenOnly')`).catch(() => {});
        await page.close();
    }
});

test('Remote Audio: a refused microphone says what to do, and Listen only then connects', async () => {
    const page = await listenPage(false);
    try {
        await page.eval(`document.getElementById('remoteAudioStartBtn').click()`);
        await page.waitFor('__alerts.length === 1', { what: 'the message that the microphone was refused' });
        expect(await page.eval('__mic === 1 && !__hellos[0].listenOnly'), 'it did not ask for the microphone');
        expect((await page.eval('__alerts[0]')).includes('Listen only'), 'the message does not mention Listen only');
        await page.waitFor(`!document.getElementById('remoteAudioStartBtn').disabled`, { what: 'the start button to be free again' });
        await page.eval(`document.getElementById('remoteAudioListenOnly').click()`);
        expect(await page.eval(`localStorage.getItem('ywc.remoteAudio.listenOnly')`) === '1', 'the choice was not saved');
        await page.eval(`document.getElementById('remoteAudioStartBtn').click()`);
        await page.waitFor(`!document.getElementById('remoteAudioStopBtn').disabled`, { what: 'the second try to connect' });
        expect(await page.eval('__mic === 1 && __hellos[1].listenOnly === true && __alerts.length === 1'), 'the second try was refused, or asked for the microphone');
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally {
        await page.eval(`localStorage.removeItem('ywc.remoteAudio.listenOnly')`).catch(() => {});
        await page.close();
    }
});

test('Home and the Radio page: Listen only is in Mic & Gain, and AUDIO has its headphones', async () => {
    const home = await open('/');
    try {
        expect(await home.eval(`!!document.querySelector('#remoteAudioListenOnly[type=checkbox]')`), 'no Listen only on Home');
    } finally { await home.close(); }
    const radio = await open('/radio');
    try {
        await radio.waitFor(`!!document.querySelector('.rp-pop-keys [data-group="audio"] svg path')`, { what: 'the headphones on the AUDIO key' });
        expect((await text(radio, '.rp-pop-keys [data-group="audio"]')).includes('AUDIO'), 'the key lost its name');
    } finally { await radio.close(); }
});

// ---------------------------------------------------------------- the Controls page
// core/js/controls-page, shared with IWC: a dial for a phone or tablet.
const CONTROLS_STATE = [['IsConnected', true], ['ActiveVfo', 0], ['FrequencyA', 14200000], ['FrequencyB', 7100000], ['ModeA', 'USB'], ['ModeB', 'LSB'],
    ['BandA', '20m'], ['BandB', '40m'], ['AfGainA', 100], ['AfGainB', 50], ['RfGainA', 200], ['RfGainB', 255], ['SquelchA', 0], ['SquelchB', 0], ['IfWidthA', '10'], ['IfWidthB', '10'],
    ['NrA', '0'], ['NrB', '1'], ['NrLevelA', 5], ['NrLevelB', 9]];
async function openControls() {
    const page = await open('/controls', { settleMs: 1500 });
    await page.waitFor('__rwcTest.started > 0', { what: 'the hub' });
    for (const [p, v] of CONTROLS_STATE) await page.state(p, v);
    await page.clearWrites();
    return page;
}
const sent = async page => (await page.writes()).map(w => w.path.toLowerCase() + ' ' + JSON.stringify(w.body ?? null));
const vfoText = (page, v) => text(page, `#pkVfo${v} span`);
/** Turn the dial with a held pointer: `turns` of a full turn, + is clockwise. */
async function spinDial(page, turns, steps = 24) {
    const c = await page.pointOf('#pkDial'), rad = 70;
    const at = i => { const a = turns * 2 * Math.PI * i / steps; return [c.x + rad * Math.cos(a), c.y + rad * Math.sin(a)]; };
    await page.mouse('mouseMoved', ...at(0));
    await page.mouse('mousePressed', ...at(0));
    for (let i = 1; i <= steps; i++) await page.mouse('mouseMoved', ...at(i));
    await page.mouse('mouseReleased', ...at(steps));
    await sleep(200);
}

test('/controls: the dial tunes the selected VFO, and Lock and a lost radio stop it', async () => {
    const page = await openControls();
    try {
        expect(await vfoText(page, 'A') === '14.200.000', `A shows ${await vfoText(page, 'A')}`);
        await spinDial(page, 1);
        expect(await vfoText(page, 'A') === '14.200.600', `a full turn went to ${await vfoText(page, 'A')}`);
        let w = await page.writes();
        expect(w.length > 0 && w.every(x => x.path === '/api/cat/frequency/a'), `wrote ${JSON.stringify(w)}`);
        expect(w.at(-1).body.frequencyHz === 14200600, `last sent ${w.at(-1).body.frequencyHz}`);
        // The stubbed radio never moved, so once let go the page says where it still is.
        await sleep(1200);
        expect(await vfoText(page, 'A') === '14.200.000', `after a refused change it shows ${await vfoText(page, 'A')}`);
        await page.clearWrites();
        await page.click('#pkLock');
        await spinDial(page, 1);
        await page.click('#pkUp');
        expect((await page.writes()).length === 0, 'it tuned while locked');
        await page.click('#pkLock');
        await page.state('IsConnected', false);
        await spinDial(page, 1);
        expect((await page.writes()).length === 0, 'it tuned with no radio');
        await page.state('IsConnected', true);
        await page.state('ActiveVfo', 1);
        await page.click('#pkDown');
        const got = await sent(page);
        expect(got.length === 1 && got[0] === '/api/cat/frequency/b {"frequencyHz":7099990}', `B sent ${got}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/controls: Listen says why when Remote Audio is off, and sends the radio nothing', async () => {
    const page = await openControls();
    try {
        await page.click('#pkListen');
        await page.waitFor(`/Remote Audio is off/.test(document.querySelector('.pk-note').textContent)`, { what: 'the reason' });
        expect(await page.eval(`document.getElementById('pkListen').getAttribute('aria-pressed')`) === 'false', 'Listen stayed lit');
        expect((await page.writes()).length === 0, `wrote ${JSON.stringify(await page.writes())}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/controls: VFO, band, mode and levels send their own setting, and nothing transmits', async () => {
    const page = await openControls();
    try {
        const check = async (what, act, want) => {
            await page.clearWrites();
            await act();
            await sleep(150);
            const got = await sent(page);
            expect(got.length === 1 && got[0] === want, `${what} sent ${JSON.stringify(got)}, expected ${want}`);
        };
        const key = id => () => page.click(`.pk-side [data-id="${id}"]`);
        const level = (id, k) => () => page.eval(`document.querySelector('.rp-slider[data-id="${id}"] .rp-sl-track').dispatchEvent(new KeyboardEvent('keydown', { key: '${k}', bubbles: true, cancelable: true }))`);
        await check('40m', key('40m'), '/api/cat/band/a {"band":"40m"}');
        await check('CW-U', key('CW-U'), '/api/cat/mode/a {"mode":"3"}');
        await check('Volume', level('af', 'ArrowRight'), '/api/cat/afgain/a 105');
        await check('RF gain', level('rf', 'ArrowLeft'), '/api/cat/rfgain/a {"value":195}');
        await check('Squelch', level('sql', 'ArrowRight'), '/api/cat/squelch/a {"value":' + (await page.eval(`document.querySelector('.rp-slider[data-id="sql"] .rp-sl-track').getAttribute('aria-valuemax')`) === '100' ? 1 : 5) + '}');
        await check('Width', level('width', 'ArrowRight'), '/api/cat/ifwidth/a {"code":"11"}');
        const nrLit = () => page.eval(`document.querySelector('.pk-side [data-id="nr"]').getAttribute('aria-pressed')`);
        expect(await nrLit() === 'false', 'DNR lit while off');
        await check('DNR on', key('nr'), '/api/cat/nr/a {"code":"1"}');
        await page.state('NrA', '1');
        expect(await nrLit() === 'true', 'DNR not lit while on');
        await check('DNR off', key('nr'), '/api/cat/nr/a {"code":"0"}');
        await check('DNR level', level('nrLevel', 'ArrowRight'), '/api/cat/nrlevel/a {"level":6}');
        await page.state('NrA', '0');
        await check('VFO B', () => page.click('#pkVfoB'), '/api/cat/active-vfo/b null');
        // B's own volume at once, not A's still waiting.
        await check('B volume', level('af', 'ArrowRight'), '/api/cat/afgain/b 55');
        expect(await nrLit() === 'true', "B's DNR is not shown");
        await check('B DNR level', level('nrLevel', 'ArrowLeft'), '/api/cat/nrlevel/b {"level":8}');
        // A press on a volume track must not jump to where it was pressed.
        await sleep(800);
        await page.clearWrites();
        await page.click('.rp-slider[data-id="af"] .rp-sl-track');
        expect((await page.writes()).length === 0, 'a press on the volume changed it');
        // AM has no widths.
        await page.state('ModeB', 'AM');
        await page.clearWrites();
        await level('width', 'ArrowRight')();
        expect((await page.writes()).length === 0, 'Width sent something in AM');
        const words = await page.eval(`[...document.querySelectorAll('.pk button')].map(b => (b.getAttribute('aria-label') ?? b.textContent).trim())`);
        expect(!words.some(x => /^(tx|tune|mox|ptt|vox|atu|send)$/i.test(x)), `a transmit key: ${words}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/controls: fits a phone and a tablet, either way up', async () => {
    const page = await openControls();
    try {
        await page.state('IsTransmitting', true);   // the fullest heading
        for (const [w, h] of [[360, 740], [390, 844], [800, 1340], [1340, 800], [780, 360]]) {
            await page.cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: true });
            await sleep(200);
            const s = await page.eval(`(() => { const d = document.getElementById('pkDial').getBoundingClientRect();
                const cut = [...document.querySelectorAll('.pk button')].filter(b => b.scrollWidth > b.clientWidth + 1).map(b => b.textContent);
                const head = [...document.querySelectorAll('.pk-head > *')].map(x => { const g = document.createRange(); g.selectNodeContents(x); return g.getBoundingClientRect(); });
                const lap = head.some((x, i) => head.some((y, j) => j > i && x.left < y.right && y.left < x.right && x.top < y.bottom && y.top < x.bottom));
                return { lap, over: document.documentElement.scrollWidth - innerWidth, bottom: d.bottom, size: d.width, round: Math.abs(d.width - d.height), cut }; })()`);
            expect(s.over <= 0, `${w}x${h}: ${s.over}px too wide`);
            expect(s.bottom <= h, `${w}x${h}: the dial ends at ${s.bottom}`);
            expect(s.size >= 200 && s.round < 1, `${w}x${h}: the dial is ${s.size}px, ${s.round}px out of round`);
            expect(!s.cut.length, `${w}x${h}: words cut off on ${s.cut}`);
            expect(!s.lap, `${w}x${h}: words overlap in the heading`);
        }
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- Quick settings
// core/js/ui/quick-settings.js, shared with the other app. The list is faked, so no test
// reads or writes the real settings.
const QUICK = [
    { id: 'auto-mode', label: 'Follow the band plan', hint: 'Why', on: true },
    { id: 'tx-alerts', label: 'Show transmit alerts', hint: 'Why', on: true },
];
const openQuick = path => open(path, { settleMs: 1500, before: `__rwcTest.getOverrides['/api/quick-settings'] = ${JSON.stringify(QUICK)};` });

for (const path of ['/', '/flexui', '/radio', '/radio-s', '/controls', '/rtty-contest'])
    test(`${path}: Quick settings opens, saves one switch and closes`, async () => {
        const page = await openQuick(path);
        try {
            await page.waitFor(`!!document.getElementById('quickSettingsBtn')`, { what: 'the key' });
            // Classic and Experimental start behind a cover that would take the click.
            await page.waitFor(`(o => !o || getComputedStyle(o).display === 'none')(document.getElementById('initOverlay'))`,
                { timeoutMs: 16000, what: 'start-up overlay gone' });
            await page.clearWrites();
            await page.click('#quickSettingsBtn');
            await page.waitFor(`!!document.getElementById('qs-tx-alerts')`, { what: 'the list' });
            const contest = path === '/rtty-contest';
            expect(await page.eval(`!!document.getElementById('qs-auto-mode')`) === !contest, 'the band plan switch is wrong for this page');
            const r = await page.eval(`(() => { const r = document.getElementById('quickSettings').getBoundingClientRect(); return { l: r.left, t: r.top, r: innerWidth - r.right, b: innerHeight - r.bottom }; })()`);
            expect(Math.min(r.l, r.t, r.r, r.b) >= 0, `the list runs off the page: ${JSON.stringify(r)}`);
            const id = contest ? 'tx-alerts' : 'auto-mode';
            await page.click('#qs-' + id);
            await page.waitFor(`__rwcTest.writes.some(w => w.path === '/api/quick-settings')`, { what: 'the save' });
            const w = await page.writes();
            expect(w.length === 1 && JSON.stringify(w[0].body) === JSON.stringify({ id, on: false }), `wrote ${JSON.stringify(w)}`);
            await page.waitFor(`!document.getElementById('qs-${id}').disabled`, { what: 'the switch coming back' });
            expect(!(await page.eval(`document.getElementById('qs-${id}').checked`)), 'the switch went back on');
            const flag = `window[document.documentElement.dataset.app + 'AutoModeChangeOnTune']`;
            expect((await page.eval(flag)) === false, 'clicks on this page would still follow the band plan');
            // Changed in another browser.
            await page.state('QuickSetting', { id: 'auto-mode', on: true });
            expect((await page.eval(flag)) === !contest, 'a change made elsewhere was not followed');
            await page.click('#quickSettingsBtn');
            expect(!(await page.eval(`!!document.getElementById('quickSettings')`)), 'the key did not close the list');
            expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
        } finally { await page.close(); }
    });

test('Quick settings: the app answers with its real list, and Settings follows a change', async () => {
    const page = await open('/Settings', { settleMs: 1500 });
    try {
        const list = await page.eval(`fetch('/api/quick-settings').then(r => r.json())`);
        for (const id of ['auto-mode', 'rtty-mode', 'rtty-centre', 'cw-apf', 'tx-alerts']) expect(list.some(s => s.id === id), `${id} is not listed`);
        expect(!list.some(s => /swr|inhibit/i.test(s.id)), 'a protection switch is in the list');
        const box = { 'auto-mode': 'Settings_AutoModeChangeOnTune', 'rtty-mode': 'rttyTunerSetMode', 'rtty-centre': 'rttyAutoCentreMark', 'cw-apf': 'cwReaderUseApf', 'tx-alerts': 'Settings_TxAlertEnabled' };
        for (const [id, el] of Object.entries(box)) for (const on of [false, true]) {
            await page.state('QuickSetting', { id, on });
            expect(await page.eval(`document.getElementById('${el}')?.checked`) === on, `${el} did not follow ${id}`);
        }
    } finally { await page.close(); }
});

// ---------------------------------------------------------------- the Gauges page
// core/js/gauges-page, shared with IWC: the radio's meters, large.
const gaugeText = (page, id) => page.eval(`document.querySelector('.gp-set [data-gauge="${id}"] .gp-value')?.textContent`);
const gaugesOn = page => page.eval(`[...document.querySelectorAll('.gp-set [data-gauge]')].map(b => b.dataset.gauge)`);
async function openGauges(path = '/gauges') {
    const page = await open(path, { settleMs: 1500 });
    await page.waitFor('__rwcTest.started > 0', { what: 'the hub' });
    for (const [p, v] of [['IsConnected', true], ['RadioPowerOn', true], ['IsTransmitting', false], ['ActiveVfo', 0], ['FrequencyA', 14200000], ['ModeA', 'USB']]) await page.state(p, v);
    await page.clearWrites();
    return page;
}

test('/gauges: five gauges follow the radio, and a lost radio shows no readings', async () => {
    const page = await openGauges();
    try {
        expect(JSON.stringify(await gaugesOn(page)) === '["s","po","swr","alc","temp"]', `shows ${await gaugesOn(page)}`);
        await page.state('SMeterA', 0);
        await sleep(400);
        expect(await gaugeText(page, 's') === 'S0', `S-meter ${await gaugeText(page, 's')}`);
        await page.state('SMeterA', 200);
        await sleep(400);
        expect(/^S9\+\d+/.test(await gaugeText(page, 's')), `S-meter ${await gaugeText(page, 's')}`);
        expect(await gaugeText(page, 'swr') === '--', 'SWR on receive');
        expect((await text(page, '.gp-freq')).trim() === '14.200.000', `frequency ${await text(page, '.gp-freq')}`);
        await page.state('IsTransmitting', true);
        await page.state('PowerMeter', { value: 150, isTransmitting: true });
        await page.state('SWRMeter', 60);
        await sleep(900);
        expect(parseFloat(await gaugeText(page, 'po')) > 10, `power ${await gaugeText(page, 'po')}`);
        expect(parseFloat(await gaugeText(page, 'swr')) > 1, `SWR ${await gaugeText(page, 'swr')}`);
        expect(await page.eval(`document.querySelector('.gp').classList.contains('tx')`), 'no transmit border');
        await page.state('IsTransmitting', false);
        await sleep(400);
        expect(await gaugeText(page, 'po') === '0 W' && await gaugeText(page, 'swr') === '--', 'transmit gauges did not rest');
        await page.state('IsConnected', false);
        await sleep(300);
        expect(await gaugeText(page, 's') === '--', 'an old S-meter reading with no radio');
        expect(await text(page, '.gp-link') === 'Radio not connected', await text(page, '.gp-link'));
        expect((await page.writes()).length === 0, `it sent ${JSON.stringify(await page.writes())}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.close(); }
});

test('/gauges: choices change the gauges, are kept for each screen, and send nothing', async () => {
    const page = await openGauges();
    const press = sel => page.eval(`document.querySelector(${JSON.stringify(sel)}).click()`);
    try {
        await press('.gp-set [data-gauge="s"]');
        await press('#gpPick [data-v="comp"]');
        expect((await gaugesOn(page))[0] === 'comp', `first is ${await gaugesOn(page)}`);
        expect(!await page.eval(`document.getElementById('gpPick').open`), 'the list stayed open');
        await press('#gpSetup');
        for (const v of ['linear', 'lit', 'slow', '3']) await press(`#gpOpts [data-v="${v}"]:not([aria-label="Settings for"] *)`);
        expect((await gaugesOn(page)).length === 3, `${await gaugesOn(page)}`);
        expect(await page.eval(`document.querySelector('.gp').classList.contains('lit')`), 'not lit');
        await press('[aria-label="Settings for"] [data-v="2"]');
        expect((await gaugesOn(page)).length === 5, 'screen 2 took the settings of screen 1');
        expect(await page.eval('location.hash') === '#screen-2', await page.eval('location.hash'));
        expect((await page.eval(`document.getElementById('gpOwn').getAttribute('href')`)).endsWith('#screen-3'), 'own window');
        await press('[aria-label="Settings for"] [data-v="1"]');
        expect(JSON.stringify(await gaugesOn(page)) === '["comp","po","swr"]', `back on screen 1: ${await gaugesOn(page)}`);
        await press('#gpOptsDone');
        // Full screen: the buttons go, and the first press only brings them back.
        await page.click('#gpFull');
        await sleep(3500);
        expect(await page.eval(`document.querySelector('.gp').classList.contains('away')`), 'the buttons stayed');
        const at = await page.pointOf('.gp-set [data-gauge="comp"]');
        const tap = async () => { await page.cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: at.x, y: at.y }] }); await page.cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] }); await sleep(300); };
        await tap();
        expect(!await page.eval(`document.querySelector('.gp').classList.contains('away')`), 'the buttons did not come back');
        expect(!await page.eval(`document.getElementById('gpPick').open`), 'the first press changed a gauge');
        await tap();
        expect(await page.eval(`document.getElementById('gpPick').open`), 'the second press did not open the list');
        expect((await page.writes()).length === 0, `it sent ${JSON.stringify(await page.writes())}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.gauges')`); await page.close(); }
});

test('/gauges: each gauge shows the setting that goes with it', async () => {
    const page = await openGauges();
    const note = id => page.eval(`document.querySelector('.gp-set [data-gauge="${id}"] .gp-note')?.textContent`);
    try {
        await page.eval(`document.querySelector('.gp-set [data-gauge="s"]').click(); document.querySelector('#gpPick [data-v="comp"]').click()`);
        for (const [p, v] of [['Power', 50], ['MicGain', 37], ['ProcEnabled', true], ['ProcLevel', 19]]) await page.state(p, v);
        await sleep(300);
        expect(await note('po') === 'Set 50 W' && await note('alc') === 'MIC 37' && await note('comp') === 'PROC 19', `${await note('po')}, ${await note('alc')}, ${await note('comp')}`);
        expect(await note('swr') === '', `SWR ${await note('swr')}`);
        for (const style of ['round', 'linear']) {
            await page.eval(`document.querySelector('#gpOpts [data-v="${style}"]').click()`);
            await page.state('IsTransmitting', true);
            await page.state('PowerMeter', { value: 255, isTransmitting: true });
            await page.state('Power', 200);
            await page.state('ProcLevel', 100);
            await sleep(900);
            const lap = await page.eval(`[...document.querySelectorAll('.gp-set button')].filter(b => { const t = [...b.querySelectorAll('text')].filter(x => x.textContent).map(x => x.getBoundingClientRect()), n = b.querySelector('.gp-note').getBoundingClientRect();
                return n.width && t.filter(x => x.left < n.right - 1 && n.left < x.right - 1 && x.top < n.bottom - n.height / 2 && n.top < x.bottom - n.height / 2).length > 1; }).map(b => b.dataset.gauge)`);
            expect(lap.length === 0, `${style}: the setting runs into other words on ${lap}`);
        }
        await page.state('ProcEnabled', false);
        await sleep(300);
        expect(await note('comp') === 'PROC off', `off: ${await note('comp')}`);
        await page.state('ProcType', 0);
        await page.state('AmcLevel', 42);
        await sleep(300);
        expect(await note('comp') === 'AMC 42', `AMC ${await note('comp')}`);
        await page.state('AmcLevel', null);
        await page.state('ModeA', 'CW-U');
        await sleep(300);
        expect(await note('alc') === '' && await note('comp') === '' && await note('po') === 'Set 200 W', `CW: ${await note('alc')}, ${await note('comp')}`);
        await page.state('IsConnected', false);
        await sleep(300);
        expect(await note('po') === '', 'an old setting with no radio');
        expect((await page.writes()).length === 0, `it sent ${JSON.stringify(await page.writes())}`);
        expect(page.exceptions.length === 0, `uncaught exceptions:\n${page.exceptions.join('\n')}`);
    } finally { await page.eval(`localStorage.removeItem('ywc.gauges')`); await page.close(); }
});

test('/gauges: fits a phone, a tablet and a monitor', async () => {
    const page = await openGauges();
    try {
        for (const [w, h] of [[360, 740], [800, 1340], [1340, 800], [780, 360], [1920, 1080], [1000, 640]]) {
            await page.cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: w < 1400 });
            await sleep(250);
            const s = await page.eval(`(() => { const b = [...document.querySelectorAll('.gp-set button')].map(x => x.getBoundingClientRect());
                return { over: document.documentElement.scrollWidth - innerWidth, down: document.documentElement.scrollHeight - innerHeight, small: Math.min(...b.map(x => Math.min(x.width, x.height))),
                    lap: b.some((x, i) => b.some((y, j) => j > i && x.left < y.right - 1 && y.left < x.right - 1 && x.top < y.bottom - 1 && y.top < x.bottom - 1)) }; })()`);
            expect(s.over <= 0 && s.down <= 0, `${w}x${h}: too big by ${s.over}, ${s.down}`);
            expect(s.small >= 70 && !s.lap, `${w}x${h}: smallest side ${s.small}px, overlapping ${s.lap}`);
        }
    } finally { await page.close(); }
});

// ----------------------------------------------------------------

try {
    const up = await fetch(BASE + '/About').then(r => r.ok, () => false);
    if (!up) { console.error(`Nothing answering at ${BASE}. Start the app first.`); process.exit(2); }
    browser = await Browser.launch({ headless: !args.includes('--headed') });
    process.exitCode = await suite.run();
} finally {
    browser?.close();
}
