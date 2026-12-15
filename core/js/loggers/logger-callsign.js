// Sends a clicked spot's callsign to the logger (Log4OM's callsign box,
// N3FJP's Call box and DXKeeper's Capture window where the app has those
// links), so
// the operator doesn't have to type it. The app's POST /api/loggers/callsign
// does the sending and knows whether it's switched on; when it's off the
// answer is { sent: false } and nothing happens. Frequency and mode are not
// sent here: the logger follows the radio itself.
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

/**
 * Which loggers take a clicked call ("Log4OM", "N3FJP", "DXKeeper"); empty when none.
 * Apps whose answer has no "loggers" list (Log4OM only) still work.
 */
export async function loggerCallsignTargets() {
    try {
        const r = await fetch('/api/loggers/callsign', { cache: 'no-store' });
        if (!r.ok) return [];
        const body = await r.json();
        if (Array.isArray(body.loggers)) return body.loggers.map(String);
        return body.log4om ? ['Log4OM'] : [];
    } catch {
        return [];
    }
}

/** Is sending the callsign to a logger switched on? For pages that only act on clicks when a logger wants them. */
export async function loggerCallsignEnabled() {
    return (await loggerCallsignTargets()).length > 0;
}
