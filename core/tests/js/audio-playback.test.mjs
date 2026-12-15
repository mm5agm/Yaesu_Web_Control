import { test } from 'node:test';
import assert from 'node:assert/strict';
import { AudioPlayback } from '../../js/audio/audio-playback.js';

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
