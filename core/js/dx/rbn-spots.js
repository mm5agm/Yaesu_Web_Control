// Radio Web Control - Reverse Beacon Network spots on the spectrum
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy. Served at /js/dx/rbn-spots.js.
//
// RBN spots (isRbn) share the list and the spectrum with the DX cluster's.
// There can be far more of them, so everything that keeps a limited number
// keeps each kind to its own limit, and the operator can have them in the list
// without having them on the spectrum.

const LS_KEY = 'rbnOnSpectrum';

const store = () => globalThis.localStorage ?? null;
const read = () => { try { return store()?.getItem(LS_KEY) !== '0'; } catch { return true; } };

let onSpectrum = read();
const listeners = new Set();
const changed = () => { for (const fn of listeners) { try { fn(onSpectrum); } catch { /* the others still hear */ } } };

/** Are RBN spots drawn on the spectrum? Remembered per browser; on unless switched off. */
export function rbnOnSpectrum() { return onSpectrum; }

export function setRbnOnSpectrum(on) {
    onSpectrum = !!on;
    try { store()?.setItem(LS_KEY, onSpectrum ? '1' : '0'); } catch { /* private window */ }
    changed();
}

export function onRbnSpectrumChange(fn) { listeners.add(fn); }

// Switched in another window or in the Radio page's DX spots panel.
globalThis.addEventListener?.('storage', e => {
    if (e.key !== LS_KEY) return;
    onSpectrum = read();
    changed();
});

const callOf = s => s.callsign ?? s.call;
const hzOf = s => s.frequencyHz ?? s.hz;

/** The spots to draw: no RBN ones when switched off, nor where the cluster has the same station. */
export function forSpectrum(spots) {
    if (!spots.some(s => s.isRbn)) return spots;
    if (!onSpectrum) return spots.filter(s => !s.isRbn);
    const cluster = new Map();
    for (const s of spots) if (!s.isRbn) cluster.set(callOf(s), [...(cluster.get(callOf(s)) ?? []), hzOf(s)]);
    return spots.filter(s => !s.isRbn || !cluster.get(callOf(s))?.some(hz => Math.abs(hz - hzOf(s)) < 1000));
}

/** Trims a newest-first list in place to max of each kind. */
export function capSpots(spots, max) {
    if (spots.length <= max) return;
    const n = [0, 0];
    let to = 0;
    for (const s of spots) if (++n[s.isRbn ? 1 : 0] <= max) spots[to++] = s;
    spots.length = to;
}

/**
 * The spots behind a Radio page or pop-out spectrum: the latest of each
 * station, aged off, handed to publish() as [{ call, hz, at, isRbn }], newest first.
 */
export class SpectrumSpotList {
    constructor(publish, { maxAgeMs, keep }) {
        this._publish = publish;
        this._maxAgeMs = maxAgeMs;
        this._keep = keep;
        this._spots = new Map();
        this._timer = null;
        onRbnSpectrumChange(() => this.publish());
    }

    add(sp) {
        if (!this._put(sp)) return;
        // The RBN can send many a second; those are drawn once a second.
        if (!(sp.isRbn ?? sp.IsRbn)) this.publish();
        else this._timer ??= setTimeout(() => this.publish(), 1000);
    }

    /** Reads the whole list again: at the start, and after the RBN filters change. */
    async load() {
        try {
            const r = await fetch('/api/dxcluster/spots');
            if (!r.ok) return;
            const list = await r.json() ?? [];
            this._spots.clear();
            // Newest first from the server, and a station's newest is the one to keep.
            for (const sp of list.reverse()) this._put(sp);
            this.publish();
        } catch { /* cluster off or host not ready */ }
    }

    publish() {
        clearTimeout(this._timer);
        this._timer = null;
        const cutoff = Date.now() - this._maxAgeMs;
        for (const [k, sp] of this._spots) if (sp.at < cutoff) this._spots.delete(k);
        const list = [...this._spots.values()].sort((a, b) => b.at - a.at);
        capSpots(list, this._keep);
        this._publish(forSpectrum(list));
    }

    _put(sp) {
        const call = sp?.callsign ?? sp?.Callsign;
        const hz = Number(sp?.frequencyHz ?? sp?.FrequencyHz);
        if (!call || !hz) return false;
        const isRbn = !!(sp.isRbn ?? sp.IsRbn);
        const at = Date.parse(sp.receivedUtc ?? sp.ReceivedUtc ?? '') || Date.now();
        this._spots.set(isRbn ? `${call}|rbn` : call, { call, hz, at, isRbn });
        return true;
    }
}
