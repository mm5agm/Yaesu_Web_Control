// bank-picker.js - make or change a memory bank by ticking channels
// (Toine's scan banks, IWC #318). The user's memories are only read: nothing
// is loaded, and no memory is changed or deleted. Used by the Memory Panel
// (memories.js) and the Radio page's MEMORIES window (window-kit.js).

import { guardDialogKeys } from './memory-dialogs.js';

const sameChannel = (a, b) => a.frequencyHz === b.frequencyHz && a.mode === b.mode && (a.label || '') === (b.label || '');

/**
 * The rows to tick: the bank's own entries, ticked, then the user's memories
 * that aren't in it, unticked.
 * @returns {{ kind: 'entry'|'memory', id: number, mem: object, ticked: boolean }[]}
 */
export function pickerRows(entries, memories) {
    return [
        ...entries.map(m => ({ kind: 'entry', id: m.id, mem: m, ticked: true })),
        ...memories.filter(m => !entries.some(e => sameChannel(e, m)))
            .map(m => ({ kind: 'memory', id: m.id, mem: m, ticked: false })),
    ];
}

/** What to send: memories ticked, and bank entries unticked. */
export function pickerChanges(rows) {
    return {
        add: rows.filter(r => r.kind === 'memory' && r.ticked).map(r => r.id),
        remove: rows.filter(r => r.kind === 'entry' && !r.ticked).map(r => r.id),
    };
}

const mhz = hz => (Number(hz) / 1e6).toFixed(6).replace(/0{1,3}$/, '');

async function read(url) {
    try { const r = await fetch(url); return r.ok ? await r.json() : null; } catch { return null; }
}

function el(tag, css, text) {
    const e = document.createElement(tag);
    if (css) e.style.cssText = css;
    if (text != null) e.textContent = text;
    return e;
}

/** The list scan remembers its bank by name (BANK_KEY in list-scan.js). */
export function followRename(from, to) {
    try {
        if (localStorage.getItem('rwc.listScan.bank') === from) localStorage.setItem('rwc.listScan.bank', to);
    } catch { /* storage blocked: the scan goes back to the memory list */ }
}

/** What the window that opened the picker says afterwards. */
export function pickedText({ name, count, renamedFrom, deleted }) {
    if (deleted) return `Deleted the bank ${name}. Your memories are as they were.`;
    const n = `${count} ${count === 1 ? 'memory' : 'memories'}`;
    return renamedFrom ? `Renamed ${renamedFrom} to ${name}: ${n}.` : `Saved ${name}: ${n}.`;
}

const BTN = 'min-height:36px;padding:4px 14px;border-radius:5px;border:1px solid #666;background:#2d2d44;color:#e0e0e0;cursor:pointer;font-size:0.9rem';

/**
 * Open the tick-list.
 * @param {{ bank?: string|null }} opts  the bank to change, or none for a new one
 * @returns {Promise<{ name: string, count: number, renamedFrom?: string, deleted?: boolean }|null>}
 *          null when cancelled
 */
export async function pickBank({ bank = null } = {}) {
    const isNew = !bank;
    const [memories, entries] = await Promise.all([
        read('/api/memory'),
        isNew ? [] : read(`/api/memorybank/${encodeURIComponent(bank)}/entries`),
    ]);
    const unread = !memories || !entries;
    const rows = unread ? [] : pickerRows(entries, memories);

    return new Promise(resolve => {
        const dlg = el('dialog', 'font-family:system-ui,sans-serif;border-radius:10px;border:2px solid #555;background:#1e1e2e;color:#e0e0e0;' +
            'padding:16px 18px;max-width:480px;width:94vw;z-index:10001;box-shadow:0 10px 40px rgba(0,0,0,0.7)');
        dlg.id = 'bankPicker';
        const title = el('p', 'margin:0 0 8px;font-size:1rem;font-weight:600', isNew ? 'New bank' : `Edit bank: ${bank}`);
        title.id = 'bankPickerTitle';
        dlg.setAttribute('aria-labelledby', title.id);
        dlg.append(title);

        const name = el('input', 'width:100%;min-height:36px;padding:6px 10px;border-radius:5px;border:1px solid #666;' +
            'background:#2d2d44;color:#e0e0e0;font-size:0.95rem;margin-bottom:8px;box-sizing:border-box');
        name.type = 'text';
        name.id = 'bankPickerName';
        name.maxLength = 40;
        name.placeholder = 'Bank name';
        name.setAttribute('aria-label', 'Bank name');
        if (!isNew) name.value = bank;      // type over it to rename the bank
        if (isNew || !unread) dlg.append(name);

        dlg.append(el('p', 'margin:0 0 8px;font-size:0.85rem;color:#bbb',
            'Tick the channels to have in the bank. Your memories stay as they are.'));

        const bar = el('div', 'display:flex;align-items:center;gap:8px;margin-bottom:8px');
        const all = el('button', BTN, 'Tick all');
        const none = el('button', BTN, 'Untick all');
        const count = el('span', 'margin-left:auto;font-size:0.85rem');
        count.id = 'bankPickerCount';
        all.type = none.type = 'button';
        bar.append(all, none, count);

        const list = el('div', 'max-height:50vh;overflow:auto;border:1px solid #444;border-radius:5px');
        const boxes = [];
        for (const r of rows) {
            // The whole line is the target, for a finger.
            const line = el('label', 'display:flex;align-items:center;gap:10px;min-height:40px;padding:2px 10px;border-bottom:1px solid #333;cursor:pointer');
            const box = el('input', 'width:20px;height:20px;flex:none');
            box.type = 'checkbox';
            box.checked = r.ticked;
            box.addEventListener('change', () => { r.ticked = box.checked; changed(); });
            boxes.push(box);
            line.append(box,
                el('span', 'flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap', r.mem.label || 'No name'),
                el('span', 'font-family:monospace', mhz(r.mem.frequencyHz)),
                el('span', 'width:76px', r.mem.mode ?? ''));
            list.append(line);
        }
        if (rows.length) dlg.append(bar, list);

        // The order in the bank is the order it is scanned in.
        const order = el('label', 'display:flex;align-items:center;gap:10px;min-height:36px;margin-top:6px;cursor:pointer;font-size:0.9rem');
        const orderBox = el('input', 'width:20px;height:20px;flex:none');
        orderBox.type = 'checkbox';
        orderBox.id = 'bankPickerOrder';
        order.append(orderBox, el('span', '', 'Put the bank in frequency order'));
        if (rows.length) dlg.append(order);

        const msg = el('p', 'margin:10px 0 0;min-height:1.3em;font-size:0.9rem;color:#fc8');
        msg.id = 'bankPickerMsg';
        msg.setAttribute('role', 'alert');
        const foot = el('div', 'display:flex;justify-content:flex-end;gap:8px;margin-top:8px');
        const cancel = el('button', BTN, 'Cancel');
        const save = el('button', BTN + ';border-color:#4a9;background:#2a5a3a;color:#cfe', 'Save');
        cancel.type = save.type = 'button';
        cancel.id = 'bankPickerCancel';
        save.id = 'bankPickerSave';
        const del = el('button', BTN + ';border-color:#a55;color:#fbb;margin-right:auto', 'Delete bank');
        del.type = 'button';
        del.id = 'bankPickerDelete';
        if (!isNew && !unread) foot.append(del);
        foot.append(cancel, save);
        dlg.append(msg, foot);

        if (!rows.length) {
            msg.textContent = !unread ? 'You have no memories yet. Save some first, then make a bank from them.'
                : isNew ? 'Your memories could not be read.' : 'That bank could not be read.';
            save.disabled = true;
        }

        let replace = false, busy = false, sure = false;
        const ticked = () => rows.filter(r => r.ticked).length;
        function changed() {
            count.textContent = `${ticked()} of ${rows.length} ticked`;
            if (rows.length) msg.textContent = '';
            replace = sure = false;
            save.textContent = 'Save';
            del.textContent = 'Delete bank';
        }
        function setAll(on) {
            rows.forEach((r, i) => { r.ticked = on; boxes[i].checked = on; });
            changed();
        }
        if (rows.length) changed();
        all.addEventListener('click', () => setAll(true));
        none.addEventListener('click', () => setAll(false));
        name.addEventListener('input', changed);

        async function submit() {
            if (busy || save.disabled) return;
            const typed = name.value.trim();
            const bankName = isNew ? typed : bank;
            const renamed = !isNew && typed !== bank;
            if (!typed) { msg.textContent = 'Type a name for the bank.'; name.focus?.(); return; }
            if (!ticked()) { msg.textContent = 'Tick at least one channel.'; return; }
            busy = true;
            msg.textContent = '';
            try {
                const r = await fetch('/api/memorybank/pick', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ name: bankName, create: isNew, overwrite: replace, ...pickerChanges(rows),
                        ...(renamed && { newName: typed }), ...(orderBox.checked && { byFrequency: true }) }),
                });
                const d = await r.json().catch(() => null);
                if (r.ok) { 
                    if (renamed) followRename(bank, d?.name ?? typed);
                    finish({ name: d?.name ?? typed, count: d?.count ?? ticked(), ...(renamed && { renamedFrom: bank }) });
                    return;
                }
                if (d?.exists) {
                    // Saving over a bank takes a second press.
                    replace = true;
                    save.textContent = 'Replace it';
                    msg.textContent = `There is already a bank called ${bankName}. Press Replace it, or type another name.`;
                } else msg.textContent = d?.error ?? 'The bank was not saved.';
            } catch {
                msg.textContent = 'The bank was not saved: the app did not answer.';
            } finally { busy = false; }
        }
        // Two presses: a bank that is gone can't be got back.
        del.addEventListener('click', async () => {
            if (busy) return;
            if (!sure) {
                changed();
                sure = true;
                del.textContent = 'Yes, delete it';
                msg.textContent = `Delete the bank ${bank}? It can't be undone. Your own memories stay as they are.`;
                return;
            }
            busy = true;
            try {
                const r = await fetch(`/api/memorybank/${encodeURIComponent(bank)}`, { method: 'DELETE' });
                if (r.ok) { finish({ name: bank, count: 0, deleted: true }); return; }
                msg.textContent = 'The bank was not deleted.';
            } catch {
                msg.textContent = 'The bank was not deleted: the app did not answer.';
            } finally { busy = false; }
        });
        save.addEventListener('click', submit);
        cancel.addEventListener('click', () => finish(null));
        dlg.addEventListener('cancel', () => finish(null));
        const release = guardDialogKeys({
            onEscape: () => finish(null),
            onEnter: () => { if (document.activeElement !== name) return false; submit(); return true; },
        });
        function finish(v) { release(); dlg.close(); dlg.remove(); resolve(v); }

        document.body.appendChild(dlg);
        dlg.showModal();
        if (isNew && rows.length) name.focus?.();
    });
}
