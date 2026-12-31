// gauge-choices.js - what the operator chose for the Gauges page: which gauges, how
// many and how they look. Each of three screens keeps its own, on this device.

export const SCREENS = 3;
export const MOST = 6;
export const OPTIONS = {
    style: [['round', 'Round'], ['linear', 'Linear']],
    face: [['dark', 'Dark'], ['lit', 'Lit']],
    needle: [['quick', 'Quick'], ['smooth', 'Smooth'], ['slow', 'Slow']],
};
const USUAL = { style: 'round', face: 'dark', needle: 'smooth' };
const FIRST_COUNT = 5;

/** The screen named in the address (#screen-2), or 1. */
export const screenIn = hash => Number(/^#screen-([1-3])$/.exec(hash ?? '')?.[1] ?? 1);

/**
 * What was kept, made to fit this radio: only gauges it has, each once, and the
 * usual ones filling the rest.
 * @param {string|null} kept   the stored text
 * @param {string[]} ids       this radio's gauges, the usual ones first
 */
export function choicesFrom(kept, ids) {
    let k = {};
    try { k = JSON.parse(kept) ?? {}; } catch { /* not ours: start from the usual */ }
    const most = Math.min(MOST, ids.length);
    const mine = { n: Number.isInteger(k.n) && k.n >= 1 ? Math.min(k.n, most) : Math.min(FIRST_COUNT, most) };
    for (const [name, list] of Object.entries(OPTIONS)) mine[name] = list.some(([v]) => v === k[name]) ? k[name] : USUAL[name];
    const wanted = Array.isArray(k.show) ? k.show.filter(id => ids.includes(id)) : [];
    mine.show = [...new Set([...wanted, ...ids])].slice(0, most);
    return mine;
}

/** Put a gauge in a place; if it is on screen already, the two change places. */
export function putGauge(show, place, id) {
    const next = [...show], was = next.indexOf(id);
    if (was >= 0) next[was] = next[place];
    next[place] = id;
    return next;
}
