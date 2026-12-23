// CW Paddle test page (Pages/CwPaddle.cshtml): MIDI paddle -> iambic keyer
// -> sidetone, with what was sent read back as text and every MIDI message
// and element logged. With Send to the shack PC ticked, each element also
// goes to the app over the hub (RadioHub.CwKey), which plays it after its
// jitter buffer and reports back. Dry run: the app only logs; nothing keys the
// radio.
//
// Shared by YWC and IWC (core/js/ui). Each app's CwPaddle.cshtml names itself
// on the script tag: data-app-short ("YWC"), data-app-name ("Yaesu Web
// Control") and data-no-port-text (what to say while no key port is chosen).
// The settings key is "<short, lower case>.cwPaddle", as it always was.

import { IambicKeyer, ElementDecoder } from '../cw/iambic-keyer.js';
import { Sidetone } from '../cw/sidetone.js';
import { MidiPaddle } from '../cw/paddle-midi.js';
import { KeyLink } from '../cw/key-link.js';
import { mountFirmwareBox } from '../cw/paddle-firmware-box.js';
import { keyPortOptions, keyPortStatusText, keySignalName } from '../cw/key-line-text.js';

// A module script has no document.currentScript, so find the tag by its src.
const page = document.querySelector('script[src*="cw-paddle-page.js"]')?.dataset ?? {};
const APP = page.appShort || 'the shack PC';
const APP_NAME = page.appName || APP;
const NO_PORT_TEXT = page.noPortText || 'Choose the port that keys the radio.';

const STORE = `${(page.appShort || 'rwc').toLowerCase()}.cwPaddle`;
const DEFAULTS = { device: '', ditNote: 20, dahNote: 21, channel: 0, swap: false,
                   wpm: 20, mode: 'B', stuckS: 5, tone: true, pitch: 600, volume: 30, link: false,
                   signal: 'DTR' };
let settings = { ...DEFAULTS };
try { settings = { ...DEFAULTS, ...JSON.parse(localStorage.getItem(STORE) || '{}') }; } catch { /* keep defaults */ }
const save = () => localStorage.setItem(STORE, JSON.stringify(settings));

const $ = id => document.getElementById(id);
const t0 = performance.now();
const stamp = ms => (ms - t0).toFixed(1).padStart(10);

const LOG_LINES = 500;
function log(text, at = performance.now()) {
    const el = $('cwpLog');
    const atBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 4;
    el.append(`${stamp(at)}  ${text}\n`);
    while (el.childNodes.length > LOG_LINES) el.removeChild(el.firstChild);
    if (atBottom) el.scrollTop = el.scrollHeight;
}

// --- The parts -----------------------------------------------------------

// The link to the shack PC. Packets are fire-and-forget (connection.send):
// waiting for each to be acknowledged would hold the next one up.
const hub = window.cwpHub;   // built in CwPaddle.cshtml
const link = new KeyLink({
    send: packet => {
        if (hub.state !== signalR.HubConnectionState.Connected) return;
        hub.send('CwKey', packet).catch(e => log(`shack  send failed: ${e.message}`));
    },
});
// A summary of each burst of keying, a second after the shack goes quiet,
// so a long log need not be read line by line. It is also how the operator
// judges the timing on their own PCs (Fabio, D#274): how late the shack's
// timer played the elements, and how much of the jitter buffer the network
// used up (the buffer less the least that was left when an event arrived).
let burst = null;
let bufferMs = null;
let burstTimer = 0;
function burstSummary() {
    const b = burst;
    burst = null;
    const safety = b.safety ? `${b.safety} safety let-go${b.safety === 1 ? '' : 's'}` : 'no safety let-go';
    const net = b.minLeft == null || bufferMs == null ? ''
        : b.minLeft < 0 ? `, network jitter over the ${bufferMs} ms buffer by ${(-b.minLeft).toFixed(0)} ms: some keying played late`
        : `, network jitter up to ${(bufferMs - b.minLeft).toFixed(0)} of the ${bufferMs} ms buffer`;
    log(`shack  SUMMARY: ${b.elements} elements, lengths within ${b.maxErr.toFixed(1)} ms of sent, ` +
        `timer up to ${b.maxLate.toFixed(1)} ms late${net}, ${safety}`);
}
hub.on('CwKeyReport', r => {
    const late = r.kind === 'key' && r.lateMs > 1 ? `  (${r.lateMs.toFixed(1)} ms late)` : '';
    log(`shack  ${r.kind === 'safety' ? '!! ' : ''}${r.text}${late}`);
    if (r.kind === 'busy') { $('cwpLinkStatus').textContent = 'Another browser has the key: close its tab.'; return; }
    burst ??= { elements: 0, maxErr: 0, maxLate: 0, minLeft: null, safety: 0 };
    if (r.kind === 'safety') burst.safety++;
    if (r.kind === 'key') burst.maxLate = Math.max(burst.maxLate, r.lateMs ?? 0);
    if (r.kind === 'key' && r.bufferLeftMs != null) burst.minLeft = Math.min(burst.minLeft ?? Infinity, r.bufferLeftMs);
    if (r.playedMs != null && r.sentMs != null) {
        burst.elements++;
        burst.maxErr = Math.max(burst.maxErr, Math.abs(r.playedMs - r.sentMs));
    }
    clearTimeout(burstTimer);
    burstTimer = setTimeout(burstSummary, 1000);
});
function linkStatus() {
    const s = $('cwpLinkStatus');
    if (!settings.link) s.textContent = 'Not sending.';
    else if (hub.state === signalR.HubConnectionState.Connected)
        s.textContent = keyPort ? `Sending to ${APP}: it keys the radio by ${keySignal} on ${keyPort}.` : `Sending to ${APP} (dry run: it logs, keys nothing).`;
    else s.textContent = `Hub ${hub.state.toLowerCase()}: waiting to send.`;
}

// The key line: the dry run, or DTR or RTS on a COM port of the shack PC.
// The port is the app's choice, not this page's: it starts as the dry run
// whenever the app starts, and this page only shows it and asks to change it.
// DTR or RTS is remembered here (settings.signal) and sent with the port.
let keyPort = null;
let keySignal = 'DTR';
// Undefined at first, so the first answer from the app is always logged.
let loggedKeyLine;
function showKeyLine() {
    const banner = $('cwpBanner');
    banner.classList.toggle('live', !!keyPort);
    banner.textContent = keyPort
        ? `Keying the radio: ${keySignal} on ${keyPort}. The radio transmits, even with BREAK-IN off.`
        : `Dry run: nothing is sent to the radio. With Send to the shack PC ticked, ${APP} plays the keying into its log only; it opens no COM port and keys nothing.`;
    linkStatus();
}
async function loadKeyLine() {
    const sel = $('cwpKeyPort'), status = $('cwpKeyPortStatus');
    let st;
    try { st = await hub.invoke('CwKeyLineStatus'); } catch (e) { status.textContent = `Could not ask ${APP}: ${e.message}`; return; }
    keyPort = st.keyPort ?? null;
    keySignal = keySignalName(st.keySignal ?? settings.signal);
    bufferMs = st.bufferMs ?? null;
    // Logged when the page first learns it and whenever it changes, so the
    // log never says dry run while the app is keying the radio.
    const line = keyPort ? `${keySignal} on ${keyPort}` : null;
    if (line !== loggedKeyLine) {
        log(line ? `key line: ${line}. The radio transmits.` : 'key line: dry run. Nothing is sent to the radio; the shack PC only logs.');
        loggedKeyLine = line;
    }
    // YWC disables the CAT port; IWC labels the CI-V port but allows it. The
    // rules, and the untested-platform note, are in key-line-text.js.
    sel.replaceChildren(...keyPortOptions(st).map(o => {
        const opt = new Option(o.label, o.value);
        opt.disabled = o.disabled;
        return opt;
    }));
    sel.value = keyPort ?? '';
    const sig = $('cwpKeySignal');
    if (sig) sig.value = keyPort ? keySignal : keySignalName(settings.signal);
    status.textContent = keyPortStatusText(st, keyPort, NO_PORT_TEXT);
    showKeyLine();
}
async function setKeyLine() {
    const sel = $('cwpKeyPort'), status = $('cwpKeyPortStatus');
    const port = sel.value || null;
    const signal = keySignalName(settings.signal);
    status.textContent = port ? `Opening ${port} (${signal})...` : '';
    let err;
    try { err = await hub.invoke('CwSetKeyLine', port, signal); } catch (e) { err = e.message; }
    if (err) log(`key line: ${err}`);
    await loadKeyLine();
    if (err) status.textContent = err;
}
$('cwpKeyPort').addEventListener('change', setKeyLine);
// DTR or RTS: remembered here. With a port chosen, the app reopens it on the new line.
$('cwpKeySignal')?.addEventListener('change', () => {
    settings.signal = keySignalName($('cwpKeySignal').value);
    save();
    if ($('cwpKeyPort').value) setKeyLine();
});

function hubUp() { linkStatus(); loadKeyLine(); }
hub.onreconnecting(linkStatus);
hub.onreconnected(hubUp);
hub.onclose(linkStatus);
hub.start().then(hubUp, e => { log(`Hub did not connect: ${e.message}`); linkStatus(); });
function setLink(on) {
    settings.link = on;
    save();
    if (on) link.start(); else link.stop();
    linkStatus();
}

const sidetone = new Sidetone({ pitchHz: settings.pitch, volume: settings.volume / 100 });
// Each character also goes to the CW Send log in the other pages.
const decoder = new ElementDecoder(s => {
    $('cwpCopy').textContent += s;
    if (hub.state === signalR.HubConnectionState.Connected) hub.send('CwPaddleText', s).catch(() => { });
});

function lightKey(start, end) {
    const now = performance.now();
    setTimeout(() => $('cwpKeyLamp').classList.add('on'), Math.max(0, start - now));
    setTimeout(() => $('cwpKeyLamp').classList.remove('on'), Math.max(0, end - now));
}

const keyer = new IambicKeyer({
    wpm: settings.wpm, mode: settings.mode, stuckMs: settings.stuckS * 1000,
    onElement: ({ paddle, start, end }) => {
        const now = performance.now();
        if (settings.tone) sidetone.element(start, end);
        link.element(start, end);
        lightKey(start, end);
        decoder.element(paddle, start, end, keyer.unitMs);
        // "timer N ms late": the keyer woke late but kept the element's proper start.
        const when = start > now + 0.5 ? `  (starts in ${(start - now).toFixed(1)} ms)`
                   : start < now - 0.5 ? `  (timer ${(now - start).toFixed(1)} ms late, start kept)` : '';
        log(`keyer  ${paddle === 'dit' ? 'dit' : 'DAH'}  ${(end - start).toFixed(0)} ms${when}`, start);
    },
    onStop: () => { sidetone.cancel(); link.abort(); $('cwpKeyLamp').classList.remove('on'); },
    onStuck: p => log(`${p} paddle held over ${(keyer.stuckAfterMs / 1000).toFixed(1)} s: treated as let go until it is released`),
});

setInterval(() => { if (!keyer.busy) decoder.idle(performance.now()); }, 50);

const paddle = new MidiPaddle({
    ditNote: settings.ditNote, dahNote: settings.dahNote, channel: settings.channel, swap: settings.swap,
    onPaddle: (p, down) => {
        $(p === 'dit' ? 'cwpDitLamp' : 'cwpDahLamp').classList.toggle('on', down);
        keyer.paddle(p, down);
    },
    onMessage: ({ input, data, at, paddle: p, down }) => {
        const hex = data.map(b => b.toString(16).padStart(2, '0').toUpperCase()).join(' ');
        log(`midi   ${hex.padEnd(9)}  ${p ? `${p} ${down ? 'pressed' : 'let go'}` : '(not a paddle note)'}  [${input}]`, at);
    },
    onDevices: list => {
        const sel = $('cwpDevice');
        const keep = settings.device;
        sel.replaceChildren(new Option('All MIDI inputs', ''));
        for (const d of list) sel.add(new Option(`${d.name}${d.state === 'connected' ? '' : ' (not connected)'}`, d.id));
        sel.value = list.some(d => d.id === keep) ? keep : '';
        const names = list.filter(d => d.state === 'connected').map(d => d.name);
        $('cwpStatus').textContent = names.length ? `MIDI inputs: ${names.join(', ')}` : 'No MIDI inputs found. Plug the paddle in.';
    },
});

// --- Controls --------------------------------------------------------------

const ch = $('cwpChannel');
ch.add(new Option('Any', '0'));
for (let i = 1; i <= 16; i++) ch.add(new Option(String(i), String(i)));

$('cwpDitNote').value = settings.ditNote;
$('cwpDahNote').value = settings.dahNote;
ch.value = String(settings.channel);
$('cwpSwap').checked = settings.swap;
$('cwpWpm').value = settings.wpm;
$('cwpMode').value = settings.mode;
$('cwpStuck').value = settings.stuckS;
$('cwpTone').checked = settings.tone;
$('cwpPitch').value = settings.pitch;
$('cwpVolume').value = settings.volume;
$('cwpLink').checked = settings.link;
if (settings.link) setLink(true);

function numberSetting(id, key, min, max, apply) {
    $(id).addEventListener('change', () => {
        const v = Math.round(Number($(id).value));
        if (!Number.isFinite(v) || v < min || v > max) { $(id).value = settings[key]; return; }
        settings[key] = v;
        save();
        apply(v);
    });
}
numberSetting('cwpDitNote', 'ditNote', 0, 127, v => { paddle.releaseAll(); paddle.ditNote = v; });
numberSetting('cwpDahNote', 'dahNote', 0, 127, v => { paddle.releaseAll(); paddle.dahNote = v; });
numberSetting('cwpWpm', 'wpm', 5, 50, v => { keyer.wpm = v; });
numberSetting('cwpStuck', 'stuckS', 1, 30, v => { keyer.stuckMs = v * 1000; });
numberSetting('cwpPitch', 'pitch', 300, 1200, v => { sidetone.pitch = v; });

ch.addEventListener('change', () => { settings.channel = Number(ch.value); save(); paddle.releaseAll(); paddle.channel = settings.channel; });
$('cwpSwap').addEventListener('change', () => { settings.swap = $('cwpSwap').checked; save(); paddle.releaseAll(); paddle.swap = settings.swap; });
$('cwpMode').addEventListener('change', () => { settings.mode = $('cwpMode').value; save(); keyer.mode = settings.mode; });
$('cwpTone').addEventListener('change', () => { settings.tone = $('cwpTone').checked; save(); if (!settings.tone) sidetone.cancel(); });
$('cwpVolume').addEventListener('input', () => { settings.volume = Number($('cwpVolume').value); save(); sidetone.volume = settings.volume / 100; });
$('cwpDevice').addEventListener('change', () => { settings.device = $('cwpDevice').value; save(); paddle.select(settings.device); });
$('cwpLink').addEventListener('change', () => setLink($('cwpLink').checked));
$('cwpClearCopy').addEventListener('click', () => { $('cwpCopy').textContent = ''; });
// A fresh start for the next test: the summary counts start again too.
$('cwpClearLog').addEventListener('click', () => {
    $('cwpLog').textContent = '';
    clearTimeout(burstTimer);
    burst = null;
});

$('cwpConnect').addEventListener('click', async () => {
    // Audio may only start from a click, so the sidetone starts here too.
    try { await sidetone.start(); } catch (e) { log(`Sidetone could not start: ${e.message}`); }
    if (!MidiPaddle.supported) {
        $('cwpStatus').textContent = 'This browser has no Web MIDI. Use Chrome or Edge, on https or localhost.';
        return;
    }
    try {
        await paddle.open();
        paddle.select(settings.device);
        $('cwpConnect').disabled = true;
        $('cwpConnect').textContent = 'Connected';
        log('MIDI open');
    } catch (e) {
        $('cwpStatus').textContent = `MIDI was refused or failed: ${e.message}`;
        log(`MIDI failed: ${e.message}`);
    }
});

// A hidden tab's timers are slowed by the browser, and the keyer's with them.
document.addEventListener('visibilitychange', () => {
    if (document.hidden) {
        keyer.stop();
        log('Page hidden: keyer stopped (the browser slows timers in hidden tabs)');
    }
});
window.addEventListener('pagehide', () => { keyer.stop(); paddle.releaseAll(); link.stop(); });

// The ESP32-S3 paddle adapter's firmware. Updating restarts the adapter, so
// the keyer lets go first.
mountFirmwareBox($('cwpFirmware'), {
    firmwareUrl: '/firmware/paddle-adapter/',
    appName: APP_NAME,
    beforeUpdate: () => { keyer.stop(); paddle.releaseAll(); log('Paddle adapter restarting for a firmware update: keyer stopped'); },
});

log('Page open.');
