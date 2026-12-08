using RadioWebControl.Core.Services.Spectrum;

namespace RadioWebControl.Core.Tests.Spectrum
{
    public class FloatFftTests
    {
        private static (double[] re, double[] im) Dft(float[] re, float[] im)
        {
            int n = re.Length;
            var or = new double[n]; var oi = new double[n];
            for (int k = 0; k < n; k++)
                for (int t = 0; t < n; t++)
                {
                    double a = -2 * Math.PI * k * t / n;
                    or[k] += re[t] * Math.Cos(a) - im[t] * Math.Sin(a);
                    oi[k] += re[t] * Math.Sin(a) + im[t] * Math.Cos(a);
                }
            return (or, oi);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(8)]
        [InlineData(64)]
        [InlineData(256)]
        public void Matches_the_definition(int n)
        {
            var rng = new Random(n);
            var re = new float[n]; var im = new float[n];
            for (int i = 0; i < n; i++) { re[i] = (float)rng.NextDouble() - 0.5f; im[i] = (float)rng.NextDouble() - 0.5f; }
            var (er, ei) = Dft(re, im);
            new FloatFft(n).Forward(re, im);
            for (int k = 0; k < n; k++)
            {
                Assert.Equal(er[k], re[k], 0.005);
                Assert.Equal(ei[k], im[k], 0.005);
            }
        }

        [Fact]
        public void A_caller_that_fills_bit_reversed_gets_the_same_answer()
        {
            const int n = 128;
            var rng = new Random(7);
            var re = new float[n]; var im = new float[n];
            for (int i = 0; i < n; i++) { re[i] = (float)rng.NextDouble(); im[i] = (float)rng.NextDouble(); }
            var fft = new FloatFft(n);
            var pr = new float[n]; var pi = new float[n];
            for (int i = 0; i < n; i++) { pr[fft.BitReverse[i]] = re[i]; pi[fft.BitReverse[i]] = im[i]; }
            fft.Forward(re, im);
            fft.ForwardPermuted(pr, pi);
            Assert.Equal(re, pr);
            Assert.Equal(im, pi);
        }

        [Fact]
        public void A_complex_tone_lands_in_its_bin()
        {
            const int n = 1024, bin = 37;
            var re = new float[n]; var im = new float[n];
            for (int i = 0; i < n; i++) { re[i] = (float)Math.Cos(2 * Math.PI * bin * i / n); im[i] = (float)Math.Sin(2 * Math.PI * bin * i / n); }
            new FloatFft(n).Forward(re, im);
            Assert.Equal(n, re[bin], 1);
            Assert.True(Math.Abs(re[bin + 1]) < 0.1 && Math.Abs(im[bin - 1]) < 0.1);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(100)]
        public void A_length_that_is_not_a_power_of_two_is_refused(int n)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new FloatFft(n));
    }
}
