// Radio Web Control - SSB voice keyer page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// One button per voice message recorded in the radio, and a STOP button.
// Pressing a message button TRANSMITS that message. Nothing plays by itself:
// the page only sends a message from a click or a key press on its button.
// Esc always stops.
//
// On radios that can (status.canRecord, Yaesu only), a REC button under each
// message records it from the mic. Recording doesn't transmit. STOP or Esc
// ends it, and the radio stops by itself after status.recordSeconds. A bar
// counts the time down. The radio reports no mic level on receive, so the
// level check is the ALC meter while a message plays: a live bar, and the
// peak of each message's last play under its button.

import { statusWords, buttonText, readLabels, cleanLabel, recordingWords, levelWords } from './voice-keyer-data.js';

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.4 system-ui, "Segoe UI", sans-serif; }
.vk { max-width: 640px; margin: 0 auto; padding: 16px; }
.vk h1 { font-size: 1.3rem; margin: 0 0 12px; }
.vk .state { padding: 8px 12px; border-radius: 6px; background: #1d1d1d; border: 1px solid #333; margin-bottom: 12px; }
.vk .state.tx { background: #5a1414; border-color: #c03030; }
.vk .state.rec { background: #4a3a10; border-color: #d0a020; }
.vk button.rec { background: #2a2a2a; border-color: #d0a020; color: #ffd060; padding: 10px; font-size: 1rem; }
.vk button.rec.on { background: #d0a020; color: #111; }
.vk .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 10px; }
.vk .msg { display: flex; flex-direction: column; gap: 4px; }
.vk button { background: #1f4f8a; color: #eee; border: 1px solid #2d6bb5; border-radius: 8px; padding: 16px 10px; cursor: pointer; font: inherit; font-size: 1.1rem; }
.vk button:disabled { opacity: .45; cursor: default; }
.vk button.stop { background: #8a1f1f; border-color: #c03030; width: 100%; margin-top: 14px; font-size: 1.4rem; padding: 18px; }
.vk input { background: #1d1d1d; color: #ccc; border: 1px solid #444; border-radius: 6px; padding: 4px 8px; font: inherit; font-size: .85rem; }
.vk .err { color: #ffcc33; margin-top: 10px; min-height: 1.4em; }
.vk .foot { color: #888; font-size: .9rem; }
.vk .bar { position: relative; height: 10px; background: #222; border: 1px solid #444; border-radius: 5px; overflow: hidden; margin: -4px 0 12px; }
.vk .bar > i { position: absolute; left: 0; top: 0; bottom: 0; background: #d0a020; }
.vk .alc { display: flex; align-items: center; gap: 8px; margin: -4px 0 12px; font-size: .9rem; }
.vk .alc .bar { flex: 1; margin: 0; height: 14px; }
.vk .alc .bar > i { background: #3a9a3a; }
.vk .alc .bar.over > i { background: #c03030; }
.vk .alc .bar > b { position: absolute; top: 0; bottom: 0; width: 2px; background: #eee; }
.vk .alc span { min-width: 3.5em; text-align: right; }
.vk .level { color: #aaa; font-size: .8rem; min-height: 1.2em; }
.vk .level.over { color: #ff7060; }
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
    const recFill = el('i');
    const recBar = el('div', { class: 'bar', id: 'voiceRecBar', 'aria-hidden': 'true' }, recFill);
    recBar.hidden = true;
    const alcFill = el('i');
    const alcMark = el('b');
    const alcTrack = el('div', { class: 'bar' }, alcFill, alcMark);
    const alcValue = el('span', { text: '0%' });
    const alcRow = el('div', { class: 'alc', id: 'voiceAlc' }, el('span', { text: 'ALC' }), alcTrack, alcValue);
    alcRow.hidden = true;

    root.append(el('div', { class: 'vk' },
        el('h1', { text: 'Voice keyer' }),
        state, recBar, alcRow, grid, stop, err,
        el('p', { class: 'foot', text:
            'Each button transmits a message recorded in the radio. Messages play only in LSB, USB, AM or FM. ' +
            'Name a button in the box under it. ' +
            'Where a REC button shows, press it, press the mic PTT once to start, speak (up to 20 seconds; recording does not transmit), then press STOP. ' +
            'Play a message into a dummy load to check its level on the ALC bar. ' + howTo })));

    let channels = 0;
    let labels = [];
    let buttons = [];
    let ready = false;
    let timer = 0;
    let canRecord = false;
    let recordSeconds = 20;
    let recording = 0;          // channel being recorded, 0 for none
    let recordEnds = 0;
    let recTick = 0;
    let recButtons = [];
    let lastStatus = null;
    let levelLines = [];
    let playing = 0;            // channel last played, until its transmission ends
    let playPeak = 0;
    let sawTx = false;
    let playStarted = 0;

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
        recButtons = [];
        levelLines = [];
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
            const rec = el('button', { type: 'button', class: 'rec', id: `voiceRec${i}`, text: `REC ${i}`, disabled: true,
                'aria-label': `Record message ${i} from the mic` });
            rec.hidden = !canRecord;
            rec.addEventListener('click', () => record(i));
            const level = el('div', { class: 'level', id: `voiceLevel${i}` });
            buttons.push(b);
            recButtons.push(rec);
            levelLines.push(level);
            grid.append(el('div', { class: 'msg' }, b, name, level, rec));
        }
    }

    function show(s) {
        lastStatus = s;
        const rec = !!(s && s.canRecord);
        if (s && s.recordSeconds) recordSeconds = s.recordSeconds;
        if (s && s.channels && (s.channels !== channels || rec !== canRecord)) { canRecord = rec; build(s.channels); }
        ready = !!(s && s.ready);
        if (recording && performance.now() > recordEnds) endRecording();
        state.textContent = recording ? recordingWords(recording, (recordEnds - performance.now()) / 1000) : statusWords(s);
        state.classList.toggle('tx', !recording && !!(s && s.transmitting));
        state.classList.toggle('rec', !!recording);
        recBar.hidden = !recording;
        if (recording) recFill.style.width = `${Math.max(0, Math.min(100, (recordEnds - performance.now()) / (recordSeconds * 10)))}%`;
        showAlc(s);
        for (const b of buttons) b.disabled = !ready || !!recording;
        recButtons.forEach((b, i) => {
            b.hidden = !canRecord;
            b.disabled = !ready || (!!recording && recording !== i + 1) || !!(s && s.transmitting);
            b.classList.toggle('on', recording === i + 1);
            b.textContent = recording === i + 1 ? `● REC ${i + 1}` : `REC ${i + 1}`;
        });
    }

    // The ALC bar while transmitting, and each message's peak once it ends.
    function showAlc(s) {
        const tx = !!(s && s.transmitting);
        const alc = tx ? Math.max(0, Math.min(100, Number(s.alc) || 0)) : 0;
        const limit = s && Number.isFinite(s.alcLimit) ? s.alcLimit : 50;
        alcRow.hidden = !tx;
        alcFill.style.width = `${alc}%`;
        alcMark.style.left = `${limit}%`;
        alcTrack.classList.toggle('over', alc > limit);
        alcValue.textContent = `${Math.round(alc)}%`;
        if (!playing) return;
        if (tx) { sawTx = true; playPeak = Math.max(playPeak, alc); return; }
        if (sawTx || performance.now() - playStarted > 5000) {
            const line = levelLines[playing - 1];
            if (line && sawTx) {
                line.textContent = levelWords(playPeak, limit);
                line.classList.toggle('over', playPeak > limit);
            }
            playing = 0;
        }
    }

    function endRecording() {
        recording = 0;
        clearInterval(recTick);
    }

    async function poll() {
        clearTimeout(timer);
        try { show(await json(`${api}/status`)); } catch { show(null); }
        // Faster while a message plays, so the ALC bar keeps up with the voice.
        timer = setTimeout(poll, playing || (lastStatus && lastStatus.transmitting) ? 200 : 1000);
    }

    async function play(n) {
        if (!ready) return;
        err.textContent = '';
        try {
            await json(`${api}/play`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ channel: n }) });
            playing = n; playPeak = 0; sawTx = false; playStarted = performance.now();
        }
        catch (e) { err.textContent = e.message; }
        poll();
    }

    async function record(n) {
        if (!ready || !canRecord) return;
        if (recording === n) return halt();
        if (recording) return;
        err.textContent = '';
        try {
            await json(`${api}/record`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ channel: n }) });
            recording = n;
            recordEnds = performance.now() + recordSeconds * 1000;
            clearInterval(recTick);
            recTick = setInterval(() => show(lastStatus), 250);
        }
        catch (e) { err.textContent = e.message; }
        poll();
    }

    async function halt() {
        err.textContent = '';
        if (recording) {
            endRecording();
            try { await json(`${api}/record/stop`, { method: 'POST' }); }
            catch (e) { err.textContent = e.message; }
            return poll();
        }
        try { await json(`${api}/stop`, { method: 'POST' }); }
        catch (e) { err.textContent = e.message; }
        poll();
    }

    stop.addEventListener('click', halt);
    document.addEventListener('keydown', e => { if (e.key === 'Escape') { e.preventDefault(); halt(); } });

    poll();
}
