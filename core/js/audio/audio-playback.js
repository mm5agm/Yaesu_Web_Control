// ?v=1 is a one-time cache-buster, not a number to bump — see gaugeFactory.js.
import {
  SAMPLE_RATE, FRAME_SAMPLES, MSG_OPUS_RX, MSG_PCM_RX,
  pcm16ToFloat, supportsWebCodecsOpus
} from './audio-protocol.js?v=1';

// The filter display draws the RX audio from the host's own analyser until
// Remote Audio starts, then from this one, so the two must read alike or the
// bars jump. The host (core/Services/Spectrum/AudioSpectrumAnalyser.cs) uses
// 2048 points and draws -100 to -30 dB, where a full-scale tone is 0 dB. The
// browser reads the same tone as 0.21 (-13.6 dB): its Blackman window averages
// 0.42 and it keeps half the tone. So its range sits that much lower.
const BROWSER_TONE_DB = 20 * Math.log10(0.42 / 2);
export const RX_ANALYSER = Object.freeze({
  fftSize: 2048,
  smoothingTimeConstant: 0.7,
  minDecibels: -100 + BROWSER_TONE_DB,
  maxDecibels: -30 + BROWSER_TONE_DB
});

/**
 * The jitter buffer the playback worklet runs: how much sound to hold back so
 * that a pause on the network is not heard.
 *
 * It starts at the app's own sizes (`prefillFrames` held before the first
 * sound, `maxFrames` at most), so a good link has no more delay than it needs.
 *  - Running dry means a pause was longer than what was held, so it holds that
 *    much more from then on, up to `ceilingMs`. A pause longer than that is not
 *    the network being uneven (the radio went off, the app restarted), and no
 *    buffer would cover it, so nothing is learned from it.
 *  - Half a minute at a time with plenty left over brings it back down a little.
 *  - Small corrections are made by playing up to 0.05 % fast or slow, a third of
 *    a hertz on a CW note, rather than by cutting sound out. This also takes up
 *    the difference between the two computers' sound clocks.
 *
 * The idea of a buffer that grows after a gap, shrinks slowly and corrects
 * itself by playing speed comes from ShackCat by Martin Bradford. This is our
 * own code.
 *
 * The worklet gets this class as text, so it must not use anything outside itself.
 */
export class JitterBuffer {
  constructor({ maxFrames = 6, prefillFrames = 4, frame = 480, rate = 48000, ceilingMs = 500 } = {}) {
    this.frame = frame;
    this.base = prefillFrames * frame;
    this.room = Math.max(1, maxFrames - prefillFrames) * frame;
    this.ceiling = Math.max(this.base, ceilingMs * rate / 1000);
    this.window = 30 * rate;
    this.smoothing = 2 * rate;
    this.target = this.base;   // samples to hold before playing
    this.queue = [];
    this.pos = 0;              // place in the first frame; not always whole
    this.held = 0;
    this.average = 0;
    this.priming = true;
    this.dry = -1;             // samples since it ran dry, or -1 when that is not being timed
    this.lastSample = 0;
    this.windowLeft = this.window;
    this.lowest = Infinity;
  }

  /** The sound is being stopped on purpose, so the gap that follows is not the network's. */
  rest() { this.resting = true; this.dry = -1; }

  push(samples) {
    if (this.dry >= 0) {
      if (this.dry <= this.ceiling) {
        this.target = Math.min(this.ceiling, this.target + this.dry + this.frame);
      }
      this.dry = -1;
    }
    this.resting = false;
    this.queue.push(samples);
    this.held += samples.length;
    while (this.held > this.target + this.room && this.queue.length > 1) {
      this.held -= this.queue.shift().length - this.pos;
      this.pos = 0;
      this.average = this.held;
    }
    if (this.priming && this.held >= this.target) {
      this.priming = false;
      this.average = this.held;
      this.windowLeft = this.window;
      this.lowest = Infinity;
    }
  }

  /** How fast to play: 1, or a shade either side to bring the amount held back to where it should be. */
  speed() {
    if (this.average > this.target + this.room / 2) return 1.0005;
    if (this.average < Math.max(this.target / 2, this.target - this.room)) return 0.9995;
    return 1;
  }

  read(out) {
    let i = 0;
    if (!this.priming) {
      this.average += (this.held - this.average) * Math.min(1, out.length / this.smoothing);
      const speed = this.speed();
      for (; i < out.length && this.queue.length; i++) {
        const cur = this.queue[0];
        const at = Math.floor(this.pos);
        const part = this.pos - at;
        const next = at + 1 < cur.length ? cur[at + 1] : (this.queue.length > 1 ? this.queue[1][0] : cur[at]);
        this.lastSample = out[i] = part ? cur[at] + (next - cur[at]) * part : cur[at];
        this.pos += speed;
        this.held -= speed;
        if (this.pos >= cur.length) { this.pos -= cur.length; this.queue.shift(); }
      }
      if (this.queue.length) this.review(out.length);
      else {
        this.priming = true;
        this.pos = this.held = 0;
        this.dry = this.resting ? -1 : 0;
      }
    }
    if (this.dry >= 0) this.dry += out.length - i;
    // Nothing to play. Fade rather than stop dead, which clicks.
    for (; i < out.length; i++) out[i] = this.lastSample = Math.abs(this.lastSample) < 1e-6 ? 0 : this.lastSample * 0.85;
  }

  /** Every half minute without running dry: hold less if some was never needed. */
  review(samples) {
    if (this.held < this.lowest) this.lowest = this.held;
    this.windowLeft -= samples;
    if (this.windowLeft > 0) return;
    const extra = this.target - this.base;
    if (extra > 0 && this.lowest > 2 * this.frame) {
      this.target -= Math.min(extra, this.lowest - this.frame, Math.max(this.frame, extra / 10));
    }
    this.windowLeft = this.window;
    this.lowest = Infinity;
  }
}

/**
 * Low-latency playback of RX Opus or PCM16 frames.
 *
 * Frames arrive bursty - the server channel is 48 frames deep and the WebSocket
 * delivers in clumps - so the worklet holds some back (see JitterBuffer). Too
 * little, and a clump or a pause puts a phase discontinuity into the waveform.
 * Speech hides that; a steady CW tone turns it into warble.
 *
 * It starts by holding up to 60 ms, with 40 ms before the first sound. An app
 * whose sound card hands over bigger clumps (IWC's WinMM capture gives 50 ms at
 * a time) passes its own starting sizes.
 */
export class AudioPlayback {
  /**
   * @param {{ maxFrames?: number, prefillFrames?: number }} [jitter] starting sizes, in 10 ms frames
   * @param {AudioContext} [context] a 48 kHz output the page made when it was tapped; stop() closes it
   */
  constructor({ maxFrames = 6, prefillFrames = 4 } = {}, context = null) {
    this._ctx = context;
    this._worklet = null;
    this._analyser = null;
    this._freqBuf = null;
    this._decoder = null;
    this._codec = 'pcm16';
    this._muted = false;
    /** Most held to begin with (6 × 10 ms frames by default); the buffer then adjusts itself. */
    this._maxQueueFrames = maxFrames;
    /** Frames to accumulate before playback starts, and after a dry spell. */
    this._prefillFrames = prefillFrames;
  }

  get muted() { return this._muted; }
  set muted(v) {
    this._muted = !!v;
    if (this._muted) this._worklet?.port.postMessage('rest');
  }

  /**
   * Live FFT magnitude bins for the filter-scope display, or null when
   * muted / not started (caller should fall back to decorative bars).
   * @returns {{ data: Uint8Array, sampleRate: number, fftSize: number } | null}
   */
  getSpectrum() {
    if (!this._analyser || !this._freqBuf || this._muted) return null;
    this._analyser.getByteFrequencyData(this._freqBuf);
    return {
      data: this._freqBuf,
      sampleRate: this._ctx.sampleRate,
      fftSize: this._analyser.fftSize
    };
  }

  async start(codec) {
    this._codec = codec || 'pcm16';
    // Prefer low output latency when the browser supports it.
    this._ctx ??= new AudioContext({
      sampleRate: SAMPLE_RATE,
      latencyHint: 'interactive'
    });

    if (this._codec === 'opus' && supportsWebCodecsOpus()) {
      try {
        await this._startOpusDecoder();
      } catch (e) {
        console.warn('Opus decode unavailable', e);
        this._codec = 'pcm16';
      }
    }

    const sizes = {
      maxFrames: this._maxQueueFrames,
      prefillFrames: this._prefillFrames,
      frame: FRAME_SAMPLES,
      rate: SAMPLE_RATE
    };
    const processorCode = `
      const JitterBuffer = ${JitterBuffer.toString()};
      class YwcPlaybackProcessor extends AudioWorkletProcessor {
        constructor() {
          super();
          this.buffer = new JitterBuffer(${JSON.stringify(sizes)});
          this.port.onmessage = (ev) => {
            if (ev.data === 'rest') this.buffer.rest();
            else if (ev.data && ev.data.length) this.buffer.push(ev.data);
          };
        }
        process(inputs, outputs) {
          const out = outputs[0][0];
          if (out) this.buffer.read(out);
          return true;
        }
      }
      registerProcessor('ywc-playback', YwcPlaybackProcessor);
    `;
    const blob = new Blob([processorCode], { type: 'application/javascript' });
    const url = URL.createObjectURL(blob);
    await this._ctx.audioWorklet.addModule(url);
    URL.revokeObjectURL(url);

    this._worklet = new AudioWorkletNode(this._ctx, 'ywc-playback');
    // Analyser sits on the playback path so filter-scope can show real RX spectrum.
    this._analyser = this._ctx.createAnalyser();
    Object.assign(this._analyser, RX_ANALYSER);
    this._freqBuf = new Uint8Array(this._analyser.frequencyBinCount);
    this._worklet.connect(this._analyser);
    this._analyser.connect(this._ctx.destination);
    if (this._ctx.state === 'suspended') await this._ctx.resume();
  }

  async _startOpusDecoder() {
    this._decoder = new AudioDecoder({
      output: (audioData) => {
        const frames = audioData.numberOfFrames;
        const buf = new Float32Array(frames);
        audioData.copyTo(buf, { planeIndex: 0 });
        audioData.close();
        this._enqueue(buf);
      },
      error: (e) => console.warn('AudioDecoder error', e)
    });
    this._decoder.configure({
      codec: 'opus',
      sampleRate: SAMPLE_RATE,
      numberOfChannels: 1
    });
  }

  handlePacket(type, payload) {
    if (this._muted) return;

    if (type === MSG_PCM_RX) {
      this._enqueue(pcm16ToFloat(payload));
      return;
    }

    if (type === MSG_OPUS_RX && this._decoder) {
      const chunk = new EncodedAudioChunk({
        type: 'key',
        timestamp: performance.now() * 1000,
        data: payload
      });
      try { this._decoder.decode(chunk); }
      catch (e) { console.warn('decode failed', e); }
    }
  }

  _enqueue(float32) {
    if (!this._worklet) return;
    // Transfer ownership to the worklet (zero-copy).
    this._worklet.port.postMessage(float32, [float32.buffer]);
  }

  async stop() {
    try { this._decoder?.close(); } catch { /* ignore */ }
    this._decoder = null;
    try { this._worklet?.disconnect(); } catch { /* ignore */ }
    try { this._analyser?.disconnect(); } catch { /* ignore */ }
    try { await this._ctx?.close(); } catch { /* ignore */ }
    this._ctx = null;
    this._worklet = null;
    this._analyser = null;
    this._freqBuf = null;
  }
}
