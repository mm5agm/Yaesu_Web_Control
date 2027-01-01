// controls-view.js - draws the Controls page: a big tuning dial to turn with a
// finger, and the few controls wanted beside it, for a phone or tablet. It
// holds no radio state: controls-page.js tells it what to show and is told what was
// pressed. It has no transmit control, by design: a phone lives in a pocket.

import { panelSlider } from '../radio-panel/slider.js';
import { angleAt, dialTurn } from './dial-turn.js';
import { CONTROLS_CSS } from './controls-style.js';

const SVG = 'http://www.w3.org/2000/svg';
const GRIPS = 60;

/** 14200000 -> '14.200.000'; not known yet -> dashes. */
export function dialText(hz) {
    if (!(hz > 0)) return '--.---.---';
    const t = String(Math.round(hz)).padStart(7, '0');
    return t.slice(0, -6) + '.' + t.slice(-6, -3) + '.' + t.slice(-3);
}

function h(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
}
function svg(tag, attrs, ...kids) {
    const e = document.createElementNS(SVG, tag);
    for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
    e.append(...kids);
    return e;
}
function button(cls, text, press, label) {
    const b = h('button', cls, text);
    b.type = 'button';
    if (label) b.setAttribute('aria-label', label);
    b.addEventListener('click', press);
    return b;
}
function gradient(id, from, to) {
    return svg('linearGradient', { id, x1: 0, y1: 0, x2: 0.7, y2: 1 },
        svg('stop', { 'stop-color': from }), svg('stop', { offset: 1, 'stop-color': to }));
}

/** A titled row of keys, one of them lit. Returns { el, light(id) }. */
function keyRow(title, items, across, press) {
    const el = h('section'), row = h('div', 'pk-row');
    row.style.setProperty('--n', across);
    row.setAttribute('role', 'group');
    row.setAttribute('aria-label', title);
    const keys = items.map(it => {
        const b = button('', it.label, () => press(it.id));
        b.dataset.id = it.id;
        b.setAttribute('aria-pressed', 'false');
        row.append(b);
        return b;
    });
    el.append(h('h2', '', title), row);
    return { el, light: id => keys.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.id === String(id)))) };
}

/**
 * @param {HTMLElement} root
 * @param {object} o
 * @param {string} o.title
 * @param {{A:string,B:string}} o.names      what each VFO is called
 * @param {boolean} o.canSelect             the radio can be told which VFO to use
 * @param {{id,label}[]} o.bands  o.modes  o.steps  o.speeds
 * @param {object[]} o.levels               panelSlider definitions, each with an id; toggle { id, label } puts an on/off key above it
 * @param {() => number} o.perTurn          notches in a full turn of the dial
 * @param {boolean} [o.listen]              show the Listen key (on.listen)
 * @param {object} o.on  { turn(notches), select(vfo), band(id), mode(id), step(id), speed(id), level(id, value), toggle(id), lock(), swap() }
 */
export function createControlsView(root, o) {
    const style = h('style', '', CONTROLS_CSS);
    const app = h('main', 'pk off');

    // ---- the top line
    const head = h('header', 'pk-head'), link = h('span', 'pk-link', 'Connecting'), tx = h('span', 'pk-tx', 'TX');
    link.setAttribute('role', 'status');
    tx.hidden = true;
    const gauges = h('a', '', 'Gauges');
    gauges.href = '/gauges';
    const listen = button('pk-listen', 'Listen', () => o.on.listen());
    listen.id = 'pkListen';
    listen.setAttribute('aria-pressed', 'false');
    listen.hidden = !o.listen;
    const quick = button('pk-quick', 'Quick settings');
    quick.id = 'quickSettingsBtn';
    quick.setAttribute('data-quick-settings', '');
    quick.setAttribute('aria-haspopup', 'dialog');
    quick.setAttribute('aria-expanded', 'false');
    head.append(h('h1', '', o.title), link, tx, listen, quick, gauges);
    if (document.fullscreenEnabled) {
        head.append(button('pk-full', 'Full screen', () => {
            (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen()).catch(() => { });
        }));
    }
    const note = h('p', 'pk-note');
    note.setAttribute('role', 'status');
    note.hidden = true;

    // ---- the two frequencies
    const vfos = h('div', 'pk-vfos'), box = {};
    for (const v of ['A', 'B']) {
        const el = button('pk-vfo', null, () => o.on.select(v)), mode = h('i'), hz = h('span', '', dialText(0));
        el.id = 'pkVfo' + v;
        el.disabled = !o.canSelect;
        el.append(h('b', '', o.names[v]), mode, hz);
        vfos.append(el);
        box[v] = { el, mode, hz };
    }

    // ---- the dial
    const grip = svg('g', {}, ...Array.from({ length: GRIPS }, (_, i) => svg('rect', {
        x: -2.4, y: -98, width: 4.8, height: 16, rx: 2, fill: '#6d767c', transform: `rotate(${i * 360 / GRIPS})`,
    })));
    const dip = svg('g', {}, svg('circle', { cy: -52, r: 21, fill: 'url(#pkDip)' }), svg('circle', { cy: -52, r: 4, fill: '#ff8a5c' }));
    const dial = svg('svg', {
        class: 'pk-dial', id: 'pkDial', viewBox: '-100 -100 200 200', role: 'slider', tabindex: 0,
        'aria-label': 'Tuning dial', 'aria-valuemin': o.minHz, 'aria-valuemax': o.maxHz, 'aria-valuenow': o.minHz, 'aria-valuetext': 'not known',
    }, svg('defs', {}, gradient('pkFace', '#5a6268', '#202427'), gradient('pkDip', '#14171a', '#50585e')),
        svg('circle', { r: 99, fill: '#0b0d0e' }), grip, svg('circle', { r: 85, fill: 'url(#pkFace)' }), svg('circle', { r: 66, fill: '#2b3034' }), dip);

    let locked = false, live = false, turned = 0, finger = null;
    const held = () => locked || !live;
    const track = dialTurn(o.perTurn);
    function rotate(deg) {
        turned = (turned + deg) % 360;
        grip.setAttribute('transform', `rotate(${turned})`);
        dip.setAttribute('transform', `rotate(${turned})`);
    }
    // The dial turns by itself for the keys and the wheel, so both ways of
    // tuning look the same.
    function nudge(n) {
        if (held()) return;
        rotate(n * 360 / o.perTurn());
        o.on.turn(n);
    }
    const angle = e => {
        const r = dial.getBoundingClientRect();
        return angleAt(e.clientX - r.left - r.width / 2, e.clientY - r.top - r.height / 2, r.width);
    };
    dial.addEventListener('pointerdown', e => {
        // One finger only: a second, or the heel of the hand, is ignored.
        if (finger !== null || e.button) return;
        finger = e.pointerId;
        dial.setPointerCapture?.(finger);
        track.start(angle(e));
    });
    dial.addEventListener('pointermove', e => {
        if (e.pointerId !== finger) return;
        if (held()) return track.start(angle(e));
        const { deg, notches } = track.move(angle(e));
        rotate(deg);
        if (notches) o.on.turn(notches);
    });
    const lift = e => { if (e.pointerId === finger) { finger = null; track.stop(); } };
    for (const type of ['pointerup', 'pointercancel', 'lostpointercapture']) dial.addEventListener(type, lift);
    dial.addEventListener('contextmenu', e => e.preventDefault());
    dial.addEventListener('wheel', e => {
        if (!e.deltaY) return;
        e.preventDefault();
        nudge(e.deltaY < 0 ? 1 : -1);
    }, { passive: false });
    dial.addEventListener('keydown', e => {
        if (e.ctrlKey || e.metaKey || e.altKey) return;
        const n = { ArrowUp: 1, ArrowRight: 1, ArrowDown: -1, ArrowLeft: -1, PageUp: 10, PageDown: -10 }[e.key];
        if (!n) return;
        e.preventDefault();
        nudge(n);
    });

    const keys = h('div', 'pk-row pk-nudge');
    const lock = button('pk-lock', 'Lock', () => o.on.lock());
    lock.id = 'pkLock';
    lock.setAttribute('aria-pressed', 'false');
    const down = button('', '\u2212', () => nudge(-1), 'Tune down one step'), up = button('', '+', () => nudge(1), 'Tune up one step');
    down.id = 'pkDown';
    up.id = 'pkUp';
    keys.append(down, lock, up);

    // ---- the rest
    const steps = keyRow('Tuning step', o.steps, 6, id => o.on.step(id));
    const bands = keyRow('Band', o.bands, 5, id => o.on.band(id));
    const modes = keyRow('Mode', o.modes, 4, id => o.on.mode(id));
    modes.el.setAttribute('data-mode-keys', '');
    const speeds = keyRow('Dial speed, in steps for each full turn', o.speeds, 3, id => o.on.speed(id));
    const levels = h('section');
    levels.hidden = !o.levels.length;
    let slider = {}, toggles = {};
    // Made afresh when the VFO changes, so a finger still on one, or a value
    // it was waiting for, can't carry over to the other receiver.
    function resetLevels() {
        slider = {};
        toggles = {};
        levels.replaceChildren(h('h2', '', 'Levels'));
        for (const def of o.levels) {
            if (def.toggle) {
                const { id, label } = def.toggle, b = button('pk-toggle', label, () => o.on.toggle(id));
                b.dataset.id = id;
                b.setAttribute('aria-pressed', 'false');
                toggles[id] = b;
                levels.append(b);
            }
            const s = panelSlider(def, x => o.on.level(def.id, x));
            s.el.dataset.id = def.id;
            slider[def.id] = s;
            levels.append(s.el);
        }
    }
    resetLevels();
    const side = h('div', 'pk-side'), tune = h('div', 'pk-tune');
    side.append(levels, bands.el, modes.el, speeds.el, button('pk-swap', 'Move the dial to the other side', () => o.on.swap()));
    tune.append(dial, keys, steps.el);
    app.append(head, note, vfos, side, tune);
    root.replaceChildren(style, app);

    return {
        root: app,
        setLink(text, ok) {
            live = ok;
            if (link.textContent !== text) link.textContent = text;
            link.classList.toggle('bad', !ok);
            app.classList.toggle('off', !ok);
            dial.setAttribute('aria-disabled', String(held()));
        },
        setTx(on) { tx.hidden = !on; },
        /** 'off', 'starting' or 'on' */
        setListen(state) {
            listen.textContent = { off: 'Listen', starting: 'Starting', on: 'Listening' }[state];
            listen.setAttribute('aria-pressed', String(state === 'on'));
        },
        setNote(text) { note.textContent = text ?? ''; note.hidden = !text; },
        setFrequency(v, hz) { box[v].hz.textContent = dialText(hz); },
        /** What the dial itself says to a screen reader: the selected VFO's frequency. */
        setDial(v, hz) {
            dial.setAttribute('aria-valuenow', hz > 0 ? hz : o.minHz);
            dial.setAttribute('aria-valuetext', hz > 0 ? `${dialText(hz)} MHz, ${o.names[v]}` : 'not known');
        },
        setMode(v, label) { box[v].mode.textContent = label; },
        setSelected(v) { for (const x of ['A', 'B']) box[x].el.setAttribute('aria-pressed', String(x === v)); },
        lightBand: bands.light, lightMode: modes.light, lightStep: steps.light, lightSpeed: speeds.light,
        setLocked(on) {
            locked = on;
            lock.textContent = on ? 'Locked' : 'Lock';
            lock.setAttribute('aria-pressed', String(on));
            app.classList.toggle('locked', on);
            dial.setAttribute('aria-disabled', String(held()));
        },
        setLeft(on) { app.classList.toggle('left', on); },
        setLevel(id, value, extra) { slider[id]?.set(value, extra); },
        setToggle(id, on) { toggles[id]?.setAttribute('aria-pressed', String(on === true)); },
        resetLevels,
    };
}
