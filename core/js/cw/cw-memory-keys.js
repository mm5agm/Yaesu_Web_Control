// ── M1 to M5 in the CW Send panel ───────────────────────────────────────────
//
// Shared by Icom Web Control and Yaesu Web Control. Nothing radio-specific.
// Edit it here, in the core, never in a wwwroot copy.
//
// The five saved CW messages as keys beside the typing box, so a contact can
// be worked from one panel. A key does exactly what typing its text and
// pressing Enter does: it hands the text to the panel's own send(), so the
// mode check, the queue, the log and Stop all apply, and nothing is sent that
// the panel would have refused.
//
// The text comes from the server (GET /api/cat/cw/memories) with the callsign
// that {CALL} stands for. It is filled in here, before the panel drops the
// characters a keyer can't send, the braces among them: otherwise "DE {CALL}"
// would go out as "DE CALL".

export const MEMORY_COUNT = 5;
const PLACEHOLDER = /\{CALL\}/gi;

/**
 * One memory as it will be sent. Pure, so it can be tested.
 *
 * @param {string} text       the saved message
 * @param {string} callsign   the station's callsign, '' when none is set
 * @returns {{text:string, problem:string|null}}  problem: why it can't be sent
 */
export function readyMemory(text, callsign) {
    const raw = String(text ?? '').trim();
    const call = String(callsign ?? '').trim().toUpperCase();
    if (!raw) return { text: '', problem: 'is empty' };
    if (raw.search(PLACEHOLDER) >= 0 && !call)
        return { text: raw, problem: 'needs your callsign, which is not set on the Settings page' };
    return { text: raw.replace(PLACEHOLDER, () => call), problem: null };
}

export class CwMemoryKeys {
    /**
     * @param {HTMLElement} host          where the keys go
     * @param {(text:string)=>void} send  the panel's send()
     */
    constructor(host, send) {
        this._host = host;
        this._send = send;
        this._ready = [];
        this._keys = [];
        for (let i = 0; i < MEMORY_COUNT; i++) {
            const b = document.createElement('button');
            b.type = 'button';
            b.id = `cwSendMem${i + 1}`;
            b.className = 'btn btn-sm btn-outline-light cws-mem';
            b.disabled = true;
            b.addEventListener('click', () => this._press(i));
            this._keys.push(b);
        }
        host.append(...this._keys);
        this.set([], '');
    }

    /** Read the messages again. They may have been changed on another page. */
    async load() {
        try {
            const r = await fetch('/api/cat/cw/memories');
            if (!r.ok) return;
            const m = await r.json();
            this.set(m.messages ?? [], m.callsign ?? '');
        } catch { /* the keys keep what they had */ }
    }

    set(messages, callsign) {
        this._ready = this._keys.map((_, i) => readyMemory(messages[i], callsign));
        this._keys.forEach((b, i) => {
            const m = this._ready[i];
            const name = `M${i + 1}`;
            b.textContent = m.text ? `${name} ${m.text}` : name;
            b.disabled = !!m.problem;
            b.title = m.problem ? `${name} ${m.problem}` : `Send ${name}: ${m.text}`;
            b.setAttribute('aria-label', b.title);
        });
    }

    _press(i) {
        const m = this._ready[i];
        if (m && !m.problem) this._send(m.text);
    }
}
