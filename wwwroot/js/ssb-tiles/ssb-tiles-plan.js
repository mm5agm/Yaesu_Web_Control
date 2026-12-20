// ssb-tiles-plan.js - the band facts behind the SSB Tiles page (#332).
// Pure functions only: no DOM, no fetch. Pinned by Tests/js/ssb-tiles-plan.test.mjs.
//
// Each band is split into CW, data and voice parts, simplified from the IARU
// Region 1 plan (and a Region 2 / USA version). They are a guide for the page,
// not a licence: the operator's own licence decides where they may talk.

// [lo kHz, hi kHz, parts [from, to, name], starting kHz for the page]
const R1 = {
    '160m': [1810, 2000, [[1810, 1838, 'CW'], [1838, 1843, 'Data'], [1843, 2000, 'Voice']], 1900],
    '80m':  [3500, 3800, [[3500, 3570, 'CW'], [3570, 3600, 'Data'], [3600, 3800, 'Voice']], 3700],
    '40m':  [7000, 7200, [[7000, 7040, 'CW'], [7040, 7060, 'Data'], [7060, 7200, 'Voice']], 7130],
    '20m':  [14000, 14350, [[14000, 14070, 'CW'], [14070, 14112, 'Data'], [14112, 14350, 'Voice']], 14237.5],
    '17m':  [18068, 18168, [[18068, 18095, 'CW'], [18095, 18120, 'Data'], [18120, 18168, 'Voice']], 18144],
    '15m':  [21000, 21450, [[21000, 21070, 'CW'], [21070, 21151, 'Data'], [21151, 21450, 'Voice']], 21300.5],
    '12m':  [24890, 24990, [[24890, 24915, 'CW'], [24915, 24940, 'Data'], [24940, 24990, 'Voice']], 24950],
    '10m':  [28000, 29700, [[28000, 28070, 'CW'], [28070, 28190, 'Data'], [28190, 28225, 'Beacons'], [28225, 29300, 'Voice'], [29300, 29510, 'Satellite'], [29510, 29700, 'Voice (FM)']], 28450],
};

const R2 = {
    '160m': [1800, 2000, [[1800, 1840, 'CW'], [1840, 1850, 'Data'], [1850, 2000, 'Voice']], 1900],
    '80m':  [3500, 4000, [[3500, 3570, 'CW'], [3570, 3600, 'Data'], [3600, 4000, 'Voice']], 3850],
    '40m':  [7000, 7300, [[7000, 7070, 'CW'], [7070, 7125, 'Data'], [7125, 7300, 'Voice']], 7200],
    '20m':  [14000, 14350, [[14000, 14070, 'CW'], [14070, 14150, 'Data'], [14150, 14350, 'Voice']], 14250],
    '17m':  [18068, 18168, [[18068, 18100, 'CW'], [18100, 18110, 'Data'], [18110, 18168, 'Voice']], 18140],
    '15m':  [21000, 21450, [[21000, 21070, 'CW'], [21070, 21200, 'Data'], [21200, 21450, 'Voice']], 21300],
    '12m':  [24890, 24990, [[24890, 24915, 'CW'], [24915, 24930, 'Data'], [24930, 24990, 'Voice']], 24960],
    '10m':  [28000, 29700, [[28000, 28070, 'CW'], [28070, 28300, 'Data'], [28300, 29500, 'Voice'], [29500, 29700, 'Voice (FM)']], 28400],
};

export const BANDS = Object.keys(R1);

// Region2 is the Americas; every other region uses the Region 1 parts.
export function planFor(region) {
    return region === 'Region2' ? R2 : R1;
}

export function bandInfo(region, band) {
    const p = planFor(region)[band];
    if (!p) return null;
    const [lo, hi, parts, start] = p;
    return { band, loHz: lo * 1000, hiHz: hi * 1000, startHz: Math.round(start * 1000),
             parts: parts.map(([a, z, name]) => ({ loHz: a * 1000, hiHz: z * 1000, name })) };
}

export function bandForHz(region, hz) {
    const plan = planFor(region);
    return BANDS.find(b => hz >= plan[b][0] * 1000 && hz <= plan[b][1] * 1000) ?? null;
}

export function partAt(info, hz) {
    if (!info) return null;
    return info.parts.find(p => hz >= p.loHz && hz < p.hiHz) ?? info.parts.at(-1);
}

export const isVoicePart = part => !!part && part.name.startsWith('Voice');

// Voice on 160, 80 and 40 m is LSB; 20 m and up is USB.
export const usualSideband = band => (band && parseInt(band, 10) >= 40 ? 'LSB' : 'USB');

// The modes a voice can be heard in. Anything else (CW, DATA, RTTY) needs a
// mode change first.
export const isVoiceMode = mode => /^(LSB|USB|AM|AM-N|FM|FM-N)$/.test(mode ?? '');

// CAT MD codes for the mode tiles (the same on every Yaesu YWC supports).
export const MODE_CODES = { LSB: '1', USB: '2', CW: '3', FM: '4', AM: '5' };
export const MODES = Object.keys(MODE_CODES);
// The mode tile a radio mode belongs to: CW-L and CW-U are both "CW".
export const modeTile = mode => (mode?.startsWith('CW') ? 'CW' : mode?.replace(/-N$/, '')) ?? '';

// Where a Scan or Fine may run: the voice part it starts in, or the whole band
// when it starts outside a voice part.
export function scanRange(info, hz) {
    const part = partAt(info, hz);
    if (isVoicePart(part) && hz >= part.loHz && hz <= part.hiHz) return { loHz: part.loHz, hiHz: part.hiHz, voice: true };
    return { loHz: info.loHz, hiHz: info.hiHz, voice: false };
}

const NOT_VOICE = /\b(FT8|FT4|CW|RTTY|PSK\d*|JT65|JT9|MSK144|Q65|WSPR|DIGI|SSTV|BEACON)\b/i;

// Cluster spots for the tiles: on this band, in a voice part, not from the
// Reverse Beacon Network (that is CW and data), newest first, one per call,
// at most maxAgeMin minutes old.
export function voiceSpots(spots, info, nowMs, maxAgeMin = 30) {
    if (!info || !Array.isArray(spots)) return [];
    const seen = new Set();
    const out = [];
    const sorted = [...spots].sort((a, b) => Date.parse(b.receivedUtc) - Date.parse(a.receivedUtc));
    for (const s of sorted) {
        const hz = Number(s.frequencyHz);
        if (s.isRbn || !(hz >= info.loHz && hz <= info.hiHz)) continue;
        if (!isVoicePart(partAt(info, hz)) || NOT_VOICE.test(s.comment ?? '')) continue;
        const call = String(s.callsign ?? '').toUpperCase();
        if (!call || seen.has(call)) continue;
        const ageMin = Math.max(0, Math.floor((nowMs - Date.parse(s.receivedUtc)) / 60000));
        if (!(ageMin <= maxAgeMin)) continue;
        seen.add(call);
        out.push({ call, hz, ageMin });
    }
    return out;
}

// 3700000 -> "3.70000 MHz" (10 Hz shown, as the mock-up did).
export const formatMHz = hz => (Math.round(hz / 10) / 1e5).toFixed(5) + ' MHz';

// The settable Stop delays, in seconds.
export const DELAYS = [0, 2, 4, 6, 8, 10];
export const nextDelay = d => DELAYS[(DELAYS.indexOf(d) + 1) % DELAYS.length];
