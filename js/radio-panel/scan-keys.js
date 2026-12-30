// Radio Web Control – the radio panel's scan keys, shared by YWC and IWC.
// M▸SCAN starts the scan of the memory list or a bank, with the settings in
// the Memories window's M▸SCAN panel. RADIO SCAN lists the radio's own scans
// (memory, select memory, VFO, programmed, ΔF, PMS: whichever the radio has,
// from radio-support radioScans) and its scan resume (scanResume). A press
// while any scan runs stops it.
// Everything goes through list-scan.js, so the Memories window, the Memory
// Panel and these keys start, stop and report the same scans.

import * as listScan from '../ui/list-scan.js';

// Short names for the key's second line.
const SHORT = {
    'memory': 'MEM', 'select': 'SEL', 'mode-select': 'MODE', 'vfo-up': 'VFO ▴', 'vfo-down': 'VFO ▾',
    'pms': 'PMS', 'programmed': 'PROG', 'fine-programmed': 'F.PROG', 'fine-df': 'F.ΔF',
    'df-5k': 'ΔF 5k', 'df-10k': 'ΔF 10k', 'df-20k': 'ΔF 20k', 'df-50k': 'ΔF 50k',
    'df-100k': 'ΔF 100k', 'df-500k': 'ΔF 500k', 'df-1m': 'ΔF 1M',
};
// Why a scan stopped, when the operator didn't stop it.
export const STOP_SHORT = {
    signal: 'SIGNAL', tuned: 'TUNED', transmit: 'TX', disconnected: 'NO RADIO', error: 'FAILED', radio: 'ENDED',
};
const MEM_TITLE = 'Scan your memories or a bank, and stop on a signal. What to scan and when to stop are in the MEMORIES window, under M▸SCAN. Press again to stop. It only receives';
const FOLLOW_MS = 2000;   // how often to look for a scan started elsewhere
const RESUME_SHORT = { off: 'OFF', on: 'ON', pause: 'PAUSE', time: '5 S' };

// The key definitions for a panel's memKeys. radioScan: this radio has scans of
// its own that the app can start.
export function scanKeyDefs({ radioScan = true } = {}) {
    return [
        { id: 'scan', label: 'M▸SCAN', title: MEM_TITLE },
        ...(radioScan ? [
            { id: 'rscan', label: 'RADIO SCAN', title: "Pick one of the radio's own scans, or what they do when they find a signal. Press again to stop. It only receives" },
        ] : []),
    ];
}

// panel: the mounted radio panel. Options:
//   onStart(kind)  a scan started: kind is the radio scan's id, or null for the list scan
//   onStop()       it stopped
//   onPlace(place) where the list scan is now, or stopped: list-scan.js placeOf, or null
// Returns { press(id) → true if it was a scan key, startRadio(kind, keyId), look() }.
export function scanKeys(panel, { onStart, onStop, onPlace } = {}) {
    let support = null, running = '', unwatch = null, sayTimer = 0, starting = false, waiting = false, runText = '';
    const getSupport = async () => {
        if (support) return support;
        try { const r = await fetch('/api/memory/radio-support'); if (r.ok) support = await r.json(); } catch { /* none */ }
        if (support) listScan.useSupport(support);
        return support;
    };
    const show = (id, on, sub) => panel.setKey(id, { on, sub }, 'mem');
    const say = (id, text) => {
        clearTimeout(sayTimer);
        show(id, false, text);
        sayTimer = setTimeout(() => show(id, false, ''), 4000);
    };
    let placeText = '';
    const setPlace = st => {
        if (!onPlace || !st) return;
        const p = listScan.placeOf(st), text = p ? `${p.n}|${p.hz}` : '';
        if (text === placeText) return;
        placeText = text;
        onPlace(p);
    };
    const stopped = st => {
        setPlace(st);
        const id = running;
        running = '';
        if (unwatch) { unwatch(); unwatch = null; }
        if (!id) return;
        show(id, false, STOP_SHORT[st?.stoppedBy] ?? '');
        onStop?.();
    };
    const watch = () => {
        if (unwatch) unwatch();
        // While it stays on a signal the key stays lit and says SIGNAL.
        // It may listen for only half a second on each memory, so a panel that
        // shows the number asks more often.
        unwatch = listScan.watchScan(st => {
            setPlace(st);
            if (st && !st.scanning) return stopped(st);
            if (st && !!st.waiting !== waiting && running) {
                waiting = !!st.waiting;
                show(running, true, waiting ? STOP_SHORT.signal : runText);
            }
        }, onPlace ? 250 : undefined);
    };
    const started = (keyId, kind) => {
        clearTimeout(sayTimer);
        if (running && running !== keyId) show(running, false, '');
        running = keyId;
        waiting = false;
        runText = kind ? (SHORT[kind] ?? 'RADIO') : listScan.stopChoice().short;
        show(keyId, true, runText);
        onStart?.(kind);
        watch();
    };
    const failText = (kind, r) => !r?.error ? 'FAILED'
        : /not connected/i.test(r.error) ? 'NO RADIO'
        : kind === 'select' && /SEL/.test(r.error) ? 'NO SEL'
        : /no bank/i.test(r.error) ? 'NO BANK'
        : /two memories/i.test(r.error) ? 'TOO FEW'
        : 'REFUSED';

    async function stop() {
        const r = await listScan.stopScan();
        if (r.ok) stopped(r.data);
        else say(running || 'scan', 'FAILED');
    }

    // These keys' own starts light their own key, so the follower below skips them.
    async function ownStart(send) {
        starting = true;
        try { return await send(); } finally { starting = false; }
    }

    async function memScan() {
        if (running) return stop();
        await getSupport();
        const r = await ownStart(() => listScan.startListScan());
        if (r.ok) started('scan', null);
        else say('scan', failText(null, r));
        panel.setKey('scan', { on: r.ok, title: r.error || MEM_TITLE }, 'mem');
    }

    async function startRadio(kind, keyId) {
        if (running) return stop();
        await getSupport();
        const r = await ownStart(() => listScan.startRadioScan(kind));
        if (r.ok) started(keyId, kind);
        else say(keyId, failText(kind, r));
    }

    async function radioList() {
        if (running) return stop();
        const s = await getSupport();
        const kinds = listScan.radioKinds(s);
        if (!kinds.length) return say('rscan', s ? 'NONE' : 'NO RADIO');
        const items = [{ group: "START THE RADIO'S OWN SCAN" }];
        for (const k of kinds) items.push({
            label: listScan.radioLabel(k),
            title: `Start the radio's ${listScan.radioLabel(k).toLowerCase()}. It only receives`,
            run: () => { startRadio(k, 'rscan'); },
        });
        const ids = (s.scanResume ?? []).filter(k => listScan.RESUME_CHOICES[k]);
        if (ids.length) {
            const now = await listScan.readResume();
            items.push({ group: 'WHEN IT FINDS A SIGNAL' });
            for (const k of ids) items.push({
                label: (k === now ? '✓ ' : '') + listScan.RESUME_CHOICES[k], on: k === now,
                run: async () => {
                    const r = await listScan.setResume(k);
                    say('rscan', r.ok ? 'RES ' + (RESUME_SHORT[k] ?? k.toUpperCase())
                        : /not connected/i.test(r.error ?? '') ? 'NO RADIO' : 'FAILED');
                },
            });
        }
        panel.openKeyList('rscan', items, 'mem');
    }

    // The keys follow a scan they didn't start (Toine, IWC D#318): at once when the
    // Memories window on this page started it, within FOLLOW_MS when another
    // page or device did, and one already running when the page opens.
    const follow = kind => { if (!running && !starting) started(kind ? 'rscan' : 'scan', kind); };
    const lookForScan = async () => {
        if (running || starting) return;
        const st = await listScan.scanStatus();
        if (running || starting) return;
        setPlace(st);
        if (st?.scanning) follow(st.source === 'radio' ? (st.kind || 'radio') : null);
    };
    listScan.onScanStarted(follow);
    getSupport().then(async s => {
        if (s?.scanning || onPlace) await lookForScan();
        setInterval(lookForScan, FOLLOW_MS).unref?.();   // unref: Node, in the tests
    });

    return {
        press(id) {
            if (id === 'scan') { memScan(); return true; }
            if (id === 'rscan') { radioList(); return true; }
            return false;
        },
        startRadio,
        stop,
        look: lookForScan,
        get running() { return running; },
    };
}
