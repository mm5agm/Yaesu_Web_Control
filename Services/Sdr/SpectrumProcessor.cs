// Yaesu Web Control – Spectrum Processor
//
// SDR-style DSP pipeline, per spectrum panel (one instance per VFO):
//
//   every FFT frame (AddFrame): DC blocker, window, FFT, time-weighted power average
//
//   every frame sent (SnapshotDb): gain, dB, reference level, clamp

using System.Numerics;
using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    internal sealed class SpectrumProcessor
    {
        // ── DSP configuration (mutable; read every frame) ────────────────────

        /// <summary>Linear gain applied to FFT magnitudes BEFORE log conversion (design doc §4.1).</summary>
        public float GainLinear { get; set; } = 1.0f;

        /// <summary>dB subtracted from each bin AFTER log conversion (design doc §4.2).</summary>
        public float RefLevelDb { get; set; } = 0.0f;

        /// <summary>Lower display clamp (dB). Bins below this are pinned to this floor.</summary>
        public float DbFloor { get; set; } = -120f;

        /// <summary>Upper display clamp (dB). Bins above this are pinned to this ceiling.</summary>
        public float DbCeiling { get; set; } = 0f;

        /// <summary>Window for the next frames. Written by the control thread.</summary>
        public SpectrumWindowKind Window
        {
            get => _windowKind;
            set { if (value != _windowKind) { _windowKind = value; _averager.Reset(); } }
        }
        private volatile SpectrumWindowKind _windowKind = SpectrumWindowKind.Hann;

        /// <summary>
        /// Time constant of the power average, in seconds (0 = latest frame only).
        /// </summary>
        public double AverageSeconds { get => _averager.TimeConstantSeconds; set => _averager.TimeConstantSeconds = Math.Max(0, value); }

        private readonly SpectrumAverager _averager = new(0.1);

        // Per-frame weight for the running DC estimate (see AddFrame).
        // Frames arrive at sampleRate/hop, so at the narrowest span
        // (62.5 kHz, 1024-point) that is ~61 frames/s and 0.005 gives a time
        // constant near 3 seconds — a notch roughly 0.3 Hz wide. Wider spans
        // converge faster, which is harmless: there the residual DC already
        // sits below the per-bin noise floor.
        private const float DcAlpha = 0.005f;
        private double      _dcI, _dcQ;
        private long        _dcFrames;

        // Scratch buffers, sized on first use.
        private FloatFft? _fft;
        private float[]? _re, _im;
        private float[]? _power;
        private float[]? _window;
        private SpectrumWindowKind _windowFor;
        private int _windowSize;

        /// <summary>Spurs removed from the displayed spectrum; the caller's IQ is not edited.</summary>
        public SpurFilter? Spurs { get; set; }

        /// <summary>
        /// Run one IQ window through DC blocker, window and FFT, and add its
        /// power to the average.
        /// </summary>
        /// <param name="iqSamples">(I, Q) interleaved floats, length ≥ fftSize × 2.</param>
        /// <param name="fftSize">Power of two.</param>
        /// <param name="dtSeconds">How far this frame advances the stream: the hop, divided by the sample rate.</param>
        /// <param name="startSample">Index in the stream of the frame's first sample (reserved).</param>
        /// <param name="visibleLoHz">Lower edge of what is shown, from the tuned centre (spur filtering only).</param>
        /// <param name="visibleHiHz">Upper edge.</param>
        public void AddFrame(float[] iqSamples, int fftSize, double dtSeconds, long startSample = 0,
                             double visibleLoHz = double.NegativeInfinity, double visibleHiHz = double.PositiveInfinity)
        {
            var kind = _windowKind;
            if (_window is null || _windowSize != fftSize || _windowFor != kind)
            {
                _window     = SpectrumWindow.Create(kind, fftSize);
                _windowSize = fftSize;
                _windowFor  = kind;
            }
            float[] window = _window;

            // Reused across frames: at a 16k-point FFT run 30 times a second
            // (the software-zoom shape) a fresh buffer per frame is ~4 MB/s
            // of garbage for nothing. Only the streaming thread calls this.
            var fft = _fft;
            if (fft is null || fft.Size != fftSize)
            {
                _fft = fft = new FloatFft(fftSize);
                _re = new float[fftSize];
                _im = new float[fftSize];
            }
            float[] re = _re!, im = _im!;
            var power = _power;
            if (power is null || power.Length != fftSize)
                _power = power = new float[fftSize];

            //
            // Low-IF tuning moves the tuner's own DC offset out of the
            // displayed span, which removed the large spike — measured at
            // 46.9 dB above the noise floor with ifType=0 and gone with
            // ifType=450. What survives is a small constant offset added
            // downstream of the API's down-converter: about -93 dBFS, still
            // ~8 dB above the floor at 61 Hz resolution, and unchanged when the
            // SDR is retuned 10 kHz — which is what proves it is generated
            // internally rather than being a carrier at the tuned frequency.
            //
            // It is cancelled by subtracting a long-running average of the IQ
            // stream, NOT each frame's own mean. Subtracting the frame mean
            // would notch out whatever sits exactly at the tuned frequency —
            // precisely the signal the user is listening to. A running average
            // only cancels what stays constant in amplitude and phase over
            // seconds; a real carrier drifts against the SDR's own LO and
            // averages to nothing long before it is touched.
            double sumI = 0, sumQ = 0;
            int idx = 0;
            if (Vector.IsHardwareAccelerated && fftSize >= Vector<float>.Count)
            {
                int vCount = Vector<float>.Count;
                var vSumEven = Vector<float>.Zero;
                var vSumOdd  = Vector<float>.Zero;
                int limit = (fftSize * 2) - vCount * 2;
                for (; idx <= limit; idx += vCount * 2)
                {
                    vSumEven += new Vector<float>(iqSamples, idx);
                    vSumOdd  += new Vector<float>(iqSamples, idx + vCount);
                }
                for (int k = 0; k < vCount; k += 2)
                {
                    sumI += vSumEven[k] + vSumOdd[k];
                    sumQ += vSumEven[k + 1] + vSumOdd[k + 1];
                }
            }
            for (; idx < fftSize * 2; idx += 2)
            {
                sumI += iqSamples[idx];
                sumQ += iqSamples[idx + 1];
            }
            double meanI = sumI / fftSize;
            double meanQ = sumQ / fftSize;
            // One NaN or infinity would stay in the averages for good.
            if (!double.IsFinite(meanI) || !double.IsFinite(meanQ)) return;

            // Cumulative mean while the estimate is young, easing into the
            // fixed-alpha EMA once 1/n drops below it. Seeding from a single
            // first frame instead was measurably wrong: a start-up frame can be
            // partial or transient, and subtracting a bad constant ADDS a DC
            // component — it took the centre bin from 8.3 dB to 15.0 dB above
            // the floor, worse than doing nothing, for the several seconds the
            // slow average needed to walk it back.
            double a = Math.Max(1.0 / (_dcFrames + 1), DcAlpha);
            _dcFrames++;
            _dcI += a * (meanI - _dcI);
            _dcQ += a * (meanQ - _dcQ);

            float dcI = (float)_dcI;
            float dcQ = (float)_dcQ;

            // Window into bit-reversed order, so the FFT needs no swap pass.
            int[] rev = fft.BitReverse;
            for (int i = 0; i < fftSize; i++)
            {
                float w = window[i];
                int j = rev[i];
                re[j] = (iqSamples[i * 2]     - dcI) * w;
                im[j] = (iqSamples[i * 2 + 1] - dcQ) * w;
            }

            fft.ForwardPermuted(re, im);

            var spurs = Spurs;
            if (spurs is { Active: true })
                spurs.SuppressSpectrum(re, im, fftSize, kind, visibleLoHz, visibleHiHz);

            // FFT-shifted power.
            float invN2 = 1.0f / ((float)fftSize * fftSize);
            int half = fftSize / 2;
            int pi = 0;
            if (Vector.IsHardwareAccelerated && half >= Vector<float>.Count)
            {
                int vCount = Vector<float>.Count;
                var vInv = new Vector<float>(invN2);
                for (; pi <= half - vCount; pi += vCount)
                {
                    int s = pi + half;
                    var rS = new Vector<float>(re, s);
                    var iS = new Vector<float>(im, s);
                    ((rS * rS + iS * iS) * vInv).CopyTo(power, pi);

                    var r0 = new Vector<float>(re, pi);
                    var i0 = new Vector<float>(im, pi);
                    ((r0 * r0 + i0 * i0) * vInv).CopyTo(power, s);
                }
            }
            for (; pi < half; pi++)
            {
                int s = pi + half;
                power[pi] = (re[s] * re[s] + im[s] * im[s]) * invN2;
                power[s]  = (re[pi] * re[pi] + im[pi] * im[pi]) * invN2;
            }

            _averager.Add(power, dtSeconds);
        }

        /// <summary>Averaged spectrum in dB (-SR/2 to +SR/2), or null before the first frame.</summary>
        public float[]? SnapshotDb()
        {
            var avg = _averager.Average;
            if (avg is null) return null;
            var bins = new float[avg.Length];
            SnapshotDbInto(avg, bins);
            return bins;
        }

        /// <summary>
        /// Writes the averaged spectrum in dB into a caller-owned buffer (resized if needed)
        /// so the streaming loop avoids per-frame LOH allocations. Returns null before the first frame.
        /// </summary>
        public float[]? SnapshotDb(ref float[]? reusable)
        {
            var avg = _averager.Average;
            if (avg is null) return null;
            if (reusable is null || reusable.Length != avg.Length)
                reusable = new float[avg.Length];
            SnapshotDbInto(avg, reusable);
            return reusable;
        }

        private void SnapshotDbInto(float[] avg, float[] bins)
        {
            float g2    = GainLinear * GainLinear;
            float refDb = RefLevelDb;
            float lo    = DbFloor;
            float hi    = DbCeiling;
            for (int i = 0; i < bins.Length; i++)
            {
                float db = 10.0f * MathF.Log10(avg[i] * g2 + 1e-20f) - refDb;
                bins[i] = db > lo ? (db < hi ? db : hi) : lo;   // NaN falls to the floor
            }
        }

        /// <summary>The running DC estimate currently being subtracted, so
        /// SpectrumProbe can measure the stream the display actually sees
        /// rather than the raw one.</summary>
        public (float I, float Q) DcEstimate => ((float)_dcI, (float)_dcQ);

        /// <summary>Drop the average. Call after a settings change that moves the
        /// scale so the old levels don't bleed into the new trace. Safe from any thread.</summary>
        public void ResetSmoothing() => _averager.Reset();
    }
}
