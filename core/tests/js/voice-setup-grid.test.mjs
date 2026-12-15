// Voice Setup tiles: grid size, paging, tile states and labels.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
    clampGrid, pageCount, clampPage, pageItems, tileState, tileView, usesLine, MAX_USES_SHOWN,
    summarise, wordsToTest, wordSize, wordKey, MIN_TEXT_PX, percent, missNote,
} from '../../js/voice-setup/voice-setup-grid.js';

const H = { heard: true };
const M = { heard: false };
const W = (w) => ({ heard: false, wrongWord: w });
const N = (c) => ({ heard: false, nearly: true, confidence: c });

test('nearly: its own word heard too unsure says so, still not passed', () => {
    assert.equal(tileState([H, N(0.35)]), 'failed');
    const v = tileView('six', [H, N(0.23), N(0.35)]);
    assert.equal(v.nearly, true);
    assert.equal(v.text, 'Nearly');
    assert.equal(v.heardInstead, 'nearly (35%)');
    assert.deepEqual(v.dots, ['heard', 'nearly', 'nearly']);
    assert.match(v.aria, /too unsure/);
    // A wrong word wins over nearly: that is the bigger problem.
    const w = tileView('six', [N(0.3), W('sixteen')]);
    assert.equal(w.nearly, false);
    assert.equal(w.heardInstead, 'heard: sixteen');
    // A plain miss after a nearly shows Not heard.
    assert.equal(tileView('six', [N(0.3), M]).text, 'Not heard');
    assert.equal(tileView('six', [H, H, H]).nearly, false);
});

test('percent and missNote', () => {
    assert.equal(percent(0.354), '35%');
    assert.equal(percent(undefined), '');
    assert.equal(missNote(N(0.5)), 'nearly (50%)');
    assert.equal(missNote({ heard: false, nearly: true }), 'nearly');
    assert.equal(missNote(W('ten')), 'heard: ten');
    assert.equal(missNote(H), '');
    assert.equal(missNote(M), '');
});

test('grid size is 1 to 6, default 3', () => {
    assert.equal(clampGrid(0), 1);
    assert.equal(clampGrid(7), 6);
    assert.equal(clampGrid('5'), 5);
    assert.equal(clampGrid(undefined), 3);
    assert.equal(clampGrid('abc'), 3);
    assert.equal(clampGrid(2.6), 3);
});

test('page counts for the grids in the plan', () => {
    const words = 30;
    assert.equal(pageCount(words, 1 * 1), 30);
    assert.equal(pageCount(words, 3 * 3), 4);
    assert.equal(pageCount(words, 5 * 5), 2);
    assert.equal(pageCount(words, 6 * 6), 1);
    assert.equal(pageCount(words, 4 * 2), 4);
    assert.equal(pageCount(0, 9), 1);
});

test('pages keep list order and the last page is short', () => {
    const items = Array.from({ length: 11 }, (_, i) => i);
    assert.deepEqual(pageItems(items, 0, 9), [0, 1, 2, 3, 4, 5, 6, 7, 8]);
    assert.deepEqual(pageItems(items, 1, 9), [9, 10]);
    assert.deepEqual(pageItems(items, 5, 9), [9, 10]);   // past the end: the last page
    assert.equal(clampPage(-1, 11, 9), 0);
});

test('a tile passes when its last 3 tries are heard', () => {
    assert.equal(tileState([]), 'untested');
    assert.equal(tileState(undefined), 'untested');
    assert.equal(tileState([H, H, H]), 'works');
    assert.equal(tileState([H, H, M]), 'failed');
    assert.equal(tileState([M]), 'failed');               // one miss colours it red
});

test('fewer than 3 tries, all heard, is part done so a user can come back', () => {
    assert.equal(tileState([H]), 'partial');
    assert.equal(tileState([H, H]), 'partial');
    assert.equal(tileState([M, H, H]), 'failed');         // the miss is still in the last 3
    assert.equal(tileState([M, H, H, H]), 'works');       // three in a row push it out
    const v = tileView('seven', [H, H]);
    assert.equal(v.text, 'Keep going');
    assert.equal(v.aria, 'seven, keep going, 2 of 3 heard');
    assert.deepEqual(v.dots, ['heard', 'heard', 'none']);
});

test('a wrong word on any try fails, even with the others heard', () => {
    assert.equal(tileState([H, W('forty'), H]), 'failed');
});

test('only the last three tries count', () => {
    assert.equal(tileState([M, H, H, H]), 'works');
});

test('labels carry the state in words and symbols, not only colour', () => {
    const v = tileView('fourteen', [H, H, H]);
    assert.equal(v.symbol, '✓');
    assert.equal(v.text, 'Works');
    assert.equal(v.aria, 'fourteen, works, 3 of 3 heard');
    assert.deepEqual(v.dots, ['heard', 'heard', 'heard']);

    const f = tileView('fourteen', [H, W('forty'), M]);
    assert.equal(f.symbol, '✗');
    assert.equal(f.heardInstead, 'heard: forty');
    assert.equal(f.aria, 'fourteen, not heard, 1 of 3 heard, heard forty instead');
    assert.deepEqual(f.dots, ['heard', 'missed', 'missed']);

    const u = tileView('seven', null);
    assert.equal(u.aria, 'seven, not tested');
    assert.deepEqual(u.dots, ['none', 'none', 'none']);
});

test('summary and Test this page pick the right words', () => {
    const p = { one: [H, H, H], two: [M, M, M] };
    const at = w => p[w];
    assert.deepEqual(summarise(['one', 'two', 'three'], at), { works: 1, partial: 0, failed: 1, untested: 1 });
    assert.deepEqual(wordsToTest(['one', 'two', 'three'], at), ['two', 'three']);
    const q = { one: [H] };
    assert.deepEqual(summarise(['one'], w => q[w]), { works: 0, partial: 1, failed: 0, untested: 0 });
    assert.deepEqual(wordsToTest(['one'], w => q[w]), ['one']);
});

test('word size shrinks with the tile and warns when too small', () => {
    const big = wordSize(400, 300, 8);
    assert.ok(big.px > 40 && !big.tooSmall);
    const tiny = wordSize(80, 50, 16);
    assert.equal(tiny.tooSmall, true);
    assert.equal(tiny.px, MIN_TEXT_PX);
});

test('word key matches the server', () => {
    assert.equal(wordKey('Numbers', ' Fourteen '), 'numbers|fourteen');
});

test('a long uses list is cut short so the word stays on the tile', () => {
    assert.equal(usesLine(['10 MHz']), '10 MHz');
    assert.equal(usesLine([]), '');
    assert.equal(usesLine(undefined), '');
    const many = Array.from({ length: 31 }, (_, i) => `${i + 1} MHz`);
    assert.equal(usesLine(many), `1 MHz · 2 MHz · 3 MHz · 4 MHz + ${31 - MAX_USES_SHOWN} more`);
    assert.equal(usesLine(many.slice(0, MAX_USES_SHOWN)).includes('more'), false);
});
