// Radio Web Control - rotator page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Shows where the beam points and turns it, through the app's /api/rotator
// (a GS-232 controller on a COM port). The rotator moves only when a Turn
// button is pressed, and Stop stops it. Type a callsign to see its short and
// long path headings, worked out from the operator's grid as on the Callsign
// lookup page; it never turns by itself.
//
// Open it with ?call=G4ABC to show that station's headings straight away.

import { normaliseCall, whereIs } from '../callsign/callsign-data.js';
import { gridToLatLon } from '../spotmap/spot-data.js';
import { parseBearing, reciprocal, needleEnd, headingWords, statusWords } from './rotator-data.js';

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.rt { max-width: 720px; margin: 0 auto; padding: 16px; }
.rt h1 { font-size: 1.3rem; margin: 0 0 12px; }
.rt .top { display: flex; flex-wrap: wrap; gap: 8px 24px; align-items: center; }
.rt select { max-width: 100%; }
.rt svg.rose { width: 260px; height: 260px; flex: none; }
.rt .now { font-size: 3rem; font-weight: 700; letter-spacing: .03em; }
.rt .status { color: #ccc; min-height: 1.4em; margin: 6px 0; }
.rt .status.err { color: #ffcc33; }
.rt input, .rt select { background: #1d1d1d; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 10px; font: inherit; }
.rt button { background: #2a2a2a; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 14px; cursor: pointer; font: inherit; }
.rt button.primary { background: #1f4f8a; border-color: #2d6bb5; }
.rt button.stop { background: #8a1f1f; border-color: #c03030; font-size: 1.3rem; font-weight: 700; padding: 10px 28px; }
.rt .row { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin: 10px 0; }
.rt .row label { min-width: 110px; color: #ccc; }
.rt .points button { min-width: 3.2em; }
.rt .card { background: #1d1d1d; border: 1px solid #333; border-radius: 8px; padding: 12px 16px; margin: 14px 0; }
.rt details { background: #181818; border: 1px solid #333; border-radius: 8px; padding: 8px 12px; margin: 14px 0; }
.rt summary { cursor: pointer; color: #ccc; }
.rt .note { color: #aaa; font-size: .9rem; }
.rt .err { color: #ffcc33; }
.rt .ok { color: #4cd964; }
`;

function el(tag, attrs = {}, ...kids) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(attrs)) {
        if (v === undefined || v === null || v === false) continue;
        if (k === 'class') e.className = v;
        else if (k === 'text') e.textContent = v;
        else e.setAttribute(k, v === true ? '' : v);
    }
    e.append(...kids.filter(k => k !== null && k !== undefined));
    return e;
}

const SVG = 'http://www.w3.org/2000/svg';
function svg(tag, attrs = {}) {
    const e = document.createElementNS(SVG, tag);
    for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
    return e;
}

function drawRose() {
    const s = svg('svg', { class: 'rose', viewBox: '0 0 200 200', role: 'img', 'aria-label': 'Beam heading' });
    s.append(svg('circle', { cx: 100, cy: 100, r: 92, fill: '#181818', stroke: '#555', 'stroke-width': 2 }));
    for (let d = 0; d < 360; d += 30) {
        const a = needleEnd(d, 92, 100, 100), b = needleEnd(d, d % 90 === 0 ? 78 : 85, 100, 100);
        s.append(svg('line', { x1: a.x, y1: a.y, x2: b.x, y2: b.y, stroke: '#777', 'stroke-width': 2 }));
    }
    for (const [d, t] of [[0, 'N'], [90, 'E'], [180, 'S'], [270, 'W']]) {
        const p = needleEnd(d, 66, 100, 100);
        const txt = svg('text', { x: p.x, y: p.y + 6, fill: '#bbb', 'font-size': 18, 'text-anchor': 'middle', 'font-family': 'system-ui, sans-serif' });
        txt.textContent = t;
        s.append(txt);
    }
    const target = svg('line', { x1: 100, y1: 100, x2: 100, y2: 100, stroke: '#ff9f1a', 'stroke-width': 4, 'stroke-dasharray': '8 6', 'stroke-linecap': 'round', visibility: 'hidden' });
    const needle = svg('line', { x1: 100, y1: 100, x2: 100, y2: 100, stroke: '#fff', 'stroke-width': 6, 'stroke-linecap': 'round', visibility: 'hidden' });
    s.append(target, needle, svg('circle', { cx: 100, cy: 100, r: 6, fill: '#fff' }));
    const point = (line, deg) => {
        if (deg === null || deg === undefined) { line.setAttribute('visibility', 'hidden'); return; }
        const e = needleEnd(deg, 80, 100, 100);
        line.setAttribute('x2', e.x); line.setAttribute('y2', e.y); line.setAttribute('visibility', 'visible');
    };
    return { el: s, show: (heading, tgt) => { point(needle, heading); point(target, tgt); } };
}

/**
 * Draws the rotator page into root.
 * options.api         the app's rotator API ('/api/rotator')
 * options.callsignApi the app's callbook API ('/api/callsign'), for a
 *                     station's grid; the country's middle is used without it
 * options.stationUrl  GET returning { call, grid } from WSJT-X, or ''
 */
export function startRotatorPage(root, { api = '/api/rotator', callsignApi = '/api/callsign', stationUrl = '' } = {}) {
    const style = document.createElement('style');
    style.textContent = CSS;
    document.head.append(style);

    const rose = drawRose();
    const now = el('div', { class: 'now', id: 'rtNow', text: '---°' });
    const status = el('div', { class: 'status', id: 'rtStatus', role: 'status', 'aria-live': 'polite' });
    const stop = el('button', { type: 'button', class: 'stop', id: 'rtStop', text: 'STOP', title: 'Stop the rotator now (Esc)' });
    const top = el('div', {}, el('div', { class: 'top' }, rose.el, el('div', {}, now, el('div', { class: 'row' }, stop))), status);

    const bearing = el('input', { id: 'rtBearing', type: 'text', inputmode: 'numeric', size: '6', maxlength: '5', autocomplete: 'off', 'aria-label': 'Bearing in degrees', placeholder: '0-359' });
    const turnForm = el('form', { class: 'row' },
        el('label', { for: 'rtBearing', text: 'Turn to' }), bearing,
        el('button', { type: 'submit', class: 'primary', id: 'rtTurn', text: 'Turn' }));
    const points = el('div', { class: 'row points', role: 'group', 'aria-label': 'Turn to a compass point' });
    for (const [t, d] of [['N', 0], ['NE', 45], ['E', 90], ['SE', 135], ['S', 180], ['SW', 225], ['W', 270], ['NW', 315]]) {
        const b = el('button', { type: 'button', id: `rtPoint${t}`, text: t, title: `Turn to ${d}°` });
        b.addEventListener('click', () => turn(d));
        points.append(b);
    }
    const turnMsg = el('div', { class: 'err', 'aria-live': 'polite' });

    // Point at a station.
    const call = el('input', { id: 'rtCall', type: 'text', autocomplete: 'off', spellcheck: 'false', maxlength: '15', size: '12', style: 'text-transform: uppercase', 'aria-label': 'Callsign' });
    const callForm = el('form', { class: 'row' },
        el('label', { for: 'rtCall', text: 'Callsign' }), call,
        el('button', { type: 'submit', id: 'rtCallGo', text: 'Find heading' }));
    const callOut = el('div', { 'aria-live': 'polite' });
    const callCard = el('div', { class: 'card' }, el('strong', { text: 'Point at a station' }), callForm, callOut);

    // Setup.
    const port = el('select', { id: 'rtPort' });
    const baud = el('select', { id: 'rtBaud' });
    const home = el('input', { id: 'rtHome', type: 'text', maxlength: '6', size: '7', autocomplete: 'off', style: 'text-transform: uppercase' });
    const setupMsg = el('div', { 'aria-live': 'polite' });
    const setupForm = el('form', {},
        el('div', { class: 'row' }, el('label', { for: 'rtPort', text: 'COM port' }), port),
        el('div', { class: 'row' }, el('label', { for: 'rtBaud', text: 'Baud rate' }), baud),
        el('div', { class: 'row' }, el('button', { type: 'submit', id: 'rtSave', text: 'Save' }), setupMsg),
        el('div', { class: 'row' }, el('label', { for: 'rtHome', text: 'Your grid' }), home),
        el('div', { class: 'note', text: 'For a Yaesu GS-232A or GS-232B controller, or a box that copies one (ERC, many rotator interfaces). GS-232 is usually 9600 baud. Close PSTRotator, HRD Rotator or any other program using the port first. Saving only reads the heading: the rotator turns only when you press a Turn button.' }));
    const setup = el('details', { id: 'rtSetup' }, el('summary', { text: 'Setup' }), setupForm);

    root.replaceChildren(el('div', { class: 'rt' }, el('h1', { text: 'Rotator' }), top, turnForm, points, turnMsg, callCard, setup));

    function show(s) {
        rose.show(s?.heading ?? null, s?.target ?? null);
        now.textContent = s?.heading === null || s?.heading === undefined ? '---°' : headingWords(s.heading);
        status.textContent = statusWords(s);
        status.className = 'status' + (s && (!s.port || s.error) ? ' err' : '');
        stop.disabled = !s?.port;
        document.title = s?.heading === null || s?.heading === undefined ? 'Rotator' : `${s.heading}° - Rotator`;
    }

    async function post(path, body) {
        try {
            const r = await fetch(`${api}/${path}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body ?? {}) });
            const j = await r.json().catch(() => ({}));
            return r.ok ? { status: j } : { error: j.error || `The app answered ${r.status}.` };
        } catch { return { error: 'Could not reach the app.' }; }
    }

    async function turn(deg) {
        turnMsg.textContent = '';
        const r = await post('turn', { bearing: deg });
        if (r.error) turnMsg.textContent = r.error; else show(r.status);
    }

    stop.addEventListener('click', async () => {
        const r = await post('stop');
        if (r.error) turnMsg.textContent = r.error; else { turnMsg.textContent = ''; show(r.status); }
    });

    // Escape stops the rotator from anywhere on the page.
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && !stop.disabled) stop.click(); });

    turnForm.addEventListener('submit', e => {
        e.preventDefault();
        const d = parseBearing(bearing.value);
        if (d === null) { turnMsg.textContent = 'Type a bearing from 0 to 359, or a compass point such as NE.'; return; }
        turn(d);
    });

    // The operator's grid: shared with the Callsign lookup page.
    const loadHome = () => { try { return JSON.parse(localStorage.getItem('callsign.home') || '""') || ''; } catch { return ''; } };
    let homeGrid = loadHome();
    home.value = homeGrid;
    home.addEventListener('change', () => {
        const g = home.value.trim().toUpperCase();
        if (g && !gridToLatLon(g)) { setupMsg.className = 'err'; setupMsg.textContent = 'That grid square doesn\'t look right (e.g. IO85 or IO85cx).'; return; }
        homeGrid = g;
        try { localStorage.setItem('callsign.home', JSON.stringify(g)); } catch { /* not remembered */ }
        setupMsg.textContent = '';
    });
    if (!homeGrid && stationUrl) {
        fetch(stationUrl, { cache: 'no-store' }).then(r => (r.ok ? r.json() : null)).then(j => {
            const g = String(j?.grid ?? '').trim().toUpperCase();
            if (!homeGrid && gridToLatLon(g)) { homeGrid = g; home.value = g; }
        }).catch(() => {});
    }

    let seq = 0;
    async function findHeading(raw) {
        const c = normaliseCall(raw);
        if (!c) { callOut.replaceChildren(el('div', { class: 'err', text: "That doesn't look like a callsign." })); return; }
        const mine = ++seq;
        callOut.replaceChildren(el('div', { class: 'note', text: 'Looking up…' }));
        let info = null;
        try {
            const r = await fetch(`${callsignApi}/lookup/${encodeURIComponent(c)}`, { cache: 'no-store' });
            if (r.ok) info = (await r.json())?.info ?? null;
        } catch { /* the country's middle will do */ }
        if (mine !== seq) return;
        const w = whereIs(c, homeGrid, info);
        if (w.beam === null) {
            callOut.replaceChildren(el('div', { class: 'err', text: gridToLatLon(homeGrid) ? `No location known for ${c}.` : 'Type your grid under Setup first.' }));
            setup.open = !gridToLatLon(homeGrid);
            return;
        }
        const where = [w.country, w.km !== null ? `${w.km.toLocaleString()} km` : '', w.exact ? '' : '(middle of the country)'].filter(Boolean).join(', ');
        const shortB = el('button', { type: 'button', class: 'primary', id: 'rtTurnShort', text: `Turn to ${headingWords(w.beam)} (short path)` });
        const longB = el('button', { type: 'button', id: 'rtTurnLong', text: `Turn to ${headingWords(reciprocal(w.beam))} (long path)` });
        shortB.addEventListener('click', () => turn(w.beam));
        longB.addEventListener('click', () => turn(reciprocal(w.beam)));
        callOut.replaceChildren(el('div', { text: `${c}: ${where}` }), el('div', { class: 'row' }, shortB, longB));
        const u = new URL(location.href); u.searchParams.set('call', c); history.replaceState(null, '', u);
    }
    callForm.addEventListener('submit', e => { e.preventDefault(); findHeading(call.value); });

    async function loadPorts() {
        try {
            const [p, s] = await Promise.all([
                fetch(`${api}/ports`, { cache: 'no-store' }).then(r => r.json()),
                fetch(`${api}/status`, { cache: 'no-store' }).then(r => r.json()),
            ]);
            port.replaceChildren(el('option', { value: '', text: 'None (rotator control off)' }));
            const names = new Set();
            for (const x of p.ports ?? []) {
                names.add(x.name);
                const cat = p.catPort && x.name.toLowerCase() === String(p.catPort).toLowerCase();
                port.append(el('option', { value: x.name, disabled: cat, text: `${x.name}${x.description ? ` - ${x.description}` : ''}${cat ? ' (the radio\'s CAT port)' : ''}` }));
            }
            if (s.port && !names.has(s.port)) port.append(el('option', { value: s.port, text: `${s.port} (not on this PC now)` }));
            port.value = s.port || '';
            baud.replaceChildren(...(p.bauds ?? [9600]).map(b => el('option', { value: String(b), text: String(b) })));
            baud.value = String(s.baud || 9600);
            if (!s.port) setup.open = true;
            show(s);
        } catch { show(null); }
    }

    setupForm.addEventListener('submit', async e => {
        e.preventDefault();
        setupMsg.className = 'note';
        setupMsg.textContent = 'Saving…';
        const r = await post('setup', { port: port.value, baud: Number(baud.value) });
        if (r.error) { setupMsg.className = 'err'; setupMsg.textContent = r.error; return; }
        setupMsg.className = 'ok';
        setupMsg.textContent = port.value ? `Saved. Reading the heading from ${port.value}…` : 'Saved. Rotator control is off.';
        show(r.status);
    });

    async function poll() {
        try {
            const r = await fetch(`${api}/status`, { cache: 'no-store' });
            show(r.ok ? await r.json() : null);
        } catch { show(null); }
    }

    loadPorts();
    setInterval(poll, 1000);

    const first = normaliseCall(new URLSearchParams(location.search).get('call'));
    if (first) { call.value = first; findHeading(first); }
    bearing.focus();
}
