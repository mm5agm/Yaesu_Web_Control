// Radio Web Control - tune VFO A to a spot from a window of its own
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy. Served at /js/dx/spot-tuner.js.
//
// The DX Spots pop-out and the Spot Map have no site.js, so click-to-tune goes
// straight to the API. These are the same CAT mode codes site.js's setMode sends.

const MODE_CODE = {
    'LSB': '1', 'USB': '2', 'CW-U': '3', 'FM': '4', 'AM': '5', 'RTTY-L': '6', 'CW-L': '7', 'DATA-L': '8',
    'RTTY-U': '9', 'DATA-FM': 'A', 'FM-N': 'B', 'DATA-U': 'C', 'AM-N': 'D', 'PSK': 'E', 'DATA-FM-N': 'F',
};

/**
 * Returns async (hz, spotMode) => true if VFO A was tuned. The mode follows:
 * the spot's own, else the band plan's, unless the operator has turned that
 * off in Settings.
 * autoModeForSpot  from /js/ui/band-plan.js
 * flag             the app's window name for that setting
 */
export function spotTuner({ autoModeForSpot, flag }) {
    const post = (url, body) => fetch(url, {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body),
    });
    // The setting as it is now, not as it was when this window opened: it can
    // be changed in the main page while this one stays open. What the page
    // already had stands if the host can't be asked.
    async function refreshAutoMode() {
        try {
            const r = await fetch('/DxSpots?handler=AutoMode', { cache: 'no-store' });
            if (r.ok) {
                const j = await r.json();
                globalThis[flag] = j.autoModeChangeOnTune !== false;
                if (j.bandPlan) globalThis.bandPlan = j.bandPlan;
            }
        } catch { /* keep the last known value */ }
    }
    return async (hz, spotMode) => {
        try {
            const [r] = await Promise.all([post('/api/cat/frequency/a', { frequencyHz: hz }), refreshAutoMode()]);
            if (!r.ok) return false;
            const code = MODE_CODE[autoModeForSpot(hz, spotMode)];
            return !code || (await post('/api/cat/mode/a', { mode: code })).ok;
        } catch (e) {
            console.error('[spot-tuner]', e);
            return false;
        }
    };
}
