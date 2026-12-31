// cat-buttons.js is shared by the Radio page's CAT BUTTONS window and RTTY
// Contest's CAT pop-up: the first 12 show, then MORE… for the rest, but a
// later button with a line for the band the radio is on shows anyway.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { visibleButtons, bankButtons, bankShown, wirePresses, FIRST, HOLD_MS } from '../../js/radio-panel/cat-buttons.js';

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

test('a bank shows only its own buttons, and All shows every one', () => {
    const list = many(4);
    list[0].banks = ['SSB', 'RTTY'];
    list[2].banks = ['RTTY'];
    assert.deepEqual(bankButtons(list, 'RTTY').map(b => b.n), [1, 3]);
    assert.deepEqual(bankButtons(list, 'SSB').map(b => b.n), [1]);
    assert.equal(bankButtons(list, '').length, 4);
    assert.deepEqual(bankButtons(null, 'SSB'), []);
});

test('MORE counts the bank, not the whole list', () => {
    const list = many(34);
    for (const b of list.slice(20)) b.banks = ['VarAC'];
    assert.equal(visibleButtons(bankButtons(list, 'VarAC'), false).length, 12);
    assert.equal(visibleButtons(bankButtons(list, 'VarAC'), true).length, 14);
});

test('a bank that has gone shows All', () => {
    assert.equal(bankShown(['SSB'], 'SSB'), 'SSB');
    assert.equal(bankShown(['SSB'], 'RTTY'), '');
    assert.equal(bankShown(null, 'SSB'), '');
});

// One wired button; fire('click', {...}) sends it an event.
function button() {
    const on = {}, got = [];
    wirePresses({ addEventListener: (t, f) => (on[t] ??= []).push(f) }, () => got.push(1), () => got.push(2));
    const fire = (t, e = {}) => {
        let stopped = false;
        for (const f of on[t] ?? []) f({ preventDefault() { stopped = true; }, clientX: 0, clientY: 0, button: 0, pointerType: 'mouse', ...e });
        return stopped;
    };
    return { fire, got };
}

test('a click sends the first commands, Shift+click and right-click the second', () => {
    const { fire, got } = button();
    fire('pointerdown'); fire('pointerup'); fire('click');
    assert.deepEqual(got, [1]);
    fire('pointerdown'); fire('pointerup'); fire('click', { shiftKey: true });
    assert.deepEqual(got, [1, 2]);
    fire('pointerdown', { button: 2 });
    assert.equal(fire('contextmenu', { button: 2 }), true);     // no browser menu
    fire('pointerup', { button: 2 });
    assert.deepEqual(got, [1, 2, 2]);
    fire('pointerdown'); fire('pointerup'); fire('click');
    assert.deepEqual(got, [1, 2, 2, 1]);
});

test('a finger held sends the second once, whatever else the browser sends', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { fire, got } = button();
    const touch = { pointerType: 'touch', isPrimary: true };
    fire('pointerdown', touch);
    t.mock.timers.tick(HOLD_MS);
    fire('contextmenu'); fire('pointerup', touch); fire('click');
    assert.deepEqual(got, [2]);

    fire('pointerdown', touch);                                 // the menu event first
    t.mock.timers.tick(HOLD_MS - 100);
    fire('contextmenu');
    t.mock.timers.tick(HOLD_MS);
    fire('pointerup', touch);
    assert.deepEqual(got, [2, 2]);

    fire('pointerdown', touch); fire('pointerup', touch); fire('click');    // a tap
    t.mock.timers.tick(HOLD_MS);
    assert.deepEqual(got, [2, 2, 1]);

    fire('pointerdown', touch);                                 // a scroll
    fire('pointermove', { ...touch, clientY: 30 });
    t.mock.timers.tick(HOLD_MS);
    assert.deepEqual(got, [2, 2, 1]);
});
