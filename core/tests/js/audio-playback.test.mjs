import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { AudioPlayback, RX_ANALYSER } from '../../js/audio/audio-playback.js';

test('the jitter buffer is 60 ms, primed with 40 ms, unless an app asks for more', () => {
  const p = new AudioPlayback();
  assert.equal(p._maxQueueFrames, 6);
  assert.equal(p._prefillFrames, 4);
  // What AudioSession passes when the app gave no jitter option.
  assert.equal(new AudioPlayback(undefined)._maxQueueFrames, 6);
});

test('an app with a clumpy sound card can ask for a deeper buffer', () => {
  const p = new AudioPlayback({ maxFrames: 16, prefillFrames: 8 });
  assert.equal(p._maxQueueFrames, 16);
  assert.equal(p._prefillFrames, 8);
});

test('the browser analyser reads the same as the host one', () => {
  // The filter display swaps between the two when Remote Audio starts.
  const host = readFileSync(new URL('../../Services/Spectrum/AudioSpectrumAnalyser.cs', import.meta.url), 'utf8');
  const def = name => Number(host.match(new RegExp(`(?:int|double) ${name} = (-?[\\d.]+)`))[1]);
  assert.equal(RX_ANALYSER.fftSize, def('fftSize'));
  assert.equal(RX_ANALYSER.smoothingTimeConstant, def('smoothing'));

  // A full-scale tone: 0 dB on the host, 0.42 / 2 through the browser's
  // Blackman window. Both ends of the scale move by that much.
  const tone = 20 * Math.log10(0.42 / 2);
  assert.ok(Math.abs(RX_ANALYSER.minDecibels - (def('minDb') + tone)) < 1e-9);
  assert.ok(Math.abs(RX_ANALYSER.maxDecibels - (def('maxDb') + tone)) < 1e-9);
});
