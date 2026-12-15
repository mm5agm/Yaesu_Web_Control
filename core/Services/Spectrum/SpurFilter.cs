using System;
using System.Collections.Generic;
using System.Linq;

namespace RadioWebControl.Core.Services.Spectrum
{
    /// <summary>How a known spur is taken out of the displayed spectrum.</summary>
    public enum SpurKind : byte
    {
        /// <summary>A narrow steady line: exact window-kernel model subtracted from the complex FFT.</summary>
        Tone = 0,

        /// <summary>Bins replaced with neighbouring floor texture; for unsteady lines such as IQ images.</summary>
        Replace = 1,
    }

    /// <summary>One spur, as a frequency from the tuned centre (negative = below).</summary>
    public readonly record struct SpurLine(double BasebandHz, SpurKind Kind);

    /// <summary>
    /// Removes known narrowband spurs from the complex FFT spectrum before power averaging.
    /// <para>
    /// <see cref="SpurKind.Tone"/> lines are estimated per frame by fitting the exact analytical
    /// DFT kernel of the active cosine-sum window (Hann, Hamming, or 4-term Blackman-Harris) over
    /// the peak and its immediate neighbours, then subtracting that complex kernel across +/-16 bins.
    /// Because the subtraction is coherent in frequency domain, both the main lobe and its window
    /// sidelobes are cancelled with sub-0.001-bin precision while leaving real signals a few bins
    /// away untouched. An exponential-moving-average presence gate and tone-fit coherence check
    /// prevent carving dips into pure noise or wideband signals when a spur is absent.
    /// </para>
    /// <para>
    /// <see cref="SpurKind.Replace"/> lines copy complex bins from the quieter adjacent reference
    /// band so the replaced region matches both the local noise floor and its natural speckle texture
    /// in the panadapter and waterfall.
    /// </para>
    /// <see cref="SetLines"/> is thread-safe and preserves presence state for lines that stay.
    /// </summary>
    public sealed class SpurFilter
    {
        private sealed class LineState
        {
            public double EmaPeak;
            public double EmaFloor;
            public int    Frames;
        }

        private sealed class Plan
        {
            public SpurLine[]  Lines  = Array.Empty<SpurLine>();
            public LineState[] States = Array.Empty<LineState>();
        }

        private static readonly Plan None = new();
        private volatile Plan _plan = None;

        // Lines closer than this are the same line.
        private const double SameLineHz = 1.0;

        // Frequency search half-width around nominal (absorbs crystal ppm and rounding error).
        private const double ToneSearchHz = 80.0;

        // EMA presence gate thresholds (linear power ratio vs quieter-side median floor;
        // pure Rayleigh noise has E[max(3 bins)] / min(medL, medR) ~ 3.1, so 5.0 / 4.0 avoids false dips).
        // The Tone ratio is for a 3-bin search; the peak of K noise bins grows like the harmonic number
        // H(K), so ToneThreshold scales it with the number of bins actually searched.
        private const double TonePresenceRatio    = 5.0;
        private const double ReplacePresenceRatio = 4.0;
        private const double PresenceAlpha        = 0.25;

        // Minimum fraction of +/-2-bin energy explained by a single pure tone kernel.
        private const double MinToneFitR2 = 0.55;

        // Kernel subtraction half-width in bins (covers sidelobes below -75 dB for all 3 windows).
        private const int KernelSubtractHalfBins = 16;

        // Golden-section iterations on delta in [-0.55, +0.55] -> < 0.0001 bin accuracy (> 90 dB cancellation).
        private const int DeltaSearchIterations = 20;

        public SpurFilter(double sampleRateHz)
        {
            if (!(sampleRateHz > 0)) throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
            SampleRateHz = sampleRateHz;
        }

        public double SampleRateHz { get; }

        public bool Active => _plan.Lines.Length > 0;

        public IReadOnlyList<SpurLine> Lines => _plan.Lines;

        /// <summary>Replace the wanted lines; those beyond 45 % of the sample rate are dropped.</summary>
        public void SetLines(IEnumerable<SpurLine> lines)
        {
            var old  = _plan;
            var keep = new List<SpurLine>();
            foreach (var l in lines)
            {
                if (!double.IsFinite(l.BasebandHz) || Math.Abs(l.BasebandHz) > 0.45 * SampleRateHz) continue;
                if (keep.Any(k => k.Kind == l.Kind && Math.Abs(k.BasebandHz - l.BasebandHz) < SameLineHz)) continue;
                keep.Add(l);
            }

            var plan = new Plan
            {
                Lines  = keep.ToArray(),
                States = new LineState[keep.Count],
            };
            for (int i = 0; i < keep.Count; i++)
            {
                int j = Array.FindIndex(old.Lines,
                    o => o.Kind == keep[i].Kind && Math.Abs(o.BasebandHz - keep[i].BasebandHz) < SameLineHz);
                plan.States[i] = j >= 0 ? old.States[j] : new LineState();
            }
            _plan = plan;
        }

        /// <summary>
        /// Suppress configured spurs in place on the unshifted complex FFT output (<paramref name="re"/>, <paramref name="im"/>).
        /// </summary>
        public void SuppressSpectrum(float[] re, float[] im, int n, SpectrumWindowKind windowKind,
                                     double visibleLoHz = double.NegativeInfinity,
                                     double visibleHiHz = double.PositiveInfinity)
        {
            var plan = _plan;
            if (plan.Lines.Length == 0 || n < 64) return;

            double binHz = SampleRateHz / n;
            for (int i = 0; i < plan.Lines.Length; i++)
            {
                var line = plan.Lines[i];
                double f = line.BasebandHz;
                if (Math.Abs(f) < 4 * binHz) continue;
                if (f < visibleLoHz - KernelSubtractHalfBins * binHz ||
                    f > visibleHiHz + KernelSubtractHalfBins * binHz) continue;

                if (line.Kind == SpurKind.Tone)
                    SuppressTone(re, im, n, binHz, f, windowKind, plan.States[i]);
                else
                    SuppressReplace(re, im, n, binHz, f, plan.States[i]);
            }
        }

        /// <summary>Tone presence ratio for a search of <paramref name="searchBins"/> bins either side of the nominal bin.</summary>
        internal static double ToneThreshold(int searchBins)
        {
            static double Harmonic(int k) => Math.Log(k) + 0.5772156649 + 0.5 / k;   // H(k), k >= 3
            return TonePresenceRatio * Math.Max(1.0, Harmonic(2 * searchBins + 1) / Harmonic(3));
        }

        private static void SuppressTone(float[] re, float[] im, int n, double binHz, double basebandHz,
                                         SpectrumWindowKind windowKind, LineState state)
        {
            int nomK   = (int)Math.Round(basebandHz / binHz);
            int search = Math.Max(1, (int)Math.Ceiling(ToneSearchHz / binHz));

            int    bestK = nomK;
            double bestP = -1;
            for (int d = -search; d <= search; d++)
            {
                int b = Wrap(nomK + d, n);
                double p = (double)re[b] * re[b] + (double)im[b] * im[b];
                if (p > bestP) { bestP = p; bestK = nomK + d; }
            }

            // Local floor from clean reference bands on both sides (quieter side wins so a real
            // signal on one side cannot mask a spur, while a wideband signal spanning both sides
            // elevates flrMin and blocks false suppression).
            const int refGap = 6;
            const int refLen = 12;
            Span<double> flrL = stackalloc double[refLen];
            Span<double> flrR = stackalloc double[refLen];
            for (int j = 0; j < refLen; j++)
            {
                int bl = Wrap(bestK - refGap - j, n);
                int br = Wrap(bestK + refGap + j, n);
                flrL[j] = (double)re[bl] * re[bl] + (double)im[bl] * im[bl];
                flrR[j] = (double)re[br] * re[br] + (double)im[br] * im[br];
            }
            flrL.Sort();
            flrR.Sort();
            double flrMin = Math.Min(flrL[refLen / 2], flrR[refLen / 2]);

            double alpha = Math.Max(1.0 / (state.Frames + 1), PresenceAlpha);
            state.Frames++;
            state.EmaPeak  += alpha * (bestP  - state.EmaPeak);
            state.EmaFloor += alpha * (flrMin - state.EmaFloor);

            if (state.EmaFloor <= 0 || state.EmaPeak < state.EmaFloor * ToneThreshold(search)) return;

            // Matched-filter objective over +/-2 bins around bestK.
            double Eval(double delta, out double aRe, out double aIm, out double r2)
            {
                double numRe = 0, numIm = 0, den = 0, tot = 0;
                for (int d = -2; d <= 2; d++)
                {
                    int b = Wrap(bestK + d, n);
                    double xr = re[b], xi = im[b];
                    tot += xr * xr + xi * xi;
                    var (wr, wi) = WindowKernel(d - delta, n, windowKind);
                    numRe += xr * wr + xi * wi;
                    numIm += xi * wr - xr * wi;
                    den   += wr * wr + wi * wi;
                }
                if (den <= 0) { aRe = 0; aIm = 0; r2 = 0; return 0; }
                aRe = numRe / den;
                aIm = numIm / den;
                double explained = (numRe * numRe + numIm * numIm) / den;
                r2 = tot > 0 ? explained / tot : 0;
                return explained;
            }

            // Golden-section search for fractional bin offset delta in [-0.55, +0.55].
            const double phi = 0.6180339887498949;
            double lo = -0.55, hi = 0.55;
            double x1 = hi - phi * (hi - lo);
            double x2 = lo + phi * (hi - lo);
            double f1 = Eval(x1, out _, out _, out _);
            double f2 = Eval(x2, out _, out _, out _);
            for (int iter = 0; iter < DeltaSearchIterations; iter++)
            {
                if (f1 < f2)
                {
                    lo = x1; x1 = x2; f1 = f2;
                    x2 = lo + phi * (hi - lo);
                    f2 = Eval(x2, out _, out _, out _);
                }
                else
                {
                    hi = x2; x2 = x1; f2 = f1;
                    x1 = hi - phi * (hi - lo);
                    f1 = Eval(x1, out _, out _, out _);
                }
            }

            double bestDelta = 0.5 * (lo + hi);
            Eval(bestDelta, out double ampRe, out double ampIm, out double fitR2);
            if (fitR2 < MinToneFitR2) return;

            for (int d = -KernelSubtractHalfBins; d <= KernelSubtractHalfBins; d++)
            {
                int b = Wrap(bestK + d, n);
                var (wr, wi) = WindowKernel(d - bestDelta, n, windowKind);
                re[b] -= (float)(ampRe * wr - ampIm * wi);
                im[b] -= (float)(ampRe * wi + ampIm * wr);
            }
        }

        private static void SuppressReplace(float[] re, float[] im, int n, double binHz, double basebandHz,
                                            LineState state)
        {
            int nomK = (int)Math.Round(basebandHz / binHz);
            int bestK = nomK;
            double bestP = -1;
            for (int d = -1; d <= 1; d++)
            {
                int b = Wrap(nomK + d, n);
                double p = (double)re[b] * re[b] + (double)im[b] * im[b];
                if (p > bestP) { bestP = p; bestK = nomK + d; }
            }

            const int half   = 1;
            const int refGap = 3;
            const int refLen = 16;
            Span<double> flrL = stackalloc double[refLen];
            Span<double> flrR = stackalloc double[refLen];
            for (int j = 0; j < refLen; j++)
            {
                int bl = Wrap(bestK - refGap - j, n);
                int br = Wrap(bestK + refGap + j, n);
                flrL[j] = (double)re[bl] * re[bl] + (double)im[bl] * im[bl];
                flrR[j] = (double)re[br] * re[br] + (double)im[br] * im[br];
            }
            flrL.Sort();
            flrR.Sort();
            double medL   = flrL[refLen / 2];
            double medR   = flrR[refLen / 2];
            double flrMin = Math.Min(medL, medR);

            double alpha = Math.Max(1.0 / (state.Frames + 1), PresenceAlpha);
            state.Frames++;
            state.EmaPeak  += alpha * (bestP  - state.EmaPeak);
            state.EmaFloor += alpha * (flrMin - state.EmaFloor);

            if (state.EmaFloor <= 0 || state.EmaPeak < state.EmaFloor * ReplacePresenceRatio) return;

            // Copy complex bins from the quieter adjacent band, skipping any bin that looks like
            // an elevated real signal (> 3x local median floor) so Replace never duplicates a signal.
            bool useLeft = medL <= medR;
            double maxCleanP = flrMin * 3.0;
            int scan = 0;
            for (int d = -half; d <= half; d++)
            {
                int dst = Wrap(bestK + d, n);
                bool copied = false;
                while (scan < refLen)
                {
                    int src = useLeft ? Wrap(bestK - refGap - scan, n) : Wrap(bestK + refGap + scan, n);
                    scan++;
                    double sp = (double)re[src] * re[src] + (double)im[src] * im[src];
                    if (sp <= maxCleanP)
                    {
                        re[dst] = re[src];
                        im[dst] = im[src];
                        copied = true;
                        break;
                    }
                }
                if (!copied)
                {
                    re[dst] = MathF.Sqrt((float)flrMin);
                    im[dst] = 0f;
                }
            }
        }

        /// <summary>
        /// Exact DFT of the symmetric cosine-sum window created by <see cref="SpectrumWindow.Create"/>
        /// evaluated at fractional bin offset <paramref name="u"/> (scale factor cancels in projection).
        /// </summary>
        private static (double re, double im) WindowKernel(double u, int n, SpectrumWindowKind kind)
        {
            double s = (double)n / (n - 1);
            double r = 0, im = 0;

            void AddTerm(double coeff, int m)
            {
                if (m == 0)
                {
                    var d = DirichletKernel(u, n);
                    r  += coeff * d.re;
                    im += coeff * d.im;
                }
                else
                {
                    var dm = DirichletKernel(u - m * s, n);
                    var dp = DirichletKernel(u + m * s, n);
                    r  += 0.5 * coeff * (dm.re + dp.re);
                    im += 0.5 * coeff * (dm.im + dp.im);
                }
            }

            switch (kind)
            {
                case SpectrumWindowKind.Hann:
                    AddTerm(0.5, 0);
                    AddTerm(-0.5, 1);
                    break;
                case SpectrumWindowKind.Hamming:
                    AddTerm(0.54, 0);
                    AddTerm(-0.46, 1);
                    break;
                case SpectrumWindowKind.BlackmanHarris:
                    AddTerm(0.35875, 0);
                    AddTerm(-0.48829, 1);
                    AddTerm(0.14128, 2);
                    AddTerm(-0.01168, 3);
                    break;
            }
            return (r, im);
        }

        private static (double re, double im) DirichletKernel(double v, int n)
        {
            if (Math.Abs(v) < 1e-9) return (n, 0);
            double mag   = Math.Sin(Math.PI * v) / Math.Sin(Math.PI * v / n);
            double phase = -Math.PI * v * (n - 1) / n;
            (double sinP, double cosP) = Math.SinCos(phase);
            return (mag * cosP, mag * sinP);
        }

        private static int Wrap(int k, int n)
        {
            int r = k % n;
            return r < 0 ? r + n : r;
        }
    }
}
