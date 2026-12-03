// Radio Web Control - first-run setup wizard: the parts with no page in them
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.

/** The wizard's steps, in order. */
export const STEPS = ['radio', 'port', 'baud', 'test', 'band', 'done'];

/** Heading for each step. */
export const STEP_TITLES = {
    radio: 'Which radio?',
    port: 'Which port?',
    baud: 'Which baud rate?',
    test: 'Test the connection',
    band: 'Which band plan?',
    done: 'All set',
};

/** The step after (or before, with dir -1) this one; stays put at either end. */
export function nextStep(step, dir = 1) {
    const i = STEPS.indexOf(step);
    if (i < 0) return STEPS[0];
    return STEPS[Math.min(STEPS.length - 1, Math.max(0, i + dir))];
}

/** Whether Next can be pressed on this step with these choices. */
export function canAdvance(step, choice = {}) {
    switch (step) {
        case 'radio': return !!choice.radioModel;
        case 'port': return !!choice.serialPort;
        case 'baud': return Number(choice.baudRate) > 0;
        case 'band': return !!choice.bandPlan;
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
