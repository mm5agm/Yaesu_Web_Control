// Ported to C# from the Python example in deepcw-engine
// (https://github.com/e04/deepcw-engine), MIT License, Copyright (c) 2026 e04.
// See THIRD-PARTY-NOTICES.md.

namespace RadioWebControl.DeepCw
{
    /// <summary>A character the model read, with where in the audio it was.</summary>
    public readonly record struct DeepCwCharacter(
        char Character, bool SpaceBefore, double StartSeconds, double EndSeconds, double Probability);

    /// <summary>
    /// The model is run on overlapping windows. This blends what each window
    /// says about the same moment, trusting the middle of a window over its
    /// edges, and releases characters once no later window can change them.
    /// </summary>
    internal sealed class PosteriorStitcher
    {
        private const double MaxSegmentSeconds   = 12.0;
        private const double LeftContextSeconds  = 4.0;
        private const double FreezeGuardSeconds  = 2.0;
        private const double LeftRampSeconds     = 2.0;
        private const double RightRampSeconds    = 1.0;
        private const int    WordBoundaryHops    = 134;
        private const float  MinViewWeight       = 1e-3f;
        private const float  UncoveredLogProb    = -30f;

        private enum Previous { None, Char, Space }

        private readonly DeepCwMetadata _meta;
        private readonly int _classes, _blank, _space;
        private readonly int _leftContextFrames, _freezeGuardFrames, _wordBoundaryFrames;
        private readonly double _framesPerSecond;

        private readonly List<float[]> _sums = new();
        private readonly List<float> _weights = new();
        private int _rowBase, _coveredEnd, _frozenEnd, _committedEnd;
        private Previous _previous = Previous.None;
        private int _blankFrames;
        private bool _hasCommitted;

        public PosteriorStitcher(DeepCwMetadata meta)
        {
            _meta    = meta;
            _classes = meta.ClassCount;
            _blank   = meta.BlankIndex;
            _space   = meta.Chars.IndexOf(' ');
            Hop      = meta.HopLength * meta.OutputTimeStride;
            _framesPerSecond    = (double)meta.SampleRate / Hop;
            MaxSegmentSamples   = (int)(MaxSegmentSeconds * meta.SampleRate);
            _leftContextFrames  = (int)Math.Round(LeftContextSeconds * _framesPerSecond);
            _freezeGuardFrames  = (int)Math.Round(FreezeGuardSeconds * _framesPerSecond);
            _wordBoundaryFrames = (int)Math.Ceiling(WordBoundaryHops / (double)meta.OutputTimeStride);
        }

        public int Hop { get; }
        public int MaxSegmentSamples { get; }
        public int ContextStartFrame => Math.Max(0, _frozenEnd - _leftContextFrames);

        public int WindowStartFrame(int endSample)
            => Math.Max(ContextStartFrame, (int)Math.Ceiling((endSample - MaxSegmentSamples) / (double)Hop));

        /// <summary>Add one window's output: frames x classes, row by row.</summary>
        public void AddWindow(int startFrame, ReadOnlySpan<float> logits, bool isFinal)
        {
            int count = logits.Length / _classes;
            if (count <= 0)
            {
                if (isFinal) _frozenEnd = _coveredEnd;
                return;
            }

            int end = startFrame + count;
            while (_rowBase + _weights.Count < end) { _sums.Add(new float[_classes]); _weights.Add(0f); }

            var logProbs = DilatedLogProbs(logits, count);
            for (int f = Math.Max(0, _frozenEnd - startFrame); f < count; f++)
            {
                double left  = startFrame == 0 ? 1.0 : SmoothStep(f / _framesPerSecond / LeftRampSeconds);
                double right = isFinal         ? 1.0 : SmoothStep((count - 1 - f) / _framesPerSecond / RightRampSeconds);
                float weight = Math.Max(MinViewWeight, (float)(left * right));
                int   row    = startFrame + f - _rowBase;
                if (row < 0) continue;
                var sum = _sums[row];
                for (int c = 0; c < _classes; c++) sum[c] += weight * logProbs[f * _classes + c];
                _weights[row] += weight;
            }

            _coveredEnd = Math.Max(_coveredEnd, end);
            _frozenEnd  = isFinal ? _coveredEnd : Math.Max(_frozenEnd, end - _freezeGuardFrames);
        }

        /// <summary>The characters that are now settled.</summary>
        public void Take(bool final, List<DeepCwCharacter> output)
        {
            int start = _committedEnd;
            int count = _coveredEnd - start;
            if (count <= 0) return;

            var scores = ReadScores(start, count);
            var argmax = new int[count];
            for (int f = 0; f < count; f++)
            {
                int best = 0;
                for (int c = 1; c < _classes; c++) if (scores[f][c] > scores[f][best]) best = c;
                argmax[f] = best;
            }
            var spans = Greedy(argmax);

            double limit = final ? double.PositiveInfinity : _frozenEnd;
            int committed = 0;
            for (int i = 0; i < spans.Count; i++)
            {
                if (start + spans[i].End + 1 >= limit) break;
                if (spans[i].Symbol != _space) committed = i + 1;
            }

            if (committed > 0)
            {
                bool space = !_hasCommitted || _previous == Previous.Space;
                for (int i = 0; i < committed; i++)
                {
                    var s = spans[i];
                    if (s.Symbol == _space) { space = true; continue; }
                    float best = float.MinValue;
                    for (int f = s.Start; f <= s.End; f++) best = Math.Max(best, scores[f][s.Symbol]);
                    output.Add(new DeepCwCharacter(_meta.Chars[s.Symbol], space,
                        (start + s.Start) / _framesPerSecond, (start + s.End + 1) / _framesPerSecond, Math.Exp(best)));
                    space = false;
                }
                _hasCommitted = true;
                _committedEnd = start + spans[committed - 1].End + 1;
                _previous     = Previous.Char;
                _blankFrames  = 0;
            }

            int release = final ? _coveredEnd : _frozenEnd;
            for (int i = committed; i < spans.Count; i++)
                if (spans[i].Symbol != _space) { release = Math.Min(release, start + spans[i].Start); break; }
            release--;

            if (release > _committedEnd)
            {
                for (int f = _committedEnd; f < release; f++)
                {
                    if (argmax[f - start] == _space) { _previous = Previous.Space; _blankFrames = 0; }
                    else _blankFrames++;
                }
                _committedEnd = release;
            }

            int drop = Math.Min(_committedEnd - _rowBase, _weights.Count);
            if (drop > 0) { _sums.RemoveRange(0, drop); _weights.RemoveRange(0, drop); _rowBase += drop; }
        }

        private readonly record struct Span(int Symbol, int Start, int End);

        // Collapse the frame-by-frame best guesses to characters, first turning
        // any long enough blank stretch between two characters into a space.
        private List<Span> Greedy(int[] argmax)
        {
            var idx = (int[])argmax.Clone();
            if (_space >= 0)
            {
                int previous = _previous switch { Previous.Char => -2, Previous.Space => _space, _ => -1 };
                for (int f = 0; f < idx.Length;)
                {
                    if (idx[f] != _blank) { previous = idx[f++]; continue; }
                    int run = f;
                    while (f < idx.Length && idx[f] == _blank) f++;
                    int following = f < idx.Length ? idx[f] : -1;
                    int length    = f - run + (run == 0 ? _blankFrames : 0);
                    if (length >= _wordBoundaryFrames && previous != -1 && previous != _space
                        && following >= 0 && following != _space)
                        Array.Fill(idx, _space, run, f - run);
                }
            }

            var spans = new List<Span>();
            int last = -1;
            for (int f = 0; f < idx.Length; f++)
            {
                int i = idx[f];
                if (i == _blank) { last = -1; continue; }
                if (i == last) { spans[^1] = spans[^1] with { End = f }; continue; }
                last = i;
                spans.Add(new Span(i, f, f));
            }
            return spans;
        }

        private float[][] ReadScores(int start, int count)
        {
            var scores = new float[count][];
            for (int f = 0; f < count; f++)
            {
                int row = start + f - _rowBase;
                var s = scores[f] = new float[_classes];
                float w = _weights[row];
                if (w > 0) for (int c = 0; c < _classes; c++) s[c] = _sums[row][c] / w;
                else { Array.Fill(s, UncoveredLogProb); s[_blank] = 0f; }
            }
            return scores;
        }

        // Each character is allowed one frame either side, so two windows that
        // place it a frame apart still agree.
        private float[] DilatedLogProbs(ReadOnlySpan<float> logits, int count)
        {
            var p = logits.ToArray();
            for (int f = 0; f < count; f++) LogSoftmax(p.AsSpan(f * _classes, _classes));
            var d = (float[])p.Clone();
            for (int f = 0; f < count; f++)
            {
                for (int c = 0; c < _classes; c++)
                {
                    if (c == _blank) continue;
                    int at = f * _classes + c;
                    if (f > 0)         d[at] = Math.Max(d[at], p[at - _classes]);
                    if (f < count - 1) d[at] = Math.Max(d[at], p[at + _classes]);
                }
                LogSoftmax(d.AsSpan(f * _classes, _classes));
            }
            return d;
        }

        private static void LogSoftmax(Span<float> v)
        {
            float peak = float.MinValue;
            foreach (float x in v) peak = Math.Max(peak, x);
            double sum = 0;
            foreach (float x in v) sum += Math.Exp(x - peak);
            float norm = peak + (float)Math.Log(sum);
            for (int i = 0; i < v.Length; i++) v[i] -= norm;
        }

        private static double SmoothStep(double v)
        {
            double t = Math.Clamp(v, 0.0, 1.0);
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
