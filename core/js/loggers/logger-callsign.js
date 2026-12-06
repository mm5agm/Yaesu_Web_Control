// Sends a clicked spot's callsign to the logger (Log4OM's callsign box), so
// the operator doesn't have to type it. The app's POST /api/loggers/callsign
// does the sending and knows whether it's switched on; when it's off the
// answer is { sent: false } and nothing happens. Frequency and mode are not
// sent here: the logger follows the radio through rigctld.
//
// Fire and forget: a click never waits for the logger, and a logger that
// isn't running never shows the operator an error from a spot click.

const RECENT_MS = 1500;
let last = { call: '', at: 0 };

/**
 * @param {string} call  the spot's callsign
 * @returns {Promise<object|null>} the app's answer, or null when nothing was sent
 */
export function sendCallToLogger(call) {
    const c = String(call ?? '').trim().toUpperCase();
    if (!c) return Promise.resolve(null);
    // One click can reach two handlers (a spectrum and its waterfall); send once.
    const now = Date.now();
    if (c === last.call && now - last.at < RECENT_MS) return Promise.resolve(null);
    last = { call: c, at: now };
    return fetch('/api/loggers/callsign', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ call: c })
    })
        .then(r => (r.ok ? r.json() : null))
        .catch(() => null);
}

/** Is sending the callsign to Log4OM switched on? For pages that only act on clicks when a logger wants them. */
export async function loggerCallsignEnabled() {
    try {
        const r = await fetch('/api/loggers/callsign', { cache: 'no-store' });
        if (!r.ok) return false;
        const body = await r.json();
        return !!body.log4om;
    } catch {
        return false;
    }
}
