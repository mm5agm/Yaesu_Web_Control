// Radio Web Control - Propagation page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Solar flux, K and A index, X-ray, solar wind and N0NBH's band conditions,
// for a second monitor or a glance. The app's GET /api/propagation relays the
// hamqsl.com feed, fetched at most once an hour however many windows are open,
// so this page can ask every 15 minutes without bothering anyone. Receive
// only: the page never touches the radio.

import { conditionClass, kIndexWords, fluxWords, xrayWords, vhfLabel, ageWords, summaryLine } from './propagation-data.js';

const REFRESH_MS = 15 * 60 * 1000;

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.pg { max-width: 760px; margin: 0 auto; padding: 16px; }
.pg h1 { font-size: 1.3rem; margin: 0 0 4px; }
.pg .sub { color: #aaa; font-size: .9rem; margin-bottom: 14px; }
.pg .tiles { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 10px; margin-bottom: 18px; }
.pg .tile { background: #1d1d1d; border: 1px solid #333; border-radius: 8px; padding: 10px 12px; }
.pg .tile .k { color: #aaa; font-size: .85rem; }
.pg .tile .v { font-size: 1.9rem; font-weight: 600; font-variant-numeric: tabular-nums; }
.pg .tile .w { color: #ccc; font-size: .85rem; min-height: 1.2em; }
.pg table { border-collapse: collapse; width: 100%; margin-bottom: 18px; }
.pg th, .pg td { text-align: left; padding: 6px 10px; border-bottom: 1px solid #2a2a2a; }
.pg th { color: #aaa; font-weight: 500; font-size: .9rem; }
.pg td.c { font-weight: 600; }
.pg .good { color: #4cd964; } .pg .fair { color: #ffcc33; } .pg .poor { color: #ff6b5e; }
.pg .closed { color: #888; } .pg .open { color: #5ee6d0; } .pg .none { color: #666; }
.pg .foot { color: #888; font-size: .85rem; }
.pg .foot a { color: #9cf; }
.pg .err { color: #ffcc33; margin: 10px 0; }
.pg button { background: #2a2a2a; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 4px 10px; cursor: pointer; }
`;

function el(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text !== undefined && text !== null) e.textContent = text;
    return e;
}

function tile(label, value, words) {
    const t = el('div', 'tile');
    t.setAttribute('role', 'group');
    t.setAttribute('aria-label', `${label} ${value ?? 'no report'}${words ? ', ' + words : ''}`);
    t.append(el('div', 'k', label), el('div', 'v', value ?? '–'), el('div', 'w', words || ''));
    return t;
}

function render(root, r, error) {
    root.replaceChildren();
    const pg = el('div', 'pg');
    pg.append(el('h1', null, 'Propagation'));

    const sub = el('div', 'sub');
    sub.setAttribute('aria-live', 'polite');
    if (r) {
        sub.textContent = `Figures updated ${r.updated || 'at an unknown time'}; fetched ${ageWords(r.fetchedUtc)}. `;
        const sr = el('span', null, summaryLine(r));
        sr.style.position = 'absolute'; sr.style.left = '-9999px';
        sub.append(sr);
    } else {
        sub.textContent = 'No figures yet.';
    }
    pg.append(sub);
    if (error) pg.append(el('div', 'err', error));

    if (r) {
        const tiles = el('div', 'tiles');
        tiles.append(
            tile('Solar flux (SFI)', r.solarFlux, fluxWords(r.solarFlux)),
            tile('K index', r.kIndex, kIndexWords(r.kIndex)),
            tile('A index', r.aIndex, r.aIndex == null ? null : (r.aIndex < 10 ? 'quiet' : r.aIndex < 30 ? 'unsettled' : 'disturbed')),
            tile('X-ray', r.xRay || null, xrayWords(r.xRay)),
            tile('Sunspots', r.sunspots, null),
            tile('Solar wind', r.solarWind == null ? null : Math.round(r.solarWind), r.solarWind == null ? null : 'km/s'),
            tile('Bz', r.magneticField, r.magneticField == null ? null : (r.magneticField < -5 ? 'southward: storms likelier' : 'nT')),
            tile('Noise', r.signalNoise || null, r.geomagField ? r.geomagField.toLowerCase().replace(/^vr\b/, 'very') : null),
        );
        if (r.muf) tiles.append(tile('MUF', r.muf, 'MHz'));
        pg.append(tiles);

        if (r.bands?.length) {
            const t = el('table');
            const cap = el('caption', null, 'HF band conditions');
            cap.style.textAlign = 'left'; cap.style.color = '#aaa'; cap.style.padding = '0 0 6px';
            t.append(cap);
            const head = el('tr');
            head.append(el('th', null, 'Bands'), el('th', null, 'Day'), el('th', null, 'Night'));
            const thead = el('thead'); thead.append(head); t.append(thead);
            const tb = el('tbody');
            for (const b of r.bands) {
                const tr = el('tr');
                tr.append(el('td', null, b.bands.replace(/-/g, ' to ')),
                          el('td', 'c ' + conditionClass(b.day), b.day || '–'),
                          el('td', 'c ' + conditionClass(b.night), b.night || '–'));
                tb.append(tr);
            }
            t.append(tb);
            pg.append(t);
        }

        if (r.vhf?.length) {
            const t = el('table');
            const cap = el('caption', null, 'VHF');
            cap.style.textAlign = 'left'; cap.style.color = '#aaa'; cap.style.padding = '0 0 6px';
            t.append(cap);
            const tb = el('tbody');
            for (const v of r.vhf) {
                const tr = el('tr');
                tr.append(el('td', null, vhfLabel(v.name, v.location)), el('td', 'c ' + conditionClass(v.status), v.status || '–'));
                tb.append(tr);
            }
            t.append(tb);
            pg.append(t);
        }
    }

    const foot = el('div', 'foot');
    foot.append('Figures from ');
    const a = el('a', null, 'N0NBH, hamqsl.com');
    a.href = 'https://www.hamqsl.com/solar.html'; a.target = '_blank'; a.rel = 'noopener';
    foot.append(a, '. Band conditions are N0NBH\'s estimate for the whole world, not for your path. ');
    const btn = el('button', null, 'Refresh');
    btn.type = 'button';
    btn.addEventListener('click', () => root.dispatchEvent(new CustomEvent('propagation-refresh')));
    foot.append(btn);
    pg.append(foot);
    root.append(pg);
}

export function startPropagationPage(root, { url = '/api/propagation' } = {}) {
    const style = document.createElement('style');
    style.textContent = CSS;
    document.head.append(style);

    let last = null, err = null;
    async function load() {
        try {
            const res = await fetch(url, { cache: 'no-store' });
            if (res.status === 204) throw new Error('nothing fetched yet: is this PC online?');
            if (!res.ok) throw new Error(`HTTP ${res.status}`);
            last = await res.json();
            err = null;
        } catch (e) {
            err = `The figures could not be fetched (${e.message}). Trying again in 15 minutes.`;
        }
        render(root, last, err);
    }
    root.addEventListener('propagation-refresh', load);
    render(root, null, null);
    load();
    setInterval(load, REFRESH_MS);
    // Keep "fetched N minutes ago" honest between fetches.
    setInterval(() => { if (last) render(root, last, err); }, 60 * 1000);
}
