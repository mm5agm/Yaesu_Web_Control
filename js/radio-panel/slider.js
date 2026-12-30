// slider.js - the sliders of the Radio-S view: the radio panel with a slider
// for each of the small two-part knobs (Colin found the knobs awkward to turn,
// 2026-12-30).
//
// Take hold anywhere along one: the handle moves with the pointer and never
// jumps to where it was pressed, so a stray click changes nothing. The - and +
// keys, the mouse wheel and the arrow keys go one step.
//
// The radio reports each value back a moment after it is set. While a slider
// is held, and for SETTLE_MS after, those reports wait, so an older one can't
// pull the handle back from under the pointer.

export const SETTLE_MS = 700;
export const STOP_MS = 400;     // the rest a `stop` slider needs at its centre
const SNAP = 0.02, STOP_SNAP = 0.05;    // how near the centre, of the whole track, counts as on it

const clamp = (x, lo, hi) => Math.max(lo, Math.min(hi, x));

/** The next value one step from v, landing on a whole step as the knobs do. */
export function stepValue(v, n, step, lo, hi) {
    return clamp(Math.round((v + n * step) / step) * step, lo, hi);
}

/**
 * Where a drag takes a slider: from fraction f0 of the track, moved by df.
 * d.mid catches the handle as it passes, wider when d.stop is set.
 */
export function dragValue(d, f0, df) {
    const f = clamp(f0 + df, 0, 1), span = d.max - d.min;
    if (d.mid != null && Math.abs(f - (d.mid - d.min) / span) <= (d.stop ? STOP_SNAP : SNAP)) return d.mid;
    return clamp(Math.round((d.min + f * span) / d.step) * d.step, d.min, d.max);
}

/**
 * One slider. def: { label, title, min, max, step, fmt(value) }, and optionally
 *   mid     the centre value: marked, caught by a drag, and set by a double-click
 *   stop    the wheel and keys halt at mid until they rest (RF gain, then squelch)
 *   lo, hi  how far the steps may go, where that is further than the track
 * onChange(value) is called for each change made here. Returns { el, set }:
 * set(value, { max, label, title }) shows the radio's own; null is not known.
 */
export function panelSlider(def, onChange, now = () => Date.now()) {
    const d = { ...def };
    const h = (tag, cls, text) => {
        const e = document.createElement(tag);
        e.className = cls;
        if (text != null) e.textContent = text;
        return e;
    };
    const lo = () => d.lo ?? d.min, hi = () => d.hi ?? d.max;
    const el = h('div', 'rp-slider idle');
    const name = h('span', 'rp-sl-name'), val = h('span', 'rp-sl-val', '--');
    const head = h('div', 'rp-sl-head'), line = h('div', 'rp-sl-line'), track = h('div', 'rp-sl-track');
    const fill = h('div', 'rp-sl-fill'), cap = h('div', 'rp-sl-cap');
    head.append(name, val);
    track.append(h('div', 'rp-sl-groove'));
    if (d.mid != null) track.append(h('div', 'rp-sl-mid'));
    track.append(fill, cap);
    const less = h('button', 'rp-sl-step', '\u2212'), more = h('button', 'rp-sl-step', '+');
    less.type = more.type = 'button';
    // The slider itself takes the arrow keys, so Tab needn't stop on these.
    less.tabIndex = more.tabIndex = -1;
    line.append(less, track, more);
    el.append(head, line);
    track.tabIndex = 0;
    track.setAttribute('role', 'slider');

    let v = null, hold = null, busyUntil = 0, waiting, timer = 0, stepped = -Infinity;
    const frac = x => clamp((x - d.min) / (d.max - d.min), 0, 1);
    function names() {
        name.textContent = d.label;
        el.title = (d.title ?? d.label) + ' - drag, mouse wheel, or \u2212 and +' + (d.mid != null ? '. Double-click for the centre' : '');
        track.setAttribute('aria-label', d.label);
        less.setAttribute('aria-label', d.label + ' down');
        more.setAttribute('aria-label', d.label + ' up');
    }
    function draw() {
        const known = v != null;
        el.classList.toggle('idle', !known);
        const f = known ? frac(v) * 100 : 0, m = d.mid != null ? frac(d.mid) * 100 : 0;
        cap.style.left = f + '%';
        fill.style.left = Math.min(f, m) + '%';
        fill.style.width = (known ? Math.abs(f - m) : 0) + '%';
        const text = known ? d.fmt(v) : '--';
        val.textContent = text;
        track.setAttribute('aria-valuemin', lo());
        track.setAttribute('aria-valuemax', hi());
        track.setAttribute('aria-valuenow', known ? v : lo());
        track.setAttribute('aria-valuetext', known ? text : 'not known');
        track.setAttribute('aria-disabled', String(!known));
    }
    // The radio's latest report, once the slider has been left alone.
    function settle() {
        clearTimeout(timer);
        timer = setTimeout(() => {
            if (hold || now() < busyUntil) return settle();
            if (waiting !== undefined) { v = waiting; waiting = undefined; draw(); }
        }, SETTLE_MS + 20);
    }
    function change(to) {
        busyUntil = now() + SETTLE_MS;
        if (v == null || to === v) return;
        v = to;
        waiting = undefined;
        draw();
        onChange?.(v);
    }
    function stepBy(n) {
        if (v == null) return;
        if (d.stop) {
            const rested = now() - stepped >= STOP_MS;
            stepped = now();
            if (v === d.mid && !rested) return;
        }
        let to = stepValue(v, n, d.step, lo(), hi());
        if (d.stop && (v - d.mid) * (to - d.mid) < 0) to = d.mid;
        change(to);
    }
    less.addEventListener('click', () => stepBy(-1));
    more.addEventListener('click', () => stepBy(1));
    el.addEventListener('wheel', e => {
        if (!e.deltaY) return;
        e.preventDefault();
        stepBy(e.deltaY < 0 ? 1 : -1);
    }, { passive: false });
    track.addEventListener('pointerdown', e => {
        if (e.button || v == null) return;
        hold = { id: e.pointerId, x: e.clientX, f: frac(v) };
        track.setPointerCapture?.(e.pointerId);
        track.classList.add('held');
    });
    track.addEventListener('pointermove', e => {
        if (!hold || e.pointerId !== hold.id || e.clientX === hold.x && !hold.moved) return;
        hold.moved = true;
        change(dragValue(d, hold.f, (e.clientX - hold.x) / track.getBoundingClientRect().width));
    });
    const drop = e => {
        if (!hold || e.pointerId !== hold.id) return;
        hold = null;
        track.classList.remove('held');
        if (waiting !== undefined) settle();
    };
    track.addEventListener('pointerup', drop);
    track.addEventListener('pointercancel', drop);
    if (d.mid != null) track.addEventListener('dblclick', () => change(d.mid));
    track.addEventListener('keydown', e => {
        if (e.ctrlKey || e.metaKey || e.altKey) return;
        const n = { ArrowRight: 1, ArrowUp: 1, ArrowLeft: -1, ArrowDown: -1, PageUp: 10, PageDown: -10 }[e.key];
        if (!n) return;
        e.preventDefault();
        stepBy(n);
    });
    names();
    draw();
    return {
        el,
        set(x, extra) {
            if (extra) { Object.assign(d, extra); names(); }
            const known = x != null && Number.isFinite(Number(x)) ? Number(x) : null;
            if (hold || now() < busyUntil) {
                waiting = known === v ? undefined : known;
                if (waiting !== undefined) settle();
            } else v = known;
            draw();
        },
    };
}
