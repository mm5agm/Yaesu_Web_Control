// Radio Web Control - Spot Map page panels (Propagation, Callsign Lookup)
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Other pages shown in a panel over the Spot Map, each with a Pop out button
// that moves it to a window of its own (for another monitor) through
// popout.js. Colin asked for this on 2026-12-04, instead of Propagation and
// Callsign Lookup being separate windows from the menu.
//
// Each panel holds its page in an iframe, so the page's own styles and
// timers stay inside it; the page sees it is framed (isEmbedded) and hides
// its own heading. The pop-out is the same page in a window, where its
// PopoutChild (named as here) reports open and closed and offers "Back to
// Spot Map". While it is popped out the panel stays shut and its bar button
// brings that window to the front.
//
// A panel can be dragged by its title and resized from its corner. Which
// panels are open, and where, is kept in this browser.

import { PopoutHost } from '../popout/popout.js';

const KEY = 'spotmap.panel.';
const load = (name, fallback) => {
    try { const v = localStorage.getItem(KEY + name); return v === null ? fallback : JSON.parse(v); } catch { return fallback; }
};
const save = (name, value) => {
    try { localStorage.setItem(KEY + name, JSON.stringify(value)); } catch { /* private mode: not remembered */ }
};

const CSS = `
.sm-panel { position: absolute; z-index: 750; display: flex; flex-direction: column; background: #111;
  border: 1px solid #555; border-radius: 6px; box-shadow: 0 4px 18px rgba(0,0,0,.6); overflow: hidden;
  resize: both; min-width: 260px; min-height: 160px; max-width: calc(100% - 8px); max-height: calc(100% - 8px); }
.sm-panel[hidden] { display: none; }
.sm-panel-head { display: flex; align-items: center; gap: 6px; padding: 4px 6px 4px 10px; background: #1d1f23;
  border-bottom: 1px solid #444; cursor: move; user-select: none; touch-action: none; }
.sm-panel-head h2 { flex: 1; font-size: 14px; margin: 0; font-weight: 600; }
.sm-panel-head button { background: #26292f; color: #eee; border: 1px solid #555; border-radius: 4px;
  padding: 2px 8px; cursor: pointer; font: inherit; font-size: 13px; }
.sm-panel iframe { flex: 1 1 auto; width: 100%; border: 0; background: #111; }
.sm-panel.sm-dragging iframe { pointer-events: none; }
`;

/**
 * Adds a bar button and a panel for each page.
 * @param {object} opts
 * @param {HTMLElement} opts.bar     the Spot Map's top bar
 * @param {HTMLElement} opts.after   the bar button the new ones go after
 * @param {HTMLElement} opts.area    the map area the panels float over
 * @param {Array<{key:string,label:string,title:string,url:string,name:string,size:{width:number,height:number}}>} opts.pages
 *        name is the PopoutChild name the page answers to
 * @returns {{ open: (key: string) => void }}
 */
export function addSpotMapPanels({ bar, after, area, pages }) {
    const style = document.createElement('style');
    style.textContent = CSS;
    document.head.append(style);

    let top = 760;   // the panel used last sits over the others
    let anchor = after;
    const all = {};

    for (const pg of pages.filter(p => p?.url)) {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.dataset.sm = `${pg.key}Btn`;
        btn.textContent = pg.label;
        btn.setAttribute('aria-pressed', 'false');
        btn.setAttribute('aria-controls', `sm-panel-${pg.key}`);
        anchor.after(btn);
        anchor = btn;

        const panel = document.createElement('div');
        panel.className = 'sm-panel';
        panel.id = `sm-panel-${pg.key}`;
        panel.dataset.sm = `${pg.key}Panel`;
        panel.setAttribute('role', 'dialog');
        panel.setAttribute('aria-label', pg.label);
        panel.hidden = true;
        const head = document.createElement('div');
        head.className = 'sm-panel-head';
        const h2 = document.createElement('h2');
        h2.textContent = pg.label;
        const pop = document.createElement('button');
        pop.type = 'button';
        pop.dataset.sm = `${pg.key}Popout`;
        pop.textContent = 'Pop out';
        pop.title = `Move ${pg.label} to a window of its own, for another monitor`;
        const close = document.createElement('button');
        close.type = 'button';
        close.dataset.sm = `${pg.key}Close`;
        close.textContent = 'Close';
        close.title = `Close ${pg.label}`;
        head.append(h2, pop, close);
        const frame = document.createElement('iframe');
        frame.title = pg.label;
        head.addEventListener('pointerdown', e => startDrag(e, panel, area, pg.key));
        panel.append(head, frame);
        area.append(panel);

        // Where it was, and how big.
        const g = load(`${pg.key}.geom`, null);
        panel.style.width = `${Math.max(260, Number(g?.width) || pg.size.width)}px`;
        panel.style.height = `${Math.max(160, Number(g?.height) || pg.size.height)}px`;
        if (Number.isFinite(g?.left) && Number.isFinite(g?.top)) {
            panel.style.left = `${g.left}px`;
            panel.style.top = `${g.top}px`;
        } else {
            panel.style.right = '12px';
            panel.style.top = '12px';
        }
        new ResizeObserver(() => {
            if (panel.hidden) return;
            save(`${pg.key}.geom`, { ...load(`${pg.key}.geom`, {}), width: panel.offsetWidth, height: panel.offsetHeight });
        }).observe(panel);

        const lit = () => {
            const on = host.isOpen || !panel.hidden;
            btn.setAttribute('aria-pressed', String(on));
            btn.title = host.isOpen
                ? `${pg.label} is in a window of its own: click to bring it to the front`
                : pg.title;
        };
        const show = on => {
            if (on && !frame.src) frame.src = pg.url;
            panel.hidden = !on;
            if (on) { panel.style.zIndex = String(++top); keepInside(panel, area); }
            save(`${pg.key}.open`, on);
            lit();
        };
        const host = new PopoutHost({
            name: pg.name,
            url: pg.url,
            defaultSize: pg.size,
            onChange: open => { if (open && !panel.hidden) show(false); lit(); },
            onReattach: () => show(true),
        }).start();

        btn.addEventListener('click', () => {
            if (host.isOpen) { host.focus(); return; }
            show(panel.hidden);
        });
        close.addEventListener('click', () => { show(false); btn.focus(); });
        pop.addEventListener('click', () => {
            if (!host.open()) {
                alert('The browser blocked the pop-out window. Allow pop-ups for this address, then try again.');
                return;
            }
            show(false);
            btn.focus();
        });
        panel.addEventListener('pointerdown', () => { panel.style.zIndex = String(++top); });
        // The panel sits inside the Leaflet map's element: without this a
        // drag, wheel, double click or key press on it would move or zoom the map
        // (Enter would count as a map click and open a beam heading popup).
        for (const t of ['keydown', 'keypress', 'keyup', 'pointerdown', 'mousedown', 'touchstart', 'wheel', 'click', 'dblclick', 'contextmenu']) {
            panel.addEventListener(t, ev => ev.stopPropagation());
        }

        lit();
        // Open again if it was open last time, unless it is popped out: the
        // host's ping gets an answer from an open pop-out within a moment.
        if (load(`${pg.key}.open`, false)) setTimeout(() => { if (!host.isOpen) show(true); }, 300);
        let loaded = false;
        frame.addEventListener('load', () => { loaded = true; });
        // Hand the page something to show (a callsign to look up): in the
        // panel's page, or the popped-out window's, over a BroadcastChannel.
        // A panel not loaded yet gets it in its address instead.
        const send = (param, value, channelName) => {
            if (host.isOpen) { postTo(channelName, { [param]: value }); host.focus(); return; }
            if (!loaded) {
                const u = new URL(pg.url, location.href);
                u.searchParams.set(param, value);
                frame.src = u.pathname + u.search;
                show(true);
                return;
            }
            show(true);
            postTo(channelName, { [param]: value });
        };
        all[pg.key] = { show, host, send };
    }

    return {
        open(key) {
            const p = all[key];
            if (!p) return;
            if (p.host.isOpen) p.host.focus(); else p.show(true);
        },
        /** True when the page has a panel for key. */
        has: key => !!all[key],
        /** Show the lookup page with this callsign looked up. */
        lookup(call) { all.lookup?.send('call', call, LOOKUP_CHANNEL); },
    };
}

// The callsign page listens on this for a call to look up (callsign-page.js).
export const LOOKUP_CHANNEL = 'rwc-lookup-call';

function postTo(name, msg) {
    try { const c = new BroadcastChannel(name); c.postMessage(msg); c.close(); } catch { /* no BroadcastChannel */ }
}

// Keep a panel's title bar inside the map area, so it can always be grabbed.
function keepInside(panel, area) {
    if (!panel.style.left) return;
    const maxLeft = Math.max(0, area.clientWidth - 80);
    const maxTop = Math.max(0, area.clientHeight - 30);
    panel.style.left = `${Math.min(Math.max(0, parseFloat(panel.style.left) || 0), maxLeft)}px`;
    panel.style.top = `${Math.min(Math.max(0, parseFloat(panel.style.top) || 0), maxTop)}px`;
}

function startDrag(e, panel, area, key) {
    if (e.button !== 0 || e.target.closest('button')) return;
    e.preventDefault();
    const a = area.getBoundingClientRect(), p = panel.getBoundingClientRect();
    const dx = e.clientX - p.left, dy = e.clientY - p.top;
    panel.style.right = '';
    panel.style.left = `${p.left - a.left}px`;
    panel.style.top = `${p.top - a.top}px`;
    panel.classList.add('sm-dragging');
    const head = e.currentTarget;
    head.setPointerCapture(e.pointerId);
    const move = ev => {
        panel.style.left = `${ev.clientX - a.left - dx}px`;
        panel.style.top = `${ev.clientY - a.top - dy}px`;
        keepInside(panel, area);
    };
    const up = () => {
        head.removeEventListener('pointermove', move);
        head.removeEventListener('pointerup', up);
        head.removeEventListener('pointercancel', up);
        panel.classList.remove('sm-dragging');
        const g = load(`${key}.geom`, {}) || {};
        save(`${key}.geom`, { ...g, left: parseFloat(panel.style.left), top: parseFloat(panel.style.top) });
    };
    head.addEventListener('pointermove', move);
    head.addEventListener('pointerup', up);
    head.addEventListener('pointercancel', up);
}
