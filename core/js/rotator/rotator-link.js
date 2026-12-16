// Radio Web Control - rotator buttons for other pages
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Gives a DX spots panel its compass buttons once a rotator controller is
// set up. A button opens the Rotator page with the station's short and long
// path headings; the rotator turns only when a Turn button there is pressed.

/**
 * @param {{ setBeam: (fn: ((call: string) => void)|null) => void }} panel
 * @param {object} [opts]
 * @param {string} [opts.api]     the app's rotator API
 * @param {string} [opts.page]    the Rotator page
 * @param {string} [opts.target]  the window name the menus open it in
 */
export async function offerRotator(panel, { api = '/api/rotator', page = '/rotator', target = 'rotator' } = {}) {
    if (!panel || typeof panel.setBeam !== 'function') return;
    try {
        const r = await fetch(`${api}/status?peek=true`, { cache: 'no-store' });
        const s = r.ok ? await r.json() : null;
        if (!s?.port) return;
        panel.setBeam(call => {
            const w = window.open(`${page}?call=${encodeURIComponent(call)}`, target);
            w?.focus?.();
        });
    } catch { /* no rotator buttons */ }
}
