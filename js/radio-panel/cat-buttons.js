// cat-buttons.js - the operator's CAT buttons: each has a name and sends only
// its own CAT commands (Bruce VK2RT, 2026-12-22, who had them in Flrig).
// Shared by the Radio page's CAT window and RTTY Contest's CAT pop-up. This
// file is copied into each app's wwwroot at build time - see js/README.md.
// Edit it here, in the core, never in a wwwroot copy.
//
// It knows only two endpoints:
//   GET  /api/cat-buttons          -> { band, buttons: [{ n, name, forBand, sendable }] }
//   POST /api/cat-buttons/{n}/send -> { sent } or { error }
// The server refuses anything that could transmit or write a memory, both
// when the buttons are saved (Settings) and when one is pressed.

/** How many buttons show before MORE…; the rest show with it. */
export const FIRST = 12;

/**
 * The buttons to show: the first FIRST, and any later one with a line for the
 * band the radio is on, or all of them with `all`.
 */
export function visibleButtons(buttons, all) {
    return (buttons ?? []).filter((b, i) => all || i < FIRST || b.forBand);
}

function el(tag, cls, text) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
}

/**
 * Fill `container` with the buttons.
 * @param {HTMLElement} container
 * @param {object} o  { keyClass - the page's key class ('rp-wkey'), noteClass,
 *                      editHref - where EDIT… goes (null for no key) }
 * @returns {{ refresh(), frequency(hz), shown(on) }}
 */
export function catButtons(container, o = {}) {
    const keyClass = o.keyClass ?? 'rp-wkey';
    const noteClass = o.noteClass ?? 'rp-wnote';
    const keys = el('div', 'rp-wbtns rwc-cat-keys');
    const tools = el('div', 'rp-wbtns rwc-cat-tools');
    const msg = el('div', noteClass + ' rwc-cat-msg', '');
    msg.setAttribute('aria-live', 'polite');
    container.append(keys, tools, msg);

    let all = false, list = [], band = null, isShown = true, timer = 0, lastHz = 0;

    function key(label, title, onClick, extra = '') {
        const b = el('button', keyClass + (extra ? ' ' + extra : ''), label);
        b.type = 'button';
        if (title) b.title = title;
        b.addEventListener('click', onClick);
        return b;
    }

    function draw() {
        keys.replaceChildren();
        tools.replaceChildren();
        if (!list.length) {
            msg.textContent = 'No CAT buttons yet.' + (o.editHref ? ' EDIT… sets them up.' : ' Set them up in Settings, CAT buttons.');
        }
        for (const b of visibleButtons(list, all)) {
            const k = key(b.name, '', () => press(b, k), b.forBand ? 'on' : '');
            k.title = b.sendable
                ? `Send ${b.name}'s CAT commands` + (b.forBand ? `, with its ${band} line` : '')
                : `${b.name} has nothing to send` + (band ? ` on ${band}` : '');
            k.disabled = !b.sendable;
            keys.append(k);
        }
        if (list.length > FIRST)
            tools.append(key(all ? 'FEWER' : `MORE… (${list.length})`, all ? `Show the first ${FIRST} only` : 'Show every CAT button',
                () => { all = !all; draw(); }));
        if (o.editHref)
            tools.append(key('EDIT…', 'Name the buttons and set their commands, in Settings (a new tab)',
                () => window.open(o.editHref, '_blank', 'noopener')));
    }

    async function refresh() {
        try {
            const r = await fetch('/api/cat-buttons');
            if (!r.ok) throw new Error(String(r.status));
            const got = await r.json();
            list = got.buttons ?? [];
            band = got.band ?? null;
        } catch {
            msg.textContent = 'Could not read the CAT buttons.';
            return;
        }
        if (msg.dataset.sent !== '1') msg.textContent = '';
        draw();
    }

    async function press(b, k) {
        k.disabled = true;
        msg.dataset.sent = '1';
        msg.textContent = `Sending ${b.name}…`;
        let body = {}, ok = false;
        try {
            const r = await fetch(`/api/cat-buttons/${b.n}/send`, { method: 'POST' });
            ok = r.ok;
            body = await r.json().catch(() => ({}));
        } catch { body = { error: 'YWC did not answer.' }; }
        msg.textContent = ok ? `${b.name} sent (${body.sent} command${body.sent === 1 ? '' : 's'}).` : (body.error || `${b.name} was not sent.`);
        k.disabled = !b.sendable;
    }

    document.addEventListener('visibilitychange', () => { if (!document.hidden && isShown) refresh(); });

    return {
        refresh,
        /** The radio's frequency changed: a new band can light other buttons. */
        frequency(hz) {
            hz = Number(hz) || 0;
            if (!isShown || Math.abs(hz - lastHz) < 500000) return;
            lastHz = hz;
            clearTimeout(timer);
            timer = setTimeout(refresh, 600);
        },
        shown(on) {
            isShown = !!on;
            if (isShown) { msg.dataset.sent = ''; refresh(); }
        },
    };
}
