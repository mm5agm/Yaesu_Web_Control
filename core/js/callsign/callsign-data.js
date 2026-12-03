// Radio Web Control - callsign lookup, pure helpers
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// The offline half of a lookup: the country from the callsign (AD1C's cty
// table, already in the Spot Map), and the distance and beam heading from
// the operator's grid. No DOM, so tested in tests/js/callsign-data.test.mjs.

import { countryFor, gridToLatLon, distanceKm, isCallsign } from '../spotmap/spot-data.js';

/** Upper case and trimmed, or '' if it can't be a callsign. */
export function normaliseCall(call) {
    const c = String(call ?? '').trim().toUpperCase().replace(/\s+/g, '');
    if (!/^[A-Z0-9/]{3,15}$/.test(c) || !/[0-9]/.test(c) || !/[A-Z]/.test(c)) return '';
    if (c.startsWith('/') || c.endsWith('/')) return '';
    return c;
}

/** Initial great-circle bearing from a to b, in whole degrees 0-359, or null. */
export function bearingDeg(a, b) {
    if (!a || !b) return null;
    const rad = Math.PI / 180;
    const [la1, lo1, la2, lo2] = [a[0] * rad, a[1] * rad, b[0] * rad, b[1] * rad];
    const y = Math.sin(lo2 - lo1) * Math.cos(la2);
    const x = Math.cos(la1) * Math.sin(la2) - Math.sin(la1) * Math.cos(la2) * Math.cos(lo2 - lo1);
    if (Math.abs(x) < 1e-12 && Math.abs(y) < 1e-12) return null;
    return Math.round((Math.atan2(y, x) / rad + 360) % 360) % 360;
}

const POINTS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
/** 47 -> 'NE'. */
export function compassPoint(deg) {
    if (deg === null || deg === undefined || Number.isNaN(deg)) return '';
    return POINTS[Math.round(((deg % 360) + 360) % 360 / 45) % 8];
}

/**
 * Where a station is and how to point at it, from the callsign alone or with
 * the callbook's grid or position. home is the operator's grid ('' if unknown).
 * Returns { country, at, exact, km, beam, longBeam } with nulls where unknown.
 * exact is true when the position is from the station's own grid or the
 * callbook, false when it is only the middle of its country.
 */
export function whereIs(call, home, info = null) {
    const ctry = countryFor(call);
    let at = null, exact = false;
    if (info && Number.isFinite(info.lat) && Number.isFinite(info.lon) && !(info.lat === 0 && info.lon === 0)) {
        at = [info.lat, info.lon]; exact = true;
    } else if (info?.grid && gridToLatLon(info.grid)) {
        at = gridToLatLon(info.grid); exact = true;
    } else if (ctry) {
        at = [ctry.lat, ctry.lon];
    }
    const me = gridToLatLon(home);
    const km = distanceKm(me, at);
    const beam = bearingDeg(me, at);
    return {
        country: info?.country || ctry?.name || '',
        at,
        exact,
        km: km === null ? null : Math.round(km),
        beam,
        longBeam: beam === null ? null : (beam + 180) % 360,
    };
}

/** The words for a lookup error code from the server. */
export function errorWords(code, message = '') {
    switch (code) {
        case 'not-set-up': return 'No callbook set up yet. Choose HamQTH (free) or QRZ.com under Callbook login.';
        case 'not-found': return 'The callbook has no entry for this callsign.';
        case 'login-failed': return `The callbook refused the login${message ? ` (${message})` : ''}. Check the user name and password under Callbook login.`;
        case 'offline': return 'The callbook could not be reached. Is this PC online?';
        case 'bad-call': return "That doesn't look like a callsign.";
        default: return message || 'The lookup failed.';
    }
}

/** Newest first, no repeats, at most max. */
export function addRecent(list, call, max = 10) {
    const c = normaliseCall(call);
    if (!c) return Array.isArray(list) ? list.slice(0, max) : [];
    return [c, ...(Array.isArray(list) ? list : []).filter(x => x !== c && isCallsign(x))].slice(0, max);
}
