// Ported to C# from the Python example in deepcw-engine
// (https://github.com/e04/deepcw-engine), MIT License, Copyright (c) 2026 e04.
// See THIRD-PARTY-NOTICES.md.

using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// Runs the DeepCW model over live audio. Once a second it looks at up to
    /// the last 12 seconds and hands back the characters that are settled, which
    /// puts the text two to three seconds behind the signal.
    ///
    /// This is the bare decoder: on an empty band it makes up letters. Put
    /// <see cref="DeepCwGuard"/> between it and anything an operator will read.
    ///
    /// Not thread-safe. The call that completes a second of audio runs the
    /// model, so never call it on an audio callback.
    /// </summary>
    public sealed class DeepCwDecoder : IDeepCwDecoder
    {
        private const double NoiseMinRelativeToPeak = 1e-3;
        private const double NoiseMin = 1e-5;
        private const int FirstLookSamples = 2 * AudioTo3200.OutputRate;
        private const int StepSamples = AudioTo3200.OutputRate;

        private readonly DeepCwMetadata _meta;
        private readonly InferenceSession _session;
        private readonly int _inputRate;
        private double _pitchHz;
        private readonly float[] _cos, _sin;       // windowed, bins x fft length

        private AudioTo3200 _resampler;
        private PosteriorStitcher _stitcher;
        private SlowSpacing _spacing = new();
        private readonly List<float> _audio = new();
        private int _audioBase, _nextLook = FirstLookSamples;

        /// <param name="modelPath">model.onnx, with model.onnx.json beside it.</param>
        public DeepCwDecoder(string modelPath, int inputSampleRate, double pitchHz)
        {
            _meta = DeepCwMetadata.Load(modelPath + ".json");

            // One thread: it needs a few per cent of one core, and must not
            // crowd the radio and audio work on a small computer.
            using var options = new SessionOptions { IntraOpNumThreads = 1, InterOpNumThreads = 1 };
            _session = new InferenceSession(modelPath, options);

            _inputRate = inputSampleRate;
            _pitchHz   = pitchHz;
            _resampler = new AudioTo3200(inputSampleRate, pitchHz);
            _stitcher  = new PosteriorStitcher(_meta);

            int n = _meta.FftLength;
            _cos = new float[_meta.Bins * n];
            _sin = new float[_meta.Bins * n];
            for (int b = 0; b < _meta.Bins; b++)
                for (int i = 0; i < n; i++)
                {
                    double window = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / n);
                    double angle  = 2.0 * Math.PI * ((long)(b + _meta.FirstBin) * i % n) / n;
                    _cos[b * n + i] = (float)(window * Math.Cos(angle));
                    _sin[b * n + i] = (float)(window * Math.Sin(angle));
                }
        }

        /// <summary>Feed audio; returns any characters that are now settled.</summary>
        public IReadOnlyList<DeepCwCharacter> Process(ReadOnlySpan<float> samples)
        {
            _resampler.Process(samples, _audio);
            if (_audioBase + _audio.Count <= _nextLook) return Array.Empty<DeepCwCharacter>();

            var output = new List<DeepCwCharacter>();
            while (_audioBase + _audio.Count > _nextLook)
            {
                RunWindow(_stitcher.WindowStartFrame(_nextLook), _nextLook, false, output);
                _nextLook += StepSamples;
                int keepFrom = Math.Min(_stitcher.ContextStartFrame * _stitcher.Hop, _audioBase + _audio.Count);
                if (keepFrom > _audioBase) { _audio.RemoveRange(0, keepFrom - _audioBase); _audioBase = keepFrom; }
            }
            _spacing.Fix(output);
            return output;
        }

        /// <summary>
        /// Hand back what is left and start afresh, when listening stops or the
        /// operator's pitch changes.
        /// </summary>
        public IReadOnlyList<DeepCwCharacter> Flush(double? newPitchHz = null)
        {
            var output = new List<DeepCwCharacter>();
            for (bool final = false; !final;)
            {
                int start = _stitcher.ContextStartFrame;
                int end   = Math.Min(_audioBase + _audio.Count, start * _stitcher.Hop + _stitcher.MaxSegmentSamples);
                final = end >= _audioBase + _audio.Count;
                RunWindow(start, end, final, output);
            }
            _spacing.Fix(output);
            _spacing = new SlowSpacing();
            _audio.Clear();
            _audioBase = 0;
            _nextLook  = FirstLookSamples;
            _pitchHz   = newPitchHz ?? _pitchHz;
            _resampler = new AudioTo3200(_inputRate, _pitchHz);
            _stitcher  = new PosteriorStitcher(_meta);
            return output;
        }

        public void Dispose() => _session.Dispose();

        private void RunWindow(int startFrame, int endSample, bool final, List<DeepCwCharacter> output)
        {
            int from = startFrame * _stitcher.Hop - _audioBase;
            int length = endSample - _audioBase - from;
            if (length < _meta.FftLength)
            {
                _stitcher.AddWindow(startFrame, default, final);
            }
            else
            {
                var audio = new float[length];
                _audio.CopyTo(from, audio, 0, length);
                var input = Spectrogram(audio, out int frames);
                var tensor = new DenseTensor<float>(input, new[] { 1, 1, frames, _meta.Bins });
                using var results = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(_meta.InputName, tensor) },
                                                 new[] { _meta.OutputName });
                _stitcher.AddWindow(startFrame, results[0].AsEnumerable<float>().ToArray(), final);
            }
            _stitcher.Take(final, output);
        }

        // Strength of each of the model's tones every 15 ms, scaled by the noise.
        private float[] Spectrogram(float[] audio, out int frames)
        {
            int n = _meta.FftLength, half = n / 2, bins = _meta.Bins;
            var padded = new float[audio.Length + n];
            audio.CopyTo(padded, half);
            for (int i = 1; i <= half; i++)
            {
                padded[half - i] = audio[i];
                padded[half + audio.Length - 1 + i] = audio[audio.Length - 1 - i];
            }

            frames = 1 + (padded.Length - n) / _meta.HopLength;
            var mag = new float[frames * bins];
            for (int f = 0; f < frames; f++)
            {
                var frame = padded.AsSpan(f * _meta.HopLength, n);
                for (int b = 0; b < bins; b++)
                {
                    float re = System.Numerics.Tensors.TensorPrimitives.Dot(frame, _cos.AsSpan(b * n, n));
                    float im = System.Numerics.Tensors.TensorPrimitives.Dot(frame, _sin.AsSpan(b * n, n));
                    mag[f * bins + b] = MathF.Sqrt(re * re + im * im);
                }
            }

            var sorted = (float[])mag.Clone();
            Array.Sort(sorted);
            double q = _meta.NoiseQuantile;
            double noise = Math.Max(NoiseMin, Math.Max(
                sorted[(int)(q * (sorted.Length - 1))] / Math.Sqrt(-2.0 * Math.Log(1.0 - q)),
                sorted[^1] * NoiseMinRelativeToPeak));
            for (int i = 0; i < mag.Length; i++) mag[i] = MathF.Log(1f + mag[i] / (float)noise);
            return mag;
        }
    }
}
