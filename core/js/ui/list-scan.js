// Radio Web Control – list scan, shared by YWC and IWC.
// The app scans its own memory list (MemoryListScanner on the server): it
// tunes to each memory, listens, and stops on the first one where the
// S-meter reaches the operator's level. Used by the Memory Panel toolbar and
// the radio panel's Memories window. Talks only to /api/memory/scan.
// Where the app says so (radio-support canRadioScan, YWC on models with a
// menu table) the same choice also offers the radio's own memory scan.

const LEVEL_KEY = 'rwc.listScan.level';
const SOURCE_KEY = 'rwc.listScan.source';
const RADIO = 'radio';
let _canRadio = false;

export const SCAN_TITLE = 'Scan the memories. "Stop at" scans this list and stops on the first memory with a signal at that level or more; "Radio\'s own scan" starts the radio\'s memory scan (on Yaesu, YWC turns menu MIC SCAN on for it and back afterwards). It only receives.';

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

export function radioChosen() {
    return _canRadio && localStorage.getItem(SOURCE_KEY) === RADIO;
}

// Fill a scan choice <select>: the stop levels, plus the radio's own scan
// where the app offers it. Safe to call again when radio-support answers.
export function fillChoices(sel, canRadio) {
    _canRadio = !!canRadio;
    sel.length = 0;
    for (const l of LEVELS) sel.add(new Option('Stop at ' + l.text, String(l.v)));
    if (_canRadio) sel.add(new Option("Radio's own scan", RADIO));
    sel.value = radioChosen() ? RADIO : String(getLevel());
    sel.title = 'Stop level for the list scan, or the radio\'s own scan';
    if (!sel.dataset.scanWired) {
        sel.dataset.scanWired = '1';
        sel.addEventListener('change', () => {
            if (sel.value === RADIO) localStorage.setItem(SOURCE_KEY, RADIO);
            else { localStorage.setItem(SOURCE_KEY, 'list'); setLevel(sel.value); }
        });
    }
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
    if (radioChosen()) return post({ action: 'start', source: RADIO });
    return post({ action: 'start', source: 'list', thresholdRaw: rawForLevel(getLevel()) });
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
    if (st.scanning) return `Scanning… ${where}`;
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
