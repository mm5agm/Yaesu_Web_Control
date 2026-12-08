// Yaesu Web Control – Spectrum Processor
//
// Implements the SDR-style DSP pipeline from the spectrum redesign design
// document:
//
//   5.1 Compute FFT
//   5.2 Apply window function (Hann)
//   5.3 Apply continuous pre-dB gain G
//   5.4 Convert magnitudes to dB
//   5.5 Subtract reference level
//   5.6 Clamp to display range
//   5.7 Apply averaging / smoothing (EMA)
//
// One instance per spectrum panel (per VFO). The instance carries the EMA
// state across frames; create once per device, call ComputeSpectrum on each
// new IQ buffer.

using MathNet.Numerics.IntegralTransforms;
using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    internal sealed class SpectrumProcessor
    {
        // Hann window cache — pure function of fftSize, shared across instances.
        private static readonly Dictionary<int, float[]> _hannWindowCache = new();

        // ── DSP configuration (mutable; read every frame) ────────────────────

        /// <summary>Linear gain applied to FFT magnitudes BEFORE log conversion (design doc §4.1).</summary>
        public float GainLinear { get; set; } = 1.0f;

        /// <summary>dB subtracted from each bin AFTER log conversion (design doc §4.2).</summary>
        public float RefLevelDb { get; set; } = 0.0f;

        /// <summary>Lower display clamp (dB). Bins below this are pinned to this floor.</summary>
        public float DbFloor { get; set; } = -120f;

        /// <summary>Upper display clamp (dB). Bins above this are pinned to this ceiling.</summary>
        public float DbCeiling { get; set; } = 0f;

        /// <summary>
        /// Time constant of the power average, in seconds (0 = latest frame only).
        /// </summary>
        public double AverageSeconds { get => _averager.TimeConstantSeconds; set => _averager.TimeConstantSeconds = Math.Max(0, value); }

        private readonly SpectrumAverager _averager = new(0.1);

        // Per-frame weight for the running DC estimate (see ComputeSpectrum).
        // Frames arrive at sampleRate/fftSize, so at the narrowest span
        // (62.5 kHz, 1024-point) that is ~61 frames/s and 0.005 gives a time
        // constant near 3 seconds — a notch roughly 0.3 Hz wide. Wider spans
        // converge faster, which is harmless: there the residual DC already
        // sits below the per-bin noise floor.
        private const float DcAlpha = 0.005f;
        private double      _dcI, _dcQ;
        private long        _dcFrames;

        // FFT scratch buffer, sized on first use (see AddFrame).
        private MathNet.Numerics.Complex32[]? _complex;
        private float[]? _power;

        /// <summary>
        /// Run one IQ window through DC blocker, Hann window and FFT, and add its
        /// linear power to the time-weighted average.
        /// </summary>
        /// <param name="iqSamples">(I, Q) interleaved floats, length ≥ fftSize × 2.</param>
        /// <param name="fftSize">Power of two.</param>
        /// <param name="dtSeconds">How far this frame advances the stream: the hop, divided by the sample rate.</param>
        public void AddFrame(float[] iqSamples, int fftSize, double dtSeconds)
        {
            float[] window  = GetHannWindow(fftSize);

            // Reused across frames: at a 16k-point FFT run 30 times a second
            // (the software-zoom shape) a fresh buffer per frame is ~4 MB/s
            // of garbage for nothing. Only the streaming thread calls this.
            var complex = _complex;
            if (complex is null || complex.Length != fftSize)
                _complex = complex = new MathNet.Numerics.Complex32[fftSize];
            var power = _power;
            if (power is null || power.Length != fftSize)
                _power = power = new float[fftSize];

            // 5.2a DC blocker.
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
            for (int i = 0; i < fftSize; i++)
            {
                sumI += iqSamples[i * 2];
                sumQ += iqSamples[i * 2 + 1];
            }
            double meanI = sumI / fftSize;
            double meanQ = sumQ / fftSize;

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

            // 5.2 windowing + load IQ into complex buffer.
            for (int i = 0; i < fftSize; i++)
            {
                float w = window[i];
                complex[i] = new MathNet.Numerics.Complex32(
                    (iqSamples[i * 2]     - dcI) * w,
                    (iqSamples[i * 2 + 1] - dcQ) * w);
            }

            // 5.1 forward FFT. AsymmetricScaling = we normalise manually below
            // so 0 dB = full-scale signal.
            Fourier.Forward(complex, FourierOptions.AsymmetricScaling);

            // FFT-shifted linear power (bin 0 = -SR/2, last = +SR/2).
            float invN2 = 1.0f / ((float)fftSize * fftSize);
            int half = fftSize / 2;
            for (int i = 0; i < half; i++)
            {
                int s = i + half;
                float rS = complex[s].Real, iS = complex[s].Imaginary;
                float r0 = complex[i].Real, i0 = complex[i].Imaginary;
                power[i] = (rS * rS + iS * iS) * invN2;
                power[s] = (r0 * r0 + i0 * i0) * invN2;
            }

            _averager.Add(power, dtSeconds);
        }

        /// <summary>Averaged spectrum in dB (-SR/2 to +SR/2), or null before the first frame.</summary>
        public float[]? SnapshotDb()
        {
            var avg = _averager.Average;
            if (avg is null) return null;

            var   bins  = new float[avg.Length];
            float g2    = GainLinear * GainLinear;
            float refDb = RefLevelDb;
            float lo    = DbFloor;
            float hi    = DbCeiling;
            for (int i = 0; i < bins.Length; i++)
            {
                float db = 10.0f * MathF.Log10(avg[i] * g2 + 1e-20f) - refDb;
                bins[i] = db < lo ? lo : db > hi ? hi : db;
            }
            return bins;
        }

        /// <summary>The running DC estimate currently being subtracted, so
        /// SpectrumProbe can measure the stream the display actually sees
        /// rather than the raw one.</summary>
        public (float I, float Q) DcEstimate => ((float)_dcI, (float)_dcQ);

        public void ResetSmoothing() => _averager.Reset();

        // ── Private helpers ──────────────────────────────────────────────────

        private static float[] GetHannWindow(int size)
        {
            if (_hannWindowCache.TryGetValue(size, out float[]? cached))
                return cached;

            var window = new float[size];
            float denom = size - 1;
            for (int i = 0; i < size; i++)
                window[i] = 0.5f * (1.0f - MathF.Cos(2.0f * MathF.PI * i / denom));

            _hannWindowCache[size] = window;
            return window;
        }
    }
}
