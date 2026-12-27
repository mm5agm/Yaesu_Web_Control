// Radio Web Control - "Radios on this PC", for the Settings page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Lists the radio profiles and makes a desktop shortcut for a new one, so
// nobody has to type --rig-name into a shortcut. It never starts a second
// copy: the user does that, and the red window then asks which one to run.

function el(tag, attrs = {}, ...kids) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(attrs)) {
        if (v === undefined || v === null || v === false) continue;
        if (k === 'class') e.className = v;
        else if (k === 'text') e.textContent = v;
        else if (k === 'id') e.id = v;
        else e.setAttribute(k, v === true ? '' : v);
    }
    e.append(...kids.filter(k => k !== null && k !== undefined));
    return e;
}

/** What to tell the user after a shortcut was asked for. { text, good } */
export function shortcutMessage(r, isNew) {
    const next = isNew ? ' The first time, it asks what to copy from another radio, then which radio and port to use.' : '';
    if (r.shortcut) return { good: true, text: `“${r.shortcut}” is on the desktop. Double-click it to change to that radio.${next}` };
    return { good: !r.problem, text: `${r.problem ? r.problem + ' ' : ''}Start this radio with: ${r.command}${next}` };
}

/**
 * Draws the panel into root. It is not part of the Settings form.
 * options.api      the app's radios API ('/api/radios')
 * options.example  a radio name to show in the box ('FT-991A')
 */
export async function startRadiosPanel(root, { api = '/api/radios', example = '' } = {}) {
    const list = el('ul', { class: 'list-group mb-3', id: 'radiosList' });
    const name = el('input', { type: 'text', id: 'radioName', class: 'form-control', maxlength: 40, autocomplete: 'off', placeholder: example });
    const add = el('button', { type: 'submit', id: 'radioAdd', class: 'btn btn-primary', text: 'Add radio' });
    const msg = el('div', { id: 'radiosMsg', class: 'small mt-2 text-break', role: 'status', 'aria-live': 'polite' });
    const form = el('form', { id: 'radioForm', class: 'row g-3 align-items-end' },
        el('div', { class: 'col-md-6' }, el('label', { for: 'radioName', class: 'form-label', text: 'Name for the new radio' }), name),
        el('div', { class: 'col-md-3' }, add));
    const say = (text, cls = '') => { msg.className = `small mt-2 text-break ${cls}`; msg.textContent = text; };

    let radios = [];
    async function ask(url, init) {
        const r = await fetch(url, { cache: 'no-store', ...init });
        const body = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(body.error || `The program answered ${r.status}.`);
        return body;
    }

    async function shortcut(rig, isNew) {
        say('Please wait…');
        try {
            const r = await ask(`${api}/shortcut`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ name: rig }) });
            const m = shortcutMessage(r, isNew);
            say(m.text, m.good ? 'text-success' : 'text-warning');
            return true;
        } catch (e) { say(e.message, 'text-danger'); return false; }
    }

    let data;
    try { data = await ask(api); }
    catch (e) { root.replaceChildren(msg); say(e.message, 'text-muted'); return; }

    radios = data.radios ?? [];
    const again = data.shortcuts ? 'Make desktop shortcut' : 'Show how to start it';
    list.replaceChildren(...radios.map(r => {
        const button = r.name === null ? null
            : el('button', { type: 'button', class: 'btn btn-sm btn-outline-primary', 'aria-label': `${again}: ${r.name}`, text: again });
        button?.addEventListener('click', () => shortcut(r.name, false));
        return el('li', { class: 'list-group-item d-flex justify-content-between align-items-center gap-2' },
            el('span', {}, r.name ?? `${r.title} (the ordinary shortcut)`, r.current ? el('span', { class: 'badge bg-success ms-2', text: 'Running now' }) : null),
            button);
    }));
    root.replaceChildren(list, form, msg,
        el('p', { class: 'form-text mb-0 mt-2', text: `Each radio keeps its own settings, memories, logs and recordings. A new radio joins the list once it has been set up. Only one can run at a time: starting another asks which one you want.` }));

    form.addEventListener('submit', async e => {
        e.preventDefault();
        const rig = name.value.trim();
        if (!rig) { say('Type a name for the radio first.', 'text-danger'); name.focus(); return; }
        const known = radios.some(r => (r.name ?? '').toLowerCase() === rig.toLowerCase());
        add.disabled = true;
        if (await shortcut(rig, !known)) name.value = '';
        add.disabled = false;
    });
}
