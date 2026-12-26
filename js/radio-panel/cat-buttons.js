// cat-buttons.js - the operator's CAT buttons: each has a name and sends only
// its own CAT commands (Bruce VK2RT, 2026-12-22, who had them in Flrig).
// Shared by the Radio page's CAT window and RTTY Contest's CAT pop-up. This
// file is copied into each app's wwwroot at build time - see js/README.md.
// Edit it here, in the core, never in a wwwroot copy.
//
// It knows only two endpoints:
//   GET  /api/cat-buttons          -> { band, buttons: [{ n, name, forBand, sendable, hasSecond }] }
//   POST /api/cat-buttons/{n}/send -> { sent } or { error }; ?second=true sends
//                                     the button's second commands instead
// A button's second commands go with Shift+click, a right-click, or a long
// press on a touch screen, as Flrig's Shift+click does.
// The server refuses anything that could transmit or write a memory, both
// when the buttons are saved (Settings) and when one is pressed.

/** The BroadcastChannel Settings posts to when the buttons are saved. */
export const CHANNEL = 'rwc-cat-buttons';

/** How many buttons show before MORE…; the rest show with it. */
export const FIRST = 12;

/**
 * The buttons to show: the first FIRST, and any later one with a line for the
 * band the radio is on, or all of them with `all`.
 */
export function visibleButtons(buttons, all) {
    return (buttons ?? []).filter((b, i) => all || i < FIRST || b.forBand);
}

/** How long a finger is held on a button for its second commands. */
export const HOLD_MS = 600;
/** A finger that moves further than this (px) is scrolling, not holding. */
const HOLD_SLOP = 10;

/**
 * Wire one button: `first()` on a click, `second()` on Shift+click,
 * right-click, or a finger or pen held for HOLD_MS. One press only ever calls
 * one of them, once: a touch screen can also send a contextmenu event for the
 * hold, and a click when the finger lifts.
 */
export function wirePresses(k, first, second) {
    let timer = 0, touch = false, done = false, x = 0, y = 0;
    const cancel = () => { clearTimeout(timer); timer = 0; };
    const hold = () => {
        cancel();
        if (done) return;
        done = true;
        second();
    };
    k.addEventListener('pointerdown', e => {
        cancel();
        done = false;
        touch = e.pointerType === 'touch' || e.pointerType === 'pen';
        x = e.clientX; y = e.clientY;
        if (touch && e.isPrimary !== false && !e.button) timer = setTimeout(hold, HOLD_MS);
    });
    k.addEventListener('pointermove', e => {
        if (timer && Math.hypot(e.clientX - x, e.clientY - y) > HOLD_SLOP) cancel();
    });
    for (const t of ['pointerup', 'pointercancel', 'pointerleave']) k.addEventListener(t, cancel);
    // The keyboard: Enter or Space is a click, with Shift the second; the
    // menu key is a contextmenu.
    k.addEventListener('keydown', () => { cancel(); touch = false; done = false; });
    k.addEventListener('contextmenu', e => {
        e.preventDefault();
        if (touch) hold(); else second();
    });
    k.addEventListener('click', e => {
        cancel();
        if (touch && done) { done = false; return; }
        if (e.shiftKey) second(); else first();
    });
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
 *                      editHref - where EDIT… goes (null for no key),
 *                      editKey - false when the page has an EDIT key of its own }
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

    // A button with second commands stays live where its first has nothing for
    // this band: the server says so if it is pressed.
    const pressable = b => b.sendable || !!b.hasSecond;

    function draw() {
        keys.replaceChildren();
        tools.replaceChildren();
        if (!list.length) {
            msg.textContent = 'No CAT buttons yet.' + (o.editHref ? (o.editKey === false ? ' EDIT sets them up.' : ' EDIT… sets them up.') : ' Set them up in Settings, CAT buttons.');
        }
        for (const b of visibleButtons(list, all)) {
            const k = el('button', keyClass + (b.forBand ? ' on' : ''), b.name);
            k.type = 'button';
            k.title = b.sendable
                ? `Send ${b.name}'s CAT commands` + (b.forBand ? `, with its ${band} line` : '')
                : `${b.name} has nothing to send` + (band ? ` on ${band}` : '');
            if (b.hasSecond) {
                k.append(el('span', 'rwc-cat-second', ' ⇧'));
                k.setAttribute('aria-label', `${b.name}, has second commands`);
                k.title += '. Shift+click, right-click or a long press sends its second commands';
                k.style.touchAction = 'manipulation';
                k.style.userSelect = k.style.webkitUserSelect = 'none';
                k.style.webkitTouchCallout = 'none';
                wirePresses(k, () => press(b, k, false), () => press(b, k, true));
            } else {
                k.addEventListener('click', e => {
                    if (!e.shiftKey) { press(b, k, false); return; }
                    msg.dataset.sent = '1';
                    msg.textContent = `${b.name} has no second commands. Nothing was sent.`;
                });
            }
            k.disabled = !pressable(b);
            keys.append(k);
        }
        if (list.length > FIRST)
            tools.append(key(all ? 'FEWER' : `MORE… (${list.length})`, all ? `Show the first ${FIRST} only` : 'Show every CAT button',
                () => { all = !all; draw(); }));
        if (o.editHref && o.editKey !== false)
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

    async function press(b, k, second) {
        if (k.disabled) return;         // still sending the last press
        k.disabled = true;
        const name = second ? `${b.name} (second)` : b.name;
        msg.dataset.sent = '1';
        msg.textContent = `Sending ${name}…`;
        let body = {}, ok = false;
        try {
            const r = await fetch(`/api/cat-buttons/${b.n}/send${second ? '?second=true' : ''}`, { method: 'POST' });
            ok = r.ok;
            body = await r.json().catch(() => ({}));
        } catch { body = { error: 'YWC did not answer.' }; }
        msg.textContent = ok ? `${name} sent (${body.sent} command${body.sent === 1 ? '' : 's'}).` : (body.error || `${name} was not sent.`);
        k.disabled = !pressable(b);
    }

    document.addEventListener('visibilitychange', () => { if (!document.hidden && isShown) refresh(); });
    // Saved in Settings: a window on another screen is never hidden, so it
    // would not notice otherwise.
    if (typeof BroadcastChannel !== 'undefined') {
        try { new BroadcastChannel(CHANNEL).onmessage = () => { if (isShown) refresh(); }; } catch { /* no channel */ }
    }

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
