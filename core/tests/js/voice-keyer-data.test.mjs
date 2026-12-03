// node --test tests/js/voice-keyer-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { statusWords, cleanLabel, buttonText, readLabels, recordingWords } from '../../js/voicekeyer/voice-keyer-data.js';

test('status says where it will transmit, or why not', () => {
    assert.equal(statusWords({ ready: true, vfo: 'A', mode: 'USB' }), 'Ready · VFO A · USB');
    assert.equal(statusWords({ ready: true, transmitting: true, vfo: 'B', mode: 'LSB' }), 'Transmitting · VFO B · LSB');
    assert.equal(statusWords({ ready: false, reason: 'VFO A is in CW-U.' }), 'VFO A is in CW-U.');
    assert.equal(statusWords({ ready: false }), 'Not ready');
    assert.equal(statusWords(null), 'Can\'t reach the app');
});

test('labels are short and on one line', () => {
    assert.equal(cleanLabel('  CQ   contest\n'), 'CQ contest');
    assert.equal(cleanLabel('x'.repeat(40)).length, 24);
    assert.equal(cleanLabel(null), '');
    assert.equal(buttonText(2, 'My call'), '2  My call');
    assert.equal(buttonText(3, '  '), 'Message 3');
});

test('saved labels always give one per channel', () => {
    assert.deepEqual(readLabels('["CQ","",5]', 4), ['CQ', '', '5', '']);
    assert.deepEqual(readLabels('not json', 2), ['', '']);
    assert.deepEqual(readLabels('{"a":1}', 2), ['', '']);
    assert.deepEqual(readLabels(null, 3), ['', '', '']);
});

test('recording line counts down and never goes below zero', () => {
    assert.equal(recordingWords(2, 19.2), 'Recording message 2 · speak into the mic · press STOP when done (20 s left)');
    assert.equal(recordingWords(1, -3), 'Recording message 1 · speak into the mic · press STOP when done (0 s left)');
});

test('the page script loads (a syntax error there leaves the page blank)', async () => {
    const page = await import('../../js/voicekeyer/voice-keyer-page.js');
    assert.equal(typeof page.startVoiceKeyerPage, 'function');
});
