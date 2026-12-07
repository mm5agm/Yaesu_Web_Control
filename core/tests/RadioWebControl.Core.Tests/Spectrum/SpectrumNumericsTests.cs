using System;
using System.Linq;
using System.Numerics;
using RadioWebControl.Core.Services.Spectrum;
using Xunit;
using Xunit.Abstractions;

namespace RadioWebControl.Core.Tests.Spectrum
{
    public class SpectrumNumericsTests
    {
        private readonly ITestOutputHelper _out;
        public SpectrumNumericsTests(ITestOutputHelper o) => _out = o;

        // Double-precision radix-2 reference.
        private static Complex[] Reference(float[] re, float[] im)
        {
            int n = re.Length;
            var x = new Complex[n];
            for (int i = 0; i < n; i++) x[i] = new Complex(re[i], im[i]);
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) (x[i], x[j]) = (x[j], x[i]);
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double a = -2 * Math.PI / len;
                for (int s = 0; s < n; s += len)
                    for (int k = 0; k < len / 2; k++)
                    {
                        var w = Complex.FromPolarCoordinates(1, a * k);
                        var u = x[s + k]; var v = x[s + k + len / 2] * w;
                        x[s + k] = u + v; x[s + k + len / 2] = u - v;
                    }
            }
            return x;
        }

        private static (float[] re, float[] im) Tones(int n, Random rng, double noise, params (double bin, double amp)[] tones)
        {
            var re = new float[n]; var im = new float[n];
            for (int i = 0; i < n; i++)
            {
                double r = 0, q = 0;
                foreach (var (bin, amp) in tones)
                {
                    double ph = 2 * Math.PI * bin * i / n;
                    r += amp * Math.Cos(ph); q += amp * Math.Sin(ph);
                }
                re[i] = (float)(r + noise * Gauss(rng)); im[i] = (float)(q + noise * Gauss(rng));
            }
            return (re, im);
        }

        private static double Gauss(Random r) => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());

        public static TheoryData<int> Sizes => new() { 1024, 16384, 65536 };

        [Theory, MemberData(nameof(Sizes))]
        public void The_float_fft_follows_the_double_reference_for_strong_weak_off_bin_and_noisy_signals(int n)
        {
            var rng = new Random(n);
            // 0 dBFS tone and one 90 dB down, both between bins, over noise 110 dB down.
            var (re, im) = Tones(n, rng, 3e-6, (n * 0.1234, 1.0), (n * 0.1234 + 3.37, 3e-5), (n * -0.31 + 0.5, 1e-3));
            var refX = Reference(re, im);
            new FloatFft(n).Forward(re, im);

            double peak = refX.Select(c => c.Magnitude).Max(), worst = 0, errSq = 0, refSq = 0;
            for (int k = 0; k < n; k++)
            {
                double e = (new Complex(re[k], im[k]) - refX[k]).Magnitude;
                worst = Math.Max(worst, e);
                errSq += e * e; refSq += refX[k].Magnitude * refX[k].Magnitude;
            }
            double worstDb = 20 * Math.Log10(worst / peak), rmsDb = 10 * Math.Log10(errSq / refSq);
            _out.WriteLine($"N={n}: worst error {worstDb:0.0} dB re peak, rms error {rmsDb:0.0} dB re total");
            Assert.True(worstDb < -140, $"{worstDb} dB");

            // The 90 dB tone reads within 0.001 dB.
            int weak = (int)Math.Round(n * 0.1234 + 3.37);
            double d = 20 * Math.Log10(new Complex(re[weak], im[weak]).Magnitude / refX[weak].Magnitude);
            Assert.True(Math.Abs(d) < 0.001, $"{d} dB");
        }

        [Fact]
        public void White_noise_matches_the_reference_bin_by_bin()
        {
            const int n = 65536;
            var (re, im) = Tones(n, new Random(5), 0.1);
            var refX = Reference(re, im);
            new FloatFft(n).Forward(re, im);
            double maxDb = 0;
            for (int k = 0; k < n; k++)
                maxDb = Math.Max(maxDb, Math.Abs(20 * Math.Log10(new Complex(re[k], im[k]).Magnitude / refX[k].Magnitude)));
            _out.WriteLine($"noise: largest per-bin level difference {maxDb:0.0000} dB");
            Assert.True(maxDb < 0.005, $"{maxDb} dB");
        }

        // Window figures from the samples themselves, at 65536 points.
        private static (double cg, double enbwBins, double scallopDb) Figures(SpectrumWindowKind kind)
        {
            const int n = 65536;
            var w = SpectrumWindow.Create(kind, n);
            double s = 0, s2 = 0, re0 = 0, reH = 0, imH = 0;
            for (int i = 0; i < n; i++)
            {
                s += w[i]; s2 += (double)w[i] * w[i];
                re0 += w[i];
                reH += w[i] * Math.Cos(Math.PI * i / n); imH -= w[i] * Math.Sin(Math.PI * i / n);   // half a bin off
            }
            return (s / n, n * s2 / (s * s), 20 * Math.Log10(Math.Sqrt(reH * reH + imH * imH) / re0));
        }

        [Theory]
        [InlineData(SpectrumWindowKind.Hann, 1.500, -1.42)]
        [InlineData(SpectrumWindowKind.Hamming, 1.363, -1.75)]
        [InlineData(SpectrumWindowKind.BlackmanHarris, 2.004, -0.83)]
        public void Every_window_has_coherent_gain_one_half_and_the_textbook_enbw_and_scalloping_loss(SpectrumWindowKind kind, double enbw, double scallop)
        {
            var (cg, e, s) = Figures(kind);
            _out.WriteLine($"{kind}: coherent gain {cg:0.0000}, ENBW {e:0.000} bins, scalloping {s:0.00} dB");
            Assert.Equal(0.5, cg, 3);
            Assert.Equal(enbw, e, 2);
            Assert.Equal(scallop, s, 1);
        }
    }
}
