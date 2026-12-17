// Radio Web Control - rotator setup, for the Settings page's Rotator tab
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// The COM port and baud rate of a GS-232 rotator controller, saved through
// the app's /api/rotator/setup into rotator.json. It used to sit under Setup
// on the Rotator page; Colin moved it to Settings (2026-12-04). Saving only
// opens the port and reads the heading: nothing here ever turns the rotator.
// The radio's CAT port is listed but can't be picked.
//
// "Turn the beam when I call a station" (off by default, Colin 2026-12-06):
// when ticked, calling a station from the Spot Map (double-click or the Call
// button) also turns the rotator to its short-path heading. A single click
// only looks, and never turns it.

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

/**
 * Draws the rotator setup into root, with the Settings page's Bootstrap look.
 * It is not part of the Settings form: its own Save button saves it at once.
 * options.api  the app's rotator API ('/api/rotator')
 */
export function startRotatorSettings(root, { api = '/api/rotator' } = {}) {
    const port = el('select', { id: 'rotatorPort', class: 'form-select' });
    const baud = el('select', { id: 'rotatorBaud', class: 'form-select' });
    const turnOnCall = el('input', { type: 'checkbox', id: 'rotatorTurnOnCall', class: 'form-check-input' });
    const save = el('button', { type: 'button', id: 'rotatorSave', class: 'btn btn-primary', text: 'Save rotator settings' });
    const msg = el('div', { id: 'rotatorSetupMsg', class: 'small mt-2', role: 'status', 'aria-live': 'polite' });

    root.replaceChildren(
        el('div', { class: 'row g-3 align-items-end' },
            el('div', { class: 'col-md-6' }, el('label', { for: 'rotatorPort', class: 'form-label', text: 'COM port' }), port),
            el('div', { class: 'col-md-3' }, el('label', { for: 'rotatorBaud', class: 'form-label', text: 'Baud rate' }), baud),
            el('div', { class: 'col-md-3' }, save)),
        el('div', { class: 'form-check mt-3' }, turnOnCall,
            el('label', { for: 'rotatorTurnOnCall', class: 'form-check-label', text: 'Turn the beam when I call a station' })),
        el('p', { class: 'form-text mb-0', text: 'When ticked, calling a station from the Spot Map (double-click it, or press Call) also turns the rotator to it, short path. A single click only shows the station and never turns the beam. Most rotators take 30 to 60 seconds to get round, so the first call may go out while it is still turning.' }),
        msg,
        el('p', { class: 'form-text mb-0 mt-2', text: 'For a Yaesu GS-232A or GS-232B controller, or a box that copies one (ERC, many rotator interfaces). GS-232 is usually 9600 baud. Close PSTRotator, HRD Rotator or any other program using the port first. Saving only reads the heading: the rotator turns only when you press a Turn button on the Rotator page, the Spot Map or Callsign Lookup, or when you call a station with the box above ticked.' }));

    const say = (text, cls) => { msg.className = `small mt-2 ${cls}`; msg.textContent = text; };

    async function loadPorts() {
        try {
            const [p, s] = await Promise.all([
                fetch(`${api}/ports`, { cache: 'no-store' }).then(r => r.json()),
                fetch(`${api}/status?peek=true`, { cache: 'no-store' }).then(r => r.json()),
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
            turnOnCall.checked = !!s.turnOnCall;
            say(s.port ? `Rotator on ${s.port} at ${s.baud || 9600} baud.` : 'Rotator control is off.', 'text-muted');
        } catch {
            say('Could not read the COM ports from the app.', 'text-warning');
        }
    }

    save.addEventListener('click', async () => {
        say('Saving…', 'text-muted');
        try {
            const r = await fetch(`${api}/setup`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ port: port.value, baud: Number(baud.value), turnOnCall: turnOnCall.checked }),
            });
            const j = await r.json().catch(() => ({}));
            if (!r.ok) { say(j.error || `The app answered ${r.status}.`, 'text-danger'); return; }
            say(port.value
                ? `Saved. Reading the heading from ${port.value}.${turnOnCall.checked ? ' Calling a station from the Spot Map turns the beam to it.' : ''}`
                : 'Saved. Rotator control is off.', 'text-success');
        } catch {
            say('Could not reach the app.', 'text-danger');
        }
    });

    loadPorts();
}
