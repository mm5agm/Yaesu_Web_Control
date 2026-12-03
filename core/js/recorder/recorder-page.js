// Radio Web Control - QSO recorder page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Records what the radio receives (its USB audio) to .wav files on this
// computer, named with the date, time, frequency, mode and the other
// station's call. Play, download or delete them here. Receive only: the
// recorder only listens and never touches the transmitter.
//
// Open it with ?call=G4ABC to fill in the other station's call.

import { formatDuration, formatBytes, levelPercent, levelWords, describeName } from './recorder-data.js';

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.rec { max-width: 760px; margin: 0 auto; padding: 16px; }
.rec h1 { font-size: 1.3rem; margin: 0 0 12px; }
.rec input { background: #1d1d1d; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 10px; font: inherit; }
.rec input.call { width: 12ch; text-transform: uppercase; letter-spacing: .05em; }
.rec button { background: #2a2a2a; color: #eee; border: 1px solid #555; border-radius: 6px; padding: 6px 14px; cursor: pointer; font: inherit; }
.rec button:disabled { opacity: .5; cursor: default; }
.rec button.go { font-size: 1.3rem; padding: 10px 26px; background: #1f4f8a; border-color: #2d6bb5; }
.rec button.go.on { background: #8a1f1f; border-color: #c03030; }
.rec button.sure { background: #8a1f1f; border-color: #c03030; }
.rec .card { background: #1d1d1d; border: 1px solid #333; border-radius: 8px; padding: 14px 16px; margin-bottom: 14px; }
.rec .row { display: flex; flex-wrap: wrap; gap: 12px; align-items: center; }
.rec .time { font-size: 2rem; font-variant-numeric: tabular-nums; min-width: 5ch; }
.rec .dot { display: inline-block; width: 12px; height: 12px; border-radius: 50%; background: #444; margin-right: 6px; vertical-align: middle; }
.rec .dot.on { background: #e33; animation: blink 1s steps(2) infinite; }
@keyframes blink { 50% { opacity: .3; } }
.rec .meter { height: 12px; background: #262626; border-radius: 6px; overflow: hidden; margin-top: 12px; }
.rec .meter > div { height: 100%; width: 0; background: #4cd964; transition: width .15s; }
.rec .meter.hot > div { background: #ff3b30; }
.rec .words { color: #aaa; font-size: .9rem; margin-top: 4px; }
.rec .name { color: #ccc; font-size: .9rem; margin-top: 8px; word-break: break-all; }
.rec .err { color: #ffcc33; margin-top: 8px; }
.rec .file { border-top: 1px solid #333; padding: 10px 0; }
.rec .file:first-child { border-top: 0; }
.rec .file .head { display: flex; flex-wrap: wrap; gap: 4px 14px; align-items: baseline; }
.rec .file .call { font-weight: 700; letter-spacing: .04em; }
.rec .file .meta { color: #aaa; font-size: .9rem; }
.rec .file audio { width: 100%; margin-top: 6px; }
.rec .file .acts { display: flex; gap: 8px; margin-top: 6px; }
.rec .file .acts a { color: #9cf; align-self: center; }
.rec .empty, .rec .foot { color: #888; font-size: .9rem; }
.rec .foot code { color: #bbb; word-break: break-all; }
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
 * Draws the recorder page into root.
 * options.api  base of the app's recorder API ('/api/recorder')
 */
export function startRecorderPage(root, { api = '/api/recorder' } = {}) {
    document.head.append(el('style', { text: CSS }));
    const params = new URLSearchParams(location.search);

    const dot = el('span', { class: 'dot' });
    const time = el('span', { class: 'time', text: '0:00' });
    const go = el('button', { class: 'go', type: 'button', id: 'recordButton', text: 'Record' });
    const call = el('input', { class: 'call', id: 'recordCall', placeholder: 'their call', maxlength: '20', autocomplete: 'off', spellcheck: 'false' });
    call.value = (params.get('call') || '').toUpperCase();
    const bar = el('div');
    const meter = el('div', { class: 'meter', title: 'Received audio level' }, bar);
    const words = el('div', { class: 'words', text: 'Not recording' });
    const name = el('div', { class: 'name' });
    const err = el('div', { class: 'err', role: 'alert' });
    const list = el('div', { id: 'recordings' });
    const folder = el('code');

    root.append(el('div', { class: 'rec' },
        el('h1', { text: 'QSO recorder' }),
        el('div', { class: 'card' },
            el('div', { class: 'row' }, go, el('span', {}, dot, time),
                el('label', {}, 'Their call ', call)),
            meter, words, name, err),
        el('div', { class: 'card' }, list),
        el('p', { class: 'foot' },
            'Records what the radio receives, never what you send. Files stay on this computer, in ', folder,
            '. Each recording stops by itself after 2 hours; when the folder passes 5 GB the oldest recordings are deleted.')));

    let recording = false;
    let current = '';
    let timer = 0;
    let busy = false;

    const json = async (url, init) => {
        const r = await fetch(url, init);
        if (!r.ok) throw new Error(`${r.status} ${r.statusText}`);
        return r.status === 204 ? null : r.json();
    };

    function show(status) {
        recording = !!status.recording;
        current = status.name || '';
        go.textContent = recording ? 'Stop' : 'Record';
        go.classList.toggle('on', recording);
        dot.classList.toggle('on', recording);
        time.textContent = formatDuration(recording ? status.seconds : 0);
        const db = recording ? status.levelDb : -90;
        bar.style.width = `${levelPercent(db)}%`;
        meter.classList.toggle('hot', recording && db >= -1);
        words.textContent = recording ? `Level: ${levelWords(db)}` : 'Not recording';
        name.textContent = recording ? current : '';
        if (status.error) err.textContent = status.error;
    }

    async function poll() {
        clearTimeout(timer);
        try {
            const s = await json(`${api}/status`);
            const was = recording;
            show(s.status);
            folder.textContent = s.folder;
            if (was && !recording) await loadFiles();   // stopped by itself
        } catch {
            words.textContent = 'Can\'t reach the app';
        }
        timer = setTimeout(poll, recording ? 500 : 3000);
    }

    async function loadFiles() {
        let files;
        try { files = await json(`${api}/files`); } catch { return; }
        list.replaceChildren();
        if (!files.length) {
            list.append(el('div', { class: 'empty', text: 'No recordings yet.' }));
            return;
        }
        for (const f of files) list.append(fileRow(f));
    }

    function fileRow(f) {
        const d = describeName(f.name);
        const url = `${api}/files/${encodeURIComponent(f.name)}`;
        const live = recording && f.name === current;
        const meta = [d.mhz && `${d.mhz} MHz`, d.mode, formatDuration(f.seconds), formatBytes(f.bytes)].filter(Boolean).join(' · ');
        const del = el('button', { type: 'button', text: 'Delete', disabled: live });
        let armed = 0;
        del.addEventListener('click', async () => {
            if (!armed) {
                // Two clicks to delete, no dialog: the second within 4 seconds.
                del.textContent = 'Sure? Click again';
                del.classList.add('sure');
                armed = setTimeout(() => { armed = 0; del.textContent = 'Delete'; del.classList.remove('sure'); }, 4000);
                return;
            }
            clearTimeout(armed);
            try { await json(url, { method: 'DELETE' }); } catch (e) { err.textContent = `Couldn't delete: ${e.message}`; }
            await loadFiles();
        });
        return el('div', { class: 'file' },
            el('div', { class: 'head' },
                el('span', { class: 'call', text: d.call || '(no call)' }),
                el('span', { text: d.when || f.name }),
                el('span', { class: 'meta', text: live ? `${meta} · recording now` : meta })),
            el('audio', { controls: true, preload: 'none', src: url }),
            el('div', { class: 'acts' },
                el('a', { href: `${url}?download=true`, download: f.name, text: 'Download' }),
                del));
    }

    go.addEventListener('click', async () => {
        if (busy) return;
        busy = true;
        go.disabled = true;
        err.textContent = '';
        try {
            if (recording) {
                await json(`${api}/stop`, { method: 'POST' });
            } else {
                const r = await json(`${api}/start`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ call: call.value.trim() }),
                });
                if (r.error) err.textContent = r.error;
            }
        } catch (e) {
            err.textContent = `Couldn't reach the app: ${e.message}`;
        } finally {
            busy = false;
            go.disabled = false;
        }
        await poll();
        await loadFiles();
    });
    call.addEventListener('input', () => { call.value = call.value.toUpperCase(); });

    // Status first, so the file being recorded is marked and can't be deleted.
    poll().then(loadFiles);
}
