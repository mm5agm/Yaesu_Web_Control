// cat-buttons.js is shared by the Radio page's CAT BUTTONS window and RTTY
// Contest's CAT pop-up: the first 12 show, then MORE… for the rest, but a
// later button with a line for the band the radio is on shows anyway.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { visibleButtons, FIRST } from '../../js/radio-panel/cat-buttons.js';

const many = n => Array.from({ length: n }, (_, i) => ({ n: i + 1, name: 'B' + (i + 1), forBand: false }));

test('the first 12 show until MORE', () => {
    assert.equal(FIRST, 12);
    assert.equal(visibleButtons(many(20), false).length, 12);
    assert.equal(visibleButtons(many(20), true).length, 20);
    assert.equal(visibleButtons(many(5), false).length, 5);
    assert.deepEqual(visibleButtons(null, false), []);
});

test("a later button for the radio's band shows without MORE", () => {
    const list = many(20);
    list[16].forBand = true;
    const shown = visibleButtons(list, false);
    assert.equal(shown.length, 13);
    assert.equal(shown.at(-1).name, 'B17');
});
