// Voice Setup tiles: grid size, paging and tile states (docs/design/voice-setup-tiles.md).
// Pure functions, no DOM, so Node tests cover them: node --test "tests/js/*.test.mjs"

export const GRID_MIN = 1;
export const GRID_MAX = 6;
export const GRID_DEFAULT = 3;
export const TRIES = 3;

/** A column or row count, 1 to 6. Anything that isn't a number becomes 3. */
export function clampGrid(n) {
    const v = Math.round(Number(n));
    if (!Number.isFinite(v)) return GRID_DEFAULT;
    return Math.min(GRID_MAX, Math.max(GRID_MIN, v));
}

/** How many pages a list of tiles needs. An empty list still has one page. */
export function pageCount(total, perPage) {
    const per = Math.max(1, perPage | 0);
    return Math.max(1, Math.ceil(Math.max(0, total | 0) / per));
}

/** Keep a page number inside 0 .. pages-1. */
export function clampPage(page, total, perPage) {
    const last = pageCount(total, perPage) - 1;
    return Math.min(last, Math.max(0, page | 0));
}

/** The tiles on one page, in list order: row by row, left to right. */
export function pageItems(items, page, perPage) {
    const per = Math.max(1, perPage | 0);
    const p = clampPage(page, items.length, per);
    return items.slice(p * per, p * per + per);
}

/**
 * A tile's state from its saved tries (the last three).
 * Last 3 rule (Colin, 2026-12-01): every try is saved as it happens. A word
 * works when its last three tries all heard it. Fewer than three, all heard,
 * is part done, so a user can stop and come back. Any try in the last three
 * that missed or heard a different word is a fail until three in a row are heard.
 */
export function tileState(tries) {
    const list = Array.isArray(tries) ? tries.slice(-TRIES) : [];
    if (list.length === 0) return 'untested';
    if (!list.every(t => t && t.heard && !t.wrongWord)) return 'failed';
    return list.length < TRIES ? 'partial' : 'works';
}

const STATE_TEXT = { untested: 'Not tested', partial: 'Keep going', works: 'Works', failed: 'Not heard', nearly: 'Nearly' };
const STATE_SYMBOL = { untested: '', partial: '…', works: '✓', failed: '✗', nearly: '~' };

/** A confidence (0 to 1) as a whole percentage, or '' when there is none. */
export function percent(confidence) {
    return typeof confidence === 'number' && Number.isFinite(confidence)
        ? `${Math.round(confidence * 100)}%` : '';
}

/**
 * The word on a try that missed: a different word heard clearly is a near
 * miss, the tile's own word heard too unsure is Nearly (say it more clearly).
 */
export function missNote(t) {
    if (!t || t.heard) return '';
    if (t.wrongWord) return `heard: ${t.wrongWord}`;
    if (t.nearly) return `nearly${percent(t.confidence) ? ` (${percent(t.confidence)})` : ''}`;
    return '';
}

/** What a tile shows and what a screen reader says for it. */
export function tileView(word, tries) {
    const list = Array.isArray(tries) ? tries.slice(-TRIES) : [];
    const state = tileState(list);
    const heard = list.filter(t => t && t.heard).length;
    const wrong = [...list].reverse().find(t => t && t.wrongWord)?.wrongWord ?? null;
    // Failed with no other word heard, but the last miss was its own word
    // guessed too unsure: show Nearly, so the user knows to say it more clearly.
    const lastMiss = [...list].reverse().find(t => t && !t.heard);
    const nearly = state === 'failed' && !wrong && !!lastMiss?.nearly;
    const shown = nearly ? 'nearly' : state;
    const dots = Array.from({ length: TRIES }, (_, i) =>
        i < list.length ? (list[i].heard ? 'heard' : list[i].nearly ? 'nearly' : 'missed') : 'none');
    let aria = `${word}, ${STATE_TEXT[shown].toLowerCase()}`;
    if (state !== 'untested') aria += `, ${heard} of ${TRIES} heard`;
    if (wrong) aria += `, heard ${wrong} instead`;
    else if (nearly) aria += ', heard but too unsure: say it more clearly';
    return {
        state,
        text: STATE_TEXT[shown],
        symbol: STATE_SYMBOL[shown],
        dots,
        heardInstead: wrong ? `heard: ${wrong}` : nearly ? missNote(lastMiss) : '',
        nearly,
        aria,
    };
}

/** Counts for the summary line. */
export function summarise(words, progressFor) {
    const out = { works: 0, partial: 0, failed: 0, untested: 0 };
    for (const w of words) out[tileState(progressFor(w))]++;
    return out;
}

/** The words on a page that Test this page should try: not tested or failed. */
export function wordsToTest(words, progressFor) {
    return words.filter(w => tileState(progressFor(w)) !== 'works');
}

// A tile's word text needs about this many pixels to stay readable at a distance.
export const MIN_TEXT_PX = 18;

/**
 * The word size for a tile of this size, and whether it's too small to read.
 * The longest word on the page decides it, so every tile uses the same size.
 */
export function wordSize(tileWidthPx, tileHeightPx, longestWordChars) {
    const chars = Math.max(4, longestWordChars | 0);
    const byWidth = (tileWidthPx * 0.85) / (chars * 0.6);
    const byHeight = tileHeightPx * 0.32;
    const px = Math.floor(Math.min(byWidth, byHeight, 96));
    return { px: Math.max(MIN_TEXT_PX, px), tooSmall: px < MIN_TEXT_PX };
}

/** The key the server uses for a tile's result: "group|word", lower case. */
export function wordKey(group, word) {
    return `${String(group).trim().toLowerCase()}|${String(word).trim().toLowerCase()}`;
}

/** Most uses shown on a tile; the rest become "+ N more" (the full list stays in the aria label). */
export const MAX_USES_SHOWN = 4;

/**
 * The short "used for" line under a tile, e.g. "1 MHz · 10 MHz · 11 MHz · 12 MHz + 27 more".
 * A long list pushed the word off the top of the tile (Colin, 2026-12-01).
 */
export function usesLine(uses, max = MAX_USES_SHOWN) {
    const list = Array.isArray(uses) ? uses.filter(u => u) : [];
    if (list.length <= max) return list.join(' · ');
    return `${list.slice(0, max).join(' · ')} + ${list.length - max} more`;
}
