// Radio Web Control - first-run setup wizard: the parts with no page in them
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.

/** The wizard's steps, in order, before any extra features are ticked. */
export const STEPS = ['radio', 'port', 'baud', 'test', 'band', 'swr', 'done'];

/** Heading for each step. An extra feature's page uses the feature's label. */
export const STEP_TITLES = {
    radio: 'Which radio?',
    port: 'Which port?',
    baud: 'Which baud rate?',
    test: 'Test the connection',
    band: 'Which band plan?',
    swr: 'Stop on high SWR?',
    you: 'About you',
    extras: 'What else do you want to use?',
    done: 'All set',
};

/** The steps every wizard with extra features has before the features' own pages. */
export const BASE_STEPS = ['radio', 'port', 'baud', 'test', 'band', 'swr', 'you', 'extras'];

/**
 * The steps for a wizard that offers extras (options.extras), with the
 * ticked ones in the order the app lists them. With no extras offered the
 * wizard is the plain STEPS.
 */
export function buildSteps(extras = [], ticked = []) {
    const list = Array.isArray(extras) ? extras : [];
    if (!list.length) return STEPS.slice();
    const on = new Set(Array.isArray(ticked) ? ticked : []);
    return [...BASE_STEPS, ...list.filter(x => x && on.has(x.id)).map(x => 'x:' + x.id), 'done'];
}

/** The extra feature a step is the page of ('x:spots' is spots), or null. */
export function extraOf(step, extras = []) {
    if (typeof step !== 'string' || !step.startsWith('x:')) return null;
    const id = step.slice(2);
    return (Array.isArray(extras) ? extras : []).find(x => x && x.id === id) || null;
}

/**
 * A callsign as typed, tidied: upper case, no spaces. '' if it doesn't look
 * like one. The same rule as the Spot Map's (letters, digits and '/', 3 to
 * 15 long), plus at least one digit and one letter.
 */
export function cleanCallsign(text) {
    const c = String(text ?? '').trim().toUpperCase().replace(/\s+/g, '');
    return /^[A-Z0-9/]{3,15}$/.test(c) && /[0-9]/.test(c) && /[A-Z]/.test(c) ? c : '';
}

/**
 * A Maidenhead grid square as typed, tidied to upper case the way the Spot
 * Map and Callsign Lookup store it (IO85 or IO85CX). '' if it isn't one.
 */
export function cleanGrid(text) {
    const g = String(text ?? '').trim().toUpperCase();
    return /^[A-R]{2}[0-9]{2}([A-X]{2})?$/.test(g) ? g : '';
}

/** The step after (or before, with dir -1) this one; stays put at either end. */
export function nextStep(step, dir = 1, steps = STEPS) {
    const i = steps.indexOf(step);
    if (i < 0) return steps[0];
    return steps[Math.min(steps.length - 1, Math.max(0, i + dir))];
}

/** The SWR limit to suggest, and the range both apps accept (core SwrStopLimits). */
export const SWR_STOP = { suggested: 3, min: 1.5, max: 5 };

/** A typed SWR limit as a number to one decimal, or 0 if it isn't in the range. */
export function cleanSwrLimit(text) {
    const n = Number(String(text ?? '').trim().replace(',', '.'));
    return n >= SWR_STOP.min && n <= SWR_STOP.max ? Math.round(n * 10) / 10 : 0;
}

/** Whether Next can be pressed on this step with these choices. */
export function canAdvance(step, choice = {}) {
    switch (step) {
        case 'radio': return !!choice.radioModel;
        case 'port': return !!choice.serialPort;
        case 'baud': return Number(choice.baudRate) > 0;
        case 'band': return !!choice.bandPlan;
        case 'swr': return !choice.swrStopEnabled || cleanSwrLimit(choice.swrStopLimit) > 0;
        case 'you': return (!String(choice.callsign ?? '').trim() || !!cleanCallsign(choice.callsign))
            && (!String(choice.grid ?? '').trim() || !!cleanGrid(choice.grid));
        default: return true;
    }
}

/**
 * The ports to offer, the radio's own first. ports is the /api/ports list;
 * details is [{ port, description, role }] where the app has them.
 * catRole marks the radio's CAT port (shown with a star), standardRole a port
 * of the radio that isn't for CAT. Nothing is chosen here.
 */
export function orderPorts(ports, details = [], { catRole = '', standardRole = '' } = {}) {
    const byPort = new Map();
    for (const d of Array.isArray(details) ? details : []) {
        if (d && d.port != null) byPort.set(String(d.port).toLowerCase(), d);
    }
    const list = (Array.isArray(ports) ? ports : []).map(p => {
        const port = String(p);
        const d = byPort.get(port.toLowerCase()) || {};
        const star = !!catRole && d.role === catRole;
        const notCat = !!standardRole && d.role === standardRole;
        const desc = d.description ? String(d.description).replace(/\s*\(COM\d+\)\s*$/i, '') : '';
        let label = port;
        if (star) label = '★ ' + port + ' — the radio’s CAT port';
        else if (notCat) label = port + ' — the radio’s other port, not for CAT';
        else if (desc) label = port + ' — ' + desc;
        return { port, value: port, label, star, notCat };
    });
    list.sort((a, b) => (b.star - a.star) || a.port.localeCompare(b.port, undefined, { numeric: true, sensitivity: 'base' }));
    return list;
}

/** The port to pre-select: the saved one if it is there, else the only starred one, else none. */
export function suggestedPort(list, saved = '') {
    const s = String(saved || '').toLowerCase();
    if (s && list.some(p => p.port.toLowerCase() === s)) return list.find(p => p.port.toLowerCase() === s).port;
    const starred = list.filter(p => p.star);
    return starred.length === 1 ? starred[0].port : '';
}

/**
 * The baud rate to pre-select: the saved one if the radio hasn't changed,
 * else the rate this app suggests for the model, else the fallback.
 */
export function suggestedBaud(model, { savedModel = '', savedBaud = 0, baudFor = {}, fallback = 0 } = {}) {
    if (model && model === savedModel && Number(savedBaud) > 0) return Number(savedBaud);
    const m = Number(baudFor[model]);
    return m > 0 ? m : Number(fallback) || 0;
}

/** The label for a value in an options list [{ value, label }], or the value itself. */
export function labelOf(options, value) {
    const o = (options || []).find(x => String(x.value) === String(value));
    return o ? o.label : String(value ?? '');
}
