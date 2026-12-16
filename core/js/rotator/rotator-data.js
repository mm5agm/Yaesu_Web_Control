// Radio Web Control - rotator, pure helpers
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// No DOM, so tested in tests/js/rotator-data.test.mjs.

import { compassPoint } from '../callsign/callsign-data.js';

const POINTS = { N: 0, NNE: 22, NE: 45, ENE: 67, E: 90, ESE: 112, SE: 135, SSE: 157, S: 180, SSW: 202, SW: 225, WSW: 247, W: 270, WNW: 292, NW: 315, NNW: 337 };

/** A bearing the operator typed ("123", "123°", " 45 ", "NE") as 0-359, or null. */
export function parseBearing(text) {
    const t = String(text ?? '').trim().toUpperCase().replace(/°|DEG(REES)?$/g, '').trim();
    if (t in POINTS) return POINTS[t];
    if (!/^\d{1,3}$/.test(t)) return null;
    const n = Number(t);
    return n >= 0 && n <= 360 ? n % 360 : null;
}

/** 0-359 from any whole number. */
export function wrap(deg) {
    return ((Math.round(deg) % 360) + 360) % 360;
}

/** The opposite heading: long path or the back of the beam. */
export function reciprocal(deg) {
    return wrap(deg + 180);
}

/** Where a needle of length r from the centre ends, in SVG coordinates (y down, 0 = north). */
export function needleEnd(deg, r, cx = 0, cy = 0) {
    const a = (wrap(deg) * Math.PI) / 180;
    const r2 = v => +v.toFixed(2) + 0; // + 0 turns -0 into 0
    return { x: r2(cx + r * Math.sin(a)), y: r2(cy - r * Math.cos(a)) };
}

/**
 * The bearing of a point on the compass from its centre, as 0-359 (y down,
 * 0 = north), or null within `dead` of the centre, where a small slip of the
 * mouse is a big change of bearing.
 */
export function bearingAt(x, y, cx = 0, cy = 0, dead = 0) {
    const dx = x - cx, dy = y - cy;
    const r = Math.hypot(dx, dy);
    if (!(r > dead)) return null;
    return wrap((Math.atan2(dx, -dy) * 180) / Math.PI);
}

/** "123° SE" or '' when unknown. */
export function headingWords(deg) {
    return deg === null || deg === undefined ? '' : `${wrap(deg)}° ${compassPoint(wrap(deg))}`;
}

/**
 * One line saying what the rotator is doing, from /api/rotator/status:
 * { port, connected, heading, target, error }.
 */
export function statusWords(s) {
    if (!s) return 'Could not reach the app.';
    if (!s.port) return 'No rotator controller set up. Choose its COM port under Setup.';
    if (s.error) return s.error;
    if (s.heading === null || s.heading === undefined) return `Waiting for the rotator controller on ${s.port}…`;
    if (s.target !== null && s.target !== undefined) return `Turning to ${headingWords(s.target)}, now at ${headingWords(s.heading)}.`;
    return `Pointing ${headingWords(s.heading)}.`;
}
