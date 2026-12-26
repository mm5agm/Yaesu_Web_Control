// Radio Web Control – the radio panel's scan keys, shared by YWC and IWC.
// SCAN opens a list of every scan the app offers for this radio: the list
// scan's stop levels (the app tunes its own memory list) and the radio's own
// scans (memory, select memory, VFO, programmed, ΔF, PMS: whichever the radio
// has, from radio-support radioScans). A press while any scan runs stops it.
// RESUME lists what the list scan does on a signal, and the radio's own scan
// resume choices (radio-support scanResume).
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
const FOLLOW_MS = 2000;   // how often to look for a scan started elsewhere
const RESUME_SHORT = { off: 'OFF', on: 'ON', pause: 'PAUSE', time: '5 S' };

// The key definitions for a panel's memKeys. RESUME is there on every radio:
// the app's own scan has a resume setting even where the radio's has none.
export function scanKeyDefs() {
    return [
        { id: 'scan', label: 'SCAN', title: "Pick a scan: your memory list (stops on a signal, the way you pick) or one of the radio's own scans. Press again to stop. It only receives" },
        { id: 'resume', label: 'RESUME', title: 'What a scan does when it finds a signal: stop, or go on. Your list and bank scans have one setting, and the radio\'s own scan another' },
    ];
}

// panel: the mounted radio panel. Options:
//   onStart(kind)  a scan started: kind is the radio scan's id, or null for the list scan
//   onStop()       it stopped
// Returns { press(id) → true if it was a scan key, startRadio(kind, keyId) }.
export function scanKeys(panel, { onStart, onStop } = {}) {
    let support = null, running = '', unwatch = null, sayTimer = 0, starting = false, waiting = false, runText = '';
    const getSupport = async () => {
        if (support) return support;
        try { const r = await fetch('/api/memory/radio-support'); if (r.ok) support = await r.json(); } catch { /* none */ }
        if (support) listScan.fillChoices(document.createElement('select'), support);
        return support;
    };
    const show = (id, on, sub) => panel.setKey(id, { on, sub }, 'mem');
    const say = (id, text) => {
        clearTimeout(sayTimer);
        show(id, false, text);
        sayTimer = setTimeout(() => show(id, false, ''), 4000);
    };
    const stopped = st => {
        const id = running;
        running = '';
        if (unwatch) { unwatch(); unwatch = null; }
        if (!id) return;
        show(id, false, STOP_SHORT[st?.stoppedBy] ?? '');
        if (id !== 'scan') show('scan', false, '');
        onStop?.();
    };
    const watch = () => {
        if (unwatch) unwatch();
        // While it stays on a signal the key stays lit and says SIGNAL.
        unwatch = listScan.watchScan(st => {
            if (st && !st.scanning) return stopped(st);
            if (st && !!st.waiting !== waiting && running) {
                waiting = !!st.waiting;
                show(running, true, waiting ? STOP_SHORT.signal : runText);
            }
        });
    };
    const started = (keyId, kind) => {
        clearTimeout(sayTimer);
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

    async function start(keyId) {
        const kind = listScan.radioChosen();
        const r = await ownStart(() => listScan.startScan());
        if (r.ok) started(keyId, kind);
        else say(keyId, failText(kind, r));
        if (!r.ok && r.error) panel.setKey(keyId, { title: r.error }, 'mem');
    }

    async function startRadio(kind, keyId) {
        if (running) return stop();
        await getSupport();
        const r = await ownStart(() => listScan.startRadioScan(kind));
        if (r.ok) started(keyId, kind);
        else say(keyId, failText(kind, r));
    }

    async function scanList() {
        if (running) return stop();
        const s = await getSupport();
        const kinds = listScan.radioKinds(s);
        let banks = null;
        try { const r = await fetch('/api/memorybank'); if (r.ok) banks = await r.json(); } catch { /* list only */ }
        const noBanks = Array.isArray(banks) && !banks.length;
        if (!Array.isArray(banks)) banks = [];
        // What to scan and when to stop are ticks that stay put, and START
        // starts the scan (Bruce VK2RT, YWC D#711: picking a level used to
        // drop the bank). The radio's own scans start at once.
        const items = () => {
            const bank = listScan.bankChoice(banks, listScan.getBank());
            const how = listScan.stopChoice(), chosen = listScan.radioChosen();
            const tick = (on, label, title, set) => ({
                label: (on ? '✓ ' : '') + label, on, title, keep: true, run: () => { set(); return items(); },
            });
            const out = [{
                label: `▶ START: ${bank || 'MY MEMORY LIST'}, ${how.v === listScan.SQUELCH ? 'STOP WHEN SQUELCH OPENS' : 'STOP AT ' + how.text}`,
                title: `Scan ${bank ? `the bank ${bank}, without loading it,` : 'your memory list'} and stop on the first memory ${how.when}. It only receives`,
                run: () => { listScan.setBank(bank); listScan.choose(String(how.v)); start('scan'); },
            }];
            out.push({ group: 'SCAN WHAT' });
            out.push(tick(!bank, 'My memory list', 'Scan your memory list', () => listScan.setBank('')));
            for (const n of banks) out.push(tick(bank === n, n, `Scan the bank ${n} without loading it`, () => listScan.setBank(n)));
            // Say why no bank is listed, so the bank scan doesn't look missing.
            if (noBanks) out.push({ group: 'NO BANKS YET. MAKE ONE WITH NEW BANK… IN MEMORIES' });
            const stops = listScan.stopChoices();
            out.push({ group: stops.length > listScan.LEVELS.length ? 'STOP AT, OR WHEN' : 'STOP AT' });
            for (const c of stops) out.push(tick(c.v === how.v, c.text, `Stop on the first memory ${c.when}`, () => listScan.setLevel(c.v)));
            if (s?.listListen) {
                out.push({ group: 'LISTEN ON EACH MEMORY FOR' });
                for (const v of listScan.LISTEN) out.push(tick(v === listScan.getListen(), `${v} s`, listScan.LISTEN_TITLE, () => { listScan.setListen(v); }));
            }
            if (kinds.length) {
                out.push({ group: "OR START THE RADIO'S OWN SCAN" });
                for (const k of kinds) out.push({
                    label: (chosen === k ? '✓ ' : '') + listScan.radioLabel(k), on: chosen === k,
                    title: `Start the radio's ${listScan.radioLabel(k).toLowerCase()}. It only receives`,
                    run: () => { listScan.choose('radio:' + k); start('scan'); },
                });
            }
            return out;
        };
        panel.openKeyList('scan', items(), 'mem');
    }

    // RESUME: the app's own scan (list or bank) and the radio's scan have a
    // setting each. The key's second line shows the one changed last.
    async function resumeList() {
        const s = await getSupport();
        const ids = (s?.scanResume ?? []).filter(k => listScan.RESUME_CHOICES[k]);
        if (!ids.length && !s?.listResume) return say('resume', 'NONE');
        const items = [];
        if (s.listResume) {
            const mine = listScan.getListResume();
            items.push({ group: 'MY LIST AND BANK SCANS' });
            for (const [v, r] of Object.entries(listScan.LIST_RESUME)) items.push({
                label: (v === mine ? '✓ ' : '') + r.text, on: v === mine,
                run: () => { listScan.setListResume(v); show('resume', false, r.short); },
            });
        }
        if (ids.length) {
            const now = await listScan.readResume();
            items.push({ group: "THE RADIO'S OWN SCAN" });
            for (const k of ids) items.push({
                label: (k === now ? '✓ ' : '') + listScan.RESUME_CHOICES[k], on: k === now,
                run: async () => {
                    const r = await listScan.setResume(k);
                    if (r.ok) show('resume', false, RESUME_SHORT[k] ?? k.toUpperCase());
                    else say('resume', /not connected/i.test(r.error ?? '') ? 'NO RADIO' : 'FAILED');
                },
            });
        }
        panel.openKeyList('resume', items, 'mem');
    }

    // SCAN follows a scan it didn't start (Toine, IWC D#318): at once when the
    // Memories window on this page started it, within FOLLOW_MS when another
    // page or device did, and one already running when the page opens.
    const follow = kind => { if (!running && !starting) started('scan', kind); };
    const lookForScan = async () => {
        if (running || starting) return;
        const st = await listScan.scanStatus();
        if (st?.scanning) follow(st.source === 'radio' ? (listScan.radioChosen() ?? 'memory') : null);
    };
    listScan.onScanStarted(follow);
    getSupport().then(async s => {
        if (s?.scanning) await lookForScan();
        setInterval(lookForScan, FOLLOW_MS).unref?.();   // unref: Node, in the tests
        if (s?.listResume) show('resume', false, listScan.LIST_RESUME[listScan.getListResume()].short);
        else if (s?.scanResume?.length) {
            const v = await listScan.readResume();
            if (v) show('resume', false, RESUME_SHORT[v] ?? '');
        }
    });

    return {
        press(id) {
            if (id === 'scan') { scanList(); return true; }
            if (id === 'resume') { resumeList(); return true; }
            return false;
        },
        startRadio,
        stop,
        get running() { return running; },
    };
}
