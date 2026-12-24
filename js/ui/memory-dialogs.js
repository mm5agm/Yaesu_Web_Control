// memory-dialogs.js - the small dialogs the memory windows share: a text
// prompt, a choice, a yes/no, and a menu of large buttons. Used by the
// Memory Panel (memories.js), the Radio page's MEMORIES window
// (radio-panel/window-kit.js) and the bank tick-list (bank-picker.js).

export function esc(str) {
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

/**
 * While a dialog is open, keep key presses away from the page's shortcuts.
 * SAFETY: either app can have Space (or any key) set as the transmit key, and
 * that shortcut works with a tick box or a button focused, so ticking a
 * channel with Space would key the radio. Caught on window, in the capture
 * phase, which is before every document listener. The key still does its
 * normal job in the dialog (types, ticks, presses).
 * onEnter returns true when it has dealt with the key.
 * @returns {() => void} call it when the dialog closes
 */
export function guardDialogKeys({ onEscape, onEnter } = {}) {
    const down = e => {
        e.stopImmediatePropagation();
        if (e.key === 'Escape') { e.preventDefault(); onEscape?.(); }
        else if (e.key === 'Enter' && onEnter?.()) e.preventDefault();
    };
    const up = e => e.stopImmediatePropagation();
    window.addEventListener?.('keydown', down, true);
    window.addEventListener?.('keyup', up, true);
    return () => {
        window.removeEventListener?.('keydown', down, true);
        window.removeEventListener?.('keyup', up, true);
    };
}

// Prompt dialog (same dark style as memConfirm but with a text input).
export function memPrompt(message, defaultValue = '', maxLength = 12) {
    return new Promise(resolve => {
        const dlg = document.createElement('dialog');
        dlg.style.cssText = [
            'font-family:system-ui,sans-serif', 'border-radius:10px', 'border:2px solid #555', 'background:#1e1e2e',
            'color:#e0e0e0', 'padding:20px 24px', 'max-width:420px', 'width:90vw',
            'z-index:10001', 'box-shadow:0 10px 40px rgba(0,0,0,0.7)'
        ].join(';');
        dlg.innerHTML =
            `<p style="margin:0 0 12px;font-size:0.88rem">${esc(message)}</p>` +
            `<input type="text" maxlength="${maxLength}" value="${esc(defaultValue)}" ` +
            `style="width:100%;padding:6px 10px;border-radius:5px;border:1px solid #666;` +
            `background:#2d2d44;color:#e0e0e0;font-size:0.88rem;margin-bottom:14px;box-sizing:border-box;">` +
            `<div style="display:flex;justify-content:flex-end;gap:8px">` +
            `<button data-r="cancel" style="padding:4px 14px;border-radius:5px;border:1px solid #666;background:#2d2d44;color:#ccc;cursor:pointer;font-size:0.85rem">Cancel</button>` +
            `<button data-r="ok" style="padding:4px 14px;border-radius:5px;border:1px solid #4a9;background:#2a5a3a;color:#cfe;cursor:pointer;font-size:0.85rem">OK</button>` +
            `</div>`;
        document.body.appendChild(dlg);
        dlg.showModal();
        const input = dlg.querySelector('input');
        input.focus();
        input.select();
        function finish(v) { release(); dlg.close(); dlg.remove(); resolve(v); }
        dlg.querySelector('[data-r="ok"]').addEventListener('click', () => finish(input.value));
        dlg.querySelector('[data-r="cancel"]').addEventListener('click', () => finish(null));
        dlg.addEventListener('cancel', () => finish(null));
        const release = guardDialogKeys({
            onEscape: () => finish(null),
            onEnter: () => { if (document.activeElement !== input) return false; finish(input.value); return true; },
        });
    });
}

export const MODES = ['LSB','USB','CW-U','CW-L','AM','AM-N','FM','FM-N','RTTY-L','RTTY-U','DATA-L','DATA-U','DATA-FM','DATA-FM-N','PSK'];

// Select dialog — like memPrompt but with a <select>.
export function memSelect(message, currentValue, choices = MODES) {
    return new Promise(resolve => {
        const dlg = document.createElement('dialog');
        dlg.style.cssText = [
            'font-family:system-ui,sans-serif', 'border-radius:10px', 'border:2px solid #555', 'background:#1e1e2e',
            'color:#e0e0e0', 'padding:20px 24px', 'max-width:320px', 'width:90vw',
            'z-index:10001', 'box-shadow:0 10px 40px rgba(0,0,0,0.7)'
        ].join(';');
        const opts = choices.map(m =>
            `<option value="${esc(m)}"${m === currentValue ? ' selected' : ''}>${esc(m)}</option>`
        ).join('');
        dlg.innerHTML =
            `<p style="margin:0 0 12px;font-size:0.88rem">${esc(message)}</p>` +
            `<select style="width:100%;padding:6px 10px;border-radius:5px;border:1px solid #666;` +
            `background:#2d2d44;color:#e0e0e0;font-size:0.88rem;margin-bottom:14px;box-sizing:border-box;">${opts}</select>` +
            `<div style="display:flex;justify-content:flex-end;gap:8px">` +
            `<button data-r="cancel" style="padding:4px 14px;border-radius:5px;border:1px solid #666;background:#2d2d44;color:#ccc;cursor:pointer;font-size:0.85rem">Cancel</button>` +
            `<button data-r="ok" style="padding:4px 14px;border-radius:5px;border:1px solid #4a9;background:#2a5a3a;color:#cfe;cursor:pointer;font-size:0.85rem">OK</button>` +
            `</div>`;
        document.body.appendChild(dlg);
        dlg.showModal();
        const sel = dlg.querySelector('select');
        sel.focus();
        function finish(v) { release(); dlg.close(); dlg.remove(); resolve(v); }
        dlg.querySelector('[data-r="ok"]').addEventListener('click', () => finish(sel.value));
        dlg.querySelector('[data-r="cancel"]').addEventListener('click', () => finish(null));
        dlg.addEventListener('cancel', () => finish(null));
        const release = guardDialogKeys({ onEscape: () => finish(null) });
    });
}

// Replaces native confirm() to avoid the "localhost:8080 says" browser header.
export function memConfirm(message) {
    return new Promise(resolve => {
        const dlg = document.createElement('dialog');
        dlg.style.cssText = [
            'font-family:system-ui,sans-serif', 'border-radius:10px', 'border:2px solid #555', 'background:#1e1e2e',
            'color:#e0e0e0', 'padding:20px 24px', 'max-width:420px', 'width:90vw',
            'z-index:10001', 'box-shadow:0 10px 40px rgba(0,0,0,0.7)'
        ].join(';');
        dlg.innerHTML =
            `<p style="margin:0 0 18px;white-space:pre-wrap;font-size:0.88rem;line-height:1.5">${
                esc(message)
            }</p>` +
            `<div style="display:flex;justify-content:flex-end;gap:8px">` +
            `<button data-r="0" style="padding:4px 14px;border-radius:5px;border:1px solid #666;background:#2d2d44;color:#ccc;cursor:pointer;font-size:0.85rem">Cancel</button>` +
            `<button data-r="1" style="padding:4px 14px;border-radius:5px;border:1px solid #4a9;background:#2a5a3a;color:#cfe;cursor:pointer;font-size:0.85rem">OK</button>` +
            `</div>`;
        document.body.appendChild(dlg);
        dlg.showModal();
        function finish(v) { release(); dlg.close(); dlg.remove(); resolve(v); }
        dlg.querySelectorAll('button').forEach(b =>
            b.addEventListener('click', () => finish(b.dataset.r === '1')));
        dlg.addEventListener('cancel', () => finish(false));
        const release = guardDialogKeys({ onEscape: () => finish(false) });
    });
}

/**
 * A menu of large buttons, for a finger as well as a mouse.
 * @param {{ value: string, label: string, danger?: boolean }[]} items
 * @returns {Promise<string|null>} the value pressed, or null
 */
export function memMenu(title, items) {
    return new Promise(resolve => {
        const dlg = document.createElement('dialog');
        dlg.className = 'mem-menu';
        dlg.style.cssText = [
            'font-family:system-ui,sans-serif', 'border-radius:10px', 'border:2px solid #555', 'background:#1e1e2e',
            'color:#e0e0e0', 'padding:16px 18px', 'max-width:320px', 'width:90vw',
            'z-index:10001', 'box-shadow:0 10px 40px rgba(0,0,0,0.7)'
        ].join(';');
        const p = document.createElement('p');
        p.style.cssText = 'margin:0 0 10px;font-size:0.95rem;font-weight:600';
        p.textContent = title;
        dlg.append(p);
        for (const it of [...items, { value: null, label: 'Cancel' }]) {
            const b = document.createElement('button');
            b.type = 'button';
            if (it.value !== null) b.dataset.act = it.value;
            b.textContent = it.label;
            b.style.cssText = 'display:block;width:100%;min-height:40px;margin-top:6px;padding:6px 12px;border-radius:5px;' +
                `border:1px solid #666;background:#2d2d44;color:${it.danger ? '#f88' : '#e0e0e0'};cursor:pointer;font-size:0.95rem;text-align:left`;
            b.addEventListener('click', () => finish(it.value));
            dlg.append(b);
        }
        dlg.addEventListener('cancel', () => finish(null));
        const release = guardDialogKeys({ onEscape: () => finish(null) });
        function finish(v) { release(); dlg.close(); dlg.remove(); resolve(v); }
        document.body.appendChild(dlg);
        dlg.showModal();
    });
}

/**
 * The mode to change a memory to, or null. A mode this list doesn't have
 * (C4FM, say) is offered too, so OK never changes it by accident.
 */
// C4FM is offered only on the radios that have it, so a memory can't be given
// a mode the radio would take for something else (it shares PSK's CAT code).
export function pickMode(current) {
    const model = globalThis.window?._radioModel;
    const modes = model === 'FT-991A' ? [...MODES, 'C4FM']
        : model === 'FTX-1' ? [...MODES, 'C4FM-DN', 'C4FM-VW'] : MODES;
    return memSelect('Change mode:', current,
        !current || modes.includes(current) ? modes : [current, ...modes]);
}
