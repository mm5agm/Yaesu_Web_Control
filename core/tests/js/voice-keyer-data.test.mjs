// node --test tests/js/voice-keyer-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { statusWords, cleanLabel, buttonText, readLabels, recordingWords, levelWords } from '../../js/voicekeyer/voice-keyer-data.js';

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
    assert.equal(recordingWords(2, 19.2), 'Recording message 2 · press the mic PTT once to start, then speak · press STOP when done (20 s left)');
    assert.equal(recordingWords(1, -3), 'Recording message 1 · press the mic PTT once to start, then speak · press STOP when done (0 s left)');
});

test('the page script loads (a syntax error there leaves the page blank)', async () => {
    const page = await import('../../js/voicekeyer/voice-keyer-page.js');
    assert.equal(typeof page.startVoiceKeyerPage, 'function');
});

test('the level line gives the ALC peak and warns over the limit', () => {
    assert.equal(levelWords(34.4, 50), 'Last play: ALC peak 34%');
    assert.equal(levelWords(72, 50), 'Last play: ALC peak 72% · too high, record it softer');
    assert.equal(levelWords(0, 50), 'Last play: ALC stayed at 0 (very quiet recording)');
    assert.equal(levelWords(null, 50), '');
    assert.equal(levelWords(140, 50), 'Last play: ALC peak 100% · too high, record it softer');
});

test('recording words say to press PTT once', () => {
    assert.match(recordingWords(2, 19.2), /message 2 · press the mic PTT once to start, then speak .*\(20 s left\)/);
});
