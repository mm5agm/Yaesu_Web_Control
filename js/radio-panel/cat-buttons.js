// cat-buttons.js - the operator's CAT buttons: each has a name and sends only
// its own CAT commands (Bruce VK2RT, 2026-12-22, who had them in Flrig).
// Shared by the Radio page's CAT window and RTTY Contest's CAT pop-up. This
// file is copied into each app's wwwroot at build time - see js/README.md.
// Edit it here, in the core, never in a wwwroot copy.
//
// It knows only two endpoints:
//   GET  /api/cat-buttons          -> { band, banks: [name], buttons: [{ n, name, banks, forBand, sendable, hasSecond }] }
//   POST /api/cat-buttons/{n}/send -> { sent } or { error }; ?second=true sends
//                                     the button's second commands instead
// A button's second commands go with Shift+click, a right-click, or a long
// press on a touch screen, as Flrig's Shift+click does.
// A button can be in any number of named banks (Bruce VK2RT, YWC D#759). The
// chooser over the buttons shows one bank, or All, and only the operator
// changes it: never the mode or the band. It is not there without banks.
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

/** Where the browser keeps the bank last chosen, for every window that opens. */
export const BANK_KEY = 'rwc.catButtons.bank';

/** The buttons in `bank`, or all of them for '' (All). */
export function bankButtons(buttons, bank) {
    return (buttons ?? []).filter(b => !bank || (b.banks ?? []).includes(bank));
}

/** The bank to show: the one asked for while it exists, else '' (All). */
export function bankShown(banks, wanted) {
    return (banks ?? []).includes(wanted) ? wanted : '';
}

function keptBank() {
    try { return localStorage.getItem(BANK_KEY) ?? ''; } catch { return ''; }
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
    const bankRow = el('label', noteClass + ' rwc-cat-bank', 'BANK ');
    const bankSel = el('select', 'rp-wselect');
    bankSel.title = 'Which of your banks to show. Settings, CAT buttons, makes the banks';
    bankSel.style.minHeight = '30px';
    bankRow.style.cssText = 'display:flex;align-items:center;gap:8px;margin-bottom:6px';
    bankRow.hidden = true;
    bankRow.append(bankSel);
    container.append(bankRow, keys, tools, msg);

    // `wanted` is what the operator chose. A bank that has gone shows All.
    let wanted = keptBank(), banks = [];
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

    bankSel.addEventListener('change', () => {
        wanted = bankSel.value;
        all = false;
        try { localStorage.setItem(BANK_KEY, wanted); } catch { /* storage blocked: kept while the window is open */ }
        msg.dataset.sent = '';
        msg.textContent = '';
        draw();
    });

    /** The chooser, filled again only when the banks changed: it may be open. */
    function drawBanks() {
        const have = [...bankSel.options].slice(1).map(x => x.value);
        if (!bankSel.options.length || have.join('\n') !== banks.join('\n'))
            bankSel.replaceChildren(...['', ...banks].map(n => {
                const x = el('option', '', n || 'All');
                x.value = n;
                return x;
            }));
        bankSel.value = bankShown(banks, wanted);
        bankRow.style.display = banks.length ? 'flex' : 'none';
        bankRow.hidden = !banks.length;
    }

    function draw() {
        drawBanks();
        const here = bankButtons(list, bankShown(banks, wanted));
        keys.replaceChildren();
        tools.replaceChildren();
        if (!list.length) {
            msg.textContent = 'No CAT buttons yet.' + (o.editHref ? (o.editKey === false ? ' EDIT sets them up.' : ' EDIT… sets them up.') : ' Set them up in Settings, CAT buttons.');
        }
        for (const b of visibleButtons(here, all)) {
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
        if (here.length > FIRST)
            tools.append(key(all ? 'FEWER' : `MORE… (${here.length})`, all ? `Show the first ${FIRST} only` : bankShown(banks, wanted) ? 'Show every button in this bank' : 'Show every CAT button',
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
            banks = got.banks ?? [];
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
        } catch { body = { error: 'No answer from the program.' }; }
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
            if (isShown) { msg.dataset.sent = ''; wanted = keptBank(); refresh(); }
        },
    };
}
