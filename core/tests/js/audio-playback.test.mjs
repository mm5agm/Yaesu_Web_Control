import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { AudioPlayback, JitterBuffer, RX_ANALYSER } from '../../js/audio/audio-playback.js';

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

// ── The buffer that adjusts itself ────────────────────────────────────
const MS = 48;                      // samples in a millisecond
const frame = (v = 0.5) => new Float32Array(480).fill(v);

/** Plays `ms` of sound, with `arrive(t)` saying how many 10 ms frames come in at each millisecond. */
function play(b, ms, arrive) {
  let gaps = 0, was = b.priming;
  for (let t = 0; t < ms; t++) {
    for (let n = arrive(t); n > 0; n--) b.push(frame());
    b.read(new Float32Array(MS));
    if (b.priming && !was) gaps++;
    was = b.priming;
  }
  return gaps;
}
const steady = t => t % 10 === 0 ? 1 : 0;
/** Nothing for the last `pause` ms of every `every` ms, then all of it at once. */
const pausing = (every, pause) => {
  let owed = 0;
  return t => {
    owed += steady(t);
    if (t % every >= every - pause) return 0;
    const n = owed; owed = 0; return n;
  };
};

test('on a good link the delay stays as short as it starts, and the sound is untouched', () => {
  const b = new JitterBuffer();
  assert.equal(play(b, 120000, steady), 0);
  assert.equal(b.target, 4 * 480);
  assert.ok(b.held <= 6 * 480);

  const ramp = new JitterBuffer({ prefillFrames: 1, maxFrames: 3 });
  const sent = Float32Array.from({ length: 480 }, (_, i) => i / 480);
  ramp.push(sent.slice());
  const out = new Float32Array(480);
  ramp.read(out);
  assert.deepEqual(out, sent);
});

test('pauses of 200 ms are heard at first, then covered', () => {
  const b = new JitterBuffer();
  const arrive = pausing(5000, 200);
  assert.ok(play(b, 20000, arrive) > 0);
  assert.equal(play(b, 120000, arrive), 0);
  assert.ok(b.target >= 180 * MS && b.target <= 300 * MS, `holds ${b.target / MS} ms`);
});

test('the delay comes back down when the link is good again', () => {
  const b = new JitterBuffer();
  play(b, 20000, pausing(5000, 200));
  const was = b.target;
  assert.equal(play(b, 120000, steady), 0);
  assert.ok(b.target < was && b.target > 4 * 480, 'a little at a time');
  assert.equal(play(b, 1200000, steady), 0);
  assert.equal(b.target, 4 * 480);
  assert.ok(b.average <= 6 * 480, 'and what is held follows it');
});

test('a long silence teaches it nothing, and neither does muting', () => {
  const b = new JitterBuffer();
  play(b, 1000, steady);
  play(b, 3000, () => 0);
  play(b, 1000, steady);
  assert.equal(b.target, 4 * 480);

  b.rest();
  play(b, 300, () => 0);
  play(b, 1000, steady);
  assert.equal(b.target, 4 * 480);
});

test('it never holds more than half a second plus its headroom', () => {
  const b = new JitterBuffer();
  play(b, 60000, pausing(3000, 450));
  assert.ok(b.target <= 500 * MS);
  assert.ok(b.held <= 520 * MS);
});

test('two sound clocks that differ are evened out without a gap or a cut', () => {
  for (const ppm of [300, -300]) {
    const b = new JitterBuffer({ maxFrames: 16, prefillFrames: 8 });
    let due = 0, low = Infinity, high = 0;
    const gaps = play(b, 600000, () => {
      due += (1 + ppm / 1e6) / 10;
      const n = Math.floor(due + 1e-9); due -= n;
      low = Math.min(low, b.priming ? low : b.held); high = Math.max(high, b.held);
      return n;
    });
    assert.equal(gaps, 0, `${ppm} ppm`);
    assert.ok(low > 480 && high < 15 * 480, `${ppm} ppm held ${low / MS} to ${high / MS} ms`);
  }
});

test('the worklet can be given the buffer as text', () => {
  const Copy = new Function(`return ${JitterBuffer.toString()}`)();
  const b = new Copy({ maxFrames: 16, prefillFrames: 8, frame: 480, rate: 48000 });
  assert.equal(play(b, 2000, steady), 0);
  assert.equal(b.priming, false);
});
