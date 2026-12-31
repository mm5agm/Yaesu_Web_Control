// gauges-page.js - the Gauges page: a tablet or a second monitor as the radio's meters.
// Shared by Yaesu Web Control and Icom Web Control; each app's gauges-*.js says
// which gauges its radio has and how they read.
//
// It only listens. It sends nothing to the radio, so nothing here can key it.

import { announceInto, createRadioAnnouncer, liveRegion } from '../ui/sr-announce.js';
import { dialText } from '../controls-page/controls-view.js';
import { MOST, OPTIONS, SCREENS, choicesFrom, putGauge, screenIn } from './gauge-choices.js';
import { columnsFor, gaugeSvg, needleAt, peakAt } from './gauge-draw.js';
import { NO_READING, createReadings } from './gauge-readings.js';
import { GAUGES_CSS } from './gauges-style.js';

const EASE_MS = { quick: 35, smooth: 90, slow: 240 };
const TICK_MS = 100;
const RETRY_MS = 3000;
const AWAY_MS = 3000;

const on = v => v === true || v === 'true' || v === 1;
const num = v => { const n = Number(v); return Number.isFinite(n) ? n : 0; };

function h(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
}
function button(id, text, press) {
    const b = h('button', '', text);
    b.type = 'button';
    if (id) b.id = id;
    b.addEventListener('click', press);
    return b;
}
function dialog(id, title, ...parts) {
    const d = h('dialog'), t = h('h2', '', title);
    d.id = id;
    t.id = id + 'Title';
    d.setAttribute('aria-labelledby', t.id);
    d.append(t, ...parts);
    return d;
}
/** A row of keys, one of them lit. items: [value, words]. */
function keyRow(title, items, press) {
    const row = h('div', 'gp-row');
    row.setAttribute('role', 'group');
    row.setAttribute('aria-label', title);
    const keys = items.map(([value, words]) => {
        const b = button('', words, () => press(value));
        b.dataset.v = value;
        row.append(b);
        return b;
    });
    return { row, light: v => keys.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.v === String(v)))) };
}

/**
 * @param {HTMLElement} root
 * @param {object} cfg
 * @param {object} cfg.conn      an unstarted /radioHub connection
 * @param {string} cfg.keep      where this app keeps its choices in localStorage
 * @param {string} cfg.title
 * @param {{A:string,B:string}} cfg.names
 * @param {(mode:string) => string} cfg.modeLabel
 * @param {object[]} cfg.gauges  the radio's gauges, the usual ones first: gauge-readings.js's
 *                               fields, plus name, zones, peak and labels (a list, or a
 *                               function of { hz } for a scale that depends on the band) and,
 *                               if the operator has a control for it, note: ({ set, mode }) =>
 *                               that control's setting ('MIC 50'), or '' where it does nothing
 * @param {string[]} [cfg.settings]  the hub properties the notes read, as set.<property>
 */
export function startGauges(root, cfg) {
    const byId = Object.fromEntries(cfg.gauges.map(g => [g.id, g]));
    const ids = cfg.gauges.map(g => g.id);
    const readings = createReadings(cfg.gauges);
    const place = { hz: 0, mode: '', set: {} };
    const r = { sel: 'A', freq: { A: 0, B: 0 }, mode: { A: '', B: '' } };
    let hubUp = false, radioUp = false, powerOn = true;

    // ---- choices, kept for each screen
    let screen = screenIn(location.hash), mine;
    const key = () => cfg.keep + (screen === 1 ? '' : '-' + screen);
    function load() {
        let kept = null;
        try { kept = localStorage.getItem(key()); } catch { /* storage is off */ }
        mine = choicesFrom(kept, ids);
    }
    function choose(change) {
        Object.assign(mine, change);
        try { localStorage.setItem(key(), JSON.stringify(mine)); } catch { /* storage is off */ }
        build();
    }

    // ---- the page
    const app = h('main', 'gp down');
    const head = h('header'), freq = h('span', 'gp-freq', dialText(0)), mode = h('span', 'gp-mode'), tx = h('span', 'gp-tx', 'TX');
    const link = h('span', 'gp-link', 'Connecting'), utc = h('span', 'gp-utc'), time = h('span'), set = h('div', 'gp-set');
    link.setAttribute('role', 'status');
    utc.append(time, ' ', h('small', '', 'UTC'));
    head.append(h('h1', '', cfg.title), freq, mode, tx, link, utc);
    const foot = h('footer'), own = h('a', '', 'Open in its own window'), controls = h('a', '', 'Controls');
    controls.href = '/controls';
    own.id = 'gpOwn';
    own.target = '_blank';
    own.addEventListener('click', e => {
        // A window rather than a tab, so it can go on another monitor.
        const w = window.open(own.href, own.dataset.name, 'popup,width=1000,height=640');
        if (w) { e.preventDefault(); w.focus(); }
    });
    const full = button('gpFull', 'Full screen', () => goFull(!only));
    foot.append(h('p', '', 'Tap a gauge to change it.'), controls, button('gpSetup', 'Set up', () => opts.showModal()), own, full);

    let which = 0;
    const kinds = keyRow('Gauge', cfg.gauges.map(g => [g.id, g.name]), id => { pick.close(); choose({ show: putGauge(mine.show, which, id) }); });
    const pick = dialog('gpPick', 'What should this gauge show?', kinds.row, button('gpPickClose', 'Close', () => pick.close()));
    const screens = keyRow('Settings for', Array.from({ length: SCREENS }, (_, i) => [i + 1, 'Screen ' + (i + 1)]), n => goScreen(n));
    const rows = {
        n: keyRow('How many', Array.from({ length: Math.min(MOST, ids.length) }, (_, i) => [i + 1, String(i + 1)]), n => choose({ n })),
        style: keyRow('Style', OPTIONS.style, style => choose({ style })),
        face: keyRow('Face', OPTIONS.face, face => choose({ face })),
        needle: keyRow('Movement', OPTIONS.needle, needle => choose({ needle })),
    };
    const opts = dialog('gpOpts', 'Set up the gauges',
        h('h3', '', 'Settings for'), screens.row, h('h3', '', 'How many'), rows.n.row, h('h3', '', 'Style'), rows.style.row,
        h('h3', '', 'Face'), rows.face.row, h('h3', '', 'Movement'), rows.needle.row, button('gpOptsDone', 'Done', () => opts.close()));
    for (const d of [pick, opts]) d.lastElementChild.className = 'gp-done';
    app.append(head, set, foot, pick, opts);
    root.append(h('style', '', GAUGES_CSS), app);
    const live = liveRegion(app);
    const sr = createRadioAnnouncer({ say: t => announceInto(live, t), names: cfg.names });

    function goScreen(n) {
        screen = n;
        history.replaceState(null, '', n === 1 ? location.pathname + location.search : '#screen-' + n);
        load();
        build();
    }
    window.addEventListener('hashchange', () => { screen = screenIn(location.hash); load(); build(); });

    // ---- drawing
    let parts = [], scales = '';
    const labelsOf = g => (typeof g.labels === 'function' ? g.labels(place) : g.labels).map(String);
    const scalesNow = () => mine.show.slice(0, mine.n).map(id => labelsOf(byId[id]).join()).join('|');
    function build() {
        app.classList.toggle('lit', mine.face === 'lit');
        const was = parts.indexOf(parts.find(p => p.el === document.activeElement));
        parts = mine.show.slice(0, mine.n).map((id, i) => {
            const el = button('', null, () => { which = i; kinds.light(id); pick.showModal(); }), g = byId[id];
            el.dataset.gauge = id;
            el.innerHTML = gaugeSvg(mine.style, g, labelsOf(g));
            return { id, g, el, needle: el.querySelector('.gp-needle'), peak: el.querySelector('.gp-peak'), value: el.querySelector('.gp-value'), note: el.querySelector('.gp-note'), f: 0, to: 0, drawn: null, said: -Infinity };
        });
        set.replaceChildren(...parts.map(p => p.el));
        parts[was]?.el.focus();
        scales = scalesNow();
        for (const [name, row] of Object.entries(rows)) row.light(mine[name]);
        screens.light(screen);
        const next = screen % SCREENS + 1;
        own.href = location.pathname + '#screen-' + next;
        own.dataset.name = cfg.keep.replace(/\W/g, '-') + '-' + next;
        layout();
        words();
        for (const p of parts) p.f = p.to;
    }
    function layout() {
        const b = set.getBoundingClientRect(), n = mine.n, c = columnsFor(b.width, b.height, n, mine.style);
        set.style.setProperty('--c', c);
        // One place left over: the first gauge takes it.
        if (parts[0]) parts[0].el.style.gridColumn = c > 1 && c * Math.ceil(n / c) - n === 1 ? 'span 2' : '';
    }
    const working = () => hubUp && radioUp && powerOn;
    function words() {
        const now = performance.now();
        for (const p of parts) {
            const got = working() ? readings.get(p.id) : { f: 0, text: NO_READING, peak: 0 };
            p.to = got.f;
            if (p.value.textContent !== got.text) p.value.textContent = got.text;
            const note = (working() && p.g.note?.(place)) || '';
            if (p.note.textContent !== note) p.note.textContent = note;
            if (p.g.peak) p.peak.setAttribute('transform', peakAt(mine.style, got.peak));
            // The words a screen reader finds on the gauge, not changing under it.
            if (now - p.said > 1000) {
                p.said = now;
                const label = `${p.g.name}: ${got.text === NO_READING ? 'no reading' : got.text}${note && ', ' + note}. Change this gauge`;
                if (p.el.getAttribute('aria-label') !== label) p.el.setAttribute('aria-label', label);
            }
        }
    }
    const still = matchMedia('(prefers-reduced-motion:reduce)');
    let last = performance.now();
    function frame(t) {
        const dt = Math.min(100, Math.max(0, t - last)), ease = still.matches ? 1 : 1 - Math.exp(-dt / EASE_MS[mine.needle]);
        last = t;
        for (const p of parts) {
            p.f += (p.to - p.f) * ease;
            const to = needleAt(mine.style, p.f);
            if (to !== p.drawn) p.needle.setAttribute('transform', p.drawn = to);
        }
        requestAnimationFrame(frame);
    }
    let beat = 0;
    function tick() {
        readings.tick(place, performance.now());
        if (beat++ % 2) return;     // the figures five times a second: faster can't be read
        words();
        const t = new Date().toISOString().slice(11, 19);
        if (time.textContent !== t) time.textContent = t;
    }

    // ---- full screen: the gauges alone. The buttons go after a few seconds, and
    // the first tap only brings them back.
    let only = false, timer = 0, swallow = false;
    const away = () => app.classList.contains('away');
    function wake() {
        app.classList.remove('away');
        clearTimeout(timer);
        if (only) timer = setTimeout(() => { if (pick.open || opts.open) wake(); else app.classList.add('away'); }, AWAY_MS);
    }
    function setOnly(v) { only = v; full.textContent = v ? 'Leave full screen' : 'Full screen'; wake(); }
    async function goFull(v) {
        setOnly(v);
        // An iPhone has no full screen; hiding the buttons still works there.
        try { if (v) await document.documentElement.requestFullscreen(); else if (document.fullscreenElement) await document.exitFullscreen(); } catch { /* not offered */ }
    }
    document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement && only) setOnly(false); });
    window.addEventListener('pointerdown', () => { swallow = away(); if (only) wake(); }, true);
    window.addEventListener('click', e => { if (swallow) { swallow = false; e.stopPropagation(); e.preventDefault(); } }, true);
    window.addEventListener('pointermove', e => { if (only && (e.movementX || e.movementY)) wake(); });
    window.addEventListener('keydown', () => { swallow = false; if (only) wake(); }, true);

    // ---- from the radio
    function showTuning() {
        place.hz = r.freq[r.sel];
        freq.textContent = dialText(place.hz);
        place.mode = r.mode[r.sel];
        mode.textContent = cfg.modeLabel(place.mode);
        if (scalesNow() !== scales) build();
    }
    function showLink() {
        const text = !hubUp ? 'Reconnecting to the computer' : !radioUp ? 'Radio not connected' : !powerOn ? 'Radio is off' : '';
        if (link.textContent !== text) link.textContent = text;
        app.classList.toggle('down', !working());
        app.classList.toggle('tx', working() && transmitting);
        words();
    }
    let transmitting = false;
    const hears = {
        IsConnected: v => { radioUp = on(v); showLink(); },
        RadioPowerOn: v => { powerOn = on(v); showLink(); },
        ActiveVfo: v => { r.sel = num(v) === 1 ? 'B' : 'A'; showTuning(); sr.selected(r.sel); },
        IsTransmitting: v => { transmitting = on(v); readings.transmitting(transmitting); showLink(); sr.tx(transmitting, r.mode[r.sel]); },
    };
    for (const vfo of ['A', 'B']) {
        hears['Frequency' + vfo] = v => { r.freq[vfo] = num(v); if (vfo === r.sel) showTuning(); sr.frequency(vfo, r.freq[vfo]); };
        hears['Mode' + vfo] = v => { r.mode[vfo] = String(v ?? ''); if (vfo === r.sel) showTuning(); sr.mode(vfo, r.mode[vfo]); };
    }
    const { conn } = cfg;
    for (const name of cfg.settings ?? []) hears[name] = v => { place.set[name] = v; };
    conn.on('RadioStateUpdate', msg => { if (!readings.take(msg?.property, msg?.value)) hears[msg?.property]?.(msg.value); });
    conn.onreconnecting(() => { hubUp = false; showLink(); });
    conn.onreconnected(() => { hubUp = true; showLink(); });
    conn.onclose(() => { hubUp = false; showLink(); });
    // hub-connection.js reconnects for ever once connected; this is the first time.
    const start = () => conn.start().then(() => { hubUp = true; showLink(); }, () => setTimeout(start, RETRY_MS));

    load();
    build();
    new ResizeObserver(layout).observe(set);
    setInterval(tick, TICK_MS);
    tick();
    requestAnimationFrame(frame);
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
