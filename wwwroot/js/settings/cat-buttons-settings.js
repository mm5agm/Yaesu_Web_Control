// cat-buttons-settings.js - the CAT Buttons card on Settings: 24 rows, each a
// name and the CAT commands that button sends (Bruce VK2RT, 2026-12-22). The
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
        const cmdCol = document.createElement('div');
        cmdCol.className = 'col-12 col-md-9';
        const cmds = document.createElement('textarea');
        cmds.className = 'form-control form-control-sm font-monospace';
        cmds.rows = 1;
        cmds.spellcheck = false;
        cmds.autocomplete = 'off';
        cmds.placeholder = i === 1 ? 'NR01;RF02;\n20m: FA014090000;' : '';
        cmds.setAttribute('aria-label', 'CAT button ' + i + ' commands');
        cmdCol.append(cmds);
        r.append(nameCol, cmdCol);
        rowsEl.append(r);
        rows.push({ name, cmds });
    }
    const grow = t => { t.rows = Math.min(6, Math.max(1, t.value.split('\n').length)); };
    for (const r of rows) r.cmds.addEventListener('input', () => grow(r.cmds));

    function show(buttons) {
        rows.forEach((r, i) => {
            const b = buttons[i];
            r.name.value = b ? b.name : '';
            r.cmds.value = b ? b.commands : '';
            grow(r.cmds);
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
        const body = rows.map(r => ({ name: r.name.value, commands: r.cmds.value }));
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
