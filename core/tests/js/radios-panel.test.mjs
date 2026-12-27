import test from 'node:test';
import assert from 'node:assert/strict';
import { shortcutMessage } from '../../js/settings/radios-panel.js';

test('a new radio is told what happens the first time', () => {
    const m = shortcutMessage({ name: 'A', shortcut: 'App (A)' }, true);
    assert.ok(m.good);
    assert.match(m.text, /App \(A\).*on the desktop.*first time/);
    assert.doesNotMatch(shortcutMessage({ shortcut: 'App (A)' }, false).text, /first time/);
});

test('with no shortcut the command is given, and a problem is said', () => {
    assert.deepEqual(shortcutMessage({ command: 'x --rig-name="A"' }, false), { good: true, text: 'Start this radio with: x --rig-name="A"' });
    const m = shortcutMessage({ command: 'x', problem: 'It failed.' }, false);
    assert.equal(m.good, false);
    assert.match(m.text, /^It failed\. Start this radio with: x/);
});
