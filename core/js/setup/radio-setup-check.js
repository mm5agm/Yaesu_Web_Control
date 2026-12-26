// Radio Web Control - Radio setup check
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Lists the radio's own menu settings that the app and WSJT-X need, says which
// are wrong, and puts a "Set it for me" button on each, so the operator doesn't
// have to find them in the radio's menus. Used on the Settings page and on the
// last page of the setup wizard.
//
// The host app does the reading and writing, and decides what may be set:
//   GET  <api>            { supported, model, message, items: [item] }
//   POST <api>/<id>       { item }  or  { error, item? } with an error status
//   item = { id, title, why, now, want, state, note, caution }
// state is one of:
//   ok        as it should be
//   fix       wrong for WSJT-X: offer to set it
//   optional  only needed for something not everyone uses: offer to set it
//   manual    can't be read just now: note says why. With a want it is still
//             offered, and the app does what is needed to set it
//   unread    the radio didn't answer
// The page never sends a value, only the item's id.

const CSS = `
.rsc-list { list-style: none; margin: 8px 0; padding: 0; }
.rsc-item { border: 1px solid rgba(128,128,128,.45); border-left-width: 5px; border-radius: 6px; padding: 8px 12px; margin: 0 0 8px; }
.rsc-item[data-state="ok"] { border-left-color: #2e9e5b; }
.rsc-item[data-state="fix"] { border-left-color: #e0a100; }
.rsc-top { display: flex; flex-wrap: wrap; gap: 4px 10px; align-items: baseline; }
.rsc-title { font-weight: 600; }
.rsc-item p { margin: 4px 0 0; }
.rsc-why { font-size: .9em; opacity: .85; }
.rsc-item button { margin-top: 8px; }
.rsc-msg { min-height: 1.4em; margin: 4px 0; }
`;

const STATE_TEXT = {
    ok: '✓ OK',
    fix: '⚠ Needs changing',
    optional: 'Optional',
    manual: 'Not checked',
    unread: 'The radio didn’t answer',
};

/** What a state is called on the page. */
export function stateText(state) {
    return STATE_TEXT[state] || STATE_TEXT.unread;
}

/** True when the item gets a "Set it for me" button. */
export function canSet(item) {
    return !!item && ['fix', 'optional', 'manual'].includes(item.state) && !!item.want;
}

/** One line for the whole list. */
export function summary(items) {
    const list = Array.isArray(items) ? items : [];
    const n = s => list.filter(i => i.state === s).length;
    const fix = n('fix'), unread = n('unread'), manual = n('manual');
    const parts = [];
    if (fix) parts.push(fix === 1 ? '1 setting needs changing.' : `${fix} settings need changing.`);
    if (unread) parts.push(unread === 1 ? 'The radio didn’t answer for 1 setting: check again.' : `The radio didn’t answer for ${unread} settings: check again.`);
    if (manual) parts.push(manual === 1 ? '1 setting isn’t checked yet.' : `${manual} settings aren’t checked yet.`);
    if (!parts.length) parts.push(n('ok') ? 'Nothing needs changing.' : 'Nothing could be checked.');
    return parts.join(' ');
}

function el(tag, props = {}, ...kids) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(props)) {
        if (k === 'text') e.textContent = v;
        else if (k === 'class') e.className = v;
        else e.setAttribute(k, v);
    }
    e.append(...kids.filter(Boolean));
    return e;
}

async function call(url, method) {
    const r = await fetch(url, { method, cache: 'no-store' });
    let body = {};
    try { body = await r.json(); } catch { /* no body */ }
    if (!r.ok) throw Object.assign(new Error(body.error || `The app answered ${r.status}.`), { item: body.item });
    return body;
}

/**
 * Draws the check in host.
 * @param {HTMLElement} host
 * @param {object} o { api, auto, buttonClass, setClass }  auto: check at once
 */
export function mountRadioSetupCheck(host, { api = '/api/radio-setup', auto = false, buttonClass = 'plain', setClass = 'primary' } = {}) {
    if (!document.getElementById('rscCss')) document.head.append(el('style', { id: 'rscCss', text: CSS }));
    const check = el('button', { type: 'button', id: 'radioSetupCheckBtn', class: buttonClass, text: 'Check the radio' });
    const msg = el('div', { class: 'rsc-msg', id: 'radioSetupMsg', role: 'status', 'aria-live': 'polite' });
    const list = el('ul', { class: 'rsc-list', id: 'radioSetupList', 'aria-label': 'Radio settings checked' });
    host.replaceChildren(check, msg, list);
    let items = [];
    let busy = false;

    const setBusy = on => {
        busy = on;
        host.querySelectorAll('button').forEach(b => { b.disabled = on; });
    };

    function row(item) {
        const li = el('li', { class: 'rsc-item', 'data-id': item.id, 'data-state': item.state, tabindex: '-1' },
            el('div', { class: 'rsc-top' },
                el('span', { class: 'rsc-title', text: item.title }),
                el('span', { class: 'rsc-state', text: stateText(item.state) })),
            item.now ? el('p', { text: `The radio has: ${item.now}` }) : null,
            item.why ? el('p', { class: 'rsc-why', text: item.why }) : null,
            item.note ? el('p', { text: item.note }) : null);
        if (canSet(item)) {
            if (item.caution) li.append(el('p', { text: item.caution }));
            const b = el('button', { type: 'button', class: setClass, 'data-set': item.id,
                'aria-label': `Set it for me: ${item.title} to ${item.want}`, text: `Set it for me: ${item.want}` });
            b.addEventListener('click', () => set(item));
            li.append(b);
        }
        return li;
    }

    const draw = () => list.replaceChildren(...items.map(row));

    async function run() {
        if (busy) return;
        setBusy(true);
        msg.textContent = 'Reading the radio…';
        try {
            const r = await call(api, 'GET');
            items = Array.isArray(r.items) ? r.items : [];
            draw();
            msg.textContent = items.length ? [summary(items), r.message].filter(Boolean).join(' ') : r.message || 'There is nothing to check on this radio.';
            check.textContent = 'Check again';
        } catch (e) {
            items = [];
            draw();
            msg.textContent = e.message;
        } finally {
            setBusy(false);
        }
    }

    async function set(item) {
        if (busy) return;
        setBusy(true);
        msg.textContent = `Setting ${item.title}…`;
        let now = item, text;
        try {
            now = (await call(`${api}/${encodeURIComponent(item.id)}`, 'POST')).item || item;
            // One that couldn't be read before may have been right already.
            text = now.state !== 'ok' ? `${now.title}: check it again.`
                : item.state === 'manual' ? `${now.title} is right: the radio has ${now.now}.`
                : `${now.title} is set, and the radio confirmed it.`;
        } catch (e) {
            now = e.item || item;
            text = now.state === 'ok' ? `${item.title} is right. ${e.message}` : `${item.title} was not set. ${e.message}`;
        }
        items = items.map(i => i.id === item.id ? now : i);
        draw();
        setBusy(false);
        msg.textContent = text;
        list.querySelector(`[data-id="${idOnly(item.id)}"]`)?.focus();
    }

    check.addEventListener('click', run);
    if (auto) run();
    return { run };
}

// An id as it can stand in a selector.
function idOnly(s) { return String(s).replace(/[^a-z0-9-]/gi, ''); }
