using System;
using System.Linq;
using RadioWebControl.Core.Services.Spectrum;
using Xunit;

namespace RadioWebControl.Core.Tests.Spectrum
{
    public sealed class SpurFilterTests
    {
        private const double Fs = 2_000_000;
        private const int    N  = 4096;

        private static (float[] re, float[] im) RunFft(float[] iq, SpectrumWindowKind kind)
        {
            var fft = new FloatFft(N);
            var win = SpectrumWindow.Create(kind, N);
            var re  = new float[N];
            var im  = new float[N];
            int[] rev = fft.BitReverse;
            for (int i = 0; i < N; i++)
            {
                int j = rev[i];
                re[j] = iq[2 * i]     * win[i];
                im[j] = iq[2 * i + 1] * win[i];
            }
            fft.ForwardPermuted(re, im);
            return (re, im);
        }

        private static float[] MakeStream(double toneHz, double toneAmp, double noiseAmp, Random rng,
                                          double tone2Hz = 0, double tone2Amp = 0)
        {
            var iq = new float[2 * N];
            double w1 = 2 * Math.PI * toneHz / Fs;
            double w2 = 2 * Math.PI * tone2Hz / Fs;
            double p1 = rng.NextDouble() * 2 * Math.PI;
            double p2 = rng.NextDouble() * 2 * Math.PI;
            for (int i = 0; i < N; i++)
            {
                double r = noiseAmp * (rng.NextDouble() * 2 - 1);
                double q = noiseAmp * (rng.NextDouble() * 2 - 1);
                if (toneAmp > 0)  { r += toneAmp  * Math.Cos(w1 * i + p1); q += toneAmp  * Math.Sin(w1 * i + p1); }
                if (tone2Amp > 0) { r += tone2Amp * Math.Cos(w2 * i + p2); q += tone2Amp * Math.Sin(w2 * i + p2); }
                iq[2 * i]     = (float)r;
                iq[2 * i + 1] = (float)q;
            }
            return iq;
        }

        private static double PeakPromDb(float[] re, float[] im, double bbHz)
        {
            double binHz = Fs / N;
            int k0 = (int)Math.Round(bbHz / binHz);
            double pk = 0;
            for (int d = -2; d <= 2; d++)
            {
                int b = ((k0 + d) % N + N) % N;
                pk = Math.Max(pk, (double)re[b] * re[b] + (double)im[b] * im[b]);
            }
            var flr = new double[40];
            int m = 0;
            for (int d = 20; d < 40; d++)
            {
                int bp = ((k0 + d) % N + N) % N;
                int bm = ((k0 - d) % N + N) % N;
                flr[m++] = (double)re[bp] * re[bp] + (double)im[bp] * im[bp];
                flr[m++] = (double)re[bm] * re[bm] + (double)im[bm] * im[bm];
            }
            Array.Sort(flr);
            return 10.0 * Math.Log10(Math.Max(pk, 1e-30) / Math.Max(flr[flr.Length / 2], 1e-30));
        }

        // Pure noise (no spur) must not be touched, however many bins the +/-80 Hz search spans:
        // the peak of K noise bins grows with K, so the presence gate has to grow with it.
        [Theory]
        [InlineData(125_000, 65536, 1.9)]   // zoom FFT: 85 search bins
        [InlineData(125_000, 16384, 7.6)]
        [InlineData(2_000_000, 4096, 488.3)]
        public void NoiseOnly_IsLeftAlone_ForAnySearchWidth(double fs, int n, double binHz)
        {
            Assert.Equal(fs / n, binHz, 1);
            var rng = new Random(12345);
            var f = new SpurFilter(fs);
            f.SetLines(new[] { new SpurLine(20_000, SpurKind.Tone) });

            int touched = 0;
            const int frames = 400;
            for (int fr = 0; fr < frames; fr++)
            {
                var re = new float[n]; var im = new float[n];
                for (int i = 0; i < n; i++) { re[i] = (float)Gauss(rng); im[i] = (float)Gauss(rng); }
                var re0 = (float[])re.Clone(); var im0 = (float[])im.Clone();
                f.SuppressSpectrum(re, im, n, SpectrumWindowKind.Hann);
                if (!re.AsSpan().SequenceEqual(re0) || !im.AsSpan().SequenceEqual(im0)) touched++;
            }
            Assert.True(touched <= frames / 50, $"noise was modified in {touched} of {frames} frames");
        }

        // The scaled gate must still pass a real spur on a long FFT (65536 points, 125 kS/s).
        [Fact]
        public void Tone_IsStillRemoved_OnTheLongestFft()
        {
            const double fs = 125_000; const int n = 65536; const double toneHz = 20_000.7;
            var rng = new Random(7);
            var fft = new FloatFft(n);
            var win = SpectrumWindow.Create(SpectrumWindowKind.Hann, n);
            var f = new SpurFilter(fs);
            f.SetLines(new[] { new SpurLine(20_000, SpurKind.Tone) });

            double before = 0, after = 0;
            for (int fr = 0; fr < 6; fr++)
            {
                var re = new float[n]; var im = new float[n];
                double ph = rng.NextDouble() * 2 * Math.PI;
                for (int i = 0; i < n; i++)
                {
                    double a = 2 * Math.PI * toneHz * i / fs + ph;
                    int j = fft.BitReverse[i];
                    re[j] = (float)((0.2 * Math.Cos(a) + 0.05 * Gauss(rng)) * win[i]);
                    im[j] = (float)((0.2 * Math.Sin(a) + 0.05 * Gauss(rng)) * win[i]);
                }
                fft.ForwardPermuted(re, im);
                int k0 = (int)Math.Round(20_000 / (fs / n));
                double Peak() { double p = 0; for (int d = -45; d <= 45; d++) { int b = (k0 + d) % n; p = Math.Max(p, (double)re[b] * re[b] + (double)im[b] * im[b]); } return p; }
                before = Peak();
                f.SuppressSpectrum(re, im, n, SpectrumWindowKind.Hann);
                after = Peak();
            }
            Assert.True(10 * Math.Log10(before / after) > 15, $"only {10 * Math.Log10(before / after):F1} dB removed");
        }

        private static double Gauss(Random rng)
            => Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());

        [Fact]
        public void SetLines_DropsOutOfBandAndDeduplicates()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[]
            {
                new SpurLine(350_000, SpurKind.Tone),
                new SpurLine(350_000.4, SpurKind.Tone),       // duplicate within 1 Hz
                new SpurLine(350_000, SpurKind.Replace),      // different kind: kept
                new SpurLine(950_000, SpurKind.Tone),         // > 0.45 * Fs: dropped
                new SpurLine(double.NaN, SpurKind.Tone),      // non-finite: dropped
            });

            Assert.True(f.Active);
            Assert.Equal(2, f.Lines.Count);
        }

        [Theory]
        [InlineData(SpectrumWindowKind.Hann)]
        [InlineData(SpectrumWindowKind.Hamming)]
        [InlineData(SpectrumWindowKind.BlackmanHarris)]
        public void SuppressSpectrum_CancelsStrongFractionalBinTone_AcrossAllWindows(SpectrumWindowKind kind)
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(350_000, SpurKind.Tone) });

            double binHz = Fs / N;
            var rng = new Random(101);
            // Fractional bin offset + 35 Hz off nominal
            var iq = MakeStream(350_035.0 + 0.37 * binHz, toneAmp: 0.05, noiseAmp: 1e-4, rng);
            var (re, im) = RunFft(iq, kind);

            double before = PeakPromDb(re, im, 350_000);
            f.SuppressSpectrum(re, im, N, kind);
            double after = PeakPromDb(re, im, 350_000);

            Assert.True(before > 50, $"expected strong tone, got {before:F1} dB");
            Assert.True(before - after > 45, $"expected > 45 dB reduction on {kind}, got {before - after:F1} dB (after={after:F1} dB)");
        }

        [Fact]
        public void SuppressSpectrum_CancelsWeakModerateTone_WithoutLockLag()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(-450_000, SpurKind.Tone) });

            var rng = new Random(202);
            double sumBefore = 0, sumAfter = 0;
            int k0 = ((-((int)Math.Round(450_000 / (Fs / N)))) % N + N) % N;
            for (int frame = 0; frame < 16; frame++)
            {
                var iq = MakeStream(-450_012, toneAmp: 0.0004, noiseAmp: 0.002, rng); // ~ +15 dB above floor
                var (re, im) = RunFft(iq, SpectrumWindowKind.Hann);
                sumBefore += (double)re[k0] * re[k0] + (double)im[k0] * im[k0];
                f.SuppressSpectrum(re, im, N, SpectrumWindowKind.Hann);
                sumAfter += (double)re[k0] * re[k0] + (double)im[k0] * im[k0];
            }

            double dropDb = 10.0 * Math.Log10(sumBefore / Math.Max(sumAfter, 1e-30));
            Assert.True(dropDb > 10, $"expected > 10 dB drop on moderate +15 dB spur, got {dropDb:F1} dB");
        }

        [Fact]
        public void SuppressSpectrum_PreservesNearbyRealSignal()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(350_000, SpurKind.Tone) });

            // Real CW signal ~6 bins (+3000 Hz at 488 Hz/bin, equivalent to +750 Hz at 16k FFT) away from a +50 dB spur.
            var rng = new Random(303);
            var iq = MakeStream(350_000, toneAmp: 0.05, noiseAmp: 1e-4, rng, tone2Hz: 353_000, tone2Amp: 0.005);
            var (re, im) = RunFft(iq, SpectrumWindowKind.Hann);

            double sigBefore = PeakPromDb(re, im, 353_000);
            int kSpur = (int)Math.Round(350_000 / (Fs / N));
            double spurPBefore = (double)re[kSpur] * re[kSpur] + (double)im[kSpur] * im[kSpur];
            f.SuppressSpectrum(re, im, N, SpectrumWindowKind.Hann);
            double spurPAfter = (double)re[kSpur] * re[kSpur] + (double)im[kSpur] * im[kSpur];
            double spurDropDb = 10.0 * Math.Log10(spurPBefore / Math.Max(spurPAfter, 1e-30));
            double sigAfter   = PeakPromDb(re, im, 353_000);

            Assert.True(spurDropDb > 45, $"spur should be strongly reduced, got {spurDropDb:F1} dB");
            Assert.InRange(sigAfter - sigBefore, -0.25, 0.25);
        }

        [Fact]
        public void SuppressSpectrum_DoesNotCarveDipIntoPureNoiseWhenSpurAbsent()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(350_000, SpurKind.Tone) });

            var rng = new Random(404);
            var avgOff = new double[N];
            var avgOn  = new double[N];
            for (int frame = 0; frame < 80; frame++)
            {
                var iq = MakeStream(0, toneAmp: 0, noiseAmp: 0.002, rng);
                var (re, im) = RunFft(iq, SpectrumWindowKind.Hann);
                for (int i = 0; i < N; i++) avgOff[i] += (double)re[i] * re[i] + (double)im[i] * im[i];
                f.SuppressSpectrum(re, im, N, SpectrumWindowKind.Hann);
                for (int i = 0; i < N; i++) avgOn[i] += (double)re[i] * re[i] + (double)im[i] * im[i];
            }

            int k0 = (int)Math.Round(350_000 / (Fs / N));
            for (int d = -2; d <= 2; d++)
            {
                int b = ((k0 + d) % N + N) % N;
                double deltaDb = 10.0 * Math.Log10(avgOn[b] / avgOff[b]);
                Assert.InRange(deltaDb, -0.5, 0.5);
            }
        }

        [Fact]
        public void SuppressSpectrum_SkipsLinesOutsideVisibleRange()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(350_000, SpurKind.Tone) });

            var iq = MakeStream(350_000, toneAmp: 0.05, noiseAmp: 1e-4, new Random(505));
            var (re1, im1) = RunFft(iq, SpectrumWindowKind.Hann);
            var (re2, im2) = RunFft(iq, SpectrumWindowKind.Hann);

            // Visible range is [-100 kHz, +100 kHz], so 350 kHz is off-screen.
            f.SuppressSpectrum(re2, im2, N, SpectrumWindowKind.Hann, visibleLoHz: -100_000, visibleHiHz: 100_000);
            Assert.Equal(re1, re2);
            Assert.Equal(im1, im2);
        }

        [Fact]
        public void SuppressSpectrum_ReplaceLine_LevelsPeakUsingAdjacentTexture()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(-300_000, SpurKind.Replace) });

            var iq = MakeStream(-300_000, toneAmp: 0.01, noiseAmp: 0.002, new Random(606));
            var (re, im) = RunFft(iq, SpectrumWindowKind.Hann);
            int k0 = ((-((int)Math.Round(300_000 / (Fs / N)))) % N + N) % N;
            double before = (double)re[k0] * re[k0] + (double)im[k0] * im[k0];

            f.SuppressSpectrum(re, im, N, SpectrumWindowKind.Hann);
            double after = (double)re[k0] * re[k0] + (double)im[k0] * im[k0];
            double dropDb = 10.0 * Math.Log10(before / Math.Max(after, 1e-30));

            Assert.True(dropDb > 20, $"expected > 20 dB reduction at replaced bin, got {dropDb:F1} dB");
        }

        [Fact]
        public void SuppressSpectrum_ReplaceLine_NeverDuplicatesAdjacentRealSignal()
        {
            var f = new SpurFilter(Fs);
            f.SetLines(new[] { new SpurLine(-300_000, SpurKind.Replace) });

            double binHz = Fs / N;
            // Place strong real signals at BOTH bestK - 3 and bestK + 3 so whichever side is chosen
            // has a real signal right at refGap! Replace must skip them and never copy them onto bestK +/- 1.
            var rng = new Random(707);
            var iq = MakeStream(-300_000, toneAmp: 0.01, noiseAmp: 0.002, rng,
                                tone2Hz: -300_000 - 3 * binHz, tone2Amp: 0.03);
            double w3 = 2 * Math.PI * (-300_000 + 3 * binHz) / Fs;
            for (int i = 0; i < N; i++)
            {
                iq[2 * i]     += (float)(0.03 * Math.Cos(w3 * i));
                iq[2 * i + 1] += (float)(0.03 * Math.Sin(w3 * i));
            }
            var (re, im) = RunFft(iq, SpectrumWindowKind.Hann);

            int k0 = ((-((int)Math.Round(300_000 / binHz))) % N + N) % N;
            int kSigL = (k0 - 3 + N) % N;
            double sigP = (double)re[kSigL] * re[kSigL] + (double)im[kSigL] * im[kSigL];

            f.SuppressSpectrum(re, im, N, SpectrumWindowKind.Hann);

            for (int d = -1; d <= 1; d++)
            {
                int b = (k0 + d + N) % N;
                double p = (double)re[b] * re[b] + (double)im[b] * im[b];
                Assert.True(p < sigP * 0.01, $"bin {d} duplicated adjacent real signal (ratio={p / sigP:F3})");
            }
        }
    }
}
