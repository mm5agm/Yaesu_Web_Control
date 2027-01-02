// CW Send - type a line, press Enter, the radio keys it.
//
// The radio has no "send this text" command. What it has is five keyer
// memories of up to 50 characters (KM) and a command that plays one of them
// whole (KY). So a typed line becomes a sequence of writes to one scratch
// slot - M5 - each followed by a play, each waited on before the next, with
// the operator's own M5 text put back when the queue drains.
//
// Everything the radio is asked to do goes through the endpoints the keyer
// panel already uses: /api/cat/cw/send writes-then-plays one chunk and
// reports whether break-in put it on the air; /api/cat/cw/playing is the
// radio's RI4 flag; /api/cat/cw/keyer/5 reads and writes the slot without
// playing it. Nothing here is a new CAT command - the sequencing is the
// whole feature.
//
// Two facts measured on the FTdx101MP (2026-09-09) shape this file:
//   - there is NO stop. KY1; clears RI4 but the message keys on regardless.
//     "Stop" here therefore means "send nothing further"; the chunk on the
//     air finishes.
//   - RI4 cannot be relied on to report a KY playback at all. With break-in
//     off it stays 0 throughout (measured 2026-09-09), and on 2026-09-13 it
//     stayed 0 for a whole message keyed on air with semi break-in too. So
//     the wait between chunks is the keying time computed from the Morse
//     table (core/js/cw/morse-timing.js) in both cases - the highlight
//     driven by the same clock kept pace with the sidetone on air, which is
//     the check that the textbook timing is the radio's. RI4 is only a
//     bonus: if it does assert it can end the wait early, or hold it.
//
// YWC-local (it is built on KM/KY/RI4, which are Yaesu's), so it lives in
// wwwroot/js/ui/, not core/.

import { durationMs, charTimeline } from '../cw/morse-timing.js';
import { CwMemoryKeys } from '../cw/cw-memory-keys.js';

const SLOT = 5;                 // scratch keyer memory
const MAX_CHUNK = 50;           // the radio's KM limit
// The size a line is cut into. Stop can only refuse the next piece - nothing
// stops the one playing (KY1/KY0/TX0/KR0/MX0/BI0, rewriting KM, and on
// 2026-10-01 flipping the TX VFO to CW-L or USB and back, all let it run
// out) - so this is how long Stop takes to bite: a word or two, a few
// seconds at normal speeds. The price is a CAT round trip at every join,
// heard as a word space a little longer than the keyer's own.
const PART_CHARS = 10;
const POLL_MS = 250;            // RI4 poll while a chunk plays
const CURSOR_MS = 40;           // how often the sent-character highlight moves
const RETRY_BUSY_MS = 1000;     // wait when the radio says something else is playing
const MAX_FOLLOW_MS = 150000;   // a 50-char chunk at 4 wpm is ~2.5 min
// Slack on top of the computed keying time before the next piece is
// written: the radio's own latency between KY and the first element, and
// a little for a keyer whose spacing is not exactly the textbook's. Small
// on purpose - every millisecond here is silence between pieces. Was
// 250 ms + 3% until 2026-10-01, when the joins in a line cut into pieces of
// a word or two were "a bit obvious": 0.76 s against a 0.34 s word space at
// 25 wpm, half of it this margin.
const TIMING_MARGIN_MS = 80;
const TIMING_MARGIN_FRAC = 0.01;
// The radio's CW WEIGHT (dot:dash ratio) lengthens every dash, so a piece
// keyed at 1:3.5 runs longer than the textbook 1:3 - at 25 wpm, CQ CQ DE
// by most of a second. Timed at 1:3 the next piece was written while the
// last was still keying and the two mashed (YWC D#686, FTDX3000 at 3.5).
// The server reads the weight at the start of each line; until it is known
// the wait assumes the heaviest the radio allows, which is slow but never
// mashes.
const WEIGHT_UNKNOWN_DASH = 4.5;
// Heavy weights get extra slack on top of the margin: at 4.0 the textbook
// sum still came out a touch short now and then and the end of one piece
// clipped the next (YWC D#686, 2026-12-22, FTDX3000). 2% of the keying
// time per unit of dash over 3, so 1:4 adds 2% and 1:4.5 adds 3%.
const HEAVY_WEIGHT_FRAC_PER_UNIT = 0.02;
// A pause this long in the paddle's text starts a new line in the log.
const PADDLE_LINE_GAP_MS = 3000;

// Same character set the server keeps (CleanCw): the chunk lengths have to
// agree with what the radio will actually store, or a 50-char chunk full of
// dropped punctuation would be padded out by the next word.
export function cleanCw(text) {
    return (text || '').toUpperCase().replace(/\s+/g, ' ').replace(/[^A-Z0-9 ?/.,]/g, '').replace(/ +/g, ' ').trim();
}

// Split cleaned text into pieces at word boundaries, packing words up to
// `max` characters. A word longer than that goes in a piece of its own,
// unbroken, so a join never lands inside a word; one longer than the radio's
// 50 (nobody sends one, but a pasted string might) is cut hard rather than
// dropped.
export function chunkCw(clean, max = PART_CHARS, hardMax = MAX_CHUNK) {
    const out = [];
    let cur = '';
    for (const word of clean.split(' ')) {
        if (!word) continue;
        if (word.length > max) {
            if (cur) { out.push(cur); cur = ''; }
            for (let i = 0; i < word.length; i += hardMax) out.push(word.slice(i, i + hardMax));
            continue;
        }
        if (!cur) cur = word;
        else if (cur.length + 1 + word.length <= max) cur += ' ' + word;
        else { out.push(cur); cur = word; }
    }
    if (cur) out.push(cur);
    return out;
}

export class CwSendPanel {
    constructor(ids = {}) {
        this._ids = Object.assign({
            dialog: 'cwSendDialog',
            input: 'cwSendInput',
            log: 'cwSendLog',
            status: 'cwSendStatus',
            banner: 'cwSendBanner',
            stopBtn: 'cwSendStopBtn',
            clearBtn: 'cwSendClearBtn',
            clearInputBtn: 'cwSendClearInputBtn',
            memories: 'cwSendMemories',
            speedSlider: 'cwSendSpeedSlider',
            speedValue: 'cwSendSpeedValue',
            breakInSelect: 'cwSendBreakInSelect',
            weightRow: 'cwSendWeightRow',
            weightSlider: 'cwSendWeightSlider',
            weightValue: 'cwSendWeightValue',
            modeWarn: 'cwSendModeWarn',
            modeWarnText: 'cwSendModeWarnText',
            switchCwBtn: 'cwSendSwitchCwBtn',
        }, ids);
        this._queue = [];          // [{ line, chunks }]
        this._current = null;      // the item whose chunks are going out
        this._running = false;
        this._savedSlot = null;    // what M5 held before we borrowed it; null = not read
        this._lastWritten = null;  // what we last put in M5
        this._breakIn = null;      // '0' | '1' | '2' | null unknown
        this._weight = null;       // CW WEIGHT in tenths (35 = 1:3.5), null unknown
        this._txVfo = null;        // 'A' | 'B' | null unknown
        this._modes = { A: null, B: null };
        this._lineNo = 0;
        this._cursor = null;       // interval moving the highlight along the piece on air
        this._paddleRow = null;    // the log line the paddle's text is going onto
        this._paddleTimer = null;
        // Called with true when a line starts going out and false once the
        // queue has drained and M5 is back. The queue lives in one page
        // only, so the pages use it to hold Pop out / Reattach while a line
        // is on its way, and the pop-out tells the main page through it.
        this.onBusy = null;
    }

    init() {
        const $ = id => document.getElementById(id);
        this._dialog = $(this._ids.dialog);
        this._input = $(this._ids.input);
        this._log = $(this._ids.log);
        this._status = $(this._ids.status);
        this._banner = $(this._ids.banner);
        this._speedSlider = $(this._ids.speedSlider);
        this._speedValue = $(this._ids.speedValue);
        this._breakInSelect = $(this._ids.breakInSelect);
        this._breakInSelect?.addEventListener('change', () => this._postBreakIn(this._breakInSelect.value));
        this._weightRow = $(this._ids.weightRow);
        this._weightSlider = $(this._ids.weightSlider);
        this._weightValue = $(this._ids.weightValue);
        this._modeWarn = $(this._ids.modeWarn);
        this._modeWarnText = $(this._ids.modeWarnText);
        this._switchCwBtn = $(this._ids.switchCwBtn);
        if (!this._dialog || !this._input) return;
        this._switchCwBtn?.addEventListener('click', () => this.switchToCw());

        this._input.addEventListener('keydown', e => this._onKeydown(e));
        const mem = $(this._ids.memories);
        if (mem) {
            this._memories = new CwMemoryKeys(mem, text => this.send(text));
            this.loadMemories();
            // They may have been changed in another window.
            window.addEventListener('focus', () => this.loadMemories());
        }
        $(this._ids.stopBtn)?.addEventListener('click', () => this.stop());
        $(this._ids.clearBtn)?.addEventListener('click', () => this.clearLog());
        $(this._ids.clearInputBtn)?.addEventListener('click', () => this.clearInput());
        if (this._speedSlider) {
            this._speedSlider.addEventListener('input', () => {
                if (this._speedValue) this._speedValue.textContent = this._speedSlider.value;
            });
            this._speedSlider.addEventListener('change', () => this._postSpeed(this._speedSlider.value));
        }
        if (this._weightSlider) {
            this._weightSlider.addEventListener('input', () => {
                if (this._weightValue) this._weightValue.textContent = (this._weightSlider.value / 10).toFixed(1);
            });
            this._weightSlider.addEventListener('change', () => this._postWeight(this._weightSlider.value));
        }
        // The keyer dialog's own controls are the source of truth for what
        // the radio said last; copy them so the box is right before the
        // first SignalR update reaches it.
        const ks = document.getElementById('cwSpeedSlider');
        if (ks) this.setSpeed(ks.value);
        const bi = document.getElementById('cwBreakInSelect');
        if (bi) this.setBreakIn(bi.value);
        this._loadWeight();
        this._say('Type a line and press Enter to send it. Escape or Stop drops anything not yet started.');
    }

    // ── Open / close ─────────────────────────────────────────────────────

    /** True from the first line queued until M5 has been put back. */
    get busy() { return this._running; }

    toggle() {
        if (!this._dialog) return;
        if (this._dialog.open) this._dialog.close();
        else this.show();
    }

    /// Read M1 to M5 again, after they may have been changed.
    loadMemories() { this._memories?.load(); }

    /// focus: false leaves the keyboard where it is. For when the panel opens
    /// by itself: an Enter meant for something else must not send a line.
    show({ focus = true } = {}) {
        if (!this._dialog) return;
        const before = document.activeElement;
        // show(), not showModal(): the operator works the rest of the station
        // while a line is on its way, and reads the CW reader beside it.
        if (!this._dialog.open) this._dialog.show();
        if (focus) this._input.focus();
        else if (before !== document.activeElement) before?.focus?.();
        this.loadMemories();
    }

    // ── Radio state pushed in from the page (SignalR) ─────────────────────

    setSpeed(v) {
        const n = parseInt(v, 10);
        if (!Number.isFinite(n)) return;
        if (this._speedSlider) this._speedSlider.value = n;
        if (this._speedValue) this._speedValue.textContent = n;
    }

    /** CW WEIGHT in tenths (25-45); 0 or null = not known. */
    setWeight(v) {
        const n = parseInt(v, 10);
        this._weight = n >= 25 && n <= 45 ? n : null;
        if (this._weight == null) return;
        if (this._weightSlider) this._weightSlider.value = this._weight;
        if (this._weightValue) this._weightValue.textContent = (this._weight / 10).toFixed(1);
    }

    setBreakIn(v) {
        this._breakIn = v == null || v === '' ? null : String(v);
        // Blank until the radio has said, so it never shows a guess.
        if (this._breakInSelect) this._breakInSelect.value = this._breakIn ?? '';
        this._renderBanner();
    }

    _renderBanner() {
        if (!this._banner) return;
        // Break-in off is a legitimate practice mode (the manual's own way
        // to audition a memory), so it is a notice, not a refusal.
        const off = this._breakIn === '0';
        this._banner.hidden = !off;
        if (off) this._banner.textContent = 'Break-in is off - text plays to the monitor only, nothing is transmitted.';
    }

    // The transmit VFO (TxVfo: 0 = A, 1 = B) and each VFO's mode, pushed in
    // from the page. KY keys nothing at all - not even the monitor - unless
    // the transmit VFO is in CW, so a line typed in DATA-U would look sent
    // and say nothing. The server refuses it too; this says so before the
    // operator types, and offers the switch. The mode is never changed
    // without the press.
    setTxVfo(v) {
        const n = parseInt(v, 10);
        this._txVfo = n === 1 ? 'B' : n === 0 ? 'A' : null;
        this._renderModeWarn();
    }

    setMode(vfo, mode) {
        if (vfo !== 'A' && vfo !== 'B') return;
        this._modes[vfo] = mode || null;
        this._renderModeWarn();
    }

    /** The transmit VFO and its mode when that mode is not CW; null when it is, or unknown. */
    get notCw() {
        const vfo = this._txVfo;
        const mode = vfo ? this._modes[vfo] : null;
        if (!vfo || !mode || mode === 'CW-U' || mode === 'CW-L') return null;
        return { vfo, mode };
    }

    _renderModeWarn() {
        if (!this._modeWarn) return;
        const bad = this.notCw;
        this._modeWarn.hidden = !bad;
        if (!bad) return;
        if (this._modeWarnText) this._modeWarnText.textContent = `VFO ${bad.vfo} is in ${bad.mode}, so the radio won't play CW.`;
        if (this._switchCwBtn) {
            this._switchCwBtn.textContent = `Switch VFO ${bad.vfo} to CW`;
            this._switchCwBtn.disabled = false;
        }
    }

    // CW-U: the radio's own CW key lands there, and it is the sideband the
    // keyer panel's pitch is set for. The panel hides itself when the
    // radio's MD announcement comes back over SignalR, not on the POST -
    // the radio says what mode it is in, not this button.
    async switchToCw() {
        const bad = this.notCw;
        if (!bad) return;
        if (this._switchCwBtn) this._switchCwBtn.disabled = true;
        try {
            const r = await fetch(`/api/cat/mode/${bad.vfo}`, {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ mode: '3' }),
            });
            if (!r.ok) {
                // The server's own words where it gave some: on an FTDX3000,
                // FTDX1200 or FT-991A it explains that the other VFO's mode
                // can only be changed on the radio.
                let msg = `HTTP ${r.status}`;
                try { const j = await r.json(); if (j?.error) msg = j.error; } catch { /* not JSON */ }
                throw new Error(msg);
            }
            this.setMode(bad.vfo, 'CW-U');
            this._say(`VFO ${bad.vfo} switched to CW-U.`);
        } catch (e) {
            this._say(`Could not switch VFO ${bad.vfo} to CW: ${e.message}`, true);
            if (this._switchCwBtn) this._switchCwBtn.disabled = false;
        }
        this._input?.focus();
    }

    // ── Input ────────────────────────────────────────────────────────────

    _onKeydown(e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            // A line that was refused stays in the box, to send once the
            // reason is put right.
            if (this.send(this._input.value) > 0) this._input.value = '';
        } else if (e.key === 'Escape') {
            e.preventDefault();
            // Escape is Stop while anything is going out; with nothing to
            // stop it empties the box instead (a paste that was never
            // meant for the keyer is the usual reason to want that).
            if (this._running || this._queue.length) this.stop();
            else this.clearInput();
        }
    }

    clearInput() {
        if (!this._input) return;
        this._input.value = '';
        this._input.focus();
    }

    // Queue a line. Returns the number of chunks it became, 0 if nothing
    // sendable was in it.
    send(text) {
        const clean = cleanCw(text);
        if (!clean) {
            if ((text || '').trim()) this._say('Nothing sendable in that line - the keyer takes A-Z, 0-9, space ? / . , only.', true);
            return 0;
        }
        const bad = this.notCw;
        if (bad) {
            this._say(`Not sent: VFO ${bad.vfo} is in ${bad.mode}, so the radio won't play CW. Switch it to CW first.`, true);
            return 0;
        }
        const chunks = chunkCw(clean);
        const item = { no: ++this._lineNo, line: clean, chunks, pos: 0, stopped: false, el: this._logLine(clean, 'queued') };
        this._queue.push(item);
        this._pump();
        return chunks.length;
    }

    // "Stop" is the honest version: the chunk already playing cannot be
    // stopped (no CAT command exists), but nothing after it starts.
    stop() {
        const dropped = this._queue.splice(0, this._queue.length);
        for (const it of dropped) this._tag(it.el, 'dropped', 'not sent');
        if (this._current) {
            this._current.stopped = true;
            this._say('Stopping after the word or two already playing - the radio cannot cut it short.');
        } else if (dropped.length) {
            this._say('Queue cleared.');
        }
    }

    clearLog() {
        if (this._log) this._log.textContent = '';
        this._paddleRow = null;
    }

    // ── The paddle ───────────────────────────────────────────────────────
    //
    // What the CW Paddle page's keyer sent, read back as text there and
    // passed on by the hub a character at a time, so the log shows the whole
    // exchange, typed and keyed. It goes on a line of its own, tagged
    // "paddle", or "paddle, dry run" while no key line is chosen and nothing
    // reached the radio. A pause, or a typed line, starts a new one.
    paddleText(text, live) {
        if (!this._log || !text) return;
        clearTimeout(this._paddleTimer);
        const state = live ? 'paddle' : 'paddle-dry';
        let row = this._paddleRow;
        if (row && row.dataset.state !== state) row = null;
        if (!row) {
            if (text === ' ') return;   // no line starts with a word space
            row = this._paddleRow = this._logLine('', state);
            this._tag(row, state, live ? 'paddle' : 'paddle, dry run');
        }
        const sp = document.createElement('span');
        sp.className = 'cws-ch cws-done';
        sp.textContent = text;
        row.querySelector('.cws-text')?.appendChild(sp);
        this._log.scrollTop = this._log.scrollHeight;
        this._paddleTimer = setTimeout(() => { this._paddleRow = null; }, PADDLE_LINE_GAP_MS);
    }

    // ── Sequencing ───────────────────────────────────────────────────────

    async _pump() {
        if (this._running) return;
        this._running = true;
        this._setMemButtons(true);
        try {
            await this._saveSlot();
            while (this._queue.length) {
                this._current = this._queue.shift();
                await this._sendItem(this._current);
                this._current = null;
            }
        } finally {
            this._current = null;
            await this._restoreSlot();
            this._running = false;
            this._setMemButtons(false);
            this._updateQueueStatus();
        }
    }

    async _sendItem(item) {
        const n = item.chunks.length;
        let wentOnAir = null;
        for (let i = 0; i < n; i++) {
            if (item.stopped) {
                this._tag(item.el, 'dropped', i ? `stopped after part ${i} of ${n}` : 'not sent');
                return;
            }
            this._tag(item.el, 'sending', n > 1 ? `sending part ${i + 1} of ${n}` : 'sending');
            this._updateQueueStatus();
            const r = await this._sendChunk(item.chunks[i], i > 0);
            if (!r) {
                this._tag(item.el, 'error', i ? `failed at part ${i + 1} of ${n}` : 'failed');
                return;
            }
            if (wentOnAir == null) wentOnAir = r.transmitted !== false;
            else if (r.transmitted === false) wentOnAir = false;
            this._cursorStart(item, r);
            await this._follow(r);
            this._cursorStop();
        }
        this._tag(item.el, wentOnAir ? 'sent' : 'monitor', wentOnAir ? 'sent' : 'monitor only');
    }

    // One KM+KY through the server. Returns the response body, or null if
    // the chunk could not be started (the line is abandoned then - text
    // arriving with a hole in it is worse than text that stops).
    async _sendChunk(chunk, continuation = false) {
        const deadline = Date.now() + MAX_FOLLOW_MS;
        for (;;) {
            let r, d;
            try {
                r = await fetch('/api/cat/cw/send', {
                    method: 'POST', headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message: chunk, slot: SLOT, continuation }),
                });
                d = await r.json().catch(() => ({}));
            } catch (e) {
                this._say(`Send failed: ${e.message}`, true);
                return null;
            }
            if (r.ok) {
                this._lastWritten = d.sent ?? chunk;
                if (d.breakIn != null) this.setBreakIn(d.breakIn);
                if (d.weight != null) this.setWeight(d.weight);
                return d;
            }
            // 409 notCw = the transmit VFO left CW (the server's own check,
            // in case the mode changed since the line was queued). Waiting
            // would not help; the line stops here and the banner offers the
            // switch.
            if (r.status === 409 && d.code === 'notCw') {
                if (d.vfo) this.setMode(d.vfo, d.mode);
                this._say(d.error, true);
                return null;
            }
            // 409 = the radio says something is still playing (a memory
            // button pressed from the keyer dialog, or our previous chunk
            // running past its estimate). It cannot be stopped, so wait.
            if (r.status === 409 && Date.now() < deadline && !this._current?.stopped) {
                this._say('Radio is still sending - waiting for it to finish.');
                await new Promise(res => setTimeout(res, RETRY_BUSY_MS));
                continue;
            }
            this._say(d.error || `Send failed (HTTP ${r.status}).`, true);
            return null;
        }
    }

    // How long the radio will be keying this piece. The speed is the one
    // the server read from the radio just before KY - it is not returned
    // as such, but its estimate is length x 10 units at that speed, so the
    // speed falls straight out of it. The slider is the fallback.
    _wpmOf(d) {
        const sent = d.sent || '';
        let wpm = NaN;
        if (d.estimatedMs > 0 && sent.length) wpm = Math.round(sent.length * 12000 / d.estimatedMs);
        if (!(wpm >= 4 && wpm <= 60)) wpm = parseInt(this._speedSlider?.value, 10);
        if (!(wpm >= 4 && wpm <= 60)) wpm = 18;
        return wpm;
    }

    _keyingMs(d) {
        return durationMs(d.sent || '', this._wpmOf(d), this._dash());
    }

    // Dash length in dot units, from the radio's CW WEIGHT.
    _dash() {
        return this._weight != null ? this._weight / 10 : WEIGHT_UNKNOWN_DASH;
    }

    // ── The character under the key ──────────────────────────────────────
    //
    // Nothing comes back from the radio about where it is in the text, so
    // this is the textbook timeline run from the moment KY was sent: the
    // same clock the wait between pieces uses. Off by the radio's own start
    // latency, and by whatever its keyer does that the textbook does not -
    // a display, not a measurement.

    _cursorStart(item, d) {
        this._cursorStop();
        const el = item.el;
        const chunk = d.sent || '';
        if (!el || !chunk) return;
        const from = item.line.indexOf(chunk, item.pos);
        if (from < 0) return;
        item.pos = from + chunk.length;
        const spans = el.querySelectorAll('.cws-ch');
        const timeline = charTimeline(chunk, this._wpmOf(d), this._dash());
        const t0 = Date.now();
        let shown = null;   // the span last scrolled into view
        const tick = () => {
            const t = Date.now() - t0;
            let cur = null;
            for (const e of timeline) {
                const sp = spans[from + e.index];
                if (!sp) continue;
                const isCur = e.start <= t && t < e.end;
                sp.classList.toggle('cws-done', e.end <= t && e.end > e.start);
                sp.classList.toggle('cws-cur', isCur);
                if (isCur && !cur) cur = sp;
            }
            if (cur && cur !== shown) { shown = cur; this._keepVisible(cur); }
        };
        // The log was scrolled to its bottom when the line was added, which
        // for a long wrapped line is its tail: start by showing its head, so
        // the highlight is on screen from the first character.
        this._keepVisible(spans[from]);
        tick();
        this._cursor = { id: setInterval(tick, CURSOR_MS), spans, from, len: chunk.length };
    }

    // Scroll the log, and only the log, so the character is in view: above
    // the box it comes to the top, below it to the bottom.
    _keepVisible(sp) {
        const log = this._log;
        if (!sp || !log) return;
        const top = sp.offsetTop;   // the log is position:relative, so this is within it
        const bottom = top + sp.offsetHeight;
        if (top < log.scrollTop) log.scrollTop = top;
        else if (bottom > log.scrollTop + log.clientHeight) log.scrollTop = bottom - log.clientHeight;
    }

    // The piece has ended (RI4 cleared, or the computed time ran out):
    // everything in it is sent, whatever the clock says.
    _cursorStop() {
        const c = this._cursor;
        if (!c) return;
        this._cursor = null;
        clearInterval(c.id);
        for (let i = c.from; i < c.from + c.len; i++) {
            const sp = c.spans[i];
            if (!sp) continue;
            sp.classList.remove('cws-cur');
            sp.classList.add('cws-done');
        }
    }

    // Wait for the chunk to finish before the next one is written: the
    // computed keying time plus a small margin, in both modes.
    //
    // Monitor only (break-in off): the radio reports nothing, so there is
    // nothing to poll.
    //
    // On air: RI4 is polled as well, but only as a bonus. It has never
    // asserted for a KY playback on the bench radio (2026-09-13, semi
    // break-in, RI4 read 0 for the whole message) - a wait that expected
    // it and fell back after an extra 1.5 s was the whole of the on-air
    // gap. If it does assert on some radio it ends the wait the moment it
    // clears, and holds the wait while it stays up.
    async _follow(d) {
        const keying = Math.max(300, this._keyingMs(d));
        const margin = TIMING_MARGIN_MS + keying * (TIMING_MARGIN_FRAC
            + HEAVY_WEIGHT_FRAC_PER_UNIT * Math.max(0, this._dash() - 3));
        if (d.transmitted === false) {
            await new Promise(r => setTimeout(r, keying + margin));
            return;
        }
        const started = Date.now();
        const endBy = started + keying + margin;
        const giveUp = started + MAX_FOLLOW_MS;
        let sawPlaying = false;
        while (Date.now() < giveUp) {
            await new Promise(r => setTimeout(r, POLL_MS));
            let playing = null;
            try {
                const r = await fetch('/api/cat/cw/playing');
                const dd = await r.json().catch(() => ({}));
                playing = dd.playing;
            } catch { break; }
            if (playing === true) { sawPlaying = true; continue; }
            if (playing === false && sawPlaying) {
                // Worth a line in the console: the radio's own end against
                // the textbook time is how the monitor-only wait gets
                // checked without a second measurement rig.
                console.info(`cw-send: RI4 cleared after ${Date.now() - started} ms, computed keying ${keying} ms`);
                return;
            }
            if (Date.now() >= endBy) return;
        }
    }

    // ── The borrowed slot ────────────────────────────────────────────────

    async _saveSlot() {
        if (this._savedSlot !== null) return;
        try {
            const r = await fetch(`/api/cat/cw/keyer/${SLOT}`);
            const d = await r.json().catch(() => ({}));
            if (r.ok && d.read && typeof d.text === 'string') this._savedSlot = d.text;
        } catch { /* leave it unknown - nothing to put back */ }
    }

    async _restoreSlot() {
        const saved = this._savedSlot;
        if (saved === null) return;
        this._savedSlot = null;
        // Nothing to do if the radio still holds what it held, or if what we
        // wrote happens to be the same text.
        if (this._lastWritten === null || saved === this._lastWritten) return;
        try {
            const r = await fetch(`/api/cat/cw/keyer/${SLOT}`, {
                method: 'PUT', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ text: saved }),
            });
            const d = await r.json().catch(() => ({}));
            if (!r.ok || d.matches === false) this._say(`M${SLOT} could not be put back to "${saved}" - check it in the CW keyer panel.`, true);
        } catch (e) {
            this._say(`M${SLOT} could not be put back: ${e.message}`, true);
        }
        this._lastWritten = null;
    }

    // ── Speed ────────────────────────────────────────────────────────────

    // Changes the radio's setting only: it sends nothing. On a refusal the
    // box goes back to what the radio was last known to hold.
    async _postBreakIn(mode) {
        const was = this._breakIn;
        try {
            const r = await fetch('/api/cat/cw/breakin', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ mode }),
            });
            if (!r.ok) throw new Error((await r.json().catch(() => null))?.error ?? `error ${r.status}`);
            const now = (await r.json().catch(() => null))?.mode;
            this.setBreakIn(now ?? mode);
            if (!this._running) this._say('');
        } catch (e) {
            this.setBreakIn(was);
            this._say(`Break-in was not changed: ${e.message}`, true);
        }
    }

    async _postSpeed(v) {
        try {
            await fetch('/api/cat/cw/speed', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ speed: parseInt(v, 10) }),
            });
        } catch (e) { this._say(`Speed change failed: ${e.message}`, true); }
    }

    // ── Weight ───────────────────────────────────────────────────────────

    // Shows the WEIGHT row only on a radio YWC can read it from.
    async _loadWeight() {
        try {
            const r = await fetch('/api/cat/cw/weight');
            const d = await r.json();
            if (this._weightRow) this._weightRow.hidden = !d.supported;
            if (d.weight != null) this.setWeight(d.weight);
        } catch { /* leave it hidden; timing falls back to the heaviest */ }
    }

    async _postWeight(v) {
        try {
            const r = await fetch('/api/cat/cw/weight', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ weight: parseInt(v, 10) }),
            });
            const d = await r.json().catch(() => ({}));
            if (r.ok) this.setWeight(d.weight);
            else this._say(d.error || `Weight change failed (HTTP ${r.status}).`, true);
        } catch (e) { this._say(`Weight change failed: ${e.message}`, true); }
    }

    // ── Display ──────────────────────────────────────────────────────────

    _logLine(text, state) {
        if (!this._log) return null;
        this._paddleRow = null;    // a typed line ends the paddle's
        const row = document.createElement('div');
        row.className = 'cws-line';
        const t = document.createElement('span');
        t.className = 'cws-time';
        t.textContent = new Date().toTimeString().slice(0, 8);
        const body = document.createElement('span');
        body.className = 'cws-text';
        // One span per character so the one under the key can be lit.
        for (const ch of text) {
            const sp = document.createElement('span');
            sp.className = 'cws-ch';
            sp.textContent = ch;
            body.appendChild(sp);
        }
        const tag = document.createElement('span');
        tag.className = 'cws-tag';
        row.append(t, body, tag);
        this._log.appendChild(row);
        this._tag(row, state, state);
        this._log.scrollTop = this._log.scrollHeight;
        return row;
    }

    _tag(row, state, label) {
        if (!row) return;
        row.dataset.state = state;
        const tag = row.querySelector('.cws-tag');
        if (tag) tag.textContent = label;
    }

    _updateQueueStatus() {
        if (!this._running) {
            // A problem reported on the way out (M5 not put back) outlives
            // the queue; only a clean finish says Ready.
            if (!this._status?.classList.contains('cws-problem')) this._say('Ready.');
            return;
        }
        const waiting = this._queue.length;
        this._say(waiting ? `Sending - ${waiting} more line${waiting === 1 ? '' : 's'} queued.` : 'Sending.');
    }

    _say(text, bad) {
        if (!this._status) return;
        this._status.textContent = text;
        this._status.classList.toggle('cws-problem', !!bad);
    }

    // The keyer dialog's M1-M5 buttons: mark them busy while a typed line
    // is on its way so a press there does not land on top of it. The hook
    // is optional - the page provides it, the module only calls it.
    _setMemButtons(busy) {
        try { window.cwMemButtonsBusy?.(busy); } catch { /* ignore */ }
        try { this.onBusy?.(busy); } catch { /* ignore */ }
    }
}
