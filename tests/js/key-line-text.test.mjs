// key-line-text.js: the CW Paddle page's key-port list and status line.
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { keyPortOptions, keyPortStatusText, keySignalName } from '../../js/cw/key-line-text.js';

const ports = [
    { name: 'COM3', description: 'COM3 (Silicon Labs Enhanced)' },
    { name: 'COM4', description: 'COM4 (Silicon Labs Standard)' },
];

test('dry run is always first and selectable', () => {
    const o = keyPortOptions({ ports: [] });
    assert.deepEqual(o, [{ label: 'Dry run: log only', value: '', disabled: false }]);
    assert.equal(keyPortOptions(null).length, 1);
});

test('YWC: the CAT port is listed but disabled, matched without case', () => {
    const o = keyPortOptions({ ports, catPort: 'com3' });
    assert.deepEqual(o[1], { label: 'COM3 (Silicon Labs Enhanced) - the CAT port, not allowed', value: 'COM3', disabled: true });
    assert.deepEqual(o[2], { label: 'COM4 (Silicon Labs Standard)', value: 'COM4', disabled: false });
});

test('IWC: the CI-V port is labelled but allowed (original IC-7300 keys on it)', () => {
    const o = keyPortOptions({ ports, civPort: 'COM4' });
    assert.deepEqual(o[2], { label: 'COM4 (Silicon Labs Standard) - the CI-V port', value: 'COM4', disabled: false });
    assert.equal(o[1].disabled, false);
});

test('no CAT or CI-V port known: every port plain and allowed', () => {
    const o = keyPortOptions({ ports, catPort: null, civPort: '' });
    assert.deepEqual(o.slice(1).map(x => [x.label, x.disabled]),
        [['COM3 (Silicon Labs Enhanced)', false], ['COM4 (Silicon Labs Standard)', false]]);
});

test('status: asks for a port only while in dry run', () => {
    assert.equal(keyPortStatusText({ tested: true }, null, 'Choose a port.'), 'Choose a port.');
    assert.equal(keyPortStatusText({ tested: true }, 'COM4', 'Choose a port.'), '');
});

test('status: untested note only when the server says tested is false', () => {
    assert.equal(keyPortStatusText({ tested: false, platform: 'Linux' }, 'COM4', 'x'),
        'Not tested on Linux yet: watch the timing in each SUMMARY line.');
    assert.equal(keyPortStatusText({ tested: false, platform: 'macOS' }, null, 'Choose a port.'),
        'Choose a port. Not tested on macOS yet: watch the timing in each SUMMARY line.');
    // IWC's server sends no tested field: no note, never "undefined".
    assert.equal(keyPortStatusText({}, 'COM4', 'x'), '');
});

test('signal: RTS in any case is RTS, anything else is DTR', () => {
    assert.equal(keySignalName('RTS'), 'RTS');
    assert.equal(keySignalName(' rts '), 'RTS');
    assert.equal(keySignalName('DTR'), 'DTR');
    assert.equal(keySignalName(undefined), 'DTR');
    assert.equal(keySignalName(null), 'DTR');
    assert.equal(keySignalName('CTS'), 'DTR');
});
