// node --test tests/js/pc-voice-keyer-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { statusWords, secondsText, levelNote, meter, recordClock } from '../../js/pcvoicekeyer/pc-voice-keyer-data.js';

test('the page module loads (a stray quote would leave the page blank)', async () => {
    const page = await import('../../js/pcvoicekeyer/pc-voice-keyer-page.js');
    assert.equal(typeof page.startPcVoiceKeyerPage, 'function');
});

test('status line', () => {
    assert.match(statusWords(null), /reach the app/);
    assert.match(statusWords({ recording: true }), /does not transmit/);
    assert.equal(statusWords({ playing: 'm1', vfo: 'A', mode: 'USB' }), 'Transmitting a message · VFO A · USB');
    assert.equal(statusWords({ transmitting: true, vfo: 'B', mode: 'LSB' }), 'Transmitting · VFO B · LSB');
    assert.equal(statusWords({ ready: false, reason: 'VFO A is in CW.' }), 'VFO A is in CW.');
    assert.equal(statusWords({ ready: false }), 'Not ready');
    assert.equal(statusWords({ ready: true, vfo: 'A', mode: 'USB' }), 'Ready · VFO A · USB');
});

test('seconds and the record clock', () => {
    assert.equal(secondsText(4.25), '4.3 s');
    assert.equal(secondsText('x'), '');
    assert.equal(recordClock(12.9, 60), '12 s of 60');
    assert.equal(recordClock(-1, undefined), '0 s of 60');
});

test('level notes', () => {
    assert.deepEqual(levelNote(null), { text: '', warn: false });
    assert.equal(levelNote(0).warn, true);
    assert.match(levelNote(-0.1).text, /clipped/);
    assert.deepEqual(levelNote(-12), { text: 'level OK', warn: false });
    assert.match(levelNote(-30).text, /very quiet/);
});

test('mic meter on a dB scale', () => {
    assert.deepEqual(meter(0), { pct: 0, hot: false, quiet: true });
    assert.deepEqual(meter(1), { pct: 100, hot: true, quiet: false });
    const half = meter(0.1);  // -20 dBFS
    assert.equal(half.pct, 60);
    assert.equal(half.hot, false);
    assert.equal(half.quiet, false);
    assert.equal(meter(5).pct, 100);
    assert.equal(meter('x').pct, 0);
});

import { peakOf, encodeWav, defaultSource } from '../../js/pcvoicekeyer/pc-voice-keyer-data.js';

test('browser recording to a .wav', () => {
    assert.equal(peakOf(new Float32Array([0.1, -0.5, 0.2])), 0.5);
    assert.equal(peakOf([]), 0);
    const wav = encodeWav([new Float32Array([0, 1]), new Float32Array([-1])], 44100);
    const v = new DataView(wav.buffer);
    assert.equal(wav.length, 44 + 6);
    assert.equal(String.fromCharCode(...wav.slice(0, 4)), 'RIFF');
    assert.equal(String.fromCharCode(...wav.slice(8, 12)), 'WAVE');
    assert.equal(v.getUint16(22, true), 1);        // mono
    assert.equal(v.getUint32(24, true), 44100);
    assert.equal(v.getUint16(34, true), 16);
    assert.equal(v.getUint32(40, true), 6);
    assert.deepEqual([v.getInt16(44, true), v.getInt16(46, true), v.getInt16(48, true)], [0, 32767, -32768]);
});

test('where a message is recorded', () => {
    assert.equal(defaultSource(null, true), 'browser');
    assert.equal(defaultSource(null, false), 'pc');
    assert.equal(defaultSource('pc', true), 'pc');
    assert.equal(defaultSource('browser', false), 'pc');   // not HTTPS here, say
});
