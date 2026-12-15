// sr-announce.js - screen-reader announcements for the Radio panel and the
// RTTY Contest view, shared by YWC and IWC.
//
// Classic speaks through #vfoStatusAnnounce and window.voiceAnnounce; those
// stay where they are. This is the same idea for the views built on
// core/js/radio-panel and core/js/rtty-contest, which had none (Colin,
// 2026-11-22; Thomas OZ1JTE uses a screen reader).
//
// Two parts:
//  - liveRegion() and announceInto(): a visually hidden aria-live element,
//    written the way Classic's tested one is: empty it, fill it a moment
//    later (so the same words twice are still read), and empty it again a
//    few seconds later (so nobody meets stale words reading down the page).
//  - createRadioAnnouncer(): what to say when the radio changes. The first
//    value of each thing is only recorded, so opening the page says nothing.
//    A frequency is spoken once the dial has stopped (settleMs), not on every
//    step; a mode change that arrives while the dial is moving joins that
//    message. TX and RX are not spoken in CW, where break-in keys them with
//    every character (Rick W2JAZ, YWC #190), as on Classic.

const MODE_WORDS = {
    'LSB': 'lower sideband', 'USB': 'upper sideband',
    'LSB-D': 'lower sideband data', 'USB-D': 'upper sideband data',
    'CW-U': 'CW upper', 'CW-L': 'CW lower', 'CW-R': 'CW reverse',
    'AM': 'A M', 'AM-N': 'A M narrow', 'AM-D': 'A M data',
    'FM': 'F M', 'FM-N': 'F M narrow', 'FM-D': 'F M data',
    'RTTY-L': 'RTTY lower', 'RTTY-U': 'RTTY upper', 'RTTY-R': 'RTTY reverse',
    'DATA-L': 'data lower', 'DATA-U': 'data upper',
    'DATA-FM': 'data F M', 'DATA-FM-N': 'data F M narrow',
    'PSK': 'P S K', 'C4FM': 'C 4 F M', 'DV': 'D V',
};

/** A mode as words, as Classic says it: 'USB' -> 'upper sideband'. */
export function spokenMode(mode) {
    if (!mode) return '';
    return MODE_WORDS[String(mode).toUpperCase()] ?? String(mode);
}

/**
 * A frequency as words: 14074000 -> '14.074 megahertz', 7074500 ->
 * '7.0745 megahertz'. At least three decimals (kHz), more only when the
 * Hz are not round. 0 or less is ''.
 */
export function spokenFrequency(hz) {
    const n = Number(hz);
    if (!Number.isFinite(n) || n <= 0) return '';
    let s = (Math.round(n) / 1e6).toFixed(6).replace(/0+$/, '');
    const dot = s.indexOf('.');
    while (s.length - dot - 1 < 3) s += '0';
    return s + ' megahertz';
}

/** '20m' -> '20 metres'; 'Unknown' -> 'out of band', as on Classic. */
export function spokenBand(band) {
    if (!band) return '';
    if (String(band).toLowerCase() === 'unknown') return 'out of band';
    const m = String(band).match(/^(\d+(?:\.\d+)?)\s*(c?m)$/i);
    if (!m) return String(band);
    return m[1] + (m[2].toLowerCase() === 'cm' ? ' centimetres' : ' metres');
}

const HIDDEN_STYLE = 'position:absolute;width:1px;height:1px;margin:-1px;padding:0;'
    + 'overflow:hidden;clip:rect(0 0 0 0);clip-path:inset(50%);white-space:nowrap;border:0';

/**
 * A visually hidden live region appended to `host`. Polite unless
 * `assertive` (for warnings that must interrupt).
 */
export function liveRegion(host, { assertive = false, doc = host.ownerDocument ?? document } = {}) {
    const el = doc.createElement('div');
    el.className = 'sr-live';
    el.setAttribute('role', assertive ? 'alert' : 'status');
    el.setAttribute('aria-live', assertive ? 'assertive' : 'polite');
    el.setAttribute('aria-atomic', 'true');
    el.setAttribute('style', HIDDEN_STYLE);
    host.append(el);
    return el;
}

/**
 * Say `text` through live region `el`: empty it, fill it a moment later (a
 * screen reader only speaks a change), empty it again after clearMs. The
 * fill waits on a short timer, not an animation frame: frames stop in a
 * background tab or a minimised window, timers only slow down.
 */
export function announceInto(el, text, {
    clearMs = 4000,
    fillMs = 50,
    timers = globalThis,
    defer = fn => timers.setTimeout(fn, fillMs),
} = {}) {
    if (!el || !text) return;
    if (el._srClear) { timers.clearTimeout(el._srClear); el._srClear = null; }
    el.textContent = '';
    defer(() => {
        el.textContent = text;
        el._srClear = timers.setTimeout(() => { el._srClear = null; el.textContent = ''; }, clearMs);
    });
}

/**
 * What to say as a radio changes. `say(text)` is polite, `urgent(text)`
 * assertive (defaults to say). `names` labels each receiver ('A' | 'B' or
 * a contest receiver id); leave a name '' on a single-receiver radio and the
 * VFO is not named, as on Classic.
 */
export function createRadioAnnouncer({
    say, urgent = say, names = {}, settleMs = 700, timers = globalThis,
} = {}) {
    const seen = new Set();
    const last = {};               // key -> last value recorded
    const pending = {};            // vfo -> { timer, mode }
    const nameOf = vfo => names[vfo] ?? '';
    const join = (...parts) => parts.filter(Boolean).join(', ');

    // true the first time a key is met: record it, say nothing.
    function first(key, value) {
        const was = seen.has(key);
        seen.add(key);
        const changed = last[key] !== value;
        last[key] = value;
        return { quiet: !was, changed };
    }

    function settle(vfo) {
        const p = pending[vfo];
        if (!p) return;
        delete pending[vfo];
        const hz = last['f' + vfo];
        if (hz === p.spokenFrom && !p.mode) return;
        say(join(nameOf(vfo), spokenFrequency(hz), p.mode ? spokenMode(p.mode) : ''));
    }

    return {
        frequency(vfo, hz) {
            hz = Number(hz) || 0;
            const before = last['f' + vfo];
            const { quiet, changed } = first('f' + vfo, hz);
            if (quiet || !changed || hz <= 0) return;
            const p = pending[vfo] ??= { spokenFrom: before, mode: '' };
            if (p.timer) timers.clearTimeout(p.timer);
            p.timer = timers.setTimeout(() => settle(vfo), settleMs);
        },
        mode(vfo, mode) {
            mode = String(mode ?? '');
            const { quiet, changed } = first('m' + vfo, mode);
            if (quiet || !changed || !mode) return;
            if (pending[vfo]) { pending[vfo].mode = mode; return; }
            say(join(nameOf(vfo), spokenMode(mode)));
        },
        tx(on, mode) {
            const { quiet, changed } = first('tx', !!on);
            if (quiet || !changed) return;
            if (/^CW/i.test(String(mode ?? ''))) return;
            urgent(on ? 'Transmit' : 'Receive');
        },
        selected(vfo) {
            const { quiet, changed } = first('sel', vfo);
            if (quiet || !changed || !nameOf(vfo)) return;
            say(nameOf(vfo) + ' selected');
        },
        split(on) {
            const { quiet, changed } = first('split', !!on);
            if (quiet || !changed) return;
            say(on ? 'Split on' : 'Split off');
        },
        /** Out of band, or back in: text is the note, null when back in a band. */
        outOfBand(vfo, text) {
            const { quiet, changed } = first('oob' + vfo, !!text);
            if (quiet || !changed) return;
            say(join(nameOf(vfo), text ? 'out of band' : 'in band'));
        },
        /** A warning banner (TX timeout and the like): spoken at once, assertive. */
        warning(text) {
            const { changed } = first('warn', text ?? '');
            if (!changed || !text) return;
            urgent(String(text));
        },
        /** Say something now, e.g. after a key press the operator asked for. */
        now(text) { if (text) say(text); },
    };
}

/** A receiver's state in one line, for an aria-label: 'MAIN, 14.074 megahertz, upper sideband'. */
export function describeVfo({ name = '', hz = 0, mode = '', selected = false, tx = false } = {}) {
    return [name, spokenFrequency(hz) || 'no frequency yet', spokenMode(mode),
        selected ? 'selected' : '', tx ? 'transmitting' : ''].filter(Boolean).join(', ');
}
