// controls-yaesu.js - what a Yaesu has for the Controls page (core/js/controls-page):
// its bands, modes and filter widths, and how its endpoints take them.

import { startControls } from '/js/controls-page/controls-page.js';
import { MODE_CAT } from '/js/ui/spectrum-tune-yaesu.js';
import { ifWidthOptionsFor } from '/js/ui/if-width-tables.js';

const BANDS = ['160m', '80m', '60m', '40m', '30m', '20m', '17m', '15m', '12m', '10m', '6m'];
const VHF_MODELS = ['FT-991A', 'FTX-1', 'FT-847', 'FT-817', 'FT-818', 'FT-857', 'FT-897'];
const MODES = ['LSB', 'USB', 'CW-U', 'CW-L', 'AM', 'FM', 'RTTY-L', 'RTTY-U', 'DATA-L', 'DATA-U'];

/** cfg: { conn, model, dual, limitedCat, canSelect, minHz, maxHz, squelchMax } */
export function startYaesuControls(root, cfg) {
    const bands = VHF_MODELS.includes(cfg.model) ? [...BANDS, '2m', '70cm'] : BANDS;
    startControls(root, {
        conn: cfg.conn,
        title: cfg.model,
        names: cfg.dual ? { A: 'MAIN', B: 'SUB' } : { A: 'A', B: 'B' },
        canSelect: cfg.canSelect,
        minHz: cfg.minHz,
        maxHz: cfg.maxHz,
        bands: bands.map(b => ({ id: b, label: b })),
        modes: MODES.map(m => ({ id: m, label: m })),
        modeBody: id => ({ mode: MODE_CAT[id] }),
        // The older CAT reaches frequency and mode, not the levels.
        hasLevels: !cfg.limitedCat,
        oneSetOfLevels: false,
        squelchMax: cfg.squelchMax,
        nr: { label: 'DNR', levelLabel: ['FTdx10', 'FT-710'].includes(cfg.model) ? 'DNR No.' : 'DNR level', min: 1, max: 15, step: 1, fmt: String },
        widths: mode => ifWidthOptionsFor(cfg.model, mode)?.map(o => ({ value: o.code, label: o.label })) ?? null,
        widthIndex: (list, code) => list.findIndex(o => parseInt(o.value, 10) === parseInt(code, 10)),
        widthWrite: (rx, code) => ({ url: `/api/cat/ifwidth/${rx}`, body: { code: String(code) } }),
    });
}
