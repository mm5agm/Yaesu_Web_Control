// Radio Web Control - propagation figures, pure helpers
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// The numbers come from the app's GET /api/propagation, which relays N0NBH's
// free feed at hamqsl.com (cached on the server for an hour). Nothing here
// touches the DOM, so it is tested in tests/js/propagation-data.test.mjs.

// A condition word becomes a class the page colours. The word is always shown
// as text too, so nothing rests on colour alone.
export function conditionClass(word) {
    switch (String(word || '').trim().toLowerCase()) {
        case 'good': return 'good';
        case 'fair': return 'fair';
        case 'poor': return 'poor';
        case 'band closed': return 'closed';
        case '': return 'none';
        default: return 'open';   // "50MHz ES", "High LAT AUR" and so on: something is open
    }
}

// The K index in words, as NOAA's G scale has it. Null when there is no figure.
export function kIndexWords(k) {
    if (k === null || k === undefined || Number.isNaN(k)) return null;
    if (k <= 1) return 'quiet';
    if (k <= 3) return 'unsettled';
    if (k === 4) return 'active';
    if (k === 5) return 'minor storm (G1)';
    if (k === 6) return 'moderate storm (G2)';
    if (k === 7) return 'strong storm (G3)';
    if (k === 8) return 'severe storm (G4)';
    return 'extreme storm (G5)';
}

// The solar flux in words: a rough guide to how high the bands go.
export function fluxWords(sfi) {
    if (sfi === null || sfi === undefined || Number.isNaN(sfi)) return null;
    if (sfi < 80) return 'low: 10 m and 12 m mostly closed';
    if (sfi < 120) return 'moderate: 15 m to 20 m best';
    if (sfi < 170) return 'good: 10 m to 15 m open by day';
    return 'very good: 10 m and 6 m F2 possible';
}

// The X-ray class (A, B, C, M, X) in words. Flares of M and X black out HF on
// the daylit side.
export function xrayWords(xray) {
    const c = String(xray || '').trim().toUpperCase()[0];
    if (!c) return null;
    if (c === 'X') return 'major flare: HF blackout likely by day';
    if (c === 'M') return 'flare: some HF fade-out by day';
    if (c === 'C') return 'small flare';
    if (c === 'A' || c === 'B') return 'quiet';
    return null;
}

// "80m-40m" stays as it is; the feed's VHF names become readable words.
const VHF_NAMES = {
    'vhf-aurora': 'Aurora',
    'e-skip': 'Sporadic E',
};
const VHF_PLACES = {
    northern_hemi: 'northern hemisphere',
    europe: 'Europe, 2 m',
    north_america: 'North America, 2 m',
    europe_6m: 'Europe, 6 m',
    europe_4m: 'Europe, 4 m',
};
export function vhfLabel(name, location) {
    const n = VHF_NAMES[String(name || '').toLowerCase()] || name || '';
    const p = VHF_PLACES[String(location || '').toLowerCase()] || String(location || '').replace(/_/g, ' ');
    return p ? `${n}, ${p}` : n;
}

// How old a fetch is, in words ("12 minutes ago").
export function ageWords(fetchedUtc, nowMs = Date.now()) {
    const t = Date.parse(fetchedUtc);
    if (Number.isNaN(t)) return '';
    const mins = Math.max(0, Math.round((nowMs - t) / 60000));
    if (mins < 1) return 'just now';
    if (mins === 1) return '1 minute ago';
    if (mins < 120) return `${mins} minutes ago`;
    return `${Math.round(mins / 60)} hours ago`;
}

// One line for a screen reader or a status strip.
export function summaryLine(r) {
    if (!r) return 'No propagation figures yet.';
    const parts = [];
    if (r.solarFlux != null) parts.push(`Solar flux ${r.solarFlux}`);
    if (r.kIndex != null) parts.push(`K ${r.kIndex} (${kIndexWords(r.kIndex)})`);
    if (r.aIndex != null) parts.push(`A ${r.aIndex}`);
    if (r.xRay) parts.push(`X-ray ${r.xRay}`);
    return parts.join(', ') + '.';
}
