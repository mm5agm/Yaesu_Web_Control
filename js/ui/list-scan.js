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

const LEVEL_KEY = 'rwc.listScan.level';
const SOURCE_KEY = 'rwc.listScan.source';
const KIND_KEY = 'rwc.listScan.radioKind';
const BANK_KEY = 'rwc.listScan.bank';
const RADIO = 'radio';
let _radioKinds = [];

export const SCAN_TITLE = 'Scan. "Stop at" scans this memory list and stops on the first memory with a signal at that level or more. The radio\'s own scans (memory, select memory, VFO, programmed, ΔF, PMS) are started on the radio itself; on Yaesu, YWC turns menu MIC SCAN on for them and back afterwards. It only receives.';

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

export function getLevel() {
    const v = Number(localStorage.getItem(LEVEL_KEY));
    return LEVELS.some(l => l.v === v) ? v : 5;
}

export function setLevel(v) {
    if (LEVELS.some(l => l.v === Number(v))) localStorage.setItem(LEVEL_KEY, String(v));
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

// Fill a scan choice <select>: the stop levels, plus the radio's own scans
// where the app offers them. support is radio-support's answer (or, from
// older callers, canRadioScan). Safe to call again when radio-support answers.
export function fillChoices(sel, support) {
    _radioKinds = radioKinds(support);
    sel.textContent = '';               // options and their groups
    const list = document.createElement('optgroup');
    list.label = 'Scan my list, stop at';
    for (const l of LEVELS) list.appendChild(new Option('Stop at ' + l.text, String(l.v)));
    sel.appendChild(list);
    if (_radioKinds.length) {
        const radio = document.createElement('optgroup');
        radio.label = "The radio's own scan";
        for (const k of _radioKinds) radio.appendChild(new Option("Radio: " + radioLabel(k), RADIO + ':' + k));
        sel.appendChild(radio);
    }
    const chosen = radioChosen();
    sel.value = chosen ? RADIO + ':' + chosen : String(getLevel());
    sel.title = 'Stop level for the list scan, or one of the radio\'s own scans';
    if (!sel.dataset.scanWired) {
        sel.dataset.scanWired = '1';
        sel.addEventListener('change', () => choose(sel.value));
    }
}

// Remember a choice: 'radio:<kind>' or a stop level.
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

async function post(body) {
    const r = await fetch('/api/memory/scan', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });
    const d = await r.json().catch(() => null);
    return { ok: r.ok, data: d, error: (!r.ok && d && d.error) ? d.error : null };
}

export function startScan() {
    const kind = radioChosen();
    if (kind) return post({ action: 'start', source: RADIO, kind });
    const bank = getBank();
    return post({ action: 'start', source: 'list', thresholdRaw: rawForLevel(getLevel()), ...(bank ? { bank } : {}) });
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
