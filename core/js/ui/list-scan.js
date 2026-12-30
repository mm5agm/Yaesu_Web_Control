// Radio Web Control – list scan, shared by YWC and IWC.
// The app scans its own memory list (MemoryListScanner on the server): it
// tunes to each memory, listens, and stops on the first one where the
// S-meter reaches the operator's level. Used by the Memory Panel toolbar and
// the radio panel's Memories window. Talks only to /api/memory/scan.
// Where the app says so (radio-support radioScans) the same choice also
// offers the radio's own scans: memory, select memory, VFO, programmed,
// ΔF, PMS, whichever the radio has; and scanResume fills a resume choice.
// The list scan can scan a saved bank instead of the list, without loading
// it (Bruce VK2RT's scan banks): fillSources fills that choice.
// Where the app can read the radio's squelch (radio-support squelchStop), the
// list scan can stop when it opens instead of at a level (IWC D#318).

const LEVEL_KEY = 'rwc.listScan.level';
const SOURCE_KEY = 'rwc.listScan.source';
const KIND_KEY = 'rwc.listScan.radioKind';
const BANK_KEY = 'rwc.listScan.bank';
const LIST_RESUME_KEY = 'rwc.listScan.resume';
const LISTEN_KEY = 'rwc.listScan.listen';
const RADIO = 'radio';
let _radioKinds = [];
let _squelchStop = false;

export const SCAN_TITLE = 'Scan. "Stop at" scans this memory list and stops on the first memory with a signal at that level or more, or where the squelch opens. The radio\'s own scans (memory, select memory, VFO, programmed, ΔF, PMS) are started on the radio itself; on Yaesu, YWC turns menu MIC SCAN on for them and back afterwards. It only receives.';

// The radio's own scans, by the id the app's radio-support sends in
// radioScans. Each app offers only those its radio has.
export const RADIO_SCANS = {
    'memory': 'Memory scan',
    'select': 'Select memory scan (SEL channels)',
    'mode-select': 'Mode select scan',
    'vfo-up': 'VFO scan up',
    'vfo-down': 'VFO scan down',
    'pms': 'PMS scan (P-1L to P-1U)',
    'programmed': 'Programmed scan (edges P1 to P2)',
    'fine-programmed': 'Fine programmed scan',
    'df-5k': 'ΔF scan ±5 kHz',
    'df-10k': 'ΔF scan ±10 kHz',
    'df-20k': 'ΔF scan ±20 kHz',
    'df-50k': 'ΔF scan ±50 kHz',
    'df-100k': 'ΔF scan ±100 kHz',
    'df-500k': 'ΔF scan ±500 kHz',
    'df-1m': 'ΔF scan ±1 MHz',
    'fine-df': 'Fine ΔF scan (the radio\'s span)',
};

// Scan resume choices, by the id radio-support sends in scanResume.
export const RESUME_CHOICES = {
    'off': 'Resume off (stop on a signal)',
    'on': 'Resume on (pause, then go on)',
    'pause': 'Resume: pause while the signal lasts',
    'time': 'Resume: go on after 5 s',
};

// radio-support's radio scans: its radioScans list, or, from an app that
// only says canRadioScan, the memory scan. Takes the object or a boolean.
export function radioKinds(support) {
    if (support && typeof support === 'object') {
        if (Array.isArray(support.radioScans)) return support.radioScans.filter(k => RADIO_SCANS[k]);
        return support.canRadioScan ? ['memory'] : [];
    }
    return support ? ['memory'] : [];
}

export function radioLabel(kind) { return RADIO_SCANS[kind] || kind; }

// S-levels offered: 1-9 are S-units, 20 is S9+20 dB (the
// calibration scale both apps use: 0-9 S-units, 10-60 dB over S9).
export const LEVELS = [
    { v: 1, text: 'S1' }, { v: 3, text: 'S3' }, { v: 5, text: 'S5' },
    { v: 7, text: 'S7' }, { v: 9, text: 'S9' }, { v: 20, text: 'S9+20' },
];

// The other way to stop: when the radio's squelch opens.
export const SQUELCH = 'squelch';

// Every way to stop that this radio offers: when = how to say it in a
// sentence, short = the SCAN key's second line.
export function stopChoices() {
    return [
        ...LEVELS.map(l => ({ v: l.v, text: l.text, option: 'Stop at ' + l.text, when: `with a signal at ${l.text} or more`, short: l.text })),
        ...(_squelchStop ? [{ v: SQUELCH, text: 'SQUELCH OPENS', option: 'Stop when the squelch opens', when: 'where the squelch opens', short: 'SQL' }] : []),
    ];
}
export function stopChoice() {
    const v = getLevel();
    return stopChoices().find(c => c.v === v);
}

// The way to stop last chosen: a level, or SQUELCH.
export function getLevel() {
    const kept = localStorage.getItem(LEVEL_KEY);
    if (kept === SQUELCH && _squelchStop) return SQUELCH;
    const v = Number(kept);
    return LEVELS.some(l => l.v === v) ? v : 5;
}

export function setLevel(v) {
    if (v === SQUELCH) localStorage.setItem(LEVEL_KEY, SQUELCH);
    else if (LEVELS.some(l => l.v === Number(v))) localStorage.setItem(LEVEL_KEY, String(v));
}

// The raw S-meter value (0-255) where the operator's calibrated meter first
// reads the level. Falls back to S9 = 120, the usual factory figure, if the
// page has no calibration engine.
export function rawForLevel(level) {
    const cal = globalThis.calibrationEngine?.calibrateNumeric;
    if (typeof cal === 'function') {
        for (let raw = 1; raw <= 255; raw++) {
            const v = Number(cal('SMETER', raw));
            if (Number.isFinite(v) && v >= level) return raw;
        }
        return 255;
    }
    if (level <= 9) return Math.max(1, Math.round(level / 9 * 120));
    return Math.min(255, Math.round(120 + (level / 60) * 135));
}

// The saved bank the list scan scans, or '' for the memory list.
export function getBank() { return localStorage.getItem(BANK_KEY) || ''; }
export function setBank(name) { localStorage.setItem(BANK_KEY, name || ''); }

// Shown where the banks would be while none is saved.
export const NO_BANKS = 'Scan bank: none saved yet - make one with New bank…';
export const NO_BANKS_TITLE = 'To scan a bank, make one first: New bank… in the memories window, and tick the channels. It is then listed here';

// What the list scan does on a signal. The app's own setting, not the
// radio's scan resume (Bruce VK2RT, YWC D#711): it is sent with each start.
export const LIST_RESUME = {
    'off': { text: 'Stop on a signal', short: 'OFF' },
    'time': { text: 'Go on after 5 s', short: '5 S' },
    'pause': { text: 'Go on when the signal has gone', short: 'PAUSE' },
};
export function getListResume() {
    const v = localStorage.getItem(LIST_RESUME_KEY);
    return LIST_RESUME[v] ? v : 'off';
}
// Keeps the choice, and tells a list scan that is running now.
export async function setListResume(v) {
    if (!LIST_RESUME[v]) return;
    localStorage.setItem(LIST_RESUME_KEY, v);
    try { await post({ action: 'resume', resume: v }); } catch { /* sent again with the next start */ }
}
// Fill a <select> with those choices. Hidden where the app can't do it.
export function fillListResume(sel, support) {
    sel.hidden = !support?.listResume;
    sel.textContent = '';
    for (const [v, r] of Object.entries(LIST_RESUME)) sel.appendChild(new Option(r.text, v));
    sel.value = getListResume();
    sel.title = 'What the scan of your list or a bank does when it finds a signal';
    if (!sel.dataset.resumeWired) {
        sel.dataset.resumeWired = '1';
        sel.addEventListener('change', () => setListResume(sel.value));
    }
}

// How long the list scan listens on each memory, in seconds: longer for a
// radio whose squelch opens late, half a second to get round a long list
// quickly (IWC D#318). Sent with each start.
export const LISTEN = [0.5, 1, 2, 3, 5];
export const LISTEN_DEFAULT = 1;   // the server's own, so it needn't be sent
export function getListen() {
    const v = Number(localStorage.getItem(LISTEN_KEY));
    return LISTEN.includes(v) ? v : LISTEN_DEFAULT;
}
// Keeps the choice, and tells a list scan that is running now.
export async function setListen(v) {
    v = Number(v);
    if (!LISTEN.includes(v)) return;
    localStorage.setItem(LISTEN_KEY, String(v));
    try { await post({ action: 'listen', listen: v }); } catch { /* sent again with the next start */ }
}
export const LISTEN_TITLE = "How long the scan of your list or a bank listens on each memory. Choose longer if it passes signals because the radio's squelch opens late";
// Fill a <select> with those choices. Hidden where the app can't do it.
export function fillListen(sel, support) {
    sel.hidden = !support?.listListen;
    sel.textContent = '';
    for (const v of LISTEN) sel.appendChild(new Option(`Listen ${v} s on each`, String(v)));
    sel.value = String(getListen());
    sel.title = LISTEN_TITLE;
    if (!sel.dataset.listenWired) {
        sel.dataset.listenWired = '1';
        sel.addEventListener('change', () => setListen(sel.value));
    }
}

// The bank to offer as chosen: the one kept, while it is still saved.
export function bankChoice(names, kept) {
    return kept && Array.isArray(names) && names.includes(kept) ? kept : '';
}

// Fill the "what to scan" <select>: the memory list, then each saved bank.
// With no bank saved it says so in the choice, so the bank scan doesn't look
// missing (Bruce VK2RT). Hidden if the banks can't be read, or where the radio
// has no scan (data-no-scan). Safe to call again after a bank is saved.
export async function fillSources(sel) {
    let names = null;
    try { const r = await fetch('/api/memorybank'); if (r.ok) names = await r.json(); } catch { /* list only */ }
    const read = Array.isArray(names);
    if (!read) names = [];
    sel.textContent = '';
    sel.appendChild(new Option('Scan my memory list', ''));
    for (const n of names) sel.appendChild(new Option('Scan bank: ' + n, n));
    if (read && !names.length) {
        const none = new Option(NO_BANKS, 'none');
        none.disabled = true;
        sel.appendChild(none);
    }
    const chosen = bankChoice(names, getBank());
    if (read) setBank(chosen);          // a failed read doesn't forget the choice
    sel.value = chosen;
    sel.hidden = !read || !!sel.dataset.noScan;
    sel.title = names.length ? 'What the list scan scans: the memory list, or a saved bank (it is not loaded)' : NO_BANKS_TITLE;
    if (!sel.dataset.sourceWired) {
        sel.dataset.sourceWired = '1';
        sel.addEventListener('change', () => setBank(sel.value));
    }
}

// The radio scan chosen, or null for the list scan.
export function radioChosen() {
    if (!_radioKinds.length || localStorage.getItem(SOURCE_KEY) !== RADIO) return null;
    const k = localStorage.getItem(KIND_KEY) || 'memory';
    return _radioKinds.includes(k) ? k : _radioKinds[0];
}

// What this radio offers, from radio-support's answer (or, from older
// callers, canRadioScan): the stop choices and radioChosen go by it.
export function useSupport(support) {
    _radioKinds = radioKinds(support);
    _squelchStop = !!support?.squelchStop;
}

// Fill a <select> with only the ways the scan of the list or a bank can stop
// (the Memories window's M▸SCAN panel).
export function fillStops(sel, support) {
    useSupport(support);
    sel.textContent = '';
    for (const c of stopChoices()) sel.appendChild(new Option(c.option, String(c.v)));
    sel.value = String(getLevel());
    sel.title = 'When the scan of your list or a bank stops';
    if (!sel.dataset.stopWired) {
        sel.dataset.stopWired = '1';
        sel.addEventListener('change', () => setLevel(sel.value));
    }
}

// Fill a scan choice <select>: the stop levels, plus the radio's own scans
// where the app offers them. support is radio-support's answer (or, from
// older callers, canRadioScan). Safe to call again when radio-support answers.
export function fillChoices(sel, support) {
    useSupport(support);
    sel.textContent = '';               // options and their groups
    const list = document.createElement('optgroup');
    list.label = 'Scan my list, and stop';
    for (const c of stopChoices()) list.appendChild(new Option(c.option, String(c.v)));
    sel.appendChild(list);
    if (_radioKinds.length) {
        const radio = document.createElement('optgroup');
        radio.label = "The radio's own scan";
        for (const k of _radioKinds) radio.appendChild(new Option("Radio: " + radioLabel(k), RADIO + ':' + k));
        sel.appendChild(radio);
    }
    const chosen = radioChosen();
    sel.value = chosen ? RADIO + ':' + chosen : String(getLevel());
    sel.title = 'When the list scan stops, or one of the radio\'s own scans';
    if (!sel.dataset.scanWired) {
        sel.dataset.scanWired = '1';
        sel.addEventListener('change', () => choose(sel.value));
    }
}

// Remember a choice: 'radio:<kind>', a stop level or SQUELCH.
export function choose(value) {
    const v = String(value);
    if (v.startsWith(RADIO + ':')) {
        localStorage.setItem(SOURCE_KEY, RADIO);
        localStorage.setItem(KIND_KEY, v.slice(RADIO.length + 1));
    } else { localStorage.setItem(SOURCE_KEY, 'list'); setLevel(v); }
}

// Fill a scan resume <select> from radio-support's scanResume, and read the
// radio's setting. Hides it where the radio has none.
export async function fillResume(sel, support) {
    const ids = (support && Array.isArray(support.scanResume) ? support.scanResume : []).filter(k => RESUME_CHOICES[k]);
    sel.hidden = !ids.length;
    if (!ids.length) return;
    sel.length = 0;
    const unknown = new Option('Scan resume…', '');
    unknown.disabled = true;
    sel.add(unknown);
    for (const k of ids) sel.add(new Option(RESUME_CHOICES[k], k));
    sel.title = 'What the radio\'s own scan does when it finds a signal';
    const v = await readResume();
    sel.value = v && ids.includes(v) ? v : '';
    if (!sel.dataset.resumeWired) {
        sel.dataset.resumeWired = '1';
        sel.addEventListener('change', async () => {
            if (!sel.value) return;
            const r = await setResume(sel.value);
            if (!r.ok) sel.value = (await readResume()) || '';
        });
    }
}

export async function readResume() {
    try {
        const r = await fetch('/api/memory/scan-resume');
        return r.ok ? (await r.json()).value : null;
    } catch { return null; }
}

export async function setResume(value) {
    try {
        const r = await fetch('/api/memory/scan-resume', {
            method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ value }),
        });
        const d = await r.json().catch(() => null);
        return { ok: r.ok, error: (!r.ok && d && d.error) ? d.error : null };
    } catch { return { ok: false, error: null }; }
}

// Called with each scan started from this page, whichever control started it:
// fn(kind), kind being the radio scan's id, or null for the list scan.
const _startListeners = new Set();
export function onScanStarted(fn) {
    _startListeners.add(fn);
    return () => _startListeners.delete(fn);
}

async function post(body) {
    const r = await fetch('/api/memory/scan', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });
    const d = await r.json().catch(() => null);
    if (r.ok && body.action === 'start')
        for (const fn of _startListeners) fn(body.source === RADIO ? body.kind : null);
    return { ok: r.ok, data: d, error: (!r.ok && d && d.error) ? d.error : null };
}

export function startScan() {
    const kind = radioChosen();
    return kind ? startRadioScan(kind) : startListScan();
}

// Scan the memory list or the chosen bank, whatever radio scan was picked last.
export function startListScan() {
    const bank = getBank();
    return post({ action: 'start', source: 'list', ...(getLevel() === SQUELCH ? { squelch: true } : { thresholdRaw: rawForLevel(getLevel()) }), ...(bank ? { bank } : {}),
        ...(getListResume() === 'off' ? {} : { resume: getListResume() }),
        ...(getListen() === LISTEN_DEFAULT ? {} : { listen: getListen() }) });
}

// Start one of the radio's own scans directly (the radio panel's keys).
export function startRadioScan(kind) {
    return post({ action: 'start', source: RADIO, kind });
}

export function stopScan() {
    return post({ action: 'stop' });
}

export async function scanStatus() {
    try {
        const r = await fetch('/api/memory/scan');
        return r.ok ? await r.json() : null;
    } catch { return null; }
}

// For the keypad's CHANNEL choice: the list or bank M▸SCAN is using, while it
// scans and until the radio leaves the memory it stopped on. Null otherwise.
export async function scanPlace() {
    const st = await scanStatus();
    if (st?.source !== 'list' || !st.inUse || !(st.count > 0)) return null;
    return { on: true, scanning: !!st.scanning, now: !st.scanning && st.number > 0 ? `${st.number} · ${st.label || mhz(st.frequencyHz)}` : '',
        scan: { name: st.bank ? `bank ${st.bank}` : 'your memory list', count: st.count } };
}

// The same place for a chip beside the frequency, while it scans and after:
// { n, hz, text }. Null when the radio isn't on a memory of the list.
export function placeOf(st) {
    if (st?.source !== 'list' || !st.inUse || !(st.number > 0) || !(st.frequencyHz > 0)) return null;
    return { n: st.number, hz: st.frequencyHz, text: `SCAN ${st.number}` };
}
// The status comes a moment after the radio moves, so the chip shows only
// with the frequency it belongs to. 10 Hz: the server's own tolerance.
export const samePlace = (place, hz) => !!place && Math.abs(hz - place.hz) <= 10;

// Puts the radio on memory n of that list; the server's response.
export const goToPlace = n => fetch(`/api/memory/scan/go/${n}`, { method: 'POST' });

// The M.CH keys while that list is in use (IWC D#318): the memory after
// (dir 1) or before (-1) the one it is on, going round at the ends. Returns
// { n, res }, or null when the list isn't in use and nothing was sent.
export async function stepPlace(dir) {
    const st = await scanStatus();
    if (st?.source !== 'list' || !st.inUse || !(st.count > 0)) return null;
    const n = st.number > 0 ? (st.number - 1 + dir + st.count) % st.count + 1 : dir > 0 ? 1 : st.count;
    return { n, res: await goToPlace(n) };
}

function mhz(hz) {
    return hz ? (hz / 1e6).toFixed(hz % 1000 ? 6 : 3).replace(/0+$/, '').replace(/\.$/, '') + ' MHz' : '';
}

// One line for the page's status text.
export function statusText(st) {
    if (!st) return '';
    const where = st.label ? `${st.label}${st.frequencyHz ? ' (' + mhz(st.frequencyHz) + ')' : ''}` : mhz(st.frequencyHz);
    if (st.source === RADIO) {
        if (st.scanning) return `Radio scanning… ${where}`;
        switch (st.stoppedBy) {
            case 'radio': return `✓ The radio stopped scanning${where ? ' on ' + where : ''}.`;
            case 'operator': return `✓ Radio scan stopped${where ? ' on ' + where : ''}.`;
            case 'transmit': return '✓ Radio scan stopped because the radio transmitted.';
            case 'disconnected': return '✗ Radio scan stopped: the radio disconnected.';
            case 'error': return '✗ The radio scan didn\'t run. See the log.';
            default: return '';
        }
    }
    if (st.scanning && st.waiting) return `On a signal: ${where}. The scan goes on ${st.resume === 'time' ? 'after 5 s' : 'when the signal has gone'}.`;
    if (st.scanning) return st.bank ? `Scanning bank ${st.bank}… ${where}` : `Scanning… ${where}`;
    switch (st.stoppedBy) {
        case 'signal': return `✓ Stopped on a signal: ${where}. Press Scan to carry on.`;
        case 'operator': return where ? `✓ Scan stopped on ${where}.` : '✓ Scan stopped.';
        case 'transmit': return '✓ Scan stopped because the radio transmitted.';
        case 'tuned': return '✓ Scan stopped because the radio was tuned away.';
        case 'disconnected': return '✗ Scan stopped: the radio disconnected.';
        case 'error': return '✗ Scan stopped: something went wrong. See the log.';
        default: return '';
    }
}

// Poll while scanning; calls onChange(status) on each change and once when it
// stops. Returns a function that stops the polling.
export function watchScan(onChange, everyMs = 700) {
    let last = '', stopped = false, timer = 0;
    const tick = async () => {
        if (stopped) return;
        const st = await scanStatus();
        const key = JSON.stringify(st);
        if (key !== last) { last = key; onChange(st); }
        if (st && st.scanning && !stopped) timer = setTimeout(tick, everyMs);
    };
    tick();
    return () => { stopped = true; clearTimeout(timer); };
}
