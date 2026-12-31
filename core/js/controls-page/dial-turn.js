// dial-turn.js - turns a finger going round a dial into tuning notches. No DOM,
// so tests/js/controls-page.test.mjs can check it.

/** How near the centre (as a part of the dial's width) a finger has no useful angle. */
export const DEAD_CENTRE = 0.08;

/**
 * The finger's angle in degrees at x,y from the dial's centre, or null when it
 * is too near the centre for the angle to mean anything.
 */
export function angleAt(x, y, width) {
    return Math.hypot(x, y) < width * DEAD_CENTRE ? null : Math.atan2(y, x) * 180 / Math.PI;
}

/**
 * Follows one finger. start(angle) when it lands, then move(angle) returns
 * { deg, notches }: how far to turn the drawing, and whole notches gone past
 * (+ is clockwise). perTurn() is the notches in a full turn, read each time.
 * Part notches carry over, so slow and fast turns end in the same place.
 */
export function dialTurn(perTurn) {
    let last = null, part = 0;
    return {
        start(angle) { last = angle; part = 0; },
        move(angle) {
            if (angle === null || last === null) { last = angle; return { deg: 0, notches: 0 }; }
            let deg = angle - last;
            if (deg > 180) deg -= 360;
            if (deg < -180) deg += 360;
            last = angle;
            part += deg * perTurn() / 360;
            // The nudge stops 0.9999999 of a notch being lost to rounding.
            const notches = Math.trunc(part + Math.sign(part) * 1e-6);
            part -= notches;
            return { deg, notches: notches || 0 };
        },
        stop() { last = null; },
    };
}
