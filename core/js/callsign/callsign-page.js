// Radio Web Control - callsign lookup page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Type a callsign and see who and where it is. The country, distance and beam
// heading work offline, from the callsign and the operator's grid. Name, QTH,
// grid, zones and QSL details come from HamQTH (free) or QRZ.com (XML
// subscription), through the app's /api/callsign, which holds the login so
// the browser never sees the password. Receive only: never touches the radio.
//
// Open it with ?call=G4ABC to look one up straight away.

import { normaliseCall, whereIs, compassPoint, errorWords, addRecent } from './callsign-data.js';
import { gridToLatLon } from '../spotmap/spot-data.js';

const KEY = 'callsign.';
const load = (name, fallback) => {
    try { const v = localStorage.getItem(KEY + name); return v === null ? fallback : JSON.parse(v); } catch { return fallback; }
};
const save = (name, value) => {
    try { localStorage.setItem(KEY + name, JSON.stringify(value)); } catch { /* private mode: not remembered */ }
};

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.cl { max-width: 720px; margin: 0 auto; padding: 16px; }
.cl h1 { font-size: 1.3rem; margin: 0 0 12px; }
/* In a Spot Map panel the panel's title bar names it (popout.js sets rwc-embedded). */
.rwc-embedded .cl h1 { display: none; }
.cl form.q { display: flex; gap: 8px; margin-bottom: 10px; }
.cl input, .cl select { background: #1d1d1d; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 10px; font: inherit; }
.cl input.call { flex: 1; font-size: 1.4rem; text-transform: uppercase; letter-spacing: .05em; }
.cl button { background: #2a2a2a; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 14px; cursor: pointer; font: inherit; }
.cl button.primary { background: #1f4f8a; border-color: #2d6bb5; }
.cl .recent { display: flex; flex-wrap: wrap; gap: 6px; margin-bottom: 14px; }
.cl .recent button { padding: 2px 8px; font-size: .85rem; }
.cl .card { background: #1d1d1d; border: 1px solid #333; border-radius: 8px; padding: 14px 16px; margin-bottom: 14px; }
.cl .card .big { font-size: 2rem; font-weight: 700; letter-spacing: .04em; }
.cl .card .name { font-size: 1.2rem; }
.cl dl { display: grid; grid-template-columns: max-content 1fr; gap: 4px 14px; margin: 10px 0 0; }
.cl dt { color: #aaa; }
.cl dd { margin: 0; }
.cl .note { color: #aaa; font-size: .9rem; margin-top: 8px; }
.cl .err { color: #ffcc33; margin: 8px 0; }
.cl .ok { color: #4cd964; }
.cl details { background: #181818; border: 1px solid #333; border-radius: 8px; padding: 8px 12px; margin-bottom: 12px; }
.cl summary { cursor: pointer; color: #ccc; }
.cl .row { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin: 8px 0; }
.cl .row label { min-width: 110px; color: #ccc; }
.cl .foot { color: #888; font-size: .85rem; }
.cl a { color: #9cf; }
.sr { position: absolute; left: -9999px; }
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

function whereWords(w) {
    if (w.km === null) return '';
    const miles = Math.round(w.km * 0.621371);
    const approx = w.exact ? '' : 'about ';
    return `${approx}${w.km.toLocaleString()} km (${miles.toLocaleString()} miles), beam ${w.beam}° ${compassPoint(w.beam)}, long path ${w.longBeam}°`;
}

/**
 * Draws the lookup page into root.
 * options.api         base of the app's lookup API ('/api/callsign')
 * options.stationUrl  GET returning { call, grid } from WSJT-X, or '' - the
 *                     operator's grid for distance and beam heading
 * options.rotatorApi  the app's rotator API ('/api/rotator'), or '' - adds
 *                     Turn rotator buttons once a rotator port is set up
 */
export function startCallsignPage(root, { api = '/api/callsign', stationUrl = '', rotatorApi = '' } = {}) {
    const style = document.createElement('style');
    style.textContent = CSS;
    document.head.append(style);

    let home = load('home', '') || '';
    let homeFrom = home ? 'typed in' : '';
    let recent = load('recent', []);

    const callInput = el('input', { class: 'call', id: 'clCall', type: 'text', autocomplete: 'off', spellcheck: 'false', 'aria-label': 'Callsign', placeholder: 'Callsign', maxlength: '15' });
    const form = el('form', { class: 'q' }, callInput, el('button', { class: 'primary', type: 'submit', id: 'clGo', text: 'Look up' }));
    const recentBox = el('div', { class: 'recent', 'aria-label': 'Recent lookups' });
    const result = el('div', { 'aria-live': 'polite' });

    // The operator's grid, for distance and heading.
    const homeInput = el('input', { id: 'clHome', type: 'text', maxlength: '6', size: '7', autocomplete: 'off', style: 'text-transform: uppercase' });
    const homeNote = el('span', { class: 'note' });
    const homeBox = el('div', { class: 'row' },
        el('label', { for: 'clHome', text: 'Your grid' }), homeInput, homeNote);

    // Callbook login.
    const provider = el('select', { id: 'clProvider' },
        el('option', { value: 'none', text: 'None: country, distance and heading only' }),
        el('option', { value: 'hamqth', text: 'HamQTH (free account)' }),
        el('option', { value: 'qrz', text: 'QRZ.com (needs an XML subscription for full details)' }));
    const user = el('input', { id: 'clUser', type: 'text', autocomplete: 'off', spellcheck: 'false' });
    const pass = el('input', { id: 'clPass', type: 'password', autocomplete: 'new-password' });
    const loginStatus = el('div', { 'aria-live': 'polite' });
    const loginForm = el('form', {},
        el('div', { class: 'row' }, el('label', { for: 'clProvider', text: 'Callbook' }), provider),
        el('div', { class: 'row' }, el('label', { for: 'clUser', text: 'User name' }), user),
        el('div', { class: 'row' }, el('label', { for: 'clPass', text: 'Password' }), pass),
        el('div', { class: 'row' }, el('button', { type: 'submit', id: 'clSave', text: 'Save and test' }), loginStatus),
        el('div', { class: 'note', text: 'The login is kept on this PC, in a file of its own, and only ever sent to the callbook you choose. A free HamQTH account works: sign up at hamqth.com. QRZ.com gives only the name and country without its XML subscription.' }));
    const login = el('details', { id: 'clLogin' }, el('summary', { text: 'Callbook login' }), loginForm, homeBox);

    const foot = el('div', { class: 'foot' });
    foot.append('Countries from AD1C\'s ', el('a', { href: 'https://www.country-files.com/', target: '_blank', rel: 'noopener', text: 'cty.dat' }),
        '. Details from ', el('a', { href: 'https://www.hamqth.com/', target: '_blank', rel: 'noopener', text: 'HamQTH' }),
        ' or ', el('a', { href: 'https://www.qrz.com/', target: '_blank', rel: 'noopener', text: 'QRZ.com' }), ', whichever you choose.');

    root.replaceChildren(el('div', { class: 'cl' }, el('h1', { text: 'Callsign lookup' }), form, recentBox, result, login, foot));

    function showHome() {
        homeInput.value = home;
        homeNote.textContent = home ? (homeFrom ? `(${homeFrom})` : '') : 'Type your grid square (e.g. IO85) for distance and beam heading.';
    }

    function showRecent() {
        recentBox.replaceChildren(...recent.map(c => {
            const b = el('button', { type: 'button', text: c, title: `Look up ${c} again` });
            b.addEventListener('click', () => { callInput.value = c; lookup(c); });
            return b;
        }));
    }

    function render(call, info, error, message) {
        const w = whereIs(call, home, info);
        const card = el('div', { class: 'card' });
        card.append(el('div', { class: 'big', text: info?.call || call }));
        if (info?.name) card.append(el('div', { class: 'name', text: info.name }));
        const dl = el('dl');
        const add = (k, v) => { if (v !== undefined && v !== null && v !== '') dl.append(el('dt', { text: k }), el('dd', { text: String(v) })); };
        const place = [info?.qth, info?.county, info?.state].filter(Boolean).join(', ');
        add('QTH', place);
        add('Country', w.country || 'not known from the callsign');
        add('Grid', info?.grid);
        add('Zones', [info?.cqZone ? `CQ ${info.cqZone}` : '', info?.ituZone ? `ITU ${info.ituZone}` : ''].filter(Boolean).join(', '));
        add('Distance', whereWords(w) + (w.km !== null && !w.exact ? ' (to the middle of the country)' : ''));
        const qsl = [info?.lotw === true ? 'LoTW' : '', info?.eqsl === true ? 'eQSL' : '', info?.qslVia ? `via ${info.qslVia}` : ''].filter(Boolean).join(', ');
        add('QSL', qsl);
        if (info?.source) add('From', info.source);
        card.append(dl);
        if (w.km === null && !gridToLatLon(home)) card.append(el('div', { class: 'note', text: 'Add your grid under Callbook login for distance and beam heading.' }));
        if (message) card.append(el('div', { class: 'note', text: message }));
        if (rotatorReady && w.beam !== null) card.append(rotatorButtons(w.beam));
        const out = [card];
        if (error) out.unshift(el('div', { class: 'err', text: errorWords(error, message) }));
        result.replaceChildren(...out);
        document.title = `${info?.call || call} - Callsign lookup`;
    }

    // Turn rotator: only shown once a rotator port is set up, and only ever
    // turns when pressed.
    let rotatorReady = false;
    function rotatorButtons(beam) {
        const msg = el('span', { class: 'note', 'aria-live': 'polite' });
        const turn = async deg => {
            msg.className = 'note';
            msg.textContent = 'Turning…';
            try {
                const r = await fetch(`${rotatorApi}/turn`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ bearing: deg }) });
                const j = await r.json().catch(() => ({}));
                if (r.ok) { msg.className = 'ok'; msg.textContent = `Rotator turning to ${deg}°.`; } else { msg.className = 'err'; msg.textContent = j.error || 'The rotator could not be turned.'; }
            } catch { msg.className = 'err'; msg.textContent = 'Could not reach the app.'; }
        };
        const longBeam = (beam + 180) % 360;
        const shortB = el('button', { type: 'button', id: 'clTurnShort', text: `Turn rotator to ${beam}°` });
        const longB = el('button', { type: 'button', id: 'clTurnLong', text: `Long path ${longBeam}°` });
        shortB.addEventListener('click', () => turn(beam));
        longB.addEventListener('click', () => turn(longBeam));
        return el('div', { class: 'row' }, shortB, longB, msg);
    }

    let seq = 0;
    async function lookup(raw) {
        const call = normaliseCall(raw);
        if (!call) { result.replaceChildren(el('div', { class: 'err', text: errorWords('bad-call') })); return; }
        recent = addRecent(recent, call); save('recent', recent); showRecent();
        const mine = ++seq;
        render(call, null, '', '');
        result.prepend(el('div', { class: 'note', text: 'Asking the callbook…' }));
        let body = null;
        try {
            const r = await fetch(`${api}/lookup/${encodeURIComponent(call)}`, { cache: 'no-store' });
            body = r.ok ? await r.json() : { error: 'offline' };
        } catch { body = { error: 'offline' }; }
        if (mine !== seq) return;
        // Not set up isn't an error worth shouting about: the offline part still answers.
        const err = body.error === 'not-set-up' ? '' : body.error;
        render(call, body.info, err, body.error === 'not-set-up' ? 'Choose a callbook under Callbook login for name, QTH and grid.' : body.message);
        const u = new URL(location.href); u.searchParams.set('call', call); history.replaceState(null, '', u);
    }

    form.addEventListener('submit', e => { e.preventDefault(); lookup(callInput.value); });

    homeInput.addEventListener('change', () => {
        const g = homeInput.value.trim().toUpperCase();
        if (g && !gridToLatLon(g)) { homeNote.textContent = 'That grid square doesn\'t look right (e.g. IO85 or IO85cx).'; return; }
        home = g; homeFrom = g ? 'typed in' : ''; save('home', g); showHome();
        const c = normaliseCall(callInput.value);
        if (c) lookup(c);
    });

    async function loadSettings() {
        try {
            const r = await fetch(`${api}/settings`, { cache: 'no-store' });
            if (!r.ok) return;
            const s = await r.json();
            provider.value = s.provider || 'none';
            user.value = s.user || '';
            pass.placeholder = s.hasPassword ? 'saved (leave blank to keep it)' : '';
            if (!s.provider || s.provider === 'none') login.open = true;
        } catch { /* the page still works offline */ }
    }

    loginForm.addEventListener('submit', async e => {
        e.preventDefault();
        loginStatus.className = 'note';
        loginStatus.textContent = 'Testing…';
        try {
            const r = await fetch(`${api}/settings`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ provider: provider.value, user: user.value.trim(), password: pass.value }),
            });
            const body = r.ok ? await r.json() : { error: 'offline' };
            pass.value = '';
            if (body.error) {
                loginStatus.className = 'err';
                loginStatus.textContent = errorWords(body.error, body.message);
            } else {
                loginStatus.className = 'ok';
                loginStatus.textContent = provider.value === 'none' ? 'Saved. No callbook will be asked.' : 'Saved, and the callbook accepted the login.';
                if (body.message) loginStatus.textContent += ` ${body.message}`;
            }
            await loadSettings();
        } catch {
            loginStatus.className = 'err';
            loginStatus.textContent = 'Could not reach the app.';
        }
    });

    showHome();
    showRecent();
    loadSettings();

    // The grid from WSJT-X wins over a typed one only if none was typed.
    if (!home && stationUrl) {
        fetch(stationUrl, { cache: 'no-store' }).then(r => (r.ok ? r.json() : null)).then(j => {
            const g = String(j?.grid ?? '').trim().toUpperCase();
            if (!home && gridToLatLon(g)) { home = g; homeFrom = 'from WSJT-X'; showHome(); }
        }).catch(() => {});
    }
    if (!home) {
        // The Spot Map's typed-in station, if there is one.
        try {
            const s = JSON.parse(localStorage.getItem('spotmap.station') || 'null');
            if (s?.grid && gridToLatLon(s.grid)) { home = String(s.grid).toUpperCase(); homeFrom = 'from the Spot Map'; showHome(); }
        } catch { /* nothing saved */ }
    }

    const first = normaliseCall(new URLSearchParams(location.search).get('call'));
    const rotatorChecked = !rotatorApi ? Promise.resolve() : fetch(`${rotatorApi}/status?peek=true`, { cache: 'no-store' })
        .then(r => (r.ok ? r.json() : null)).then(s => { rotatorReady = !!s?.port; }).catch(() => {});
    if (first) { callInput.value = first; rotatorChecked.then(() => lookup(first)); }
    callInput.focus();

    // The Spot Map sends a callsign here on a right-click on a station, to
    // this page in its panel or in its own window (spot-map-panels.js).
    try {
        new BroadcastChannel('rwc-lookup-call').addEventListener('message', ev => {
            const c = normaliseCall(ev.data?.call);
            if (!c) return;
            callInput.value = c;
            rotatorChecked.then(() => lookup(c));
        });
    } catch { /* no BroadcastChannel: the Spot Map opens the page with ?call= instead */ }
}
