// cat-buttons-settings.js - the CAT Buttons card on Settings: 24 rows, each a
// name, the CAT commands that button sends, and the second commands it sends
// on Shift+click, right-click or a long press (Bruce VK2RT, 2026-12-22). The
// boxes are not part of the Settings form: SAVE CAT BUTTONS puts them to
// /api/cat-buttons, which refuses the lot, naming each problem, if any button
// has a command that could transmit or write a memory.
(function () {
    'use strict';
    const MAX = 24;
    const rowsEl = document.getElementById('catButtonsRows');
    const saveBtn = document.getElementById('catButtonsSave');
    const status = document.getElementById('catButtonsStatus');
    if (!rowsEl || !saveBtn) return;

    const rows = [];
    for (let i = 1; i <= MAX; i++) {
        const r = document.createElement('div');
        r.className = 'row g-2 align-items-start';
        const nameCol = document.createElement('div');
        nameCol.className = 'col-12 col-md-3';
        const name = document.createElement('input');
        name.type = 'text';
        name.className = 'form-control form-control-sm';
        name.maxLength = 24;
        name.placeholder = 'Button ' + i;
        name.setAttribute('aria-label', 'CAT button ' + i + ' name');
        // Enter here would submit the Settings form around the card.
        name.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });
        nameCol.append(name);
        const box = (cols, label, placeholder) => {
            const col = document.createElement('div');
            col.className = cols;
            const t = document.createElement('textarea');
            t.className = 'form-control form-control-sm font-monospace';
            t.rows = 1;
            t.spellcheck = false;
            t.autocomplete = 'off';
            t.placeholder = placeholder;
            t.setAttribute('aria-label', 'CAT button ' + i + ' ' + label);
            col.append(t);
            return [col, t];
        };
        const [cmdCol, cmds] = box('col-12 col-md-5', 'commands', i === 1 ? 'NR01;RF02;\n20m: FA014090000;' : '');
        const [secondCol, second] = box('col-12 col-md-4', 'second commands', i === 1 ? 'Second (optional): NR00;' : '');
        r.append(nameCol, cmdCol, secondCol);
        rowsEl.append(r);
        rows.push({ name, cmds, second });
    }
    const grow = t => { t.rows = Math.min(6, Math.max(1, t.value.split('\n').length)); };
    for (const r of rows) for (const t of [r.cmds, r.second]) t.addEventListener('input', () => grow(t));

    function show(buttons) {
        rows.forEach((r, i) => {
            const b = buttons[i];
            r.name.value = b ? b.name : '';
            r.cmds.value = b ? b.commands : '';
            r.second.value = b ? b.second || '' : '';
            grow(r.cmds);
            grow(r.second);
        });
    }

    function say(text, bad) {
        status.textContent = text;
        status.className = 'ms-2 small ' + (bad ? 'text-danger' : 'text-success');
    }

    fetch('/api/cat-buttons')
        .then(r => (r.ok ? r.json() : Promise.reject(r.status)))
        .then(got => show(got.buttons || []))
        .catch(() => say('Could not read the CAT buttons.', true));

    saveBtn.addEventListener('click', async () => {
        const body = rows.map(r => ({ name: r.name.value, commands: r.cmds.value, second: r.second.value }));
        saveBtn.disabled = true;
        say('Saving…', false);
        try {
            const r = await fetch('/api/cat-buttons', {
                method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body),
            });
            const got = await r.json().catch(() => ({}));
            if (r.ok) {
                show(got.buttons || []);
                say('CAT buttons saved.', false);
                // Any open CAT BUTTONS window reads them again (core cat-buttons.js CHANNEL).
                try { const c = new BroadcastChannel('rwc-cat-buttons'); c.postMessage('saved'); c.close(); } catch { /* not supported */ }
            } else {
                say((got.errors && got.errors.length ? got.errors.join(' ') : got.error) || 'Not saved.', true);
            }
        } catch {
            say('YWC did not answer: not saved.', true);
        } finally {
            saveBtn.disabled = false;
        }
    });
})();
