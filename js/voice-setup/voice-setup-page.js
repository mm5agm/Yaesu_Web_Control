// Voice Setup page (docs/design/voice-setup-tiles.md): a grid of word tiles.
// Tap a tile, say the word three times, and the tile shows whether the
// Windows speech engine heard it. The page only calls /api/voice/setup/*,
// which listens and saves results: nothing is ever sent to the radio.
//
// Shared by YWC and IWC. The grid rules are in voice-setup-grid.js (tested in Node).

import {
    clampGrid, pageCount, clampPage, pageItems, tileState, tileView, summarise, wordsToTest,
    wordSize, wordKey, usesLine, percent, TRIES,
} from './voice-setup-grid.js';

const $ = (id) => document.getElementById(id);

const state = {
    groups: [],
    groupId: null,
    page: 0,
    cols: 3,
    rows: 3,
    progress: {},      // "group|word" -> { tries: [...], testedUtc }
    testing: false,    // a tile or a page is being tested
    stopAsked: false,
    showGrid: false,
    hearMode: false,   // Hear tries: a tap plays the last try instead of testing
    clips: new Set(),  // "group|word" keys with a clip to play (held in memory on the server)
    hideMode: false,   // Not for me: a tap hides the tile and takes its word out of the voice pack
    hidden: [],        // [{ group, word }] tiles marked Not for me
    lastHidden: null,  // the word Undo brings back
};

// ── server ──────────────────────────────────────────────────────────────────

async function api(url, body) {
    const opts = body === undefined
        ? { cache: 'no-store' }
        : { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
    let r;
    try { r = await fetch(url, opts); }
    catch { return { ok: false, status: 0, data: { error: "The program isn't answering." } }; }
    const data = await r.json().catch(() => ({}));
    return { ok: r.ok, status: r.status, data };
}

// ── helpers ─────────────────────────────────────────────────────────────────

const group = () => state.groups.find(g => g.id === state.groupId) ?? state.groups[0];
const perPage = () => state.cols * state.rows;
const triesFor = (g, word) => state.progress[wordKey(g, word)]?.tries ?? [];
const sleep = (ms) => new Promise(r => setTimeout(r, ms));
const hasClip = (g, word) => state.clips.has(wordKey(g, word));

let messageTimer = null;
function showMessage(text, error = false) {
    const box = $('vsMessage');
    box.textContent = text;
    box.classList.toggle('vs-error', !!error);
    clearTimeout(messageTimer);
    if (text) messageTimer = setTimeout(() => { box.textContent = ''; box.classList.remove('vs-error'); }, 8000);
}

let audio = null;
function beep() {
    try {
        audio ??= new (window.AudioContext || window.webkitAudioContext)();
        const osc = audio.createOscillator();
        const gain = audio.createGain();
        osc.frequency.value = 880;
        gain.gain.setValueAtTime(0.15, audio.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.001, audio.currentTime + 0.15);
        osc.connect(gain).connect(audio.destination);
        osc.start();
        osc.stop(audio.currentTime + 0.16);
    } catch { /* no sound is fine: the screen says when to speak */ }
}

// ── drawing ─────────────────────────────────────────────────────────────────

function renderGroups() {
    const nav = $('vsGroups');
    nav.replaceChildren();
    for (const g of state.groups) {
        const b = document.createElement('button');
        b.type = 'button';
        b.className = 'vs-group';
        b.setAttribute('aria-pressed', String(g.id === group()?.id));
        const s = summarise(g.tiles.map(t => t.word), w => triesFor(g.id, w));
        b.append(g.title);
        const count = document.createElement('span');
        count.className = 'vs-group-count';
        count.textContent = `${s.works} of ${g.tiles.length}`;
        b.append(count);
        b.setAttribute('aria-label', `${g.title}, ${s.works} of ${g.tiles.length} work`);
        b.addEventListener('click', () => {
            if (state.testing) return;
            state.groupId = g.id;
            state.page = 0;
            render();
        });
        nav.append(b);
    }
}

function tileButton(g, tile) {
    const view = tileView(tile.word, triesFor(g.id, tile.word));
    const b = document.createElement('button');
    b.type = 'button';
    b.className = 'vs-tile' + (view.state === 'works' ? ' vs-works' : view.nearly ? ' vs-nearly' : view.state === 'failed' ? ' vs-failed'
        : view.state === 'partial' ? ' vs-partial' : '');
    b.dataset.word = tile.word;
    b.setAttribute('aria-label', (tile.label ? `${tile.label}: ` : '') + view.aria
        + (!tile.label && tile.uses?.length ? `. Used for ${tile.uses.join(', ')}` : ''));
    if (tile.label) b.classList.add('vs-labelled');

    // A mode tile is headed with the mode as the mode list names it ("DATA-U").
    let label = null;
    if (tile.label) {
        label = document.createElement('span');
        label.className = 'vs-label';
        label.textContent = tile.label;
    }

    const word = document.createElement('span');
    word.className = 'vs-word';
    word.textContent = tile.word;

    const st = document.createElement('span');
    st.className = 'vs-state';
    st.textContent = view.symbol ? `${view.symbol} ${view.text}` : view.text;
    if (state.hearMode) {
        const can = hasClip(g.id, tile.word);
        st.textContent = can ? '▶ Tap to hear' : 'Nothing to play';
        b.classList.add('vs-hear');
        if (!can) b.classList.add('vs-noclip');
        b.setAttribute('aria-label', `${tile.word}, ${can ? 'tap to hear its last try' : 'nothing to play'}`);
    }
    if (state.hideMode) {
        st.textContent = '✕ Tap: not for me';
        b.classList.add('vs-hide');
        b.setAttribute('aria-label', `${tile.word}, tap if you won't say it`);
    }

    const dots = document.createElement('span');
    dots.className = 'vs-dots';
    dots.setAttribute('aria-hidden', 'true');
    for (const d of view.dots) {
        const dot = document.createElement('span');
        dot.className = 'vs-dot' + (d === 'heard' ? ' vs-heard' : d === 'nearly' ? ' vs-nearly' : d === 'missed' ? ' vs-missed' : '');
        dots.append(dot);
    }

    if (label) b.append(label);
    b.append(word, st, dots);
    if (view.heardInstead) {
        const inst = document.createElement('span');
        inst.className = 'vs-instead';
        inst.textContent = view.heardInstead;
        b.append(inst);
    }
    // One small line under the dots: what it heard instead, else what the word is for.
    else if (tile.uses?.length && !tile.label) {
        const uses = document.createElement('span');
        uses.className = 'vs-uses';
        uses.textContent = usesLine(tile.uses);
        b.append(uses);
    }
    b.addEventListener('click', () => {
        if (state.testing) return;
        if (state.hideMode) hideTile(g, tile.word);
        else if (state.hearMode) playClip(g, tile.word);
        else testWords([tile.word]);
    });
    return b;
}

function render() {
    const g = group();
    if (!g) {
        // Every tile is hidden: only Show hidden is left to press.
        renderGroups();
        $('vsGrid').replaceChildren();
        $('vsHint').textContent = 'Every word is hidden. Tap Show hidden to bring them back.';
        $('vsSummary').textContent = '';
        $('vsUndo').hidden = !state.lastHidden;
        $('vsShowHidden').hidden = !state.hidden.length;
        $('vsShowHidden').textContent = `Show hidden (${state.hidden.length})`;
        return;
    }
    state.groupId = g.id;
    renderGroups();

    $('vsHint').textContent = g.hint;
    const s = summarise(g.tiles.map(t => t.word), w => triesFor(g.id, w));
    $('vsSummary').textContent = `${s.works} work, `
        + (s.partial ? `${s.partial} part done, ` : '')
        + `${s.failed} not heard, ${s.untested} not tested`;

    const per = perPage();
    state.page = clampPage(state.page, g.tiles.length, per);
    const pages = pageCount(g.tiles.length, per);
    const items = pageItems(g.tiles, state.page, per);

    const grid = $('vsGrid');
    grid.style.gridTemplateColumns = `repeat(${state.cols}, minmax(0, 1fr))`;
    // A group that fits on one page uses only the rows it fills, so its tiles
    // get the empty rows' height (Colin, 2026-12-02: mode tiles too short).
    const rows = pages === 1 ? Math.max(1, Math.ceil(items.length / state.cols)) : state.rows;
    grid.style.gridTemplateRows = `repeat(${rows}, minmax(0, 1fr))`;
    const focusedWord = document.activeElement?.dataset?.word;
    grid.replaceChildren(...items.map(t => tileButton(g, t)));
    for (let i = items.length; i < rows * state.cols; i++) {
        const blank = document.createElement('div');
        blank.className = 'vs-tile vs-blank';
        blank.setAttribute('aria-hidden', 'true');
        grid.append(blank);
    }
    if (focusedWord) grid.querySelector(`[data-word="${CSS.escape(focusedWord)}"]`)?.focus();

    $('vsPage').textContent = `Page ${state.page + 1} of ${pages}`;
    $('vsBack').disabled = state.testing || state.page === 0;
    $('vsNext').disabled = state.testing || state.page >= pages - 1;
    $('vsTestPage').disabled = state.testing || state.hearMode || state.hideMode;
    $('vsHear').disabled = state.testing;
    $('vsHear').setAttribute('aria-pressed', String(state.hearMode));
    $('vsHear').textContent = state.hearMode ? 'Back to testing' : 'Hear tries';
    $('vsNotForMe').disabled = state.testing;
    $('vsNotForMe').setAttribute('aria-pressed', String(state.hideMode));
    $('vsNotForMe').textContent = state.hideMode ? 'Back to testing' : 'Not for me';
    $('vsUndo').hidden = !state.lastHidden;
    $('vsUndo').disabled = state.testing;
    $('vsUndo').textContent = state.lastHidden ? `Undo "${state.lastHidden}"` : 'Undo';
    const showHidden = $('vsShowHidden');
    showHidden.hidden = state.hidden.length === 0;
    showHidden.disabled = state.testing;
    if (!showHidden.classList.contains('vs-confirm')) showHidden.textContent = `Show hidden (${state.hidden.length})`;
    $('vsTestPage').textContent = wordsToTest(items.map(t => t.word), w => triesFor(g.id, w)).length
        ? 'Test this page' : 'Test this page again';
    $('vsStop').hidden = !state.testing;
    $('vsGridSize').disabled = state.testing;
    $('vsClear').disabled = state.testing;
    $('vsCols').textContent = state.cols;
    $('vsRows').textContent = state.rows;
    requestAnimationFrame(sizeWords);
}

// Every tile on the page gets the same word size, set by the longest word.
function sizeWords() {
    const first = $('vsGrid').querySelector('.vs-tile');
    if (!first) return;
    const longest = Math.max(0, ...[...document.querySelectorAll('.vs-word')].map(w => w.textContent.length));
    // A mode tile's label takes height the word can't use.
    const label = $('vsGrid').querySelector('.vs-label');
    const height = first.clientHeight - (label ? label.offsetHeight : 0);
    const { px, tooSmall } = wordSize(first.clientWidth, height, longest);
    document.querySelectorAll('.vs-word').forEach(w => { w.style.fontSize = `${px}px`; });
    $('vsTooSmall').hidden = !tooSmall;
    document.querySelectorAll('#vsGrid .vs-tile').forEach(fitUses);
}

// The small uses line gives way first: two lines, then one, then none,
// so the word, state and dots always stay whole on the tile.
function fitUses(tile) {
    const uses = tile.querySelector('.vs-uses');
    if (!uses) return;
    uses.hidden = false;
    uses.style.webkitLineClamp = uses.style.lineClamp = '2';
    const spills = () => {
        const t = tile.getBoundingClientRect();
        const top = t.top + tile.clientTop, bottom = top + tile.clientHeight;
        return [...tile.children].some(c => {
            if (c.hidden) return false;
            const r = c.getBoundingClientRect();
            return r.top < top - 0.5 || r.bottom > bottom + 0.5;
        });
    };
    if (!spills()) return;
    uses.style.webkitLineClamp = uses.style.lineClamp = '1';
    if (spills()) uses.hidden = true;
}

// ── testing ─────────────────────────────────────────────────────────────────

function sayPanel(word, tryNo, note) {
    $('vsSay').hidden = false;
    $('vsSayWord').textContent = word;
    $('vsSayTry').textContent = `Say it after each beep: try ${tryNo} of ${TRIES}`;
    $('vsSayNote').textContent = note;
}

/**
 * Tests each word in turn. Every try is saved and coloured at once, so a user
 * can stop and come back. A word gets up to three tries per tap and stops as
 * soon as its last three are all heard.
 */
async function testWords(words) {
    const g = group();
    if (!g || !words.length) return;
    state.testing = true;
    state.stopAsked = false;
    render();
    $('vsSayStop').focus();

    let error = null;
    let tested = 0;
    for (const word of words) {
        if (state.stopAsked) break;
        document.querySelector(`.vs-tile[data-word="${CSS.escape(word)}"]`)?.classList.add('vs-busy');
        let triedThis = false;
        for (let i = 1; i <= TRIES && !state.stopAsked; i++) {
            sayPanel(word, i, i === 1 ? 'Listening… say it now' : 'Again… say it now');
            beep();
            await sleep(250);   // let the beep finish so the mic doesn't hear it as the word
            if (state.stopAsked) break;
            const r = await api('/api/voice/setup/try', { group: g.id, word });
            if (!r.ok) { error = r.data?.error || `Voice Setup failed (${r.status}).`; break; }
            if (r.data?.stopped) break;   // Stop ended this try: it isn't saved
            const { clip, ...tryResult } = r.data;
            if (clip) state.clips.add(wordKey(g.id, word)); else state.clips.delete(wordKey(g.id, word));
            // Save this try straight away; the server keeps the last three.
            const saved = await api('/api/voice/setup/result',
                { group: g.id, word, tries: [...triesFor(g.id, word), tryResult] });
            if (!saved.ok) { error = saved.data?.error || 'Could not save the result.'; break; }
            state.progress[wordKey(g.id, word)] = saved.data;
            triedThis = true;
            render();
            document.querySelector(`.vs-tile[data-word="${CSS.escape(word)}"]`)?.classList.add('vs-busy');
            sayPanel(word, i, r.data.heard ? '✓ Heard'
                : r.data.wrongWord ? `✗ Heard "${r.data.wrongWord}"`
                : r.data.nearly ? `~ Nearly${percent(r.data.confidence) ? ` (${percent(r.data.confidence)})` : ''}: say it a little more clearly`
                : '✗ Not heard');
            await sleep(700);
            if (tileState(triesFor(g.id, word)) === 'works') break;
        }
        if (triedThis) tested++;
        if (error) break;
    }

    $('vsSay').hidden = true;
    state.testing = false;
    render();
    if (error) showMessage(error, true);
    else if (state.stopAsked) {
        showMessage(tested ? 'Stopped. Every try so far is saved, so you can carry on later.' : 'Stopped.');
    }
    else if (words.length > 1) showMessage(`Page tested: ${tested} word${tested === 1 ? '' : 's'}.`);
    const focus = document.querySelector(`.vs-tile[data-word="${CSS.escape(words[0])}"]`);
    (focus ?? $('vsTestPage')).focus();
}

// ── hear tries ──────────────────────────────────────────────────────────────

let player = null;
/** Plays what the speech engine heard on this word's last try. */
async function playClip(g, word) {
    if (!hasClip(g.id, word)) {
        showMessage(`Nothing to play for "${word}": the last try heard nothing, or the program has restarted since.`);
        return;
    }
    player?.pause();
    player = new Audio(`/api/voice/setup/clip?group=${encodeURIComponent(g.id)}&word=${encodeURIComponent(word)}&t=${Date.now()}`);
    showMessage(`Playing what it heard for "${word}"…`);
    try { await player.play(); }
    catch {
        state.clips.delete(wordKey(g.id, word));
        render();
        showMessage(`Couldn't play "${word}". Test it again to record a new try.`, true);
    }
}

function toggleHear() {
    if (state.testing) return;
    state.hearMode = !state.hearMode;
    if (state.hearMode) state.hideMode = false;
    if (!state.hearMode) player?.pause();
    render();
    showMessage(state.hearMode
        ? 'Tap a tile to hear what the program heard on its last try. Tap Back to testing when done.'
        : '');
}

// ── not for me ──────────────────────────────────────────────────────────────

function toggleHide() {
    if (state.testing) return;
    state.hideMode = !state.hideMode;
    if (state.hideMode) { state.hearMode = false; player?.pause(); }
    render();
    showMessage(state.hideMode
        ? "Tap each word you won't say. Mode and band words leave your voice words, so they can't be misheard. "
          + 'Number words that frequencies need stay: those are only hidden. Tap Back to testing when done.'
        : '');
}

/** Hides a tile the user won't say; the server takes its word out of the voice pack where it safely can. */
async function hideTile(g, word) {
    const r = await api('/api/voice/setup/not-for-me', { group: g.id, word });
    if (!r.ok) { showMessage(r.data?.error || `Could not hide "${word}".`, true); return; }
    g.tiles = g.tiles.filter(t => t.word !== word);
    state.hidden.push({ group: g.id, word });
    state.lastHidden = word;
    if (!g.tiles.length) state.groups = state.groups.filter(x => x !== g);
    render();
    showMessage(r.data.note
        ? `"${word}" is hidden. ${r.data.note}`
        : `"${word}" is gone from your voice words, so it can't be misheard.`);
}

/** Undo (the newest hidden tile) or Show hidden (all of them): puts the words back in the voice pack. */
async function showHidden(undo) {
    const r = await api('/api/voice/setup/show-hidden', undo ? { undo: true } : {});
    if (!r.ok) { showMessage(r.data?.error || 'Could not bring the words back.', true); return; }
    state.lastHidden = null;
    if (!await loadCatalog()) return;
    const shown = (r.data.shown ?? []).map(s => `"${s.word}"`);
    showMessage(shown.length ? `Back: ${shown.join(', ')}.` : 'Nothing was hidden.');
}

let showHiddenTimer = null;
function confirmShowHidden() {
    const b = $('vsShowHidden');
    if (!b.classList.contains('vs-confirm')) {
        b.classList.add('vs-confirm');
        b.textContent = `Tap again to bring back ${state.hidden.length}`;
        showHiddenTimer = setTimeout(() => { b.classList.remove('vs-confirm'); render(); }, 4000);
        return;
    }
    clearTimeout(showHiddenTimer);
    b.classList.remove('vs-confirm');
    showHidden(false);
}

/** Stop ends the try that's listening now, straight away. That try isn't saved. */
function stopTesting() {
    if (!state.testing || state.stopAsked) return;
    state.stopAsked = true;
    $('vsSayNote').textContent = 'Stopping…';
    api('/api/voice/setup/stop', {});
}

// ── bar ─────────────────────────────────────────────────────────────────────

let gridSaveTimer = null;
function changeGrid(dCols, dRows) {
    state.cols = clampGrid(state.cols + dCols);
    state.rows = clampGrid(state.rows + dRows);
    render();
    clearTimeout(gridSaveTimer);
    gridSaveTimer = setTimeout(async () => {
        const r = await api('/api/voice/setup/grid', { columns: state.cols, rows: state.rows });
        if (!r.ok) showMessage(r.data?.error || 'Could not save the grid size.', true);
    }, 600);
}

let clearTimer = null;
async function clearResults() {
    const b = $('vsClear');
    if (!b.classList.contains('vs-confirm')) {
        b.classList.add('vs-confirm');
        b.textContent = 'Tap again to clear';
        clearTimer = setTimeout(() => { b.classList.remove('vs-confirm'); b.textContent = 'Clear results'; }, 4000);
        return;
    }
    clearTimeout(clearTimer);
    b.classList.remove('vs-confirm');
    b.textContent = 'Clear results';
    const r = await api('/api/voice/setup/clear', {});
    if (!r.ok) { showMessage(r.data?.error || 'Could not clear the results.', true); return; }
    state.progress = {};
    state.clips.clear();
    render();
    showMessage('Results cleared for this language and microphone. Your voice words are unchanged.');
}

function wire() {
    $('vsBack').addEventListener('click', () => { state.page--; render(); });
    $('vsNext').addEventListener('click', () => { state.page++; render(); });
    $('vsTestPage').addEventListener('click', () => {
        const g = group();
        const words = pageItems(g.tiles, state.page, perPage()).map(t => t.word);
        const todo = wordsToTest(words, w => triesFor(g.id, w));
        testWords(todo.length ? todo : words);
    });
    $('vsStop').addEventListener('click', stopTesting);
    $('vsHear').addEventListener('click', toggleHear);
    $('vsNotForMe').addEventListener('click', toggleHide);
    $('vsUndo').addEventListener('click', () => showHidden(true));
    $('vsShowHidden').addEventListener('click', confirmShowHidden);
    $('vsSayStop').addEventListener('click', stopTesting);
    document.addEventListener('keydown', e => { if (e.key === 'Escape') stopTesting(); });
    $('vsGridSize').addEventListener('click', () => {
        state.showGrid = !state.showGrid;
        $('vsGridPanel').hidden = !state.showGrid;
        $('vsGridSize').setAttribute('aria-expanded', String(state.showGrid));
        requestAnimationFrame(sizeWords);
    });
    $('vsColsDown').addEventListener('click', () => changeGrid(-1, 0));
    $('vsColsUp').addEventListener('click', () => changeGrid(1, 0));
    $('vsRowsDown').addEventListener('click', () => changeGrid(0, -1));
    $('vsRowsUp').addEventListener('click', () => changeGrid(0, 1));
    $('vsClear').addEventListener('click', clearResults);
    new ResizeObserver(() => sizeWords()).observe($('vsGrid'));
}

function showOff(title, text) {
    $('vsOffTitle').textContent = title;
    $('vsOffText').textContent = text;
    $('vsOff').hidden = false;
    for (const id of ['vsGroups', 'vsGrid', 'vsGridPanel']) $(id).hidden = true;
    document.querySelector('.vs-sub').hidden = true;
    document.querySelector('.vs-bar').hidden = true;
}

/** Loads (or reloads, after Show hidden) the tiles, grid size and results. False if the page can't go on. */
async function loadCatalog() {
    const r = await api('/api/voice/setup/catalog');
    if (!r.ok) {
        showOff("Voice Setup can't start.", r.status === 404
            ? 'Voice control needs Windows. It is not available on this computer.'
            : (r.data?.error || "The program isn't answering."));
        return false;
    }
    const c = r.data;
    state.groups = c.groups ?? [];
    state.cols = clampGrid(c.columns);
    state.rows = clampGrid(c.rows);
    state.progress = c.progress ?? {};
    state.clips = new Set(c.clips ?? []);
    state.hidden = c.hidden ?? [];
    $('vsRun').textContent = `${c.culture} · ${c.microphone}${c.radioModel ? ' · ' + c.radioModel : ''}`;
    if (!state.groups.length && !state.hidden.length) {
        showOff('No words to test.', 'The active voice pack has no words. Check Settings → Voice.');
        return false;
    }
    render();
    return true;
}

async function start() {
    wire();
    await loadCatalog();
}

start();
