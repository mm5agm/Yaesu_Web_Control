// cat-buttons-settings.js - the CAT Buttons card on Settings, shared by both
// apps: a row for each button, with a name, the commands it sends, and the
// second commands it sends on Shift+click, right-click or a long press (Bruce
// VK2RT, 2026-12-22). Above the rows are the banks (YWC D#759): with a bank
// chosen, a tick on each row says whether that button is in it. The boxes are
// not part of the Settings form: SAVE CAT BUTTONS puts them to
// /api/cat-buttons, which refuses the lot, naming each problem, if any button
// has a command that could transmit or write a memory.
//
// The page gives #catButtonsBanks, #catButtonsRows, #catButtonsSave and
// #catButtonsStatus. data-example and data-example-second on the rows element
// are the placeholders of the first row. How many rows there are comes from
// the server's `max`.
(function () {
    'use strict';
    const banksEl = document.getElementById('catButtonsBanks');
    const rowsEl = document.getElementById('catButtonsRows');
    const saveBtn = document.getElementById('catButtonsSave');
    const status = document.getElementById('catButtonsStatus');
    if (!banksEl || !rowsEl || !saveBtn || !status) return;

    // The same key as core cat-buttons.js BANK_KEY and CHANNEL.
    const BANK_KEY = 'rwc.catButtons.bank';
    const CHANNEL = 'rwc-cat-buttons';
    const MAX_BANK_NAME = 24;

    const rows = [];
    let banks = [];             // every bank on the card, saved or not
    let bank = '';              // the one the ticks are for, '' for none
    let savedAs = new Map();    // bank name now -> its name when last saved

    const make = (tag, cls, text) => {
        const e = document.createElement(tag);
        if (cls) e.className = cls;
        if (text) e.textContent = text;
        return e;
    };
    // Enter in a text box would submit the Settings form around the card.
    const noSubmit = (input, then) => input.addEventListener('keydown', e => {
        if (e.key === 'Enter') { e.preventDefault(); then?.(); }
    });

    function say(text, bad) {
        status.textContent = text;
        status.className = 'ms-2 small ' + (bad ? 'text-danger' : 'text-success');
    }

    // ── The banks ──────────────────────────────────────────────────────────
    const bankSel = make('select', 'form-select form-select-sm w-auto');
    bankSel.id = 'catButtonsBank';
    const bankName = make('input', 'form-control form-control-sm w-auto');
    bankName.type = 'text';
    bankName.id = 'catButtonsBankName';
    bankName.maxLength = MAX_BANK_NAME;
    bankName.placeholder = 'Bank name';
    bankName.setAttribute('aria-label', 'Name for a new bank, or a new name for this one');
    const bankKey = (id, text, title, fn) => {
        const b = make('button', 'btn btn-sm btn-outline-secondary', text);
        b.type = 'button';
        b.id = id;
        b.title = title;
        b.addEventListener('click', fn);
        return b;
    };
    const newKey = bankKey('catButtonsBankNew', 'New bank', 'Make a bank with the name in the box', newBank);
    const renameKey = bankKey('catButtonsBankRename', 'Rename', 'Give this bank the name in the box', renameBank);
    const deleteKey = bankKey('catButtonsBankDelete', 'Delete bank', 'Delete this bank. Its buttons stay', deleteBank);
    const bankLabel = make('label', 'small', 'Bank');
    bankLabel.htmlFor = bankSel.id;
    const bankSay = make('div', 'small mt-1');
    bankSay.setAttribute('role', 'status');
    const bankLine = make('div', 'd-flex flex-wrap align-items-center gap-2');
    bankLine.append(bankLabel, bankSel, bankName, newKey, renameKey, deleteKey);
    banksEl.append(bankLine, bankSay);
    noSubmit(bankName, newBank);
    bankSel.addEventListener('change', () => { bank = bankSel.value; bankSay.textContent = ''; drawBanks(); });

    const same = (a, b) => a.toLowerCase() === b.toLowerCase();

    function drawBanks() {
        banks.sort((a, b) => a.localeCompare(b, undefined, { sensitivity: 'base' }));
        if (!banks.includes(bank)) bank = '';
        const none = make('option', '', banks.length ? 'Choose a bank…' : 'No banks yet');
        none.value = '';
        bankSel.replaceChildren(none, ...banks.map(n => {
            const o = make('option', '', n);
            o.value = n;
            return o;
        }));
        bankSel.value = bank;
        renameKey.disabled = deleteKey.disabled = !bank;
        for (const r of rows) {
            r.tickBox.classList.toggle('d-none', !bank);
            r.tick.checked = !!bank && r.banks.has(bank);
            r.tick.setAttribute('aria-label', `CAT button ${r.n} is in bank ${bank}`);
        }
    }

    /** The name in the box if a bank may have it, else null with the reason shown. */
    function typedName(besides) {
        const name = bankName.value.trim();
        const why = !name ? 'Type a name for the bank in the box first.'
            : same(name, 'All') ? 'A bank can\'t be called All: that is the choice that shows every button.'
                : banks.some(b => b !== besides && same(b, name)) ? `There is already a bank called ${name}.` : '';
        bankSay.textContent = why;
        if (why) { bankName.focus(); return null; }
        bankName.value = '';
        return name;
    }

    function newBank() {
        const name = typedName();
        if (!name) return;
        banks.push(name);
        bank = name;
        drawBanks();
        bankSay.textContent = `Tick the buttons to have in ${name}, then press Save CAT buttons.`;
    }

    function renameBank() {
        const was = bank, name = was && typedName(was);
        if (!name) return;
        banks = banks.map(b => (b === was ? name : b));
        for (const r of rows) if (r.banks.delete(was)) r.banks.add(name);
        if (savedAs.has(was)) { const old = savedAs.get(was); savedAs.delete(was); savedAs.set(name, old); }
        bank = name;
        drawBanks();
        bankSay.textContent = `${was} is now ${name}. Press Save CAT buttons to keep that.`;
    }

    function deleteBank() {
        const was = bank;
        if (!was) return;
        banks = banks.filter(b => b !== was);
        for (const r of rows) r.banks.delete(was);
        savedAs.delete(was);
        bank = '';
        drawBanks();
        bankSay.textContent = `${was} is deleted once you press Save CAT buttons. Its buttons stay.`;
    }

    // ── The rows ───────────────────────────────────────────────────────────
    const grow = t => { t.rows = Math.min(6, Math.max(1, t.value.split('\n').length)); };

    function addRow(i) {
        const r = make('div', 'row g-2 align-items-start');
        const nameCol = make('div', 'col-12 col-md-3');
        const group = make('div', 'input-group input-group-sm');
        const tickBox = make('div', 'input-group-text d-none');
        const tick = make('input', 'form-check-input mt-0');
        tick.type = 'checkbox';
        tickBox.append(tick);
        const name = make('input', 'form-control form-control-sm');
        name.type = 'text';
        name.maxLength = 24;
        name.placeholder = 'Button ' + i;
        name.setAttribute('aria-label', 'CAT button ' + i + ' name');
        noSubmit(name);
        noSubmit(tick);
        group.append(tickBox, name);
        nameCol.append(group);
        const box = (cols, label, placeholder) => {
            const col = make('div', cols);
            const t = make('textarea', 'form-control form-control-sm font-monospace');
            t.rows = 1;
            t.spellcheck = false;
            t.autocomplete = 'off';
            t.placeholder = placeholder || '';
            t.setAttribute('aria-label', 'CAT button ' + i + ' ' + label);
            t.addEventListener('input', () => grow(t));
            col.append(t);
            return [col, t];
        };
        const [cmdCol, cmds] = box('col-12 col-md-5', 'commands', i === 1 ? rowsEl.dataset.example : '');
        const [secondCol, second] = box('col-12 col-md-4', 'second commands', i === 1 ? rowsEl.dataset.exampleSecond : '');
        r.append(nameCol, cmdCol, secondCol);
        rowsEl.append(r);
        const row = { n: i, name, cmds, second, tick, tickBox, banks: new Set() };
        tick.addEventListener('change', () => { if (tick.checked) row.banks.add(bank); else row.banks.delete(bank); });
        rows.push(row);
    }

    function show(got) {
        const buttons = got.buttons || [];
        for (let i = rows.length + 1; i <= Math.max(got.max || 0, buttons.length); i++) addRow(i);
        rows.forEach((r, i) => {
            const b = buttons[i];
            r.name.value = b ? b.name : '';
            r.cmds.value = b ? b.commands : '';
            r.second.value = b ? b.second || '' : '';
            r.banks = new Set(b?.banks ?? []);
            grow(r.cmds);
            grow(r.second);
        });
        banks = [...(got.banks || [])];
        savedAs = new Map(banks.map(b => [b, b]));
        drawBanks();
    }

    /** A renamed bank stays the one the CAT BUTTONS window shows. */
    function followRename(renames, saved) {
        try {
            const kept = localStorage.getItem(BANK_KEY);
            const now = [...renames].find(([name, old]) => old === kept && name !== old && saved.includes(name));
            if (now) localStorage.setItem(BANK_KEY, now[0]);
        } catch { /* storage blocked */ }
    }

    // Nothing to save until the buttons there are have been read: saving empty
    // rows would delete them all.
    saveBtn.disabled = true;
    fetch('/api/cat-buttons')
        .then(r => (r.ok ? r.json() : Promise.reject(r.status)))
        .then(got => { show(got); saveBtn.disabled = false; })
        .catch(() => say('Could not read the CAT buttons. Reload this page to try again.', true));

    saveBtn.addEventListener('click', async () => {
        const body = rows.map(r => ({ name: r.name.value, commands: r.cmds.value, second: r.second.value, banks: [...r.banks] }));
        const had = banks, renames = savedAs;
        saveBtn.disabled = true;
        say('Saving…', false);
        try {
            const r = await fetch('/api/cat-buttons', {
                method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body),
            });
            const got = await r.json().catch(() => ({}));
            if (r.ok) {
                show(got);
                const empty = had.filter(b => !banks.some(k => same(k, b)));
                bankSay.textContent = '';
                say('CAT buttons saved.' + (empty.length ? ` Not kept, as no button is in it: ${empty.join(', ')}.` : ''), false);
                followRename(renames, banks);
                // Any open CAT BUTTONS window reads them again.
                try { const c = new BroadcastChannel(CHANNEL); c.postMessage('saved'); c.close(); } catch { /* not supported */ }
            } else {
                say((got.errors && got.errors.length ? got.errors.join(' ') : got.error) || 'Not saved.', true);
            }
        } catch {
            say('No answer from the program: not saved.', true);
        } finally {
            saveBtn.disabled = false;
        }
    });
})();
