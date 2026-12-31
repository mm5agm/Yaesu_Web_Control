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
 * Low-latency playback of RX Opus or PCM16 frames.
 *
 * The worklet is a jitter buffer. Frames arrive bursty - the server channel is
 * 48 frames deep and the WebSocket delivers in clumps - so the buffer has to
 * absorb a burst rather than throw one away. It used to hold 3 frames (30 ms),
 * which meant any burst of four deleted 10 ms of audio and any momentary
 * starvation spliced in silence. Both put a phase discontinuity into the
 * waveform. Speech hides that; a steady CW tone turns it into warble.
 *
 * So: hold up to 60 ms, and prime 40 ms before starting, re-priming after a
 * dry spell so a starved buffer splices once instead of on every render
 * quantum. Sixty is enough to ride out host load while the main window
 * navigates, without adding delay the operator can hear.
 *
 * Those are the defaults. An app whose sound card hands over bigger clumps
 * (IWC's WinMM capture gives 50 ms at a time) passes its own sizes.
 */
export class AudioPlayback {
  /** @param {{ maxFrames?: number, prefillFrames?: number }} [jitter] in 10 ms frames */
  constructor({ maxFrames = 6, prefillFrames = 4 } = {}) {
    this._ctx = null;
    this._worklet = null;
    this._analyser = null;
    this._freqBuf = null;
    this._decoder = null;
    this._codec = 'pcm16';
    this._muted = false;
    /** Jitter buffer (6 × 10 ms frames by default) - absorbs host load while navigating. */
    this._maxQueueFrames = maxFrames;
    /** Frames to accumulate before playback starts, and after a dry spell. */
    this._prefillFrames = prefillFrames;
  }

  get muted() { return this._muted; }
  set muted(v) { this._muted = !!v; }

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
    this._ctx = new AudioContext({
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

    const maxFrames = this._maxQueueFrames;
    const prefillFrames = this._prefillFrames;
    const processorCode = `
      class YwcPlaybackProcessor extends AudioWorkletProcessor {
        constructor() {
          super();
          this.queue = [];
          this.offset = 0;
          this.maxFrames = ${maxFrames};
          this.prefillFrames = ${prefillFrames};
          this.priming = true;
          this.lastSample = 0;
          this.port.onmessage = (ev) => {
            if (!ev.data || !ev.data.length) return;
            this.queue.push(ev.data);
            while (this.queue.length > this.maxFrames) {
              this.queue.shift();
              this.offset = 0;
            }
            if (this.priming && this.queue.length >= this.prefillFrames) {
              this.priming = false;
            }
          };
        }
        process(inputs, outputs) {
          const out = outputs[0][0];
          if (!out) return true;
          if (this.priming) { out.fill(0); return true; }
          let i = 0;
          while (i < out.length) {
            if (!this.queue.length) {
              // Ran dry. Decay to silence rather than cutting to hard zero -
              // a step to 0 mid-waveform clicks. Then refill before playing
              // again, so the gap costs one splice rather than one per render
              // quantum until frames return.
              for (; i < out.length; i++) {
                this.lastSample *= 0.85;
                out[i] = this.lastSample;
              }
              this.priming = true;
              break;
            }
            const cur = this.queue[0];
            const avail = cur.length - this.offset;
            const need = out.length - i;
            const take = Math.min(avail, need);
            out.set(cur.subarray(this.offset, this.offset + take), i);
            this.lastSample = out[i + take - 1];
            i += take;
            this.offset += take;
            if (this.offset >= cur.length) {
              this.queue.shift();
              this.offset = 0;
            }
          }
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
