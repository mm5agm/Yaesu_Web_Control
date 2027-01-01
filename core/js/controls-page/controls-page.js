// controls-page.js - the Controls page: a phone or tablet on the home network used as a
// tuning dial and a few levels for the radio. Shared by Yaesu Web Control and
// Icom Web Control; each app's controls-*.js says what its radio has.
//
// What is on screen is what the radio last said, except for a moment after the
// operator changes something. If the radio didn't take a change, the page goes
// back to the radio's own value. Nothing here can key the transmitter, and the
// Listen key only brings the radio's sound here: it never uses a microphone.

import { dialStepper } from '../radio-panel/dial-stepper.js';
import { announceInto, createRadioAnnouncer, liveRegion } from '../ui/sr-announce.js';
import { foldedSend } from './folded-send.js';
import { createControlsView } from './controls-view.js';
import { soundKey } from './sound-key.js';

const STEPS = [[1, '1 Hz'], [10, '10 Hz'], [100, '100 Hz'], [500, '500 Hz'], [1000, '1 kHz'], [5000, '5 kHz']];
const SPEEDS = [[30, '30 slow'], [60, '60'], [120, '120 fast']];
const KEEP = 'rwc.controls';
const NOTE_MS = 5000;
const RETRY_MS = 3000;

const items = list => list.map(([id, label]) => ({ id, label }));
const on = v => v === true || v === 'true' || v === 1;
const num = v => { const n = Number(v); return Number.isFinite(n) ? n : 0; };
const percent = max => v => Math.round(v / max * 100) + '%';

function loadChoices() {
    const mine = { step: 10, speed: 60, left: false };
    try {
        const kept = JSON.parse(localStorage.getItem(KEEP)) ?? {};
        if (STEPS.some(([s]) => s === kept.step)) mine.step = kept.step;
        if (SPEEDS.some(([s]) => s === kept.speed)) mine.speed = kept.speed;
        mine.left = kept.left === true;
    } catch { /* storage is off: start from the usual choices */ }
    return mine;
}

/**
 * @param {HTMLElement} root
 * @param {object} cfg
 * @param {object} cfg.conn          an unstarted /radioHub connection
 * @param {string} cfg.title
 * @param {{A:string,B:string}} cfg.names
 * @param {boolean} cfg.canSelect
 * @param {number} cfg.minHz  cfg.maxHz
 * @param {{id,label}[]} cfg.bands   id as the band endpoint takes it
 * @param {{id,label}[]} cfg.modes   id as the hub reports it
 * @param {(id:string) => object} cfg.modeBody    what the mode endpoint takes
 * @param {boolean} cfg.hasLevels
 * @param {boolean} cfg.oneSetOfLevels   volume, squelch and RF gain serve both VFOs, reported as A
 * @param {{maxFrames,prefillFrames}} [cfg.jitter]   Remote Audio's starting buffer, where the app has its own
 * @param {number} cfg.squelchMax
 * @param {{label,levelLabel,min,max,step,fmt}} cfg.nr   noise reduction: what the radio calls it, and its level's range
 * @param {(mode:string) => {value,label}[]|null} cfg.widths     narrowest first; null where the mode has none
 * @param {(list, value) => number} cfg.widthIndex               where the reported width is in it, -1 if not
 * @param {(rx:string, value) => {url, body}} cfg.widthWrite
 */
export function startControls(root, cfg) {
    const mine = loadChoices();
    const keep = () => { try { localStorage.setItem(KEEP, JSON.stringify(mine)); } catch { /* storage is off */ } };
    const pair = x => ({ A: x, B: x });
    const r = { sel: 'A', freq: pair(0), mode: pair(''), band: pair(''), af: pair(null), rf: pair(null), sql: pair(null), nr: pair(null), nrLevel: pair(null), width: pair(null) };
    const shown = pair(0);        // the frequency on screen, ahead of r.freq while the dial turns
    let hubUp = false, radioUp = false, locked = false, emptyChannel = false, said = '', saidTimer = 0, soundProblem = '';

    const view = createControlsView(root, {
        title: cfg.title, names: cfg.names, canSelect: cfg.canSelect, minHz: cfg.minHz, maxHz: cfg.maxHz,
        bands: cfg.bands, modes: cfg.modes, steps: items(STEPS), speeds: items(SPEEDS),
        perTurn: () => mine.speed,
        listen: true,
        levels: !cfg.hasLevels ? [] : [
            { id: 'af', label: 'Volume', min: 0, max: 255, step: 5, fmt: percent(255) },
            { id: 'sql', label: 'Squelch', min: 0, max: cfg.squelchMax, step: cfg.squelchMax > 100 ? 5 : 1, fmt: percent(cfg.squelchMax), title: 'Squelch: 0 is open' },
            { id: 'rf', label: 'RF gain', min: 0, max: 255, step: 5, fmt: percent(255) },
            { id: 'width', label: 'Width', min: 0, max: 1, step: 1, fmt: i => cfg.widths(r.mode[r.sel])?.[i]?.label ?? '--' },
            { id: 'nrLevel', label: cfg.nr.levelLabel, min: cfg.nr.min, max: cfg.nr.max, step: cfg.nr.step, fmt: cfg.nr.fmt, toggle: { id: 'nr', label: cfg.nr.label } },
        ],
        on: {
            turn: n => { for (let i = Math.abs(n); i > 0; i--) stepper.turn(r.sel, Math.sign(n)); },
            select: selectVfo,
            band: id => send(`/api/cat/band/${rx()}`, { band: id }),
            mode: id => send(`/api/cat/mode/${rx()}`, cfg.modeBody(id)),
            step: id => { mine.step = id; keep(); view.lightStep(id); },
            speed: id => { mine.speed = id; keep(); view.lightSpeed(id); },
            level: setLevel,
            toggle: () => send(`/api/cat/nr/${rx()}`, { code: levelOf('nr') ? '0' : '1' }),
            lock: () => { locked = !locked; view.setLocked(locked); },
            listen: () => sound.press(),
            swap: () => { mine.left = !mine.left; keep(); view.setLeft(mine.left); },
        },
    });
    const live = liveRegion(view.root);
    const sr = createRadioAnnouncer({ say: t => announceInto(live, t), names: cfg.names });
    const rx = () => r.sel.toLowerCase();

    // ---- to the radio
    function tell(text) {
        clearTimeout(saidTimer);
        said = text;
        if (text) saidTimer = setTimeout(() => tell(''), NOTE_MS);
        showNote();
    }
    function showNote() {
        view.setNote(said || soundProblem || (emptyChannel ? 'The radio is on an empty memory channel. Choose another channel, or put the radio in VFO mode.' : ''));
    }
    /** POST, and say so if the radio didn't take it. Returns { ok, answer }. */
    async function send(url, body) {
        if (!hubUp || !radioUp) return { ok: false, answer: null };
        const init = { method: 'POST' };
        if (body !== undefined) { init.headers = { 'Content-Type': 'application/json' }; init.body = JSON.stringify(body); }
        try {
            const res = await fetch(url, init);
            if (res.ok) return { ok: true, answer: null };
            const answer = await res.json().catch(() => null);
            tell(typeof answer?.error === 'string' ? answer.error : 'The radio did not take that. Try again.');
            return { ok: false, answer };
        } catch {
            tell('That did not reach the computer. Check the Wi-Fi.');
            return { ok: false, answer: null };
        }
    }

    // ---- the radio's sound, on this device
    const sound = soundKey({
        jitter: cfg.jitter,
        show: (state, problem) => { view.setListen(state); soundProblem = problem; showNote(); },
    });
    window.addEventListener('pagehide', () => sound.stop());
    document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') sound.wake(); });

    const stepper = dialStepper({
        minHz: cfg.minHz, maxHz: cfg.maxHz,
        stepHz: () => mine.step,
        freq: vfo => r.freq[vfo],
        show: (vfo, hz) => { showFrequency(vfo, hz); catchUp(vfo); },
        write: async (vfo, hz) => {
            const { ok, answer } = await send(`/api/cat/frequency/${vfo.toLowerCase()}`, { frequencyHz: hz });
            // Icom answers a refusal with the frequency the radio is still on.
            if (!ok && answer?.frequencyHz > 0) r.freq[vfo] = num(answer.frequencyHz);
        },
    });
    // Once the dial is left alone, show the radio's own frequency again.
    const waiting = pair(0);
    function catchUp(vfo) {
        clearTimeout(waiting[vfo]);
        waiting[vfo] = setTimeout(() => stepper.holds(vfo) ? catchUp(vfo) : showFrequency(vfo, r.freq[vfo]), 150);
    }

    let choosing = false;
    async function selectVfo(vfo) {
        if (choosing || vfo === r.sel) return;
        choosing = true;
        try {
            if ((await send(`/api/cat/active-vfo/${vfo}`)).ok) showSelected(vfo);
        } finally { choosing = false; }
    }

    const fold = foldedSend();
    function setLevel(id, value) {
        const vfo = r.sel, to = vfo.toLowerCase();
        if (id === 'width') {
            const w = cfg.widths(r.mode[vfo])?.[value];
            if (!w) return;
            const { url, body } = cfg.widthWrite(to, w.value);
            return fold('width' + vfo, null, () => send(url, body));
        }
        const path = { af: 'afgain', rf: 'rfgain', sql: 'squelch', nrLevel: 'nrlevel' }[id];
        const body = { af: x => x, nrLevel: x => ({ level: x }) }[id] ?? (x => ({ value: x }));
        return fold(id + vfo, value, x => send(`/api/cat/${path}/${to}`, body(x)));
    }

    // ---- from the radio
    function showFrequency(vfo, hz) {
        shown[vfo] = hz;
        view.setFrequency(vfo, hz);
        if (vfo === r.sel) view.setDial(vfo, hz);
        sr.frequency(vfo, hz);
    }
    const levelOf = id => r[id][cfg.oneSetOfLevels ? 'A' : r.sel];
    function showLevels() {
        for (const id of ['af', 'sql', 'rf', 'nrLevel']) view.setLevel(id, levelOf(id));
        view.setToggle('nr', levelOf('nr'));
        showWidth();
    }
    function showWidth() {
        const list = cfg.widths(r.mode[r.sel]), at = list?.length > 1 && r.width[r.sel] != null ? cfg.widthIndex(list, r.width[r.sel]) : -1;
        view.setLevel('width', at < 0 ? null : at, { max: Math.max(1, (list?.length ?? 0) - 1) });
    }
    function showSelected(vfo) {
        const moved = vfo !== r.sel;
        r.sel = vfo;
        view.setSelected(vfo);
        view.setDial(vfo, shown[vfo]);
        view.lightBand(r.band[vfo]);
        view.lightMode(r.mode[vfo]);
        if (moved) view.resetLevels();
        showLevels();
        sr.selected(vfo);
    }
    function showLink() {
        view.setLink(!hubUp ? 'Reconnecting to the computer' : !radioUp ? 'Radio not connected' : 'Connected', hubUp && radioUp);
    }

    const modeLabel = id => cfg.modes.find(m => m.id === id)?.label ?? id;
    const perVfo = {
        Frequency: (vfo, v) => { r.freq[vfo] = num(v); if (!stepper.holds(vfo)) showFrequency(vfo, r.freq[vfo]); },
        Band: (vfo, v) => { r.band[vfo] = String(v ?? ''); if (vfo === r.sel) view.lightBand(r.band[vfo]); },
        Mode: (vfo, v) => {
            r.mode[vfo] = String(v ?? '');
            view.setMode(vfo, modeLabel(r.mode[vfo]));
            sr.mode(vfo, r.mode[vfo]);
            if (vfo === r.sel) { view.lightMode(r.mode[vfo]); showWidth(); }
        },
        AfGain: (vfo, v) => { r.af[vfo] = num(v); view.setLevel('af', levelOf('af')); },
        RfGain: (vfo, v) => { r.rf[vfo] = num(v); view.setLevel('rf', levelOf('rf')); },
        Squelch: (vfo, v) => { r.sql[vfo] = num(v); view.setLevel('sql', levelOf('sql')); },
        Nr: (vfo, v) => { r.nr[vfo] = num(v) > 0; view.setToggle('nr', levelOf('nr')); },
        NrLevel: (vfo, v) => { r.nrLevel[vfo] = num(v); view.setLevel('nrLevel', levelOf('nrLevel')); },
        IfWidth: (vfo, v) => { r.width[vfo] = v; if (vfo === r.sel) showWidth(); },
    };
    const hears = {
        IsConnected: v => { radioUp = on(v); showLink(); },
        ActiveVfo: v => showSelected(num(v) === 1 ? 'B' : 'A'),
        IsTransmitting: v => { view.setTx(on(v)); sr.tx(on(v), r.mode[r.sel]); },
        EmptyMemoryChannel: v => { emptyChannel = on(v); showNote(); },
    };
    for (const [name, fn] of Object.entries(perVfo)) for (const vfo of ['A', 'B']) hears[name + vfo] = v => fn(vfo, v);

    const { conn } = cfg;
    conn.on('RadioStateUpdate', msg => hears[msg?.property]?.(msg.value));
    conn.onreconnecting(() => { hubUp = false; showLink(); });
    conn.onreconnected(() => { hubUp = true; showLink(); });
    conn.onclose(() => { hubUp = false; showLink(); });
    // hub-connection.js reconnects for ever once connected; this is the first time.
    const start = () => conn.start().then(() => { hubUp = true; showLink(); }, () => setTimeout(start, RETRY_MS));

    view.lightStep(mine.step);
    view.lightSpeed(mine.speed);
    view.setLeft(mine.left);
    view.setSelected(r.sel);
    showLink();
    start();
    stayAwake();
}

// Browsers only allow this on an https page (or this PC's own); elsewhere the
// device's own screen timeout applies.
function stayAwake() {
    const ask = () => { if (document.visibilityState === 'visible') navigator.wakeLock?.request('screen').catch(() => { }); };
    document.addEventListener('visibilitychange', ask);
    ask();
}
