// Radio Web Control - PC voice keyer page
// Copied into each app's wwwroot at build time - see js/README.md. Edit it
// here, in the core, never in a wwwroot copy.
//
// Voice messages kept as .wav files on the PC. Pressing a message TRANSMITS
// it: the app keys the radio and plays the sound to the radio's USB sound
// device. Nothing plays by itself: only a click on a message button sends
// one. STOP and Esc always stop. Recording never transmits: it uses the
// microphone of the computer the browser is on (so it works remotely), or one
// on the shack PC; a level bar shows the mic while recording.

import { statusWords, secondsText, levelNote, meter, recordClock, peakOf, encodeWav, defaultSource } from './pc-voice-keyer-data.js';

// Message names: room for this many characters on a tile (the server keeps the same limit).
const NAME_MAX = 15;

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.pvk { max-width: 1280px; margin: 0 auto; padding: 16px; }
.pvk h1 { font-size: 1.3rem; margin: 0 0 12px; }
.pvk h2 { font-size: 1rem; color: #aaa; margin: 16px 0 8px; font-weight: 600; }
.pvk .ctl { position: sticky; top: 0; z-index: 2; background: #111; padding: 4px 0 8px; display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
.pvk button { background: #1f4f8a; color: #eee; border: 1px solid #2d6bb5; border-radius: 8px; padding: 10px 12px; cursor: pointer; font: inherit; }
.pvk button:disabled { opacity: .45; cursor: default; }
.pvk button.small { padding: 6px 10px; font-size: .9rem; background: #2a2a2a; border-color: #555; }
.pvk button.small.sure { background: #8a1f1f; border-color: #c03030; }
.pvk .ctl button { padding: 8px 14px; font-size: .95rem; white-space: nowrap; }
.pvk button.rec { background: #2a2a2a; border-color: #d0a020; color: #ffd060; }
.pvk button.rec.on { background: #d0a020; color: #111; }
.pvk button.stop { background: #2a2a2a; border-color: #7a3030; color: #e8a0a0; }
.pvk button.stop.live { background: #c02828; border-color: #ff5050; color: #fff; box-shadow: 0 0 0 3px #c0282855; }
.pvk #pvkRecName { width: 23ch; padding: 7px 9px; font-size: .95rem; }
.pvk .state { font-size: .85rem; padding: 3px 10px; border-radius: 999px; background: #2a2410; border: 1px solid #806a20; color: #ffe090; }
.pvk .state:empty { display: none; }
.pvk .state.tx { background: #5a1414; border-color: #c03030; color: #ffd0d0; }
.pvk .state.rec { background: #4a3a10; border-color: #d0a020; color: #ffe090; }
.pvk .editsw { margin-left: auto; color: #aaa; font-size: .9rem; display: flex; gap: 6px; align-items: center; cursor: pointer; }
.pvk .list { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 8px; margin-top: 4px; }
.pvk .tile { display: flex; flex-direction: column; gap: 4px; min-width: 0; }
.pvk button.play { width: 100%; min-height: 60px; text-align: left; padding: 8px 10px; display: flex; flex-direction: column; justify-content: center; gap: 2px; }
.pvk button.play.on { background: #a02020; border-color: #e04040; opacity: 1; }
.pvk button.play .t { font-size: 1.05rem; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.pvk button.play .t b { color: #9cc4f0; margin-right: 6px; font-weight: 600; }
.pvk button.play.on .t b { color: #fff; }
.pvk button.play .sub { font-size: .8rem; color: #b8c8dc; }
.pvk button.play .sub .warn { color: #ffb080; }
.pvk .tile .edit { display: flex; gap: 4px; }
.pvk .tile .edit input { flex: 1; min-width: 0; }
.pvk input, .pvk select { background: #1d1d1d; color: #ddd; border: 1px solid #444; border-radius: 6px; padding: 5px 8px; font: inherit; font-size: .9rem; max-width: 100%; }
.pvk select { min-width: 0; flex: 1; }
.pvk details.setup { margin-top: 16px; border-top: 1px solid #2a2a2a; padding-top: 10px; }
.pvk details.setup > summary { cursor: pointer; color: #aaa; }
.pvk .setgrid { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 12px; margin-top: 10px; align-items: start; }
.pvk .recbox { display: flex; flex-direction: column; gap: 8px; background: #181818; border: 1px solid #2a2a2a; border-radius: 8px; padding: 10px; }
.pvk .recbox h2 { margin: 0; }
.pvk .line { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
.pvk .recbox > label.line { flex-wrap: nowrap; }
.pvk #pvkImportFile { flex: 1; min-width: 0; font-size: .8rem; }
.pvk .bar { position: relative; width: 140px; flex: none; height: 14px; background: #222; border: 1px solid #444; border-radius: 5px; overflow: hidden; }
.pvk .bar > i { position: absolute; left: 0; top: 0; bottom: 0; background: #3a9a3a; transition: width 80ms linear; }
.pvk .bar.hot > i { background: #c03030; }
.pvk .bar.quiet > i { background: #777; }
.pvk #pvkClock { font-size: .9rem; color: #ccc; font-variant-numeric: tabular-nums; }
.pvk .err { color: #ffcc33; margin: 0 0 8px; }
.pvk .err:empty { display: none; }
.pvk .foot { color: #888; font-size: .85rem; }
.pvk .empty { color: #888; font-style: italic; grid-column: 1 / -1; }
@media (max-width: 1000px) { .pvk .list { grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); } }
@media (max-width: 600px) { .pvk #pvkRecName { width: 100%; } .pvk .ctl { position: static; } .pvk .editsw { margin-left: 0; } }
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
 * Draws the PC voice keyer into root.
 * options.api      base of the app's API ('/api/pc-voice-keyer')
 * options.modHelp  one line on setting the radio to take audio from USB
 * options.app      the app's short name, for the words ('IWC', 'YWC')
 */
export function startPcVoiceKeyerPage(root, { api = '/api/pc-voice-keyer', modHelp = '', app = 'the app' } = {}) {
    document.head.append(el('style', { text: CSS }));

    const browserCanRecord = !!(window.isSecureContext && navigator.mediaDevices && navigator.mediaDevices.getUserMedia);
    const SOURCE_KEY = 'pcvk.recordSource';
    const BROWSER_MIC_KEY = 'pcvk.browserMic';
    let source = defaultSource(localStorage.getItem(SOURCE_KEY), browserCanRecord);

    // Says nothing while all is well: it appears only while sending or
    // recording, or when a message can't be sent (wrong mode, no radio).
    const state = el('span', { class: 'state', id: 'pvkState', role: 'status', 'aria-live': 'polite', text: 'Connecting\u2026' });
    const list = el('div', { class: 'list', id: 'pvkList' });
    const stop = el('button', { class: 'stop', type: 'button', id: 'pvkStop', text: '\u25a0 Stop (Esc)' });
    const err = el('div', { class: 'err', role: 'alert' });

    const srcBrowser = el('input', { type: 'radio', name: 'pvkSource', id: 'pvkSrcBrowser', value: 'browser', disabled: !browserCanRecord });
    const srcPc = el('input', { type: 'radio', name: 'pvkSource', id: 'pvkSrcPc', value: 'pc' });
    const srcNote = el('div', { class: 'foot', id: 'pvkSrcNote' });
    const browserMic = el('select', { id: 'pvkBrowserMic', 'aria-label': 'Microphone on this computer' },
        el('option', { value: '', text: 'Default microphone' }));
    const recName = el('input', { id: 'pvkRecName', maxlength: String(NAME_MAX), placeholder: 'Name (up to 15 characters)', title: 'Name for the next message you record or add', 'aria-label': 'Name for the new message' });
    const recBtn = el('button', { type: 'button', class: 'rec', id: 'pvkRec', text: '\u25cf Record (after the beep)' });
    const fill = el('i');
    const bar = el('div', { class: 'bar quiet', id: 'pvkLevel', 'aria-hidden': 'true' }, fill);
    const clock = el('span', { id: 'pvkClock', text: '' });
    const importFile = el('input', { type: 'file', id: 'pvkImportFile', accept: '.wav,audio/wav', 'aria-label': 'A .wav file to add' });
    const importBtn = el('button', { type: 'button', class: 'small', id: 'pvkImport', text: 'Add .wav file' });

    const micSel = el('select', { id: 'pvkMic', 'aria-label': 'Microphone on the shack PC' });
    const outSel = el('select', { id: 'pvkOut', 'aria-label': 'Radio USB sound device' });
    const devSave = el('button', { type: 'button', class: 'small', id: 'pvkDevSave', text: 'Save' });
    const devNote = el('span', { class: 'foot', id: 'pvkDevNote' });
    const browserMicLine = el('label', { class: 'line' }, el('span', { text: 'Microphone here' }), browserMic);

    // Off: the tiles are just the send buttons. On: a name box and Delete under each.
    const editBox = el('input', { type: 'checkbox', id: 'pvkEdit' });
    let editing = false;
    editBox.addEventListener('change', () => { editing = editBox.checked; rows = ''; show(last); });

    // Setup is opened once and then left shut; the page remembers which.
    const SETUP_KEY = 'pcvk.setupOpen';
    const setup = el('details', { class: 'setup', id: 'pvkSetup', open: localStorage.getItem(SETUP_KEY) === '1' },
        el('summary', { text: 'Setup: microphone, sound devices, import a file' }),
        el('div', { class: 'setgrid' },
            el('div', { class: 'recbox' },
                el('h2', { text: 'Record with' }),
                el('label', { class: 'line' }, srcBrowser, el('span', { text: 'This computer\u2019s microphone' })),
                el('label', { class: 'line' }, srcPc, el('span', { text: 'The shack PC\u2019s microphone' })),
                srcNote,
                browserMicLine),
            el('div', { class: 'recbox' },
                el('h2', { text: 'Shack PC sound devices' }),
                el('label', { class: 'line' }, el('span', { text: 'Shack PC microphone' }), micSel),
                el('label', { class: 'line' }, el('span', { text: 'Play to (the radio)' }), outSel),
                el('div', { class: 'line' }, devSave, devNote)),
            el('div', { class: 'recbox' },
                el('h2', { text: 'Add a .wav file' }),
                el('div', { class: 'foot', text: 'It takes the name typed in the Name box.' }),
                el('div', { class: 'line' }, importFile, importBtn))),
        el('p', { class: 'foot', text:
            `Each message button TRANSMITS: ${app} keys the radio and plays the message to the radio\u2019s USB sound device on the shack PC. ` +
            'Messages play only in LSB, USB, AM or FM. Recording does not transmit. ' +
            'Every message is levelled to the same peak when it is saved. ' + modHelp }));
    setup.addEventListener('toggle', () => localStorage.setItem(SETUP_KEY, setup.open ? '1' : '0'));

    root.append(el('div', { class: 'pvk' },
        el('h1', { text: 'PC Voice Keyer' }),
        el('div', { class: 'ctl' },
            recName, recBtn, stop, bar, clock, state,
            el('label', { class: 'editsw', title: 'Rename or delete messages' }, editBox, el('span', { text: 'Edit names / delete' }))),
        err,
        el('section', { 'aria-label': 'Messages' }, list),
        setup));

    let last = null;
    let timer = 0;
    let rows = '';
    const sure = new Set();
    // A recording made in this browser: the server knows nothing of it until it is sent.
    let brec = null;
    // True from the Record press until the beep has finished and recording starts.
    let arming = false;

    /**
     * A short beep in this browser. Resolves once the beep has left the
     * speakers, so it isn't recorded: sound comes out 100-300 ms after it's
     * played, so the wait is the device's own latency plus 350 ms.
     */
    function beep(ctx) {
        return new Promise(resolve => {
            let c = ctx;
            try { c = c || new AudioContext(); } catch { resolve(); return; }
            const o = c.createOscillator();
            const g = c.createGain();
            o.frequency.value = 880;
            g.gain.value = 0.25;
            o.connect(g);
            g.connect(c.destination);
            let finished = false;
            const done = () => {
                if (finished) return;
                finished = true;
                const lag = ((c.outputLatency || 0) + (c.baseLatency || 0)) * 1000;
                if (!ctx) c.close().catch(() => { });
                setTimeout(resolve, 350 + Math.min(lag, 500));
            };
            o.onended = done;
            const t = c.currentTime;
            o.start(t);
            o.stop(t + 0.18);
            setTimeout(done, 1500);   // a suspended context never ends it (done waits again)
        });
    }

    const json = async (url, init) => {
        const r = await fetch(url, init);
        const body = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(body.error || `${r.status} ${r.statusText}`);
        return body;
    };
    const post = (path, body) => json(`${api}/${path}`, {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body ?? {}) });

    function showSource() {
        srcBrowser.checked = source === 'browser';
        srcPc.checked = source === 'pc';
        browserMicLine.style.display = source === 'browser' ? '' : 'none';
        srcNote.textContent = !browserCanRecord
            ? `This browser can only use a microphone over HTTPS, or on the shack PC itself. To record from here, open ${app} by its https:// address.`
            : source === 'browser'
                ? 'Records with the microphone of the computer or tablet this page is open on, then sends it to the shack PC. Use this when operating remotely.'
                : 'Records with the microphone chosen under Shack PC sound devices.';
    }
    for (const r of [srcBrowser, srcPc]) {
        r.addEventListener('change', () => {
            if (!r.checked || brec || (last && last.recording)) { showSource(); return; }
            source = r.value;
            localStorage.setItem(SOURCE_KEY, source);
            showSource();
            if (source === 'browser') listBrowserMics();
        });
    }

    /** Microphones in this browser, once it has been allowed to use one (before that it hides their names). */
    async function listBrowserMics() {
        if (!browserCanRecord) return;
        try {
            const all = await navigator.mediaDevices.enumerateDevices();
            // The radio's USB Audio CODEC is its receiver, not a microphone.
            const mics = all.filter(d => d.kind === 'audioinput' && d.deviceId && d.deviceId !== 'default'
                && d.deviceId !== 'communications' && !/USB\s+Audio\s+CODEC/i.test(d.label));
            const saved = localStorage.getItem(BROWSER_MIC_KEY) || '';
            browserMic.replaceChildren(el('option', { value: '', text: 'Default microphone' }),
                ...mics.map((d, i) => el('option', { value: d.deviceId, text: d.label || `Microphone ${i + 1}` })));
            browserMic.value = mics.some(d => d.deviceId === saved) ? saved : '';
        } catch { /* keeps the default */ }
    }
    browserMic.addEventListener('change', () => localStorage.setItem(BROWSER_MIC_KEY, browserMic.value));

    async function startBrowserRecording() {
        if (last && (last.playing || last.transmitting)) { err.textContent = 'Wait until the radio stops transmitting.'; return; }
        if (last && last.messages.length >= last.maxMessages) { err.textContent = 'The list is full. Delete a message first.'; return; }
        const audio = { echoCancellation: false, noiseSuppression: false, autoGainControl: false, channelCount: 1 };
        if (browserMic.value) audio.deviceId = { exact: browserMic.value };
        let stream;
        try { stream = await navigator.mediaDevices.getUserMedia({ audio }); }
        catch (e) {
            err.textContent = e && e.name === 'NotAllowedError'
                ? 'The browser was not allowed to use the microphone. Allow it in the address bar and press Record again.'
                : 'No microphone found on this computer.';
            return;
        }
        const ctx = new AudioContext();
        const input = ctx.createMediaStreamSource(stream);
        const proc = ctx.createScriptProcessor(4096, 1, 1);
        const rec = { stream, ctx, input, proc, blocks: [], level: 0, started: performance.now(), samples: 0, max: 0, rate: ctx.sampleRate, armed: false, skipped: false };
        rec.max = Math.round(((last && last.maxSeconds) || 60) * ctx.sampleRate);
        proc.onaudioprocess = e => {
            if (!rec.armed) return;
            // The first block after the beep was partly captured before it
            // ended (the buffer is ~85 ms), so it's dropped.
            if (!rec.skipped) { rec.skipped = true; return; }
            const d = e.inputBuffer.getChannelData(0);
            const room = rec.max - rec.samples;
            if (room <= 0) return;
            const block = new Float32Array(room < d.length ? d.subarray(0, room) : d);
            rec.blocks.push(block);
            rec.samples += block.length;
            rec.level = peakOf(block);
            if (rec.samples >= rec.max) halt();
        };
        input.connect(proc);
        proc.connect(ctx.destination);   // silent: the processor writes nothing to its output
        brec = rec;
        listBrowserMics();               // the names show once the browser has been allowed
        show(last);
        await beep(ctx);
        if (brec !== rec) return;        // stopped during the beep
        rec.armed = true;
        rec.started = performance.now();
        show(last);
        poll();
    }

    function closeBrowserRecording(rec) {
        try { rec.proc.disconnect(); rec.input.disconnect(); } catch { }
        rec.stream.getTracks().forEach(t => t.stop());
        rec.ctx.close().catch(() => { });
    }

    async function finishBrowserRecording() {
        const rec = brec;
        brec = null;
        closeBrowserRecording(rec);
        if (rec.samples < rec.rate * 0.3) { show(last); return; }   // too short to be speech
        const form = new FormData();
        form.append('file', new Blob([encodeWav(rec.blocks, rec.rate)], { type: 'audio/wav' }), 'browser-recording.wav');
        form.append('name', recName.value);
        form.append('source', 'browser');
        state.textContent = 'Sending the recording to the shack PC\u2026';
        try { await json(`${api}/import`, { method: 'POST', body: form }); recName.value = ''; }
        catch (e) { err.textContent = e.message; }
        rows = ''; poll();
    }

    function buildRows(s) {
        list.replaceChildren();
        if (!s.messages.length) {
            list.append(el('p', { class: 'empty', text: 'No messages yet. Record one, or add a .wav file.' }));
            return;
        }
        s.messages.forEach((m, i) => {
            const note = levelNote(m.peakDb);
            const play = el('button', { type: 'button', class: 'play', id: `pvkPlay${i + 1}`, 'data-id': m.id,
                    title: `${m.name} - transmits`, 'aria-label': `${i + 1} ${m.name}, ${secondsText(m.seconds)}. Transmits.` },
                el('span', { class: 't' }, el('b', { text: String(i + 1) }), m.name),
                el('span', { class: 'sub' }, secondsText(m.seconds),
                    note.warn ? el('span', { class: 'warn', text: ` \u00b7 ${note.text}` }) : null));
            play.addEventListener('click', () => playMsg(m.id));
            const tile = el('div', { class: 'tile' }, play);
            if (editing) {
                const name = el('input', { maxlength: String(NAME_MAX), value: m.name, 'aria-label': `Name for message ${i + 1}` });
                name.addEventListener('change', async () => {
                    try { await post('rename', { id: m.id, name: name.value }); } catch (e) { err.textContent = e.message; }
                    rows = ''; poll();
                });
                const del = el('button', { type: 'button', class: 'small', id: `pvkDel${i + 1}`, text: 'Delete', 'aria-label': `Delete message ${i + 1}` });
                del.addEventListener('click', async () => {
                    if (!sure.has(m.id)) {
                        sure.add(m.id);
                        del.textContent = 'Sure?';
                        del.classList.add('sure');
                        setTimeout(() => { sure.delete(m.id); del.textContent = 'Delete'; del.classList.remove('sure'); }, 4000);
                        return;
                    }
                    sure.delete(m.id);
                    try { await post('delete', { id: m.id }); } catch (e) { err.textContent = e.message; }
                    rows = ''; poll();
                });
                tile.append(el('div', { class: 'edit' }, name, del));
            }
            list.append(tile);
        });
    }

    function show(s) {
        last = s;
        const recording = !!brec || !!(s && s.recording);
        const sending = !!(s && (s.playing || s.transmitting));
        state.textContent = arming || (brec && !brec.armed)
            ? 'Recording starts after the beep\u2026'
            : brec
            ? 'Recording in this browser \u00b7 press Stop to keep it'
            : s && s.recording
            ? 'Recording \u00b7 press Stop to keep it'
            : s && s.ready && !sending
            ? ''
            : statusWords(s);
        state.classList.toggle('tx', sending);
        state.classList.toggle('rec', recording || arming);
        stop.classList.toggle('live', sending || recording);
        if (!s) return;
        const key = JSON.stringify(s.messages);
        if (key !== rows) { rows = key; buildRows(s); }
        const busy = !!(s.playing || recording);
        list.querySelectorAll('button.play').forEach(b => {
            b.disabled = !s.ready || busy;
            b.classList.toggle('on', b.dataset.id === s.playing);
        });
        recBtn.disabled = !!s.playing || s.transmitting || (!recording && s.messages.length >= s.maxMessages)
            || (!recording && source === 'browser' && !browserCanRecord);
        recBtn.classList.toggle('on', recording);
        recBtn.textContent = recording ? '\u25a0 Stop and keep' : '\u25cf Record (after the beep)';
        if (arming) recBtn.disabled = true;
        importBtn.disabled = busy;
        srcBrowser.disabled = !browserCanRecord || recording;
        srcPc.disabled = recording;
        const m = meter(brec ? brec.level : s.recording ? s.recordLevel : 0);
        fill.style.width = `${m.pct}%`;
        bar.classList.toggle('hot', m.hot);
        bar.classList.toggle('quiet', m.quiet);
        clock.textContent = brec
            ? recordClock(brec.samples / brec.rate, s.maxSeconds)
            : s.recording ? recordClock(s.recordSeconds, s.maxSeconds) : '';
    }

    async function poll() {
        clearTimeout(timer);
        try { show(await json(`${api}/status`)); } catch { show(null); }
        // Fast while recording or playing, for the level bar and the button lights.
        timer = setTimeout(poll, brec || (last && (last.recording || last.playing || last.transmitting)) ? 100 : 1000);
    }

    async function playMsg(id) {
        if (!last || !last.ready || brec) return;
        err.textContent = '';
        try { await post('play', { id }); } catch (e) { err.textContent = e.message; }
        poll();
    }

    /** STOP and Esc: stop a message (unkeys), or stop and keep a recording. */
    async function halt() {
        err.textContent = '';
        try {
            if (brec) return finishBrowserRecording();
            if (last && last.recording) {
                await post('record/stop', { name: recName.value });
                recName.value = '';
            } else {
                await post('stop');
            }
        } catch (e) { err.textContent = e.message; }
        rows = ''; poll();
    }

    recBtn.addEventListener('click', async () => {
        err.textContent = '';
        if (arming) return;
        if (brec || (last && last.recording)) return halt();
        if (source === 'browser') return startBrowserRecording();
        // The shack PC records only after the beep, so the beep isn't in the message.
        arming = true;
        show(last);
        try { await beep(); await post('record'); } catch (e) { err.textContent = e.message; }
        finally { arming = false; }
        poll();
    });

    importBtn.addEventListener('click', async () => {
        err.textContent = '';
        const f = importFile.files && importFile.files[0];
        if (!f) { err.textContent = 'Choose a .wav file first.'; return; }
        const form = new FormData();
        form.append('file', f);
        form.append('name', recName.value);
        try { await json(`${api}/import`, { method: 'POST', body: form }); importFile.value = ''; recName.value = ''; }
        catch (e) { err.textContent = e.message; }
        rows = ''; poll();
    });

    async function loadDevices() {
        try {
            const d = await json(`${api}/devices`);
            micSel.replaceChildren(el('option', { value: '', text: 'First microphone found' }),
                ...d.inputs.map(n => el('option', { value: n, text: n })));
            outSel.replaceChildren(el('option', { value: '', text: 'Find the USB Audio CODEC' }),
                ...d.outputs.map(n => el('option', { value: n, text: n })));
            micSel.value = d.inputs.includes(d.input) ? d.input : '';
            outSel.value = d.outputs.includes(d.output) ? d.output : '';
            devNote.textContent = [
                d.inputInUse ? `Recording from: ${d.inputInUse}` : 'No microphone on the shack PC (the radio\u2019s USB Audio CODEC is not offered: it is the receiver).',
                d.outputInUse ? `Playing to: ${d.outputInUse}` : 'No radio USB sound device found.',
            ].join(' \u00b7 ');
        } catch (e) { devNote.textContent = e.message; }
    }

    devSave.addEventListener('click', async () => {
        try { await post('devices', { input: micSel.value, output: outSel.value }); devNote.textContent = 'Saved.'; }
        catch (e) { devNote.textContent = e.message; }
        loadDevices(); poll();
    });

    stop.addEventListener('click', halt);
    document.addEventListener('keydown', e => { if (e.key === 'Escape') { e.preventDefault(); halt(); } });
    // Never leave the microphone open when the page goes away.
    window.addEventListener('pagehide', () => { if (brec) { closeBrowserRecording(brec); brec = null; } });

    showSource();
    if (source === 'browser') listBrowserMics();
    loadDevices();
    poll();
}
