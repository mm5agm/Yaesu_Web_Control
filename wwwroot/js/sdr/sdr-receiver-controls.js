// SDR receiver panel (gain, correction, FFT, device state) behind an "RX" button.
// YWC-only: uses /api/sdr. An FFT length restarts the workers.

const API = '/api/sdr';
const POLL_MS = 2000;
const GR_MIN = 20, GR_MAX = 59, LNA_MAX = 9;
const WIDE_SIZES = [512, 1024, 2048, 4096, 8192, 16384, 32768, 65536];
const ZOOM_SIZES = [4096, 8192, 16384, 32768, 65536];

export const RECEIVER_TITLE =
    'Receiver - FFT settings (both SDRs) and, for an SDRplay, gain, DC/IQ correction ' +
    'and the state of the receiver.';

const STYLE_ID = 'sdr-receiver-style';
const CSS = `
.sdr-rx-panel{position:fixed;z-index:3000;width:21rem;max-width:calc(100vw - 1rem);padding:.6rem .7rem;
  background:#1c1f24;color:#e6e6e6;border:1px solid #555;border-radius:.4rem;box-shadow:0 .5rem 1.5rem rgba(0,0,0,.5);
  font:12px/1.35 system-ui,sans-serif}
.sdr-rx-panel h4{margin:.5rem 0 .2rem;font-size:11px;letter-spacing:.06em;text-transform:uppercase;color:#9ab}
.sdr-rx-panel h4:first-of-type{margin-top:0}
.sdr-rx-panel .sdr-rx-head{display:flex;justify-content:space-between;align-items:center;margin-bottom:.3rem;font-weight:600}
.sdr-rx-panel .sdr-rx-row{display:flex;align-items:center;gap:.4rem;margin:.2rem 0}
.sdr-rx-panel .sdr-rx-row>label{flex:0 0 5.2rem;color:#bbb}
.sdr-rx-panel select,.sdr-rx-panel input[type=number]{flex:1;min-width:0;background:#111;color:#eee;border:1px solid #666;border-radius:.25rem;padding:.1rem .25rem}
.sdr-rx-panel input[type=range]{flex:1;min-width:0}
.sdr-rx-panel .sdr-rx-val{flex:0 0 2.6rem;text-align:right;font-variant-numeric:tabular-nums}
.sdr-rx-panel .sdr-rx-note{color:#9ab;font-size:11px;margin:.1rem 0}
.sdr-rx-panel .sdr-rx-dev{font-family:ui-monospace,Consolas,monospace;font-size:11px;white-space:pre-wrap;color:#cfd}
.sdr-rx-panel .sdr-rx-warn{color:#f90}
.sdr-rx-panel button.sdr-rx-x{background:none;border:0;color:#ccc;font-size:16px;line-height:1;cursor:pointer}
`;

function ensureStyle() {
    if (document.getElementById(STYLE_ID)) return;
    const s = document.createElement('style');
    s.id = STYLE_ID;
    s.textContent = CSS;
    document.head.append(s);
}

const el = (tag, props = {}, ...kids) => {
    const e = Object.assign(document.createElement(tag), props);
    e.append(...kids);
    return e;
};
const opt = (value, text) => new Option(text, String(value));
const row = (label, ...ctl) => el('div', { className: 'sdr-rx-row' }, el('label', { textContent: label }), ...ctl);

async function getJson(url) {
    try { const r = await fetch(url); return r.ok ? await r.json() : null; } catch { return null; }
}
async function postJson(url, body) {
    try {
        const r = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
        const json = await r.json().catch(() => ({}));
        return r.ok ? json : { error: json.error ?? json.title ?? `HTTP ${r.status}` };
    } catch (e) { return { error: e.message }; }
}

export function describeDevice(d) {
    if (!d) return 'No report from the SDR yet.';
    const { accepted: a, reported: r, measured: m } = d;
    const on = v => v ? 'on' : 'off';
    const out = [
        d.device ?? 'SDR',
        `Accepted  ADC ${a.fsHz / 1e6} MS/s${a.adcBits ? ` (${a.adcBits} bit)` : ''}  IF ${a.ifKHz ? `${a.ifKHz} kHz` : 'zero'}`,
        `          filter ${a.bwKHz} kHz  decim ${a.decim} -> ${a.nominalHz / 1e3} kS/s`,
        `          ${a.gainMode}  ${a.gainMode === 'agc' ? 'start ' : ''}GR ${a.grDb} dB  LNA ${a.lnaState}`,
        `          DC ${on(a.dcEnable)}  IQ ${on(a.iqEnable)}${a.overridden ? '  (override)' : ''}`,
        r.grDb == null ? 'Reported  no gain event yet' : `Reported  GR ${r.grDb} dB  LNA GR ${r.lnaGrDb} dB`,
        `          ${r.grDb == null ? '' : `system gain ${r.gainDb} dB  `}overload ${r.overloaded ? 'YES' : 'no'}`,
        `Measured  ${m.rateHz == null ? '-' : `${(m.rateHz / 1e3).toFixed(1)} kS/s`}  dropped ${m.dropped}`,
    ];
    if (d.error) out.push(d.error);
    return out.join('\n');
}

let openPanel = null;

function closePanel() {
    if (!openPanel) return;
    clearInterval(openPanel.timer);
    openPanel.root.remove();
    document.removeEventListener('pointerdown', openPanel.outside, true);
    document.removeEventListener('keydown', openPanel.key, true);
    openPanel = null;
}

function buildPanel(vfo) {
    const gmSel   = el('select', { ariaLabel: 'Gain mode' }, opt('guard', 'Guard (reduce on overload)'), opt('fixed', 'Fixed'), opt('agc', 'AGC'));
    const grRng   = el('input', { type: 'range', min: GR_MIN, max: GR_MAX, step: 1, ariaLabel: 'Gain reduction in dB' });
    const grVal   = el('span', { className: 'sdr-rx-val' });
    const lnaRng  = el('input', { type: 'range', min: 0, max: LNA_MAX, step: 1, ariaLabel: 'LNA state' });
    const lnaVal  = el('span', { className: 'sdr-rx-val' });
    const dcChk   = el('input', { type: 'checkbox', ariaLabel: 'DC offset correction' });
    const iqChk   = el('input', { type: 'checkbox', ariaLabel: 'IQ imbalance correction' });
    const winSel  = el('select', { ariaLabel: 'FFT window' }, opt('hann', 'Hann'), opt('hamming', 'Hamming'), opt('blackmanharris', 'Blackman-Harris'));
    const avgNum  = el('input', { type: 'number', min: 0, max: 5000, step: 50, ariaLabel: 'Averaging in ms' });
    const wideSel = el('select', { ariaLabel: 'FFT length above 100 kHz' }, ...WIDE_SIZES.map(n => opt(n, String(n))));
    const zoomSel = el('select', { ariaLabel: 'FFT length up to 100 kHz' }, ...ZOOM_SIZES.map(n => opt(n, String(n))));
    const note    = el('div', { className: 'sdr-rx-note', role: 'status' });
    const refused = el('div', { className: 'sdr-rx-note sdr-rx-warn' });
    const dev     = el('div', { className: 'sdr-rx-dev' });
    const close   = el('button', { type: 'button', className: 'sdr-rx-x', textContent: '×', title: 'Close', ariaLabel: 'Close the receiver panel' });

    // SDRplay only.
    const rsp = el('div', { hidden: true },
        el('h4', { textContent: 'Gain' }), row('Mode', gmSel),
        row('GR dB', grRng, grVal), row('LNA', lnaRng, lnaVal),
        el('h4', { textContent: 'Correction (API)' }),
        row('DC offset', dcChk), row('IQ imbalance', iqChk));
    const device = el('div', { hidden: true }, el('h4', { textContent: 'Device' }), dev);
    const root = el('div', { className: 'sdr-rx-panel', role: 'dialog', ariaLabel: `Receiver, SDR ${vfo}` },
        el('div', { className: 'sdr-rx-head' }, el('span', { textContent: `Receiver · SDR ${vfo}` }), close),
        rsp,
        el('h4', { textContent: 'FFT (both SDRs)' }), row('Window', winSel), row('Average ms', avgNum),
        row('Length >100k', wideSel), row('Length ≤100k', zoomSel),
        note, refused, device);

    let busy = 0;      // while a change is in flight the poll must not overwrite the controls
    const say = (text, warn = false) => { note.textContent = text; note.classList.toggle('sdr-rx-warn', warn); };

    function show(info) {
        if (!info || busy) return;
        rsp.hidden = device.hidden = !info.sdrplay;
        lnaRng.max = info.device?.lnaMax ?? LNA_MAX;
        gmSel.value = info.gain.mode;
        if (document.activeElement !== grRng)  grRng.value = info.gain.grDb;
        if (document.activeElement !== lnaRng) lnaRng.value = info.gain.lnaState;
        grVal.textContent = grRng.value; lnaVal.textContent = lnaRng.value;
        if (info.correction) {
            dcChk.checked = info.correction.dcEnable;
            iqChk.checked = info.correction.iqEnable;
        }
        winSel.value = info.fft.window;
        if (document.activeElement !== avgNum) avgNum.value = info.fft.averageMs;
        wideSel.value = String(info.fft.wideFftSize);
        zoomSel.value = String(info.fft.zoomFftSize);
        refused.textContent = (info.refused ?? []).map(e => `Requested, not applied: ${e}`).join(' ');
        dev.textContent = describeDevice(info.device);
    }
    const refresh = async () => { if (!document.hidden) show(await getJson(`${API}/receiver/${vfo}`)); };

    async function send(what, p, restarts = false) {
        busy++;
        say(restarts ? 'Restarting the SDR…' : 'Saving…');
        const r = await p;
        busy--;
        say(r.error ? `${what} was not saved: ${r.error}` : '', !!r.error);
        // A focused control is not overwritten by refresh; let a refused value go back.
        if (r.error) document.activeElement?.blur();
        setTimeout(refresh, 300);
    }
    const sendGain = () => send('Gain', postJson(`${API}/gain/${vfo}`, { mode: gmSel.value, grDb: Number(grRng.value), lnaState: Number(lnaRng.value) }));
    const sendFft  = restarts => send('FFT', postJson(`${API}/fft`, {
        window: winSel.value, averageMs: Number(avgNum.value) || 0,
        wideFftSize: Number(wideSel.value), zoomFftSize: Number(zoomSel.value),
    }), restarts);

    const sendCorrection = () => send('Correction', postJson(`${API}/correction/${vfo}`, {
        dcEnable: dcChk.checked, iqEnable: iqChk.checked,
    }));
    for (const c of [dcChk, iqChk]) c.addEventListener('change', sendCorrection);
    gmSel.addEventListener('change', sendGain);
    for (const [r, v] of [[grRng, grVal], [lnaRng, lnaVal]]) {
        r.addEventListener('input', () => { v.textContent = r.value; });
        r.addEventListener('change', sendGain);   // on release: each POST saves settings
    }
    winSel.addEventListener('change', () => sendFft(false));
    avgNum.addEventListener('change', () => { avgNum.value = Math.min(5000, Math.max(0, Number(avgNum.value) || 0)); sendFft(false); });
    wideSel.addEventListener('change', () => sendFft(true));
    zoomSel.addEventListener('change', () => sendFft(true));
    close.addEventListener('click', closePanel);

    return { root, refresh };
}

export function toggleReceiverPanel(vfo, anchor) {
    const same = openPanel?.vfo === vfo;
    closePanel();
    if (same) return;
    ensureStyle();
    const { root, refresh } = buildPanel(vfo);
    document.body.append(root);
    const r = anchor.getBoundingClientRect();
    const w = root.offsetWidth, h = root.offsetHeight;
    root.style.left = Math.max(4, Math.min(r.left, innerWidth - w - 4)) + 'px';
    root.style.top = (r.bottom + h + 8 < innerHeight ? r.bottom + 4 : Math.max(4, r.top - h - 4)) + 'px';
    openPanel = {
        vfo, root,
        timer: setInterval(refresh, POLL_MS),
        outside: e => { if (!root.contains(e.target) && !anchor.contains(e.target)) closePanel(); },
        key: e => { if (e.key === 'Escape') closePanel(); },
    };
    document.addEventListener('pointerdown', openPanel.outside, true);
    document.addEventListener('keydown', openPanel.key, true);
    refresh();
}

/** RX button for a VFO; hidden until the server reports an SDR. */
export function receiverButton(vfo, className) {
    const b = el('button', { type: 'button', className: className + ' sdr-rx-btn', textContent: 'RX', title: RECEIVER_TITLE });
    b.setAttribute('aria-label', `Receiver settings for SDR ${vfo}: gain, correction and FFT`);
    b.style.display = 'none';
    b.addEventListener('click', e => { e.stopPropagation(); toggleReceiverPanel(vfo, b); });
    // Keep the click from reaching click-to-tune.
    for (const ev of ['pointerdown', 'wheel']) b.addEventListener(ev, e => e.stopPropagation());
    getJson(`${API}/receiver/${vfo}`).then(info => { if (info?.sdr) b.style.display = ''; });
    return b;
}

/** Insert the RX button before `before`, else append. */
export function addReceiverTo(strip, vfo, className, before = null) {
    if (!strip) return null;
    const b = receiverButton(vfo, className);
    const at = before && strip.querySelector(before);
    if (at) strip.insertBefore(b, at); else strip.append(b);
    return b;
}
