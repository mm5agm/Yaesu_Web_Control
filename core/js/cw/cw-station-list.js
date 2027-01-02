// Radio Web Control - the CW Reader's list of every station in the passband
// Shared by Icom Web Control and Yaesu Web Control. Copied into each app's
// wwwroot at build time - see js/README.md. Edit it here, never in a copy.
//
// One line each, lowest frequency first. The server says what is on the list
// (CwAllStations in Core); this draws it and reports the line clicked.
//
// Lines are kept and changed in place, by the server's id, never rebuilt: a
// line replaced between mouse down and mouse up would lose the click, and one
// with the keyboard on it would lose its place. While a button is held down
// nothing moves at all.
//
// A station sending now is bright, with a lit dot; one that has stopped is
// dimmer, and one not heard for a while dimmer still.

import { renderInto } from './cw-tokens.js';

const SHOWN = 160;      // characters of the end of a line worth drawing

/** 14025310 as "14025.31": kHz, as a CW operator reads a dial. */
export const kHz = hz => (hz / 1000).toFixed(2);

/** How full the strength bar is, in percent. 25 dB is a very strong station. */
export const strength = snrDb => Math.round(Math.min(Math.max(snrDb, 0), 25) * 4);

/** The list as text, for Save. */
export const listText = stations => stations
    .map(s => `${kHz(s.freqHz)} kHz${s.wpm ? `  ${s.wpm} wpm` : ''}  ${s.text.trim()}`)
    .join('\n');

export class CwStationList {
    /**
     * @param {HTMLElement} el              where the lines go
     * @param {(id:number)=>void} onSelect  a line was clicked
     */
    constructor(el, onSelect) {
        this._el     = el;
        this._select = onSelect;
        this._rows   = new Map();   // id -> { btn, now, freq, snr, wpm, tail, text, shown }
        this._order  = '';
        this._held   = false;
        this.stations = [];

        el.addEventListener('pointerdown', () => { this._held = true; });
        // After the click, which follows the release.
        const release = () => setTimeout(() => { this._held = false; }, 0);
        for (const type of ['pointerup', 'pointercancel']) document.addEventListener(type, release);
    }

    clear() {
        for (const row of this._rows.values()) row.btn.remove();
        this._rows.clear();
        this._order = '';
        this.stations = [];
    }

    update(stations) {
        if (this._held) return;
        this.stations = stations;

        const here = new Set(stations.map(s => s.id));
        for (const [id, row] of this._rows) {
            if (here.has(id)) continue;
            row.btn.remove();
            this._rows.delete(id);
        }
        for (const s of stations) this._draw(this._rows.get(s.id) ?? this._add(s.id), s);

        const order = stations.map(s => s.id).join();
        if (order === this._order) return;
        this._order = order;
        const focused = document.activeElement;
        for (const s of stations) this._el.append(this._rows.get(s.id).btn);   // moves, does not copy
        if (focused && focused !== document.activeElement && this._el.contains(focused)) focused.focus();
    }

    _add(id) {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'cwr-stn';
        btn.title = 'Tune to this station and read it on its own. Nothing is sent.';
        btn.addEventListener('click', () => this._select(id));
        const part = name => {
            const span = document.createElement('span');
            span.className = `cwr-stn-${name}`;
            btn.append(span);
            return span;
        };
        const row = { btn, now: part('now'), freq: part('freq'), snr: part('snr'), wpm: part('wpm'), tail: part('tail'), shown: null };
        row.now.setAttribute('aria-hidden', 'true');
        row.snr.title = 'How strong it is: decibels above the noise';
        row.text = document.createElement('span');
        row.tail.append(row.text);
        this._rows.set(id, row);
        return row;
    }

    _draw(row, s) {
        const set = (el, text) => { if (el.textContent !== text) el.textContent = text; };
        set(row.freq, kHz(s.freqHz));
        set(row.wpm, s.wpm ? `${s.wpm} wpm` : '');
        set(row.snr, `${s.snrDb} dB`);
        row.snr.style.setProperty('--strength', `${strength(s.snrDb)}%`);
        row.btn.classList.toggle('cwr-stn-sending', !!s.sending);
        row.btn.classList.toggle('cwr-stn-quiet', !!s.quiet);
        if (row.shown === s.text) return;
        row.shown = s.text;
        // Cut at a space, so half a callsign is not coloured as if it were one.
        let tail = s.text.replace(/\s+/g, ' ');
        if (tail.length > SHOWN) tail = tail.slice(-SHOWN).replace(/^\S*\s/, '');
        renderInto(row.text, tail);
    }
}
