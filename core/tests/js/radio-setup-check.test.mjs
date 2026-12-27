// node --test tests/js/radio-setup-check.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { stateText, canSet, firstChoice, summary } from '../../js/setup/radio-setup-check.js';

test('only a setting that may be wrong, with a value to set, gets a button', () => {
    assert.equal(canSet({ state: 'fix', want: 'USB' }), true);
    assert.equal(canSet({ state: 'optional', want: 'ON' }), true);
    assert.equal(canSet({ state: 'manual', want: '3000 Hz' }), true);
    for (const state of ['fix', 'manual']) assert.equal(canSet({ state, want: null }), false);
    for (const state of ['ok', 'unread', undefined]) assert.equal(canSet({ state, want: 'USB' }), false);
    assert.equal(canSet(null), false);
});

test('a setting with choices can be changed when it is right, and starts on what the radio has', () => {
    const choices = ['4000 Hz', '3000 Hz', '2400 Hz'];
    assert.equal(canSet({ state: 'ok', want: '4000 Hz', choices }), true);
    assert.equal(canSet({ state: 'ok', want: '2400 Hz', choices: ['2400 Hz'] }), false);
    assert.equal(canSet({ state: 'unread', want: '4000 Hz', choices }), false);
    assert.equal(firstChoice({ state: 'ok', now: '3000 Hz in DATA-U', want: '4000 Hz', choices }), '3000 Hz');
    assert.equal(firstChoice({ state: 'ok', now: '3200 Hz', want: '4000 Hz', choices }), '4000 Hz');
    assert.equal(firstChoice({ state: 'fix', now: '600 Hz', want: '4000 Hz', choices }), '4000 Hz');
    assert.equal(firstChoice({ state: 'fix', want: 'USB' }), 'USB');
});

test('a state the page does not know reads as no answer', () => {
    assert.equal(stateText('nonsense'), stateText('unread'));
    assert.match(stateText('ok'), /OK/);
});

test('the summary counts what is wrong and what did not answer', () => {
    const s = (...states) => summary(states.map(state => ({ state })));
    assert.equal(s('ok', 'optional'), 'Nothing needs changing.');
    assert.equal(s('ok', 'manual'), '1 setting isn’t checked yet.');
    assert.equal(s('fix', 'manual', 'manual'), '1 setting needs changing. 2 settings aren’t checked yet.');
    assert.equal(s('ok', 'fix'), '1 setting needs changing.');
    assert.equal(s('fix', 'fix'), '2 settings need changing.');
    assert.match(s('ok', 'unread'), /didn’t answer for 1 setting/);
    assert.match(s('fix', 'unread', 'unread'), /^1 setting needs changing\. The radio didn’t answer for 2 settings/);
    assert.equal(summary(undefined), 'Nothing could be checked.');
});
