// Radio Web Control – gauge faces, shared by YWC and IWC.
//
// gauge.js draws the Yaesu faces. An app whose radios read differently picks
// a named set of faces here with an attribute on its page's <html> element:
//
//     <html data-gauge-faces="icom">
//
// Each face is a plain set of gauge options. gaugeFactory.js lays them under
// the high-contrast colours and the caller's own options, so a caller that
// passes, say, maxValue still gets exactly what it asked for.

const GREEN  = 'rgba(0,255,0,.25)';
const YELLOW = 'rgba(255,255,0,.25)';
const RED    = 'rgba(255,0,0,.25)';

const ticks = (from, to, step) => {
    const out = [];
    for (let v = from; v <= to; v += step) out.push(String(v));
    return out;
};

// IWC's faces, as they were before gauge.js was shared:
// - power: 0-100 W, green to 90, amber above (IC-7300 and friends are 100 W);
// - alc:   the IC-7300 reports ALC as 0-100 %, not volts;
// - compression: 0-30 dB, the range of the Icom COMP meter;
// - vdd:   the 13.8 V supply, amber below 12.5 V and red above 15 V.
export const GAUGE_FACES = Object.freeze({
    icom: Object.freeze({
        power: {
            maxValue: 100,
            majorTicks: ticks(0, 100, 25),
            labels: ticks(0, 100, 25),
            highlights: [
                { from: 0,  to: 90,  color: GREEN },
                { from: 90, to: 100, color: YELLOW }
            ]
        },
        alc: {
            maxValue: 100,
            majorTicks: ticks(0, 100, 20),
            labels: ticks(0, 100, 20),
            highlights: [
                { from: 0,  to: 80,  color: GREEN },
                { from: 80, to: 95,  color: YELLOW },
                { from: 95, to: 100, color: RED }
            ],
            gaugeTitleDefault: '0',
            gaugeTitleSuffix: '%'
        },
        compression: {
            maxValue: 30,
            majorTicks: ticks(0, 30, 5),
            labels: ticks(0, 30, 5),
            highlights: [
                { from: 0,  to: 10, color: GREEN },
                { from: 10, to: 20, color: YELLOW },
                { from: 20, to: 30, color: RED }
            ]
        },
        vdd: {
            minValue: 10,
            maxValue: 16,
            nominal: 13.8,
            highlights: [
                { from: 10,   to: 12.5, color: YELLOW },
                { from: 12.5, to: 15,   color: GREEN },
                { from: 15,   to: 16,   color: RED }
            ]
        }
    })
});

/** The face set the page asks for, from <html data-gauge-faces>, or ''. */
export function pageFaces(doc = globalThis.document) {
    return doc?.documentElement?.dataset?.gaugeFaces ?? '';
}

/**
 * Options for one gauge type in a face set. Returns a fresh copy (arrays
 * included), so a gauge can never change the shared table. Unknown sets and
 * types give {}: the gauge keeps its gauge.js face.
 */
export function faceOptions(type, faces) {
    const set = Object.hasOwn(GAUGE_FACES, faces) ? GAUGE_FACES[faces] : null;
    const face = set && Object.hasOwn(set, type) ? set[type] : null;
    return face ? structuredClone(face) : {};
}
