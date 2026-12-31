// gauge-draw.js - the pictures on the Gauges page: a round and a linear gauge as
// SVG text, and where the needle goes. Pure: no page, no radio.
//
// A gauge is { id, name, zones, peak } with its scale's labels alongside, evenly
// spaced. zones is [[from, 'g'|'y'|'r'], ...], from as a fraction of the scale.

const CX = 200, CY = 208, R = 164, A = 68;     // round: centre, radius, half the sweep in degrees
const BX = 24, BW = 352;                       // linear: left end and width of the bar

export const SHAPE = { round: 392 / 226, linear: 400 / 106 };

const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const angle = f => -A + 2 * A * f;
const at = (f, r) => { const a = angle(f) * Math.PI / 180; return [(CX + r * Math.sin(a)).toFixed(1), (CY - r * Math.cos(a)).toFixed(1)]; };
/** Each zone with where it ends: [from, to, colour]. */
const spans = zones => zones.map(([from, c], i) => [from, zones[i + 1]?.[0] ?? 1, c]).filter(([a, b]) => b > a);

function round(g, labels) {
    const n = labels.length - 1;
    let t = '';
    for (const [a, b, c] of spans(g.zones)) t += `<path d="M${at(a, R - 7)}A${R - 7} ${R - 7} 0 0 1 ${at(b, R - 7)}" fill="none" stroke="var(--${c})" stroke-width="10"/>`;
    for (let j = 0; j <= n * 2; j++) {
        const p = at(j / n / 2, j % 2 ? R - 6 : R - 14), q = at(j / n / 2, R + 3);
        t += `<line x1="${p[0]}" y1="${p[1]}" x2="${q[0]}" y2="${q[1]}" stroke="var(--mark)" stroke-width="${j % 2 ? 1.5 : 3}"/>`;
    }
    labels.forEach((x, j) => {
        const p = at(j / n, R + 20 + 4 * Math.abs(2 * j / n - 1));
        t += `<text x="${p[0]}" y="${+p[1] + 6}" text-anchor="middle" font-size="17" font-weight="600" fill="var(--mark)">${esc(x)}</text>`;
    });
    return `<svg viewBox="4 12 392 226" aria-hidden="true">${t}
<g class="gp-peak">${g.peak ? `<path d="M${CX} ${CY - R + 16}l-6 13h12z" fill="var(--mark)"/>` : ''}</g>
<g class="gp-needle"><path d="M${CX - 3.5} ${CY}L${CX - 1} ${CY - R + 4}h2L${CX + 3.5} ${CY}z" fill="var(--needle)"/></g>
<circle cx="${CX}" cy="${CY}" r="13" fill="var(--soft)"/>
<text x="24" y="230" font-size="22" font-weight="600" fill="var(--soft)">${esc(g.name)}</text>
<text class="gp-note" x="376" y="194" text-anchor="end" font-size="19" font-weight="600" fill="var(--soft)"></text>
<text class="gp-value" x="376" y="230" text-anchor="end" font-size="34" font-weight="700" fill="var(--mark)"></text></svg>`;
}

// The zones are drawn bright and a shade covers the part above the reading.
function linear(g, labels) {
    const n = labels.length - 1, x = f => BX + BW * f;
    let zones = '', t = '';
    for (const [a, b, c] of spans(g.zones)) zones += `<rect x="${x(a)}" y="42" width="${BW * (b - a)}" height="24" fill="var(--${c})"/>`;
    for (let j = 0; j <= n * 2; j++) t += `<path d="M${x(j / n / 2)} 68v${j % 2 ? 6 : 11}" stroke="var(--mark)" stroke-width="${j % 2 ? 1.5 : 2.5}"/>`;
    labels.forEach((l, j) => { t += `<text x="${x(j / n)}" y="96" text-anchor="middle" font-size="15" font-weight="600" fill="var(--mark)">${esc(l)}</text>`; });
    return `<svg viewBox="0 0 400 106" aria-hidden="true">${zones}
<g class="gp-needle"><rect x="${-BW}" y="41" width="${BW}" height="26" fill="var(--face)" opacity=".78"/></g>${t}
<g class="gp-peak">${g.peak ? `<path d="M${BX - 2} 38h4v32h-4z" fill="var(--mark)"/>` : ''}</g>
<text x="24" y="30" font-size="20" font-weight="600" fill="var(--soft)">${esc(g.name)}</text>
<text class="gp-note" x="208" y="30" text-anchor="middle" font-size="18" font-weight="600" fill="var(--soft)"></text>
<text class="gp-value" x="376" y="32" text-anchor="end" font-size="30" font-weight="700" fill="var(--mark)"></text></svg>`;
}

/** The gauge as SVG text. */
export function gaugeSvg(style, gauge, labels) {
    return (style === 'linear' ? linear : round)(gauge, labels);
}

/** The transform that puts the needle (or the shade) at a reading. */
export function needleAt(style, f) {
    return style === 'linear' ? `translate(${BX + BW} 0) scale(${(1 - f).toFixed(4)} 1)` : `rotate(${angle(f).toFixed(2)} ${CX} ${CY})`;
}

/** The transform that puts the peak mark at a reading. */
export function peakAt(style, f) {
    return style === 'linear' ? `translate(${(BW * f).toFixed(1)} 0)` : `rotate(${angle(f).toFixed(2)} ${CX} ${CY})`;
}

/** How many gauges side by side make them biggest. */
export function columnsFor(width, height, count, style) {
    let best = 0, columns = 1;
    for (let c = 1; c <= count; c++) {
        const w = Math.min(width / c, height / Math.ceil(count / c) * SHAPE[style]);
        if (w > best + 1) { best = w; columns = c; }
    }
    return columns;
}
