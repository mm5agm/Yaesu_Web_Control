// node --test tests/js/recorder-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { formatDuration, formatBytes, levelPercent, levelWords, describeName } from '../../js/recorder/recorder-data.js';

test('durations and sizes', () => {
    assert.equal(formatDuration(0), '0:00');
    assert.equal(formatDuration(75.9), '1:15');
    assert.equal(formatDuration(3723), '1:02:03');
    assert.equal(formatDuration(-5), '0:00');
    assert.equal(formatDuration('x'), '0:00');
    assert.equal(formatBytes(500), '500 B');
    assert.equal(formatBytes(2048), '2 KB');
    assert.equal(formatBytes(1536 * 1024), '1.5 MB');
    assert.equal(formatBytes(5 * 1024 ** 3), '5.00 GB');
});

test('level bar and words', () => {
    assert.equal(levelPercent(-90), 0);
    assert.equal(levelPercent(-30), 50);
    assert.equal(levelPercent(0), 100);
    assert.equal(levelPercent(6), 100);
    assert.equal(levelPercent(undefined), 0);
    assert.equal(levelWords(-90), 'no audio');
    assert.equal(levelWords(-40), 'quiet');
    assert.equal(levelWords(-12), 'good');
    assert.match(levelWords(-0.5), /clipping/);
});

test('names say when, where and what', () => {
    assert.deepEqual(describeName('2026-12-03_143205Z_14.074MHz_USB_G4ABC.wav'),
        { when: '2026-12-03 14:32:05Z', mhz: '14.074', mode: 'USB', call: 'G4ABC' });
    assert.deepEqual(describeName('2026-12-03_143205Z_144.300MHz_FM_EA8-G4ABC_take2.wav'),
        { when: '2026-12-03 14:32:05Z', mhz: '144.300', mode: 'FM', call: 'EA8/G4ABC' });
    assert.deepEqual(describeName('2026-12-03_143205Z.wav'),
        { when: '2026-12-03 14:32:05Z', mhz: '', mode: '', call: '' });
    assert.deepEqual(describeName('2026-12-03_143205Z_7.1555MHz_LSB_take3.wav'),
        { when: '2026-12-03 14:32:05Z', mhz: '7.1555', mode: 'LSB', call: '' });
    assert.equal(describeName('holiday.wav').when, '');
    assert.equal(describeName(null).when, '');
});
