// node --test tests/js/radio-setup-check.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { stateText, canSet, summary } from '../../js/setup/radio-setup-check.js';

test('only a wrong or optional setting with a value to set gets a button', () => {
    assert.equal(canSet({ state: 'fix', want: 'USB' }), true);
    assert.equal(canSet({ state: 'optional', want: 'ON' }), true);
    assert.equal(canSet({ state: 'fix', want: null }), false);
    for (const state of ['ok', 'manual', 'unread', undefined]) assert.equal(canSet({ state, want: 'USB' }), false);
    assert.equal(canSet(null), false);
});

test('a state the page does not know reads as no answer', () => {
    assert.equal(stateText('nonsense'), stateText('unread'));
    assert.match(stateText('ok'), /OK/);
});

test('the summary counts what is wrong and what did not answer', () => {
    const s = (...states) => summary(states.map(state => ({ state })));
    assert.equal(s('ok', 'optional', 'manual'), 'Nothing needs changing.');
    assert.equal(s('ok', 'fix'), '1 setting needs changing.');
    assert.equal(s('fix', 'fix'), '2 settings need changing.');
    assert.match(s('ok', 'unread'), /didn’t answer for 1 setting/);
    assert.match(s('fix', 'unread', 'unread'), /^1 setting needs changing\. The radio didn’t answer for 2 settings/);
    assert.equal(s('manual'), 'Nothing could be checked.');
    assert.equal(summary(undefined), 'Nothing could be checked.');
});
