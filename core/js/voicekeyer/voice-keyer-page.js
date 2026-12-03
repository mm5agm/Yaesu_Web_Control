// Radio Web Control - SSB voice keyer page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// One button per voice message recorded in the radio, and a STOP button.
// Pressing a message button TRANSMITS that message. Nothing plays by itself:
// the page only sends a message from a click or a key press on its button.
// Esc always stops.

import { statusWords, buttonText, readLabels, cleanLabel } from './voice-keyer-data.js';

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.vk { max-width: 640px; margin: 0 auto; padding: 16px; }
.vk h1 { font-size: 1.3rem; margin: 0 0 12px; }
.vk .state { padding: 8px 12px; border-radius: 6px; background: #1d1d1d; border: 1px solid #333; margin-bottom: 12px; }
.vk .state.tx { background: #5a1414; border-color: #c03030; }
.vk .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 10px; }
.vk .msg { display: flex; flex-direction: column; gap: 4px; }
.vk button { background: #1f4f8a; color: #eee; border: 1px solid #2d6bb5; border-radius: 8px; padding: 16px 10px; cursor: pointer; font: inherit; font-size: 1.1rem; }
.vk button:disabled { opacity: .45; cursor: default; }
.vk button.stop { background: #8a1f1f; border-color: #c03030; width: 100%; margin-top: 14px; font-size: 1.4rem; padding: 18px; }
.vk input { background: #1d1d1d; color: #ccc; border: 1px solid #444; border-radius: 6px; padding: 4px 8px; font: inherit; font-size: .85rem; }
.vk .err { color: #ffcc33; margin-top: 10px; min-height: 1.4em; }
.vk .foot { color: #888; font-size: .9rem; }
`;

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
 * Draws the voice keyer into root.
 * options.api       base of the app's voice keyer API ('/api/voicekeyer')
 * options.storeKey  localStorage key for the button names
 * options.howTo     one line on recording messages into this radio
 */
export function startVoiceKeyerPage(root, { api = '/api/voicekeyer', storeKey = 'voiceKeyerLabels', howTo = '' } = {}) {
    document.head.append(el('style', { text: CSS }));

    const state = el('div', { class: 'state', role: 'status', 'aria-live': 'polite', text: 'Connecting…' });
    const grid = el('div', { class: 'grid' });
    const stop = el('button', { class: 'stop', type: 'button', id: 'voiceStop', text: 'STOP  (Esc)' });
    const err = el('div', { class: 'err', role: 'alert' });

    root.append(el('div', { class: 'vk' },
        el('h1', { text: 'Voice keyer' }),
        state, grid, stop, err,
        el('p', { class: 'foot', text:
            'Each button transmits a message recorded in the radio. Messages play only in LSB, USB, AM or FM. ' +
            'Name a button in the box under it. ' + howTo })));

    let channels = 0;
    let labels = [];
    let buttons = [];
    let ready = false;
    let timer = 0;

    const json = async (url, init) => {
        const r = await fetch(url, init);
        const body = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(body.error || `${r.status} ${r.statusText}`);
        return body;
    };

    function build(n) {
        channels = n;
        labels = readLabels(localStorage.getItem(storeKey), n);
        grid.replaceChildren();
        buttons = [];
        for (let i = 1; i <= n; i++) {
            const b = el('button', { type: 'button', id: `voiceMsg${i}`, text: buttonText(i, labels[i - 1]), disabled: true });
            b.addEventListener('click', () => play(i));
            const name = el('input', { 'aria-label': `Name for message ${i}`, maxlength: '24', placeholder: 'name', value: labels[i - 1] });
            name.addEventListener('change', () => {
                labels[i - 1] = cleanLabel(name.value);
                name.value = labels[i - 1];
                localStorage.setItem(storeKey, JSON.stringify(labels));
                b.textContent = buttonText(i, labels[i - 1]);
            });
            buttons.push(b);
            grid.append(el('div', { class: 'msg' }, b, name));
        }
    }

    function show(s) {
        if (s && s.channels && s.channels !== channels) build(s.channels);
        ready = !!(s && s.ready);
        state.textContent = statusWords(s);
        state.classList.toggle('tx', !!(s && s.transmitting));
        for (const b of buttons) b.disabled = !ready;
    }

    async function poll() {
        clearTimeout(timer);
        try { show(await json(`${api}/status`)); } catch { show(null); }
        timer = setTimeout(poll, 1000);
    }

    async function play(n) {
        if (!ready) return;
        err.textContent = '';
        try { await json(`${api}/play`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ channel: n }) }); }
        catch (e) { err.textContent = e.message; }
        poll();
    }

    async function halt() {
        err.textContent = '';
        try { await json(`${api}/stop`, { method: 'POST' }); }
        catch (e) { err.textContent = e.message; }
        poll();
    }

    stop.addEventListener('click', halt);
    document.addEventListener('keydown', e => { if (e.key === 'Escape') { e.preventDefault(); halt(); } });

    poll();
}
