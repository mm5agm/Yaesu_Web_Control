// if-width-tables.js — per-mode bandwidth tables for IF Width (SH command).
//
// The SH command takes the same code for all modes on each radio, but the
// resulting bandwidth differs by mode. In SSB code 8 = 1650 Hz; in CW the
// same code 8 = 400 Hz. This module provides the mode-aware lookup used by
// both the dropdown rebuild logic in site.js and the Filter Function Display
// in filter-scope-panel.js.
//
// Data is sourced from Table 3 of each radio's official CAT manual.

// Mode group: classifies each operating mode into a bandwidth table column.
//   'ssb' — wide SSB widths
//   'cw'  — narrow CW / RTTY / PSK / DATA widths
//   null  — AM, FM, DATA-FM and variants: IF Width dropdown does not apply
//
// DATA-L / DATA-U read the CW column. They used to be put in the SSB column
// on the grounds that FT8 wants SSB widths, but the column is the radio's
// choice, not ours: the FTdx101 and FTdx10 CAT manuals give DATA the PSK
// column (identical to CW), the FT-710's lists it under CW, and an FTdx101MP
// measured on 2026-09-24 from band noise in DATA-U gave 217 Hz at code 5,
// 428 at 9, 785 at 12, 1166 at 13 -- the CW widths. With the SSB labels an
// operator who picked "2400" got 1400 Hz. The FTDX3000 is assumed to match.
const MODE_GROUP = {
    'LSB': 'ssb', 'USB': 'ssb',
    'DATA-L': 'cw', 'DATA-U': 'cw',
    'CW-U': 'cw', 'CW-L': 'cw',
    'RTTY-L': 'cw', 'RTTY-U': 'cw',
    'PSK': 'cw',
    'AM': null, 'AM-N': null,
    'FM': null, 'FM-N': null, 'C4FM': null,
    'C4FM-DN': null, 'C4FM-VW': null,
    'DATA-FM': null, 'DATA-FM-N': null,
};

function modeGroup(mode) {
    if (mode == null) return 'ssb';
    return MODE_GROUP.hasOwnProperty(mode) ? MODE_GROUP[mode] : 'ssb';
}

// Per-radio bandwidth tables. Each value is the bandwidth in Hz at that SH code.
// Code 0 is the radio's mode-dependent default; rendered as "Default".
const TABLES = {
    'FTdx101MP': {
        ssb: {
            // Codes 0-21 per the 2308-L CAT manual; codes 22 and 23 verified
            // empirically on Colin's FTdx101MP (issue #50) — current firmware
            // extends the SSB filter set to 3.5 kHz and 4 kHz.
            0: 'default',
            1: 300, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1200, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2200, 13: 2300, 14: 2400, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200,
            22: 3500, 23: 4000
        },
        cw: {
            // Codes 0-18 per the 2308-L CAT manual; codes 19/20/21 verified
            // empirically on Colin's FTdx101MP (issue #50) — current firmware
            // extends the CW filter set to 3.2 / 3.5 / 4.0 kHz. Same kHz
            // values as SSB codes 21/22/23 but at different code numbers
            // (the SH command is mode-aware, not a flat code→Hz lookup).
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 600, 12: 800, 13: 1200, 14: 1400, 15: 1700,
            16: 2000, 17: 2400, 18: 3000,
            19: 3200, 20: 3500, 21: 4000
        }
    },
    'FTdx10': {
        ssb: {
            0: 'default',
            1: 300, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1200, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2250, 13: 2400, 14: 2450, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200, 22: 3500, 23: 4000
        },
        cw: {
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 600, 12: 800, 13: 1200, 14: 1400, 15: 1700,
            16: 2000, 17: 2400, 18: 3000, 19: 3200, 20: 3500, 21: 4000
        }
    },
    'FTX-1': {
        // The SH table in the FTX-1 CAT manual: the FTdx10's widths.
        ssb: {
            0: 'default',
            1: 300, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1200, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2250, 13: 2400, 14: 2450, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200, 22: 3500, 23: 4000
        },
        cw: {
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 600, 12: 800, 13: 1200, 14: 1400, 15: 1700,
            16: 2000, 17: 2400, 18: 3000, 19: 3200, 20: 3500, 21: 4000
        }
    },
    'FTDX3000': {
        // Table 5 of the CAT manual. SSB codes 1-9 are its Narrow column and
        // 9-25 its Wide one; code 9 is the same width in both.
        ssb: {
            0: 'default',
            1: 200, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1350, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2200, 13: 2300, 14: 2400, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200,
            22: 3400, 23: 3600, 24: 3800, 25: 4000
        },
        cw: {
            // Codes 1-10 are the Narrow column and 10-16 the Wide one. The
            // server switches the radio between them (YaesuIfWidth.NarrowFor).
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 800, 12: 1200, 13: 1400, 14: 1700, 15: 2000,
            16: 2400
        }
    },
    'FTDX5000MP': {
        // The SH table in the FTDX5000 CAT manual (1907-D). SSB codes 1-7 are
        // its Narrow column and 7-25 its Wide one; it has no code 14, and
        // codes 12 and 13 differ from the FTDX3000's.
        ssb: {
            0: 'default',
            1: 200, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1350, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2250, 13: 2400, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200,
            22: 3400, 23: 3600, 24: 3800, 25: 4000
        },
        cw: {
            // The FTDX3000's columns.
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 800, 12: 1200, 13: 1400, 14: 1700, 15: 2000,
            16: 2400
        }
    },
    'FT-991A': {
        // From the SH table in the FT-991A CAT manual. Narrow and Wide (the
        // NA command) are separate columns there, but a code that appears in
        // both means the same width, so one table per mode covers both.
        // Code 0 is 1500/2400 Hz SSB depending on NA - left as 'default'.
        ssb: {
            0: 'default',
            1: 200, 2: 400, 3: 600, 4: 850, 5: 1100, 6: 1350, 7: 1500, 8: 1650,
            9: 1800, 10: 1950, 11: 2100, 12: 2200, 13: 2300, 14: 2400, 15: 2500,
            16: 2600, 17: 2700, 18: 2800, 19: 2900, 20: 3000, 21: 3200
        },
        cw: {
            0: 'default',
            1: 50, 2: 100, 3: 150, 4: 200, 5: 250, 6: 300, 7: 350, 8: 400,
            9: 450, 10: 500, 11: 800, 12: 1200, 13: 1400, 14: 1700, 15: 2000,
            16: 2400, 17: 3000
        }
    },
};
// The FT-710's Table 3 is the FTdx10's, code for code. It used to have a table
// of its own with half the codes missing and SSB 20-22 one step too wide.
TABLES['FT-710'] = TABLES['FTdx10'];
// The FTDX1200 shares the FTDX3000 width codes (Table 5 of its CAT manual).
TABLES['FTDX1200'] = TABLES['FTDX3000'];
// The FTDX5000D and MP share one CAT manual.
TABLES['FTDX5000D'] = TABLES['FTDX5000MP'];
// FTdx101D shares the FTdx101MP tables.
TABLES['FTdx101D'] = TABLES['FTdx101MP'];

function hzLabel(hz) {
    if (hz === 'default') return 'Default';
    if (hz >= 1000) {
        const k = hz / 1000;
        return Number.isInteger(k) ? `${k}.0 kHz` : `${k} kHz`;
    }
    return `${hz} Hz`;
}

// Returns the bandwidth in Hz for (model, mode, code), or null if the
// dropdown does not apply (AM/FM modes).
function ifWidthHzFor(model, mode, code) {
    const group = modeGroup(mode);
    if (!group) return null;
    const table = TABLES[model]?.[group];
    if (!table) return null;
    const hz = table[code];
    return (hz == null || hz === 'default') ? null : hz;
}

// Returns an array of { code, label, hz } for the given model+mode, or null
// if the dropdown should be hidden (AM/FM modes).
function ifWidthOptionsFor(model, mode) {
    const group = modeGroup(mode);
    if (!group) return null;
    const table = TABLES[model]?.[group];
    if (!table) return null;
    return Object.entries(table)
        .map(([code, hz]) => ({ code: String(code), label: hzLabel(hz), hz }))
        .sort((a, b) => parseInt(a.code) - parseInt(b.code));
}

// Tooltip for the IF Width select while it does not apply. The widths are
// the FTdx101's (operating manual, WIDTH table); other models are not far
// off, but the point of the message is "fixed", not the number.
const FIXED_WIDTH_TITLE =
    'IF Width does not apply in AM or FM - the radio uses a fixed filter ' +
    '(FTdx101: 9 kHz AM, 6 kHz AM-N, 16 kHz FM, 9 kHz FM-N).';

// Rebuild a <select> element with the options for the current mode.
// Preserves the currently selected code if it still exists in the new options.
//
// In AM / FM the select is disabled and shows a single "Fixed" entry. This
// used to try to hide the whole row instead, and never managed it:
// Bootstrap's .d-flex is display:flex !important, so the inline
// display:none lost every time -- which was as well, because the same row
// holds the Audio Filter button and IF Shift. The stale code from the
// previous mode ("400 Hz" after CW) was left showing instead.
function rebuildIfWidthSelect(selectEl, model, mode) {
    if (!selectEl) return;
    const options = ifWidthOptionsFor(model, mode);
    const wrap = selectEl.closest('.ctl-tip-wrap');
    if (!options) {
        if (!selectEl.dataset.ifwLabel) selectEl.dataset.ifwLabel = selectEl.getAttribute('aria-label') || '';
        if (!selectEl.dataset.ifwCode)  selectEl.dataset.ifwCode  = selectEl.value || '';
        selectEl.innerHTML = '';
        const optEl = document.createElement('option');
        optEl.value = '';
        optEl.textContent = 'Fixed';
        selectEl.appendChild(optEl);
        selectEl.disabled = true;
        // The tooltip goes on the wrapper: a disabled control never fires the
        // hover that would show its own title.
        selectEl.removeAttribute('title');
        selectEl.setAttribute('aria-label',
            `${selectEl.dataset.ifwLabel || 'IF width'} - ${FIXED_WIDTH_TITLE}`);
        if (wrap) {
            wrap.title = FIXED_WIDTH_TITLE;
            wrap.classList.add('is-inert');
        }
        return;
    }
    if (selectEl.disabled) {
        selectEl.disabled = false;
        const label = selectEl.dataset.ifwLabel || '';
        if (label) {
            selectEl.setAttribute('aria-label', label);
            selectEl.title = label;
        }
        if (wrap) {
            wrap.removeAttribute('title');
            wrap.classList.remove('is-inert');
        }
    }

    // The code from before a spell in AM / FM, if we have one, otherwise
    // whatever is selected now.
    const previousCode = selectEl.dataset.ifwCode || selectEl.value;
    delete selectEl.dataset.ifwCode;
    selectEl.innerHTML = '';
    for (const opt of options) {
        const optEl = document.createElement('option');
        optEl.value = opt.code;
        optEl.textContent = opt.label;
        selectEl.appendChild(optEl);
    }
    // Preserve the selected code if still valid.
    if (Array.from(selectEl.options).some(o => o.value === previousCode)) {
        selectEl.value = previousCode;
    }
}

// Expose to non-module code (site.js loads as a regular script).
window.IfWidth = {
    modeGroup,
    ifWidthHzFor,
    ifWidthOptionsFor,
    rebuildIfWidthSelect,
};

export { modeGroup, ifWidthHzFor, ifWidthOptionsFor, rebuildIfWidthSelect };
