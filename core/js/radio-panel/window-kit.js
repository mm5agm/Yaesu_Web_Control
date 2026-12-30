// window-kit.js - the parts of the radio panel's windows that are the same in
// every app: framed pages, browser windows of their own (⇱), memories and
// banks, the DX watch list, the frequency keypad and meter bars.
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Each app says which windows it has and fills the radio's own panels itself
// (radio-panel-yaesu-windows.js, radio-panel-icom-windows.js); what is here
// talks only to the apps' shared HTTP API (/api/memory, /api/memorybank,
// /api/dxcluster/watched, /api/cat/frequency) and to panel-windows.js.
//
// `kit` is { windows, shows }: windows is the panel's windows API
// (panel-windows.js, or the stand-in on a /RadioWindow page), and shows maps
// 'group/panel' to fn(shown), which the app calls from its onShow.

import { PopoutHost } from '../popout/popout.js';
import * as listScan from '../ui/list-scan.js';
import { pickBank, pickedText } from '../ui/bank-picker.js';
import { memConfirm, memMenu, memPrompt, pickMode } from '../ui/memory-dialogs.js';

export const num = v => { const n = Number(v); return Number.isFinite(n) ? n : 0; };
export const on = v => v === true || v === 'true' || v === 1 || (typeof v === 'string' && v !== '' && v !== '0' && v !== 'false');

export function h(tag, cls, text) {
    const el = document.createElement(tag);
    if (cls) el.className = cls;
    if (text != null) el.textContent = text;
    return el;
}
export function key(label, onClick, cls = '') {
    const b = h('button', 'rp-wkey' + (cls ? ' ' + cls : ''), label);
    b.type = 'button';
    b.addEventListener('click', onClick);
    return b;
}
export function note(el, text) { el.append(h('div', 'rp-wnote', text)); }

/** A label and its value on one line; returns the value's element. */
export function row(body, label) {
    const out = h('span', 'rp-wval', '--');
    const r = h('div', 'rp-wrow');
    r.append(h('span', 'rp-wlabel', label), out);
    body.append(r);
    return out;
}
/**
 * The mouse wheel over `el` calls step(+1) for a notch up and step(-1) for a
 * notch down, as a value's + / - keys do - at most once every 60 ms, so a
 * trackpad's burst of events doesn't flood the radio.
 */
export function wheelSteps(el, step) {
    let last = 0;
    el.title = (el.title ? el.title + '. ' : '') + 'Mouse wheel to change';
    el.addEventListener('wheel', e => {
        e.preventDefault();
        const now = Date.now();
        if (now - last < 60 || !e.deltaY) return;
        last = now;
        step(e.deltaY < 0 ? 1 : -1);
    }, { passive: false });
}
/** A line of keys: list is [label, onClick, cls?]; returns the line. */
export function keys(body, list) {
    const b = h('div', 'rp-wbtns');
    for (const [label, fn, cls] of list) b.append(key(label, fn, cls));
    body.append(b);
    return b;
}

export async function getJson(url) {
    try { const r = await fetch(url); return r.ok ? await r.json() : null; } catch { return null; }
}

export function mhzText(hz) {
    const f = num(hz) / 1e6;
    return f.toFixed(f >= 10 ? 4 : 5).replace(/0+$/, '').replace(/\.$/, '.0');
}

// ---- framed pages ----------------------------------------------------------
// The pop-out pages' own window controls mean nothing in a frame: the panel
// window has its own title, close and tear-off. embedCss is the app's list.
//
// url may be a function, read each time the panel is shown; reload() re-reads
// it for a page that follows the selected receiver.
export function framed(kit, g, p, url, title, { allow, embedCss } = {}) {
    const body = kit.windows.slot(g, p);
    if (!body) return null;
    body.classList.add('flush');
    const f = h('iframe', 'rp-wframe');
    f.title = title;
    if (allow) f.allow = allow;
    const urlNow = () => (typeof url === 'function' ? url() : url);
    f.addEventListener('load', () => {
        try {
            const doc = f.contentDocument;
            if (!embedCss || !doc?.head || doc.getElementById('rp-embed-css')) return;
            const st = doc.createElement('style');
            st.id = 'rp-embed-css';
            st.textContent = embedCss;
            doc.head.append(st);
        } catch { /* not same-origin: leave it as it is */ }
    });
    body.append(f);
    // Loaded the first time the panel is shown, not with the page.
    kit.shows[g + '/' + p] = shown => { if (shown && !f.getAttribute('src')) f.src = urlNow(); };
    return {
        reload() {
            const u = urlNow();
            if (f.getAttribute('src') && f.getAttribute('src') !== u) f.src = u;
        },
    };
}

// ---- browser windows of their own (⇱) ----------------------------------------
// While one is open its panel is off the board, so the page is not running
// twice. A pop-out already open from Classic says so when this page starts,
// and takes its panel off here too. A group marked popout opens whole, at
// /RadioWindow?g=<id>, the same way. Returns 'g' / 'g/p' -> PopoutHost.
export function windowPopouts(kit, groups) {
    const { windows } = kit;
    const popouts = {};
    for (const g of groups) {
        if (g.popout) {
            popouts[g.id] = new PopoutHost({
                name: 'radio-win-' + g.id,
                url: '/RadioWindow?g=' + g.id,
                defaultSize: g.popout,
                // Out of the board whole, torn-off panels included (Colin,
                // 2026-10-15); REATTACH brings them all back in the window.
                onChange: open => {
                    if (!open) return;
                    windows.close(g.id);
                    for (const p of g.panels) windows.closePanel(g.id, p.id);
                },
                onReattach: () => windows.open(g.id),
            }).start();
        }
        for (const p of g.panels) {
            // In a group that pops out whole (CW, RTTY), a panel's ⇱ does that
            // too: the reader alone, without its keyer and send, is half a job.
            if (!p.popout || g.popout) continue;
            popouts[g.id + '/' + p.id] = new PopoutHost({
                name: p.popout.name,
                url: p.popout.url,
                defaultSize: p.popout.size,
                onChange: open => { if (open) windows.closePanel(g.id, p.id); },
                onReattach: () => windows.showPanel(g.id, p.id),
            }).start();
        }
    }
    return popouts;
}

/**
 * A launcher key, with pop-outs in mind. A window that is out whole is
 * brought to the front, not drawn on the board as well; panels that are out
 * on their own stay out when the rest of their window opens. Returns true if
 * it dealt with the key, false to let the board open the window as usual.
 */
export function launchWithPopouts(popouts, windows, g) {
    const whole = popouts[g];
    if (whole?.isOpen) { whole.focus(); return true; }
    const out = Object.keys(popouts).filter(k => k.startsWith(g + '/') && popouts[k].isOpen);
    if (!out.length) return false;
    windows.open(g);
    for (const k of out) windows.closePanel(g, k.slice(g.length + 1));
    return true;
}

/** A panel's ⇱ key, or a group's (p null): open its browser window. */
export function openPopout(popouts, g, p) {
    const host = (p && popouts[g + '/' + p]) || popouts[g];
    if (host && !host.open()) alert('The browser blocked the window. Allow pop-ups for this page and press the key again.');
}

// ---- meter bars ----------------------------------------------------------------
/** Bars in a panel body: add(id, label, tx), set(id, fraction, text). */
export function meterBars(body) {
    const bars = {};
    return {
        add(id, label, tx) {
            const el = h('div', 'rp-wbar' + (tx ? ' tx' : ''));
            const track = h('div', 'track'), fill = h('div', 'fill'), txt = h('span', 'txt', '--');
            track.append(fill);
            el.append(h('span', 'lbl', label), track, txt);
            el.dataset.meter = id;
            body.append(el);
            bars[id] = { fill, txt };
        },
        set(id, frac, text) {
            const b = bars[id];
            if (!b) return;
            b.fill.style.width = (Math.max(0, Math.min(1, frac)) * 100).toFixed(1) + '%';
            b.txt.textContent = text;
        },
    };
}

// ---- memories ----------------------------------------------------------------
/**
 * The memories window: bank, channel tiles, scan, save. Panels mem/memBank,
 * mem/memTiles, mem/memScan and mem/memRadio.
 * @param {object} ctx  { post, selected(), freq(vfo), dual, appShort }  appShort: 'YWC' / 'IWC'
 * @returns {{ mark() }}  mark: light the tile the selected VFO sits on
 */
export function memoriesWindow(kit, ctx) {
    const STARTER = '__starter__';
    const slot = (g, p) => kit.windows.slot(g, p);
    const bankBody = slot('mem', 'memBank');
    const sel = h('select', 'rp-wselect');
    const loadBtn = key('LOAD', () => loadBank());
    const saveBtn = key('SAVE TO BANK', () => saveBank());
    saveBtn.title = 'Write the memories you have now over the chosen bank';
    const IDLE = 'LOAD replaces the memories you have now with the bank. SAVE TO BANK writes them over the bank.';
    const bankMsg = h('div', 'rp-wnote', IDLE);
    const bb = h('div', 'rp-wbtns');
    // Tick channels into a bank: nothing is loaded and the memories stay put.
    const newBtn = key('NEW BANK…', () => tickBank(null));
    newBtn.title = 'Make a bank by ticking the memories to put in it. Your memories stay as they are';
    const editBtn = key('EDIT BANK…', () => {
        if (!sel.value || sel.value === STARTER) { bankMsg.textContent = 'Choose a saved bank first.'; return; }
        tickBank(sel.value);
    });
    editBtn.title = 'Change what is in the chosen bank, its name or its order, or delete it, without loading it';
    bb.append(loadBtn, saveBtn, newBtn, editBtn);
    bankBody.append(sel, bb, bankMsg);

    const tilesBody = slot('mem', 'memTiles');
    const tiles = h('div', 'rp-wtiles');
    // CHANGE, then a channel: the right-click menu for a finger.
    const TILE_TITLE = 'Tune the selected receiver here. Right-click to rename it, change its mode, add it to a bank or delete it';
    let changing = false;
    const changeBtn = key('CHANGE…', () => setChanging(!changing));
    changeBtn.title = 'Press this, then a channel, to rename it, change its mode, add it to a bank or delete it';
    changeBtn.setAttribute('aria-pressed', 'false');
    const tileMsg = h('div', 'rp-wnote', '');
    tileMsg.setAttribute('role', 'status');
    const tb = h('div', 'rp-wbtns');
    tb.append(changeBtn);
    tilesBody.append(tb, tileMsg, tiles);
    function setChanging(on) {
        changing = on;
        changeBtn.classList.toggle('on', on);
        changeBtn.setAttribute('aria-pressed', String(on));
        tileMsg.textContent = on ? 'Press the channel to change. Press CHANGE… again to stop.' : '';
    }

    const saveBody = slot('mem', 'memRadio');
    const saveMsg = h('div', 'rp-wnote', '');
    const sb = h('div', 'rp-wbtns');
    sb.append(key(ctx.dual ? 'SAVE MAIN' : 'SAVE VFO-A', () => saveVfo('A')),
              key(ctx.dual ? 'SAVE SUB' : 'SAVE VFO-B', () => saveVfo('B')));
    const edit = key('EDIT…', () => window.open('/Memories', '_blank', 'noopener'));
    // The radio's own channels: the same four actions, with the same names, as
    // the Memories page and the Classic panel. Each takes two presses.
    const radioKeys = [
        ['import', 'IMPORT (REPLACE)', 'Read the radio\'s channels and replace all your memories with them', 'Press again to replace all your memories with the radio\'s channels.', () => radioCall('import-radio', { mode: 'replace' })],
        ['merge', 'IMPORT (ADD)', 'Read the radio\'s channels and add them to your memories', 'Press again to add the radio\'s channels to your memories.', () => radioCall('import-radio', { mode: 'merge' })],
        ['export', 'EXPORT TO RADIO', 'Write your memories to the radio, each to its own channel, overwriting what is there', 'Press again to write your memories over the radio\'s channels.', () => radioCall('export-radio')],
        ['exportAdd', 'EXPORT TO RADIO (ADD)', 'Write your memories only into the radio\'s empty channels', 'Press again to write your memories into the radio\'s empty channels.', () => radioCall('export-radio-add')],
    ].map(([id, label, title, ask, run]) => {
        const b = key(label, () => { if (arm(id, b, 'SURE? ' + label, ask, radioMsg)) { disarm(); run(); } });
        b.title = title;
        b.dataset.label = label;
        b.dataset.act = id;
        return b;
    });
    const rb = h('div', 'rp-wbtns');
    rb.append(...radioKeys);
    const radioMsg = h('div', 'rp-wnote', '');
    saveBody.append(sb, saveMsg, rb, radioMsg, edit);

    // M▸SCAN: the app tunes to each memory in the list, or in a saved bank
    // scanned without loading it (Bruce VK2RT), in turn and stops on the first
    // with a signal (list-scan.js). Its settings have a panel of their own
    // (Toine, IWC D#318); the main display's M▸SCAN key uses them too.
    const scanBody = slot('mem', 'memScan');
    let scanning = false, unwatch = null;
    const scanKey = key('START SCAN', () => scanCall());
    const scanMsg = h('div', 'rp-wnote', '');
    scanMsg.setAttribute('role', 'status');
    const choice = (label, aria) => {
        const s = h('select', 'rp-wselect');
        s.setAttribute('aria-label', aria);
        const box = h('div', 'rp-wchoice');
        box.append(h('span', 'rp-wlabel', label), s);
        return { sel: s, box };
    };
    const scanSource = choice('WHAT TO SCAN', 'What to scan: the memory list or a saved bank');
    const scanLevel = choice('WHEN TO STOP', 'When the scan stops');
    const listListen = choice('LISTEN FOR', 'How long the scan listens on each memory');
    const listResume = choice('ON A SIGNAL', 'What the scan does on a signal');
    const scanParts = [scanSource, scanLevel, listListen, listResume];
    const showScan = on => {
        scanning = on;
        scanKey.textContent = on ? 'STOP SCAN' : 'START SCAN';
        scanKey.title = on ? 'Stop the scan' : 'Tune to each memory in turn and stop on a signal. It only receives';
        scanKey.classList.toggle('on', on);
    };
    const watch = () => {
        if (unwatch) unwatch();
        unwatch = listScan.watchScan(st => {
            if (!st) return;
            showScan(!!st.scanning);
            const text = listScan.statusText(st);
            if (text) scanMsg.textContent = text;
        });
    };
    showScan(false);
    scanKey.hidden = true;
    for (const c of scanParts) c.box.hidden = true;
    scanBody.append(scanKey, scanMsg, ...scanParts.map(c => c.box));
    listScan.onScanStarted(() => { showScan(true); watch(); });   // by the main display's keys
    // Hide what this radio can't do (no memory CAT commands, or no writes yet).
    getJson('/api/memory/radio-support').then(async s => {
        if (!s) return;                       // an app without the call: show them all
        for (const b of radioKeys) {
            const isImport = b.dataset.act === 'import' || b.dataset.act === 'merge';
            b.hidden = isImport ? !s.canImport : !s.canExport;
        }
        if (!s.canImport) radioMsg.textContent = "This radio's memory channels can't be read or written over CAT.";
        if (!s.canScan) { scanMsg.textContent = "Your memories can't be scanned on this radio."; return; }
        scanKey.hidden = false;
        listScan.fillStops(scanLevel.sel, s);
        listScan.fillListen(listListen.sel, s);
        listScan.fillListResume(listResume.sel, s);
        await listScan.fillSources(scanSource.sel);
        for (const c of scanParts) c.box.hidden = c.sel.hidden;
        showScan(!!s.scanning);
        if (s.scanning) watch();
    });

    let list = [], armed = null, armTimer = null, armMsg = null;    // armed: the action waiting for its second press

    async function refreshBanks() {
        const names = (await getJson('/api/memorybank')) ?? [];
        const keep = sel.value;
        sel.textContent = '';
        sel.append(new Option('Choose a bank…', ''), new Option((ctx.appShort ?? '') + ' starter bank', STARTER));
        for (const n of names) sel.append(new Option(String(n), String(n)));
        if ([...sel.options].some(o => o.value === keep)) sel.value = keep;
        if (!scanKey.hidden) listScan.fillSources(scanSource.sel).then(() => { scanSource.box.hidden = scanSource.sel.hidden; });
    }
    async function refreshTiles() {
        const got = await getJson('/api/memory');
        if (!got) { tiles.textContent = ''; note(tiles, 'Could not read the memories.'); return; }
        list = [...got].sort((a, b) => num(a.frequencyHz) - num(b.frequencyHz));
        tiles.textContent = '';
        if (!list.length) { note(tiles, 'No memories yet. SAVE puts the VFO here; EDIT… opens the editor.'); return; }
        for (const m of list) {
            const t = h('button', 'rp-wtile');
            t.type = 'button';
            t.dataset.memId = m.id;
            t.append(h('span', 't', m.label || ('Mem ' + m.id)), h('span', 'f', mhzText(m.frequencyHz)), h('span', 'm', m.mode ?? ''));
            t.title = TILE_TITLE;
            t.addEventListener('click', () => changing ? changeTile(m) : ctx.post(`/api/memory/${m.id}/recall`));
            t.addEventListener('contextmenu', e => { e.preventDefault(); changeTile(m); });
            tiles.append(t);
        }
        mark();
    }
    // One channel's menu: the Memory Panel's right-click menu, as buttons.
    async function changeTile(m) {
        const name = m.label || mhzText(m.frequencyHz);
        const act = await memMenu(`${name}, ${mhzText(m.frequencyHz)} MHz`, [
            { value: 'recall', label: 'Tune here' },
            { value: 'rename', label: 'Rename…' },
            { value: 'mode', label: 'Change mode…' },
            { value: 'bank', label: 'Add to a bank…' },
            { value: 'delete', label: 'Delete…', danger: true },
        ]);
        if (!act) return;
        setChanging(false);
        if (act === 'recall') { ctx.post(`/api/memory/${m.id}/recall`); return; }
        if (act === 'bank') { await addToBank(m, name); return; }
        let ok = false, done = '';
        if (act === 'delete') {
            if (!await memConfirm(`Delete "${name}" from your memories?`)) return;
            ok = await send('DELETE', m.id);
            done = `Deleted ${name}.`;
        } else {
            const change = {};
            if (act === 'rename') {
                const label = await memPrompt('Rename memory (max 12 characters):', m.label || '');
                if (label === null) return;
                change.label = label.trim();
                done = `Renamed to ${change.label || 'no name'}.`;
            } else {
                const mode = await pickMode(m.mode);
                if (mode === null) return;
                change.mode = mode;
                done = `${name} is now ${mode}.`;
            }
            ok = await send('PUT', m.id, { ...m, ...change });
        }
        tileMsg.textContent = ok ? done : 'That change was not saved.';
        refreshTiles();
    }
    async function send(method, id, body) {
        try {
            const r = await fetch(`/api/memory/${id}`, body
                ? { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) } : { method });
            return r.ok;
        } catch { return false; }
    }
    // A copy of one channel into a bank, without loading the bank.
    async function addToBank(m, name) {
        const names = (await getJson('/api/memorybank')) ?? [];
        if (!names.length) { tileMsg.textContent = 'There are no saved banks yet. Press NEW BANK… to make one.'; return; }
        const bank = await memMenu(`Add ${name} to which bank?`, names.map(n => ({ value: String(n), label: String(n) })));
        if (!bank) return;
        const res = await ctx.post(`/api/memorybank/${encodeURIComponent(bank)}/add/${m.id}`);
        tileMsg.textContent = res?.ok ? `Added ${name} to ${bank}.` : `${name} was not added to ${bank}.`;
        if (res?.ok) refreshTiles();
    }
    // bank: the bank to edit, or null for a new one.
    async function tickBank(bank) {
        disarm();
        const saved = await pickBank({ bank });
        if (!saved) return;
        await refreshBanks();
        if (!saved.deleted) sel.value = saved.name;
        bankMsg.textContent = pickedText(saved);
    }
    // The tile the selected receiver is sitting on.
    function mark() {
        const hz = ctx.freq(ctx.selected());
        for (const t of tiles.children) {
            const m = list.find(x => String(x.id) === t.dataset.memId);
            t.classList.toggle('on', !!m && num(m.frequencyHz) === hz);
        }
    }
    // The bank and radio keys take two presses: each replaces a whole list.
    function arm(which, btn, text, msg, msgEl = bankMsg) {
        if (armed === which) return true;
        disarm();
        armed = which;
        armMsg = msgEl;
        btn.textContent = text;
        btn.classList.add('warn');
        msgEl.textContent = msg;
        armTimer = setTimeout(disarm, 4000);
        return false;
    }
    async function scanCall() {
        const start = !scanning;
        scanKey.disabled = true;
        scanMsg.textContent = start ? 'Starting the scan…' : 'Stopping the scan…';
        try {
            const r = start ? await listScan.startListScan() : await listScan.stopScan();
            if (r.ok) {
                showScan(start);
                scanMsg.textContent = listScan.statusText(r.data);
                if (start) watch();
            } else {
                scanMsg.textContent = r.error ? '✗ ' + r.error : (start ? '✗ The scan did not start.' : '✗ The scan did not stop.');
            }
        } catch {
            scanMsg.textContent = '✗ Error';
        } finally {
            scanKey.disabled = false;
        }
    }
    // Import or Export, with the same messages as the Classic panel.
    let busy = false;
    async function radioCall(path, body) {
        if (busy) return;
        busy = true;
        for (const b of radioKeys) b.disabled = true;
        const reading = path === 'import-radio';
        radioMsg.textContent = reading ? 'Reading the radio — this may take up to 30 s…' : 'Writing to the radio…';
        try {
            const r = await fetch('/api/memory/' + path, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(body ?? {}),
            });
            const d = await r.json().catch(() => null);
            if (!r.ok) {
                radioMsg.textContent = r.status === 409 && d?.error ? '✗ ' + d.error
                    : reading ? '✗ Import failed — is the radio connected?' : '✗ Export failed — is the radio connected?';
            } else if (reading) {
                radioMsg.textContent = d?.warning ? '⚠ ' + d.warning
                    : `✓ Imported ${d?.imported ?? 0} from the radio.` + (d?.skipped > 0 ? ` ${d.skipped} already in your list, left out.` : '');
                refreshTiles();
            } else {
                const refused = d?.refused ?? [];
                radioMsg.textContent = (d?.written === 0 && d?.noRoom > 0 && path === 'export-radio-add'
                        ? 'The radio is full — no empty channels.'
                        : `✓ Saved ${d?.written ?? 0} to the radio.`)
                    + (d?.noRoom > 0 && d?.written > 0 ? ` ${d.noRoom} didn't fit: no free channel.` : '')
                    + (d?.skipped > 0 ? ` ${d.skipped} already on the radio, not written again.` : '')
                    + (refused.length ? ` The radio refused channel${refused.length === 1 ? '' : 's'} ${refused.join(', ')}.`
                        + ' If the memory list is open on the radio, close it and export again.' : '');
            }
        } catch {
            radioMsg.textContent = '✗ Error';
        } finally {
            busy = false;
            for (const b of radioKeys) b.disabled = false;
        }
    }
    async function loadBank() {
        const name = sel.value;
        if (!name) { bankMsg.textContent = 'Choose a bank first.'; return; }
        if (!arm('load', loadBtn, 'SURE? LOAD', 'Press again to replace your memories with this bank.')) return;
        disarm();
        const res = name === STARTER
            ? await ctx.post('/api/memory/starter-bank/load', { mode: 'replace' })
            : await ctx.post(`/api/memorybank/${encodeURIComponent(name)}/load`);
        bankMsg.textContent = res?.ok ? 'Loaded.' : 'That bank did not load.';
        refreshTiles();
    }
    async function saveBank() {
        const name = sel.value;
        if (!name) { bankMsg.textContent = 'Choose a bank first.'; return; }
        if (name === STARTER) { bankMsg.textContent = "The starter bank is built in and can't be saved over. Press NEW BANK… to make your own."; return; }
        if (!arm('save', saveBtn, 'SURE? SAVE', `Press again to write your memories over ${name}.`)) return;
        disarm();
        const res = await ctx.post('/api/memorybank/save', { name });
        bankMsg.textContent = res?.ok ? `Saved to ${name}.` : 'That bank was not saved.';
    }
    function disarm() {
        armed = null;
        clearTimeout(armTimer);
        loadBtn.textContent = 'LOAD';
        saveBtn.textContent = 'SAVE TO BANK';
        loadBtn.classList.remove('warn');
        saveBtn.classList.remove('warn');
        for (const b of radioKeys) { b.textContent = b.dataset.label; b.classList.remove('warn'); }
        if (armMsg === radioMsg) radioMsg.textContent = '';
        else bankMsg.textContent = IDLE;
        armMsg = null;
    }
    async function saveVfo(vfo) {
        const res = await ctx.post(`/api/memory/save-vfo/${vfo.toLowerCase()}`, { label: '' });
        saveMsg.textContent = res?.ok ? 'Saved ' + mhzText(ctx.freq(vfo)) + ' MHz.' : 'Not saved.';
        refreshTiles();
    }
    kit.shows['mem/memBank'] = shown => { if (shown) refreshBanks(); };
    kit.shows['mem/memTiles'] = shown => { if (shown) refreshTiles(); };
    return { mark };
}

// ---- DX watch list -------------------------------------------------------------
/** Panel dx/dxWatch: the cluster's watch list, one call or prefix per line. */
export function dxWatchWindow(kit) {
    const body = kit.windows.slot('dx', 'dxWatch');
    if (!body) return;
    const ta = h('textarea', 'rp-wselect');
    ta.rows = 8;
    ta.spellcheck = false;
    ta.style.flex = '1';
    ta.style.resize = 'none';
    ta.style.fontFamily = 'monospace';
    ta.placeholder = 'One call per line.\nVK2* for a prefix.';
    const msg = h('div', 'rp-wnote', 'A spot for any of these pops up an alert.');
    const b = h('div', 'rp-wbtns');
    b.append(key('SAVE', async () => {
        const patterns = ta.value.split('\n').map(s => s.trim()).filter(Boolean);
        try {
            const r = await fetch('/api/dxcluster/watched', {
                method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ patterns }),
            });
            const j = r.ok ? await r.json() : null;
            if (j) ta.value = (j.patterns ?? []).join('\n');
            msg.textContent = j ? 'Saved.' : 'Not saved.';
        } catch { msg.textContent = 'Not saved.'; }
    }));
    body.append(ta, b, msg);
    kit.shows['dx/dxWatch'] = async shown => {
        if (!shown) return;
        const j = await getJson('/api/dxcluster/watched');
        if (j && document.activeElement !== ta) ta.value = (j.patterns ?? []).join('\n');
    };
}

// ---- frequency entry -----------------------------------------------------------
/** The highest channel the keypad takes: ordinary memories, or those in a bank. */
const LAST_CHANNEL = 99;

/**
 * Panel kbd/kbdPad, opened by a VFO box's ENT chip.
 * With ctx.channel there is a FREQ / CHANNEL choice, so 14 can be memory
 * channel 14 and not 14 MHz (Toine, IWC D#318). It opens on CHANNEL when the
 * radio is on a memory channel.
 * @param {object} ctx  { post, freq(vfo), dual, maxHz, minHz?, channel? }
 *   channel: {
 *     can(vfo)      false where this VFO can't be put on a channel
 *     state(vfo)    { on, now, bank } or a promise of it: on a memory channel,
 *                   that channel's name, and the bank the numbers are in.
 *                   With scan { name, count } the numbers are places in the
 *                   app's own list that M▸SCAN is using. later: a promise of a
 *                   state to use instead, or of null to keep this one
 *     go(vfo, n, scan)  puts the radio on channel n, or on place n where the
 *                   keypad was showing a scan's list; the server's response
 *   }
 * @returns {{ open(vfo), draw() }}
 */
export function frequencyEntryWindow(kit, ctx) {
    const { windows } = kit;
    const minHz = ctx.minHz ?? 30000;
    const body = windows.slot('kbd', 'kbdPad');
    let target = 'A', typed = '', asked = 0, waiting = false;
    let byChannel = false, chose = false, at = {};
    const shown = h('div', 'rp-wentry', '');
    const last = () => at.scan?.count ?? LAST_CHANNEL;
    const hint = () => (byChannel && at.scan ? `M▸SCAN is using ${at.scan.name}. Type a place in it, 1 to ${last()}.`
        : byChannel ? `Type a memory channel${at.bank ? ' in bank ' + at.bank : ''}, 1 to ${LAST_CHANNEL}.`
        : 'Type MHz with a point, or kHz without.');
    const err = h('div', 'rp-wnote', hint());
    err.setAttribute('role', 'status');
    const pad = h('div', 'rp-wpad');
    for (const d of ['7', '8', '9', '4', '5', '6', '1', '2', '3', '.', '0', '⌫'])
        pad.append(key(d, () => press(d)));
    const ends = h('div', 'rp-wbtns');
    const clr = key('CLR', () => { typed = ''; draw(); });
    const go = key('ENTER', () => enter());
    go.classList.add('on');
    clr.style.flex = go.style.flex = '1';
    ends.append(clr, go);
    const which = h('div', 'rp-wbtns');
    const byFreq = key('FREQ', () => { chose = true; choose(false); });
    const byCh = key('CHANNEL', () => { chose = true; choose(true); });
    byFreq.style.flex = byCh.style.flex = '1';
    which.append(byFreq, byCh);
    which.style.display = 'none';
    body.append(which, shown, pad, ends, err);
    function choose(channel) {
        if (waiting) return;
        byChannel = channel;
        typed = '';
        for (const [b, on] of [[byFreq, !channel], [byCh, channel]]) {
            b.classList[on ? 'add' : 'remove']('on');
            b.setAttribute('aria-pressed', String(on));
        }
        err.textContent = hint();
        draw();
    }
    function draw() {
        shown.textContent = byChannel ? (typed ? 'CH ' + typed : at.now || 'CH --') : typed || mhzText(ctx.freq(target));
        shown.style.opacity = typed ? '1' : '.55';
    }
    function press(d) {
        if (d === '⌫') typed = typed.slice(0, -1);
        else if (byChannel) { if (d !== '.' && typed.length < Math.max(2, String(last()).length)) typed += d; }
        else if (d === '.') { if (!typed.includes('.')) typed = (typed || '0') + '.'; }
        else if (typed.replace('.', '').length < 10) typed += d;
        err.textContent = hint();
        draw();
    }
    // 14.074 is MHz; 14074 is kHz; a bare number up to the radio's top MHz
    // with no point is still MHz (7 -> 7 MHz), as on a radio's keypad.
    function toHz(t) {
        const v = Number(t);
        if (!t || !Number.isFinite(v) || v <= 0) return null;
        if (t.includes('.') || v <= ctx.maxHz / 1e6) return Math.round(v * 1e6);
        return Math.round(v * 1e3);
    }
    async function enter() {
        if (waiting) return;
        const hz = byChannel ? null : toHz(typed), ch = byChannel ? Number(typed) : 0;
        if (byChannel && !(ch >= 1 && ch <= last())) { err.textContent = hint(); return; }
        if (!byChannel && (hz == null || hz < minHz || hz > ctx.maxHz)) {
            err.textContent = `Between ${(minHz / 1e6).toFixed(3)} and ${(ctx.maxHz / 1e6).toFixed(3)} MHz.`;
            return;
        }
        // The keypad closes only when the radio has taken it.
        const mine = ++asked;
        waiting = true;
        err.textContent = 'Setting…';
        let res, why;
        try {
            res = await (ch ? ctx.channel.go(target, ch, at.scan) : ctx.post(`/api/cat/frequency/${target.toLowerCase()}`, { frequencyHz: hz }));
            if (!res?.ok) why = (await res?.json())?.error;
        } catch { /* no reason given */ }
        if (mine !== asked) return;     // opened again meanwhile
        waiting = false;
        if (!res?.ok) { err.textContent = 'Not set. ' + (why || (res ? "The radio didn't take it." : 'No answer from the program.')); return; }
        err.textContent = hint();
        typed = '';
        draw();
        windows.close('kbd');
    }
    // Keys typed while the keypad is open go to it.
    document.addEventListener('keydown', e => {
        if (!windows.isOpen('kbd') || e.ctrlKey || e.altKey || e.metaKey) return;
        const t = e.target;
        if (t && (t.tagName === 'INPUT' || t.tagName === 'TEXTAREA' || t.tagName === 'SELECT')) return;
        if (/^[0-9.]$/.test(e.key)) press(e.key);
        else if (e.key === 'Backspace') press('⌫');
        else if (e.key === 'Enter') enter();
        else if (e.key === 'Escape') windows.close('kbd');
        else return;
        e.preventDefault();
    });
    function aim(vfo) {
        target = vfo === 'B' ? 'B' : 'A';
        const mine = ++asked;
        waiting = false;
        chose = false;
        at = {};
        const can = !!ctx.channel && ctx.channel.can?.(target) !== false;
        which.style.display = can ? '' : 'none';
        const state = can ? ctx.channel.state(target) : null;
        if (state && typeof state.then !== 'function') at = state;
        choose(!!at.on);
        // One that has to ask the radio: the answer doesn't take the keypad
        // from somebody who has begun typing or has chosen.
        const later = at === state ? state?.later : state;
        if (later) Promise.resolve(later).then(s => {
            // A channel number half typed is for the list the keypad named.
            if (mine !== asked || !s || (byChannel && typed)) return;
            at = s;
            if (s.on && !chose && !typed) choose(true);
            else { err.textContent = hint(); draw(); }
        }, () => {});
        windows.setSubtitle('kbd', ctx.dual ? (target === 'A' ? 'MAIN · VFO-A' : 'SUB · VFO-B') : 'VFO-' + target);
        draw();
    }
    // Left open when the page was last closed, it comes back without ENT.
    queueMicrotask(() => { if (!asked && windows.isOpen('kbd')) aim('A'); });
    return {
        open(vfo) {
            aim(vfo);
            windows.open('kbd');
        },
        draw,
    };
}

/** The group's own page, /RadioWindow?g=: the windows API the builders expect. */
export function windowPageApi(pop, groupId) {
    const spare = {};
    return {
        slot: (gid, pid) => (gid === groupId ? pop.slot(pid) : (spare[gid + '/' + pid] ??= document.createElement('div'))),
        isOpen: gid => gid === groupId,
        isShown: gid => gid === groupId,
        open() {}, close() {}, closePanel() {}, showPanel() {},
        setSubtitle: (gid, text) => { if (gid === groupId) pop.setSubtitle(text); },
    };
}
