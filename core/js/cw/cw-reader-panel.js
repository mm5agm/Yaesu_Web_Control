// Radio Web Control - CW Reader Panel
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Shows what the server-side CW decoder is making of the radio's receive
// audio, live. The decoding happens in Core (CwDecoderEngine); this only
// starts it, polls it and prints it. Radio-agnostic: everything radio-specific
// arrives through the /api/cw endpoints, which each app implements itself.
//
// Polling, not a socket: decoded CW arrives a few characters at a time at a
// handful of characters a second, so twice a second reads as live and costs
// nothing. Each poll sends the cursor from the previous reply and gets back
// only what is new.
//
// A word on what the text is worth. This decoder is honest about being a
// machine reading Morse out of noise: on a clean strong signal it is close to
// perfect, and on a marginal one it prints plausible-looking rubbish with no
// outward sign of the difference. The readouts along the bottom - signal
// present, SNR, whether the element timing has locked - are there so the
// operator can tell which they are looking at. That is also why the text is
// never dressed up as a transcript, and why nothing here hides low-confidence
// output: measurements on bench recordings found the decoder's own confidence
// figure to be anti-informative, high on junk and low on clean copy, so
// gating the display on it would show the rubbish and hide the good copy.

const POLL_MS      = 500;
const MAX_RENDERED = 20000;   // characters kept in the pane
const SWITCH_SECS  = 30;      // how much to show again after a change of decoder

import { cwPhasor }   from './cw-phasor.js';
import { cwSpectrum } from './cw-spectrum.js';
import { renderInto, decoderMarker } from './cw-tokens.js';
import { CwStationList, listText } from './cw-station-list.js';
import { chosenDecoder, CW_SETTINGS_KEY as LS_KEY } from './cw-decoder-choice.js';
import { sendCallToLogger, loggerCallsignTargets } from '../loggers/logger-callsign.js';

export class CwReaderPanel {
    constructor() {
        this._dialog   = null;
        this._out      = null;
        this._status   = null;
        this._statusSig = null;   // last message shown, so a redraw that says the same thing leaves the DOM alone
        this._startBtn = null;
        this._clearBtn = null;
        this._autoScrl = null;
        this._timer    = null;
        this._cursor   = 0;
        this._chosen   = 'fast';   // the FAST / DEEP key
        this._decoder  = 'fast';   // whose text and cursor these are: FAST while DEEP cannot run
        this._recent   = false;    // the next poll asks for the last half minute, not from the cursor
        this._epoch    = 0;        // moves on at a change of decoder or a clear; replies from before it are dropped
        this._running  = false;
        this._text     = '';
        this._readerMode = false;
        this._autoNote   = null;   // { text, problem, until } - Auto's answer, held on the status line a while
        this._standalone = false;
        this._paused   = false;
        this._pausedEl = null;
        this._spotFeedOn = false;   // N1MM spot feed or Log4OM callsign is on: callsigns are clickable
        this._n1mmOn = false;       // the host app's N1MM spot feed is on
        this._log4omOn = false;     // the host app sends clicked calls to Log4OM or N3FJP
        this._all = null;           // the server's { state, limited, stations }; state is off, list or one
        this._allBusy = false;      // a press is on its way; replies to older polls do not count
        this._allEpoch = 0;
        this._listShown = false;

        /** The host page may set this: a station on the list was chosen and tuned to. */
        this.onStationChosen = null;
    }

    // ── Lifecycle ───────────────────────────────────────────────────────────

    /**
     * @param {object} [opts]
     * @param {boolean} [opts.standalone]  the panel is the whole page (a
     *     pop-out window), not a floating dialog: no dragging, and the
     *     in-page position is neither restored nor overwritten. The host
     *     page calls startPolling() itself.
     */
    init(opts = {}) {
        this._standalone = !!opts.standalone;
        this._dialog = document.getElementById('cwReaderDialog');
        if (!this._dialog) return;
        this._pausedEl = document.getElementById('cwReaderPaused');

        this._out      = document.getElementById('cwReaderOut');
        this._status   = document.getElementById('cwReaderStatus');
        this._startBtn = document.getElementById('cwReaderStartBtn');
        this._clearBtn = document.getElementById('cwReaderClearBtn');
        this._autoScrl = document.getElementById('cwReaderAutoScroll');

        // The tuning figure. Off by default: it is a thing you reach for while
        // hunting for a signal, not something to leave spinning all session.
        // Found before _loadSettings, which restores it: looked up after, the
        // remembered setting had nothing to land on, so a fresh page - the
        // pop-out every time - always came up with Tune off.
        this._phasorBox = document.getElementById('cwPhasorBox');
        this._phasorTgl = document.getElementById('cwPhasorToggle');

        this._fastBtn  = document.getElementById('cwReaderFastBtn');
        this._deepBtn  = document.getElementById('cwReaderDeepBtn');
        this._deepRow  = document.getElementById('cwReaderDecoderRow');
        this._deepNote = document.getElementById('cwReaderDeepNote');

        this._allBtn   = document.getElementById('cwReaderAllBtn');
        this._allBox   = document.getElementById('cwReaderStations');
        this._allNone  = document.getElementById('cwReaderStationsNone');
        const lines    = document.getElementById('cwReaderStationLines');
        this._list     = lines ? new CwStationList(lines, id => this._selectStation(id)) : null;
        this._allBtn?.addEventListener('click', () => this._allStations(this._listing ? 'off' : 'on'));

        this._loadSettings();
        this._chosen = this._decoder = this._deepBtn ? chosenDecoder() : 'fast';
        this._showDecoderKey();
        this._fastBtn?.addEventListener('click', () => this._choose('fast'));
        this._deepBtn?.addEventListener('click', () => this._choose('deep'));
        if (this._autoScrl) {
            this._autoScrl.addEventListener('change', () => this._saveSettings());
        }

        this._startBtn?.addEventListener('click', () => this._toggleRunning());
        this._clearBtn?.addEventListener('click', () => this._clear());

        // Save writes the copy to a text file, as a record of the QSO
        // (IWC Discussion #86). Optional, like the buttons below.
        document.getElementById('cwReaderSaveBtn')
            ?.addEventListener('click', () => this._save());

        // Reader Mode sets the radio up for decoding and remembers what to put
        // back. The button is optional: the host page may not offer it, and an
        // app whose radio cannot be driven this way simply omits it.
        this._modeBtn = document.getElementById('cwReaderModeBtn');
        if (this._modeBtn) {
            this._modeBtn.addEventListener('click', () => this._toggleReaderMode());
            this._refreshReaderMode();
        }

        // Auto finds the station the reader is copying, puts it on pitch and
        // sets the filter for its speed. Optional, like Reader Mode: it needs
        // a server that can move the dial and the filter.
        this._autoBtn = document.getElementById('cwReaderAutoBtn');
        this._autoBtn?.addEventListener('click', () => this._runAuto());

        // A click on a callsign spots it for N1MM Logger+'s band map (YWC
        // #394): N1MM takes no call from other programs, but it takes spots,
        // and on the radio's frequency N1MM puts the call in its call-frame,
        // where the space bar pulls it into the callsign box. One click by the operator, never
        // automatic. Only when the host app's spot feed is on; an app without
        // one answers 404 and the copy stays plain text.
        this._out?.addEventListener('click', e => this._spotClicked(e));
        this._refreshSpotFeed();

        this._phasorTgl?.addEventListener('change', () => {
            this._applyPhasor();
            this._saveSettings();
        });

        // Stopping the decoder when the dialog closes would throw away the
        // operator's copy mid-QSO if they closed it by accident. The decoder
        // is cheap to leave running, so closing only stops the polling.
        this._dialog.addEventListener('close', () => this._stopPolling());

        if (!this._standalone) this._initDrag();
    }

    /** Start reading. For a standalone page; the dialog does this on open. */
    startPolling() { this._startPolling(); }

    /** Stop reading. The decoder itself keeps running, as it does on close. */
    stopPolling()  { this._stopPolling(); }

    get isPaused() { return this._paused; }

    /**
     * Pause or resume the panel without closing it - for a pop-out window,
     * where closing itself whenever the mode changed would make a window
     * vanish off a second monitor. Paused, it stops polling and shows the
     * host page's #cwReaderPaused banner, if it has one, with `message`.
     * The decoder keeps running on the server either way.
     */
    setPaused(paused, message) {
        this._paused = !!paused;
        if (this._pausedEl) {
            if (message) this._pausedEl.textContent = message;
            this._pausedEl.hidden = !this._paused;
        }
        if (this._paused) this._stopPolling();
        else this._startPolling();
    }

    toggle() {
        if (!this._dialog) return;
        if (this._dialog.open) {
            this._dialog.close();
        } else {
            // show(), not showModal(): the whole point of reading CW is to
            // work the station, and a modal would lock the operator out of
            // the VFO and the keyer while the text was on screen.
            this._dialog.show();
            this._startPolling();
        }
    }

    // ── Decoder control ─────────────────────────────────────────────────────

    async _toggleRunning() {
        // Stopping the decoder puts the radio back. The plan says the restore
        // happens when the reader closes, but closing the dialog deliberately
        // leaves the decoder running - so Stop, not close, is the moment the
        // operator has actually finished reading. Closing the panel and
        // finding the filter had silently re-opened to 2.4 kHz mid-QSO would
        // be the worse surprise of the two.
        if (this._running) {
            if (this._readerMode) await this._setReaderMode(false);
            await this._sendRunning('stop');
            return;
        }

        await this._sendRunning('start');
    }

    async _sendRunning(what) {
        try {
            const epoch = this._epoch;
            const res = await fetch(`/api/cw/${what}?decoder=${this._decoder}`, { method: 'POST' });
            if (!res.ok) {
                const body = await res.json().catch(() => ({}));
                this._showError(body.error || `HTTP ${res.status}`);
                return;
            }
            const snap = await res.json();
            if (epoch === this._epoch) this._apply(snap, { statusOnly: true });
            this._startPolling();
            this._poll();       // the text comes from here, and from nowhere else
        } catch (e) {
            this._showError(e.message);
        }
    }

    // ── FAST / DEEP ─────────────────────────────────────────────────────────
    //
    // Two decoders read the same audio on the server, each with its own text
    // and its own cursor. The key only changes which one this page shows. The
    // copy already on the screen stays; a line marks the change, and the new
    // decoder starts half a minute back so the two can be compared.

    _choose(decoder) {
        if (decoder === this._chosen) return;
        this._chosen = decoder;
        this._saveSettings();
        // The list is DEEP's, and it has the filter wide open, which is no use to FAST.
        if (decoder === 'fast' && (this._all?.state ?? 'off') !== 'off') this._allStations('off');
        this._switchTo(decoder);
        if (this._timer) this._poll();
    }

    _switchTo(decoder) {
        if (decoder !== this._decoder) {
            this._decoder = decoder;
            this._epoch++;              // anything on its way is the other one's
            this._recent  = !!this._text;
            if (!this._text) this._cursor = 0;      // nothing shown yet: fetch all there is
            else {
                // Changed there and back with nothing read between: one line, not two.
                this._text = this._text.replace(/\n── (?:FAST|DEEP) ──\n$/, '') + `\n${decoderMarker(decoder)}\n`;
                this._renderText();
            }
            this._applyAll(this._all);      // the list is only DEEP's
        }
        this._showDecoderKey();
    }

    _showDecoderKey(problem = null) {
        for (const [btn, decoder] of [[this._fastBtn, 'fast'], [this._deepBtn, 'deep']]) {
            if (!btn) continue;
            const on = this._decoder === decoder;
            btn.classList.toggle('btn-info', on);
            btn.classList.toggle('btn-outline-info', !on);
            btn.setAttribute('aria-pressed', String(on));
        }
        if (this._deepBtn) this._deepBtn.disabled = !!problem;
    }

    // What the server says about DEEP. If it cannot run, show FAST and say why,
    // but keep the operator's choice: it comes back when DEEP does.
    _applyDeep(deep) {
        if (!this._deepBtn) return;
        if (this._deepRow) this._deepRow.hidden = !deep;
        const problem = deep ? deep.problem : 'not in this app';
        const wanted  = problem ? 'fast' : this._chosen;
        if (wanted !== this._decoder) this._switchTo(wanted);
        this._showDecoderKey(problem);

        const note = !deep ? '' : problem ? problem
            : this._decoder !== 'deep' ? ''
            : this._listing ? (this._all.limited
                ? 'This computer cannot follow them all, so the weakest are left out.'
                : 'Click a station to tune to it.')
            : !deep.keepingUp ? 'This computer is too slow to keep up, so some of the signal is being missed. FAST will not miss it.'
            : 'The text is 2 to 3 seconds behind the signal.';
        if (this._deepNote && this._deepNote.textContent !== note) this._deepNote.textContent = note;
    }

    // ── All stations ────────────────────────────────────────────────────────
    //
    // DEEP reading every station in the passband, a line each. The server
    // holds the state, the frequency to go back to and the operator's filter,
    // so the dialog, the pop-out and a reloaded page agree. Nothing here
    // transmits.

    get _listing() { return this._decoder === 'deep' && this._all?.state === 'list'; }

    _selectStation(id) { return this._allStations(`select?id=${id}`); }

    async _allStations(what) {
        if (!this._allBtn || this._allBusy) return;
        this._allBusy = true;
        this._allEpoch++;
        this._allBtn.disabled = true;
        try {
            const res = await fetch(`/api/cw/allstations/${what}`, { method: 'POST' });
            const body = await res.json().catch(() => ({}));
            if (!res.ok) { this._showError(body.error || `HTTP ${res.status}`); return; }
            if (body.readerMode) this._applyReaderMode(body.readerMode);
            this._applyAll(body.allStations);
            if (body.message) {
                this._autoNote = { text: body.message, problem: !!body.problem, until: Date.now() + 12000 };
                this._setStatus(body.message, null, body.problem ? 'problem' : null);
            }
            this._startPolling();   // All stations starts the reader if it was stopped
            if (body.ok && what.startsWith('select')) this.onStationChosen?.();
        } catch (e) {
            this._showError(e.message);
        } finally {
            this._allBusy = false;
            this._allEpoch++;
            this._allBtn.disabled = false;
        }
    }

    _applyAll(all) {
        if (!this._allBtn) return;
        const was = this._listShown;
        this._all = all ?? null;
        const now = this._listShown = this._listing, one = this._all?.state === 'one';

        this._allBtn.hidden = !all || this._decoder !== 'deep';
        const label = one ? 'Back to all stations' : 'All stations';
        if (this._allBtn.textContent !== label) this._allBtn.textContent = label;
        this._allBtn.classList.toggle('btn-info', now);
        this._allBtn.classList.toggle('btn-outline-info', !now);
        this._allBtn.setAttribute('aria-pressed', String(now));
        this._allBtn.title = now ? 'Close the list and put your filter back'
            : one ? 'Open the filter again, go back to where the list was, and show every station'
            : 'Open the filter and read every station in it, one line each. Click a line to tune to that station.';

        if (now !== was) {
            // The line with the keyboard on it is about to go. The text takes
            // it, not the key: a held Enter there would go straight back.
            const onLine = was && this._allBox?.contains?.(document.activeElement);
            if (this._allBox) this._allBox.hidden = !now;
            if (this._out) this._out.hidden = now;
            if (onLine) this._out?.focus();
            if (!now) this._list?.clear();
        }
        // These set the radio up for one station, which the list does not want.
        if (now || was)
            for (const btn of [this._modeBtn, this._autoBtn, document.getElementById('cwZinBtn')])
                if (btn) btn.disabled = now;
        if (!now) return;
        this._list?.update(this._all.stations);
        if (this._allNone) this._allNone.hidden = this._all.stations.length > 0;
    }

    /// Download what is in the pane as a .txt file. The file goes wherever
    /// the browser saves downloads, so on a tablet it lands on the tablet,
    /// not the radio's PC. It holds the pane's text, the last MAX_RENDERED
    /// characters, exactly as decoded: no colour, nothing corrected.
    async _save() {
        const text = (this._listing ? listText(this._all.stations) : this._text).trim();
        if (!text) {
            this._autoNote = { text: 'Nothing to save yet.', problem: false, until: Date.now() + 4000 };
            this._setStatus(this._autoNote.text, null, null);
            return;
        }
        // UTC, as a log is kept: the file name sorts by time and says when.
        const iso   = new Date().toISOString();          // 2026-10-29T14:32:05.123Z
        const stamp = iso.slice(0, 16).replace('T', ' ');
        const body  = `CW Reader copy, saved ${stamp} UTC\r\n\r\n`
                    + text.replace(/\r?\n/g, '\r\n') + '\r\n';
        const name = `cw-read-${iso.slice(0, 10)}-${iso.slice(11, 16).replace(':', '')}z.txt`;
        const blob = new Blob([body], { type: 'text/plain' });

        // Chrome and Edge: a real Save dialog. The id makes the browser open
        // it in the folder used last time (Colin, 2026-10-29). Needs a secure
        // page (localhost or https); elsewhere, and in Firefox/Safari, fall
        // back to a download into the browser's download folder.
        if (window.showSaveFilePicker) {
            try {
                const handle = await window.showSaveFilePicker({
                    id: 'cw-reader-save',
                    startIn: 'documents',
                    suggestedName: name,
                    types: [{ description: 'Text file', accept: { 'text/plain': ['.txt'] } }],
                });
                const w = await handle.createWritable();
                await w.write(blob);
                await w.close();
                return;
            } catch (e) {
                if (e?.name === 'AbortError') return;   // the user pressed Cancel
                console.warn('CW save dialog failed, downloading instead', e);
            }
        }

        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = name;
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    }

    async _clear() {
        this._text = '';
        if (this._out) this._out.textContent = '';
        try {
            const epoch = ++this._epoch;
            const res = await fetch(`/api/cw/clear?decoder=${this._decoder}`, { method: 'POST' });
            if (res.ok) {
                const snap = await res.json();
                if (epoch !== this._epoch) return;
                this._recent = false;
                // Take the server's cursor, so the next poll asks for what
                // comes after the clear rather than replaying the buffer.
                this._cursor = snap.cursor ?? 0;
                this._apply(snap, { statusOnly: true });
            }
        } catch (e) {
            this._showError(e.message);
        }
    }

    // ── Reader Mode ─────────────────────────────────────────────────────────
    //
    // What the operator feeds the decoder matters more than the decoding: a
    // 2.4 kHz filter full of adjacent signals defeats any decoder there is.
    // The server holds the previous settings, not this panel, so the restore
    // survives a page reload - which is the whole reason it is not three fetch
    // calls from here.

    async _toggleReaderMode() {
        await this._setReaderMode(!this._readerMode);
    }

    async _setReaderMode(on) {
        if (!this._modeBtn) return;
        this._modeBtn.disabled = true;
        try {
            const res = await fetch(`/api/cw/readermode/${on ? 'on' : 'off'}`, { method: 'POST' });
            const body = await res.json().catch(() => ({}));
            if (!res.ok) { this._showError(body.error || `HTTP ${res.status}`); return; }
            this._applyReaderMode(body);
        } catch (e) {
            this._showError(e.message);
        } finally {
            this._modeBtn.disabled = false;
        }
    }

    async _refreshReaderMode() {
        try {
            const res = await fetch('/api/cw/readermode');
            if (res.ok) this._applyReaderMode(await res.json());
        } catch { /* the button just stays as it is */ }
    }

    _applyReaderMode(status) {
        this._readerMode = !!status.on;
        if (!this._modeBtn) return;

        this._modeBtn.textContent = this._readerMode ? 'Reader Mode ON' : 'Reader Mode';
        this._modeBtn.classList.toggle('btn-warning', this._readerMode);
        this._modeBtn.classList.toggle('btn-outline-info', !this._readerMode);
        this._modeBtn.setAttribute('aria-pressed', String(this._readerMode));

        // Naming what will be put back is what makes the button safe to press.
        // An operator who has spent a while getting their filters right will
        // not hand them to a button that does not say what it is holding.
        const width = status.ifWidthHz ? `${status.ifWidthHz} Hz` : `code ${status.ifWidthCode ?? '?'}`;
        this._modeBtn.title = this._readerMode
            ? `${status.mode ?? 'CW'}, ${width}, APF ${status.apfOn ? 'on' : 'off'}. `
              + `Press again to restore ${status.restoresMode ?? 'your mode'}`
              + `${status.restoresWidth ? ` and IF width code ${status.restoresWidth}` : ''}.`
            : 'Set CW mode, a narrow filter and APF for decoding. Your current settings are put back when you stop.';
    }

    // ── Auto ────────────────────────────────────────────────────────────────
    //
    // The server waits for a readable lock, moves the dial onto pitch, then
    // narrows - in that order, or the narrowing throws the station away. Its
    // answer is held on the status line for a while, because the next poll
    // would otherwise overwrite it before anyone could read it.

    async _runAuto() {
        if (!this._autoBtn) return;
        const label = this._autoBtn.textContent;
        this._autoBtn.disabled = true;
        this._autoBtn.textContent = 'Auto: looking...';
        try {
            const res = await fetch('/api/cw/auto', { method: 'POST' });
            const body = await res.json().catch(() => ({}));
            if (!res.ok) { this._showError(body.error || `HTTP ${res.status}`); return; }
            if (body.readerMode) this._applyReaderMode(body.readerMode);
            this._autoNote = { text: body.message || '', problem: !body.ok, until: Date.now() + 12000 };
            this._setStatus(this._autoNote.text, null, this._autoNote.problem ? 'problem' : null);
            this._startPolling();   // Auto starts the reader if it was stopped
        } catch (e) {
            this._showError(e.message);
        } finally {
            this._autoBtn.disabled = false;
            this._autoBtn.textContent = label;
        }
    }

    // ── Polling ─────────────────────────────────────────────────────────────

    // Asks the host app whether its N1MM spot feed, or sending calls to
    // Log4OM, is on, and marks the copy so callsigns show as clickable.
    // Checked when the reader opens, not every poll: they are settings, and
    // a click asks the server anyway.
    async _refreshSpotFeed() {
        let n1mm = false;
        try {
            const r = await fetch('/api/n1mm/spotfeed', { cache: 'no-store' });
            if (r.ok) n1mm = !!(await r.json()).enabled;
        } catch { /* no feed in this app */ }
        const loggers = await loggerCallsignTargets();
        const log4om = loggers.length > 0;
        this._n1mmOn = n1mm;
        this._log4omOn = log4om;
        const on = n1mm || log4om;
        this._spotFeedOn = on;
        this._out?.classList.toggle('cwr-spotfeed', on);
        if (this._out) {
            const to = [n1mm ? 'N1MM Logger+' : null, ...loggers].filter(Boolean).join(' and ');
            this._out.title = on ? `Click a callsign to send it to ${to}` : '';
        }
    }

    async _spotClicked(e) {
        if (!this._spotFeedOn) return;
        const tok = e.target?.closest?.('.cw-tok-call, .cw-tok-call1');
        if (!tok || !this._out.contains(tok)) return;
        // A drag to select and copy text ends in a click too; leave that alone.
        const sel = window.getSelection?.();
        if (sel && !sel.isCollapsed && String(sel).trim().length > 0) return;
        const call = tok.textContent.trim();
        const notes = [];
        let problem = false;
        if (this._log4omOn) {
            const body = await sendCallToLogger(call);
            if (body?.message) notes.push(body.message);
            if (body && body.sent === false) problem = true;
        }
        if (this._n1mmOn) {
            try {
                const r = await fetch('/api/n1mm/spot', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ call })
                });
                const body = await r.json().catch(() => ({}));
                notes.push(r.ok ? (body.message || `Sent ${call} to N1MM`) : (body.error || `Couldn't send ${call} to N1MM`));
                if (!r.ok || body.sent === false) problem = true;
            } catch {
                notes.push(`Couldn't send ${call} to N1MM`);
                problem = true;
            }
        }
        const text = notes.join('. ') || `Sent ${call}`;
        this._autoNote = { text, problem, until: Date.now() + 6000 };
        this._setStatus(text, null, problem ? 'problem' : null);
    }

    _startPolling() {
        // Start and Clear call this too, and must not quietly undo a pause.
        if (this._paused) return;
        // Re-apply here rather than only on the toggle, so a panel reopened
        // with the figure remembered comes back with it running.
        this._applyPhasor();
        if (this._timer) return;
        this._refreshSpotFeed();
        this._poll();
        this._timer = setInterval(() => this._poll(), POLL_MS);
    }

    _stopPolling() {
        cwPhasor.stop();
        cwSpectrum.stop();
        if (!this._timer) return;
        clearInterval(this._timer);
        this._timer = null;
    }

    /// Show or hide the tuning aids, and start or stop their polling with them.
    ///
    /// Both live behind the one switch because they answer the two halves of
    /// the same question and in a fixed order: the spectrum shows where a
    /// signal is in the passband, and the phasor shows whether you have landed
    /// on it. Splitting them into two toggles would ask the operator to know
    /// which half of the problem they have before they have looked.
    _applyPhasor() {
        const on = !!this._phasorTgl?.checked;
        if (this._phasorBox) this._phasorBox.style.display = on ? '' : 'none';

        if (!on) { cwPhasor.stop(); cwSpectrum.stop(); return; }
        if (cwSpectrum.attach('cwSpectrumCanvas', 'cwSpectrumInfo')) cwSpectrum.start();
        if (cwPhasor.attach('cwPhasorCanvas', 'cwPhasorInfo')) cwPhasor.start();
    }

    async _poll() {
        try {
            const epoch = this._epoch, since = this._cursor, recent = this._recent, all = this._allEpoch;
            const res = await fetch(`/api/cw/poll?since=${since}&decoder=${this._decoder}`
                + (recent ? `&recent=${SWITCH_SECS}` : ''));
            if (!res.ok) return;
            const snap = await res.json();
            // From before a change of decoder or a clear, or its text has
            // already come with another poll's reply on a slow link.
            if (epoch !== this._epoch || since !== this._cursor || recent !== this._recent) return;
            if (recent) this._recent = false;
            if (all !== this._allEpoch) snap.allStations = this._all;   // from before the press
            this._apply(snap);
        } catch {
            // A dropped poll is not worth reporting: the next one is 500 ms
            // away and will either succeed or keep failing visibly in status.
        }
    }

    // ── Rendering ───────────────────────────────────────────────────────────

    _apply(snap, opts = {}) {
        if (!snap) return;

        this._running = !!snap.running;

        // The replies to Start and Stop leave the cursor alone, so the next
        // poll fetches whatever was read while they were on their way.
        if (!opts.statusOnly) this._cursor = snap.cursor ?? this._cursor;

        if (!opts.statusOnly && snap.text) {
            if (snap.truncated) {
                // The buffer rolled over between polls. Say so rather than
                // silently splicing text that is not contiguous.
                this._text += '\n[...]\n';
            }
            this._text += snap.text;
            if (this._text.length > MAX_RENDERED) {
                this._text = this._text.slice(this._text.length - MAX_RENDERED);
            }
            this._renderText();
        }
        this._applyAll(snap.allStations);      // before the decoder's note, which depends on it
        this._applyDeep(snap.deep);

        if (this._startBtn) {
            this._startBtn.textContent = this._running ? 'Stop' : 'Start';
            this._startBtn.classList.toggle('btn-danger',  this._running);
            this._startBtn.classList.toggle('btn-success', !this._running);
        }

        this._renderStatus(snap);
    }

    _renderText() {
        if (!this._out) return;
        // Re-render the whole buffer rather than appending: which
        // callsigns count as confirmed depends on how often they have
        // appeared, so new copy can change the markup of old copy.
        renderInto(this._out, this._text);
        if (this._autoScrl?.checked) this._out.scrollTop = this._out.scrollHeight;
    }

    // A status line that names a missing prerequisite is much more use with a
    // way to fix it, but the fix is app-specific and this panel is shared.
    // The host app may publish `window.radioFeatureSetup`; if it has not, or
    // it does not provide this particular pop-out, the text stands on its own
    // and nothing here changes.
    _setStatus(text, setupKind, level) {
        if (!this._status) return;

        // Rebuilt on every poll tick, this would replace the button between a
        // mousedown and its mouseup and the click would never land. Nothing
        // here changes while the message does not, so leave the node alone.
        const sig = level + '|' + setupKind + '|' + text;
        if (this._statusSig === sig) return;
        this._statusSig = sig;

        this._status.textContent = text;

        // Running commentary and 'your radio audio is not working' were being
        // drawn identically - small, dim and monospaced - and the operator
        // read straight past the one that mattered. The host app styles
        // `.cwr-problem`; it is the host's business because only the host
        // knows its own palette.
        const problem = level === 'problem';
        this._status.classList.toggle('cwr-problem', problem);

        const setup = (typeof window !== 'undefined') ? window.radioFeatureSetup : null;
        if (!setupKind || !setup || typeof setup.open !== 'function') return;
        if (typeof setup.provides === 'function' && !setup.provides(setupKind)) return;

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn btn-sm ms-2 ' + (problem ? 'btn-warning' : 'btn-outline-primary');
        btn.textContent = 'Set it up';
        btn.addEventListener('click', () => setup.open(setupKind));
        this._status.appendChild(btn);
    }

    _renderStatus(snap) {
        if (!this._status) return;

        if (!snap.running) {
            this._setStatus('Stopped.');
            return;
        }

        // The decoder opens the radio's capture device itself, for listening
        // only, so nothing else has to be running first. It used to need a
        // live remote-audio session, and the advice here used to say so -
        // that is no longer true and must not come back.
        //
        // What it can still hit is a device that is not chosen, or one that
        // has gone away. The host reports either as a message rather than a
        // bare failure, so repeat what it said: a healthy-looking panel
        // printing nothing, with no way to tell why, is what sent the
        // operator hunting through Settings the first time.
        if (snap.captureError) {
            this._setStatus('Running, but the radio audio could not be opened. '
                + snap.captureError, 'cw-audio', 'problem');
            return;
        }

        // No error and no device is a genuine fault rather than something the
        // operator has left undone - the capture went away under us.
        if (!snap.audioDevicesOpen) {
            this._setStatus('Running, but the radio audio device is not open. '
                + 'Stop and start the reader; if it keeps happening, check the '
                + 'radio is still connected.', 'cw-audio', 'problem');
            return;
        }

        // FAST's figures are about one station on the pitch. Beside a list of
        // twenty they would only say that more than one signal can be heard.
        if (this._listing) {
            const n = this._all.stations.length;
            const bits = [`${n} station${n === 1 ? '' : 's'}`, `pitch ${Math.round(snap.pitchHz)} Hz`,
                          snap.filterWidthHz ? `filter ${snap.filterWidthHz} Hz` : 'filter unknown'];
            if (snap.droppedFrames) bits.push(`${snap.droppedFrames} frames dropped`);
            this._showBits(bits);
            return;
        }

        const bits = [];

        // The decoder shows no text when the marks arriving cannot be Morse,
        // so the panel has to say why. A blank transcript sitting beside a
        // healthy SNR and a confident tone reading is precisely what sent the
        // operator looking for a fault in the radio, when the radio was fine
        // and the band was not.
        if (snap.readability === 'Chatter') {
            bits.push('nothing readable - the tone is breaking up, not keying');
        } else if (snap.readability === 'Jumbled') {
            bits.push('nothing readable - more than one signal in the passband');
        } else {
            bits.push(snap.signalPresent ? 'signal' : 'no signal');
        }
        if (snap.toneHz)        bits.push(`tone ${Math.round(snap.toneHz)} Hz`);
        bits.push(`pitch ${Math.round(snap.pitchHz)} Hz`);

        // Both numbers have been shown side by side all along, and it still
        // took a bench session to notice that one was 120 Hz above the other:
        // a station reported as very quiet turned out to be sitting on the
        // skirt of a 300 Hz filter. The reader already computes the
        // correction, so say it in words rather than leaving it to be
        // inferred from two readings that look equally healthy.
        //
        // Below about 25 Hz this is tracker jitter rather than mistuning -
        // the tone wanders that much on a perfectly centred signal - so
        // saying nothing is the honest answer there.
        if (Number.isFinite(snap.zeroInOffsetHz) && Math.abs(snap.zeroInOffsetHz) >= 25) {
            const hz = Math.round(snap.zeroInOffsetHz);
            bits.push(`off pitch - tune ${hz > 0 ? '+' : ''}${hz} Hz`);
        }

        // Say plainly when the radio has not told us a width, because the
        // search window is then a default rather than the passband.
        bits.push(snap.filterWidthHz
            ? `filter ${snap.filterWidthHz} Hz`
            : 'filter unknown');
        // The window is sized from the filter width, but only over part of
        // the range: it is half the width clamped to 100..500 Hz. So a 2.4 kHz
        // SSB filter implies +/-1200 and receives +/-500, and a 100 Hz CW
        // filter implies +/-50 and receives +/-100. Printing the width and the
        // window side by side without saying that reads as though the width
        // set the window, and an operator who widens the filter to help the
        // reader find a station is then owed an explanation of why nothing
        // changed. Above the clamp a wider window would only offer more wrong
        // tones to lock onto - that regime is what multi-signal decode is for.
        const win  = Math.round(snap.searchWindowHz);
        const half = snap.filterWidthHz ? snap.filterWidthHz / 2 : null;
        let note = '';
        if (half !== null && half > win + 1)      note = ' (clamped)';
        else if (half !== null && half < win - 1) note = ' (wider than the filter)';
        bits.push(`search +/-${win} Hz${note}`);

        // Speed is left out unless the reader says the estimate is worth
        // reporting. It is the reading that misleads most: with the detector
        // chattering it rails at the maximum, which looks like a very fast
        // operator rather than a decoder with nothing to decode.
        //
        // isLocked is the whole test now. It used to be paired with a
        // readability check here because isLocked only counted marks and would
        // happily lock onto noise; it now carries the readability condition
        // itself, with a hold so the speed does not blink off across QSB. The
        // check that was here also let Unknown through, so a quiet band showed
        // a speed for the first few seconds of every session.
        if (snap.wordsPerMinute && snap.isLocked) bits.push(`${snap.wordsPerMinute.toFixed(0)} wpm`);
        if (Number.isFinite(snap.snrDb)) bits.push(`SNR ${snap.snrDb.toFixed(0)} dB`);
        if (snap.droppedFrames)  bits.push(`${snap.droppedFrames} frames dropped`);
        this._showBits(bits);
    }

    _showBits(bits) {
        const auto = this._autoNote;
        if (auto && Date.now() < auto.until) {
            this._setStatus(`${auto.text}  |  ${bits.join('  |  ')}`, null, auto.problem ? 'problem' : null);
            return;
        }
        this._autoNote = null;
        this._setStatus(bits.join('  |  '));
    }

    _showError(message) {
        this._setStatus(`Error: ${message}`, null, 'problem');
    }

    // ── Settings ────────────────────────────────────────────────────────────

    _loadSettings() {
        try {
            const raw = localStorage.getItem(LS_KEY);
            if (!raw) return;
            const s = JSON.parse(raw);
            if (this._phasorTgl && typeof s.phasor === 'boolean') {
                this._phasorTgl.checked = s.phasor;
            }
            if (this._autoScrl && typeof s.autoScroll === 'boolean') {
                this._autoScrl.checked = s.autoScroll;
            }
            if (this._dialog && !this._standalone && typeof s.left === 'number' && typeof s.top === 'number') {
                // A <dialog> shown with show() is position:absolute, so it is placed
                // against the document and scrolls with it. Every coordinate here is a
                // viewport one - getBoundingClientRect on the way out, the stored value
                // on the way back - so pinning it fixed is what makes the two agree.
                // Left absolute, grabbing the header moved the panel up by exactly the
                // page's scroll offset, i.e. it jumped to the top of the document.
                this._dialog.style.position = 'fixed';
                this._dialog.style.margin   = '0';
                this._dialog.style.left   = `${s.left}px`;
                this._dialog.style.top    = `${this._clampTop(s.top)}px`;
            }
        } catch {
            // Corrupt or unavailable storage is not worth failing the panel for.
        }
    }

    _saveSettings() {
        try {
            const s = {
                autoScroll: this._autoScrl ? this._autoScrl.checked : true,
                phasor:     this._phasorTgl ? this._phasorTgl.checked : false,
                decoder:    this._chosen,
            };
            if (this._standalone) {
                // A pop-out fills its window, so its rect is no place for the
                // in-page dialog. Keep whatever the main page last saved.
                const prev = JSON.parse(localStorage.getItem(LS_KEY) || 'null');
                if (prev && typeof prev.left === 'number') { s.left = prev.left; s.top = prev.top; }
            } else {
                const rect = this._dialog?.getBoundingClientRect();
                if (rect) { s.left = Math.round(rect.left); s.top = Math.round(rect.top); }
            }
            localStorage.setItem(LS_KEY, JSON.stringify(s));
        } catch {
            // Private browsing, quota, storage disabled - all fine to ignore.
        }
    }

    // ── Drag ─────────────────────────────────────────────────────────────────────

    // The whole header bar stays on screen: below the host page's sticky
    // navbar (a show() dialog is not in the top layer, so the navbar paints
    // over it) and above the bottom edge, with a little to spare. Left and
    // right are looser - 40 px of grip is enough there.
    _clampTop(t) {
        const margin = 12;
        const head   = this._dialog.querySelector('.cwr-header')?.offsetHeight || 44;
        const nav    = document.querySelector('header.sticky-top, header.fixed-top');
        const topMin = (nav ? Math.max(0, nav.getBoundingClientRect().bottom) : 0) + margin;
        return Math.max(topMin, Math.min(Math.max(topMin, window.innerHeight - head - margin), t));
    }

    // Same behaviour as the DX Spots panel: a non-modal dialog that cannot be
    // moved will eventually sit over whatever the operator needs to see.
    _initDrag() {
        const header = this._dialog.querySelector('.cwr-header');
        if (!header) return;
        header.addEventListener('mousedown', (e) => {
            if (e.target.closest('button, input, label')) return;
            const rect  = this._dialog.getBoundingClientRect();
            const origX = e.clientX, origY = e.clientY;
            const baseL = rect.left,  baseT = rect.top;

            // A <dialog> shown with show() is position:absolute, so it is placed
            // against the document and scrolls with it. Every coordinate here is a
            // viewport one - getBoundingClientRect on the way out, the stored value
            // on the way back - so pinning it fixed is what makes the two agree.
            // Left absolute, grabbing the header moved the panel up by exactly the
            // page's scroll offset, i.e. it jumped to the top of the document.
            this._dialog.style.position = 'fixed';
            this._dialog.style.margin   = '0';
            this._dialog.style.left     = `${baseL}px`;
            this._dialog.style.top      = `${baseT}px`;

            const onMove = (ev) => {
                let l = baseL + (ev.clientX - origX);
                let t = baseT + (ev.clientY - origY);
                l = Math.max(-rect.width + 40, Math.min(window.innerWidth - 40, l));
                t = this._clampTop(t);
                this._dialog.style.left = `${l}px`;
                this._dialog.style.top  = `${t}px`;
            };
            const onUp = () => {
                document.removeEventListener('mousemove', onMove);
                document.removeEventListener('mouseup',   onUp);
                this._saveSettings();
            };
            document.addEventListener('mousemove', onMove);
            document.addEventListener('mouseup',   onUp);
            e.preventDefault();
        });
    }
}
