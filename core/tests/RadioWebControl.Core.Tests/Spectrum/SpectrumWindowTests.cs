using RadioWebControl.Core.Services.Spectrum;

namespace RadioWebControl.Core.Tests.Spectrum
{
    public class SpectrumWindowTests
    {
        [Theory]
        [InlineData(SpectrumWindowKind.Hann)]
        [InlineData(SpectrumWindowKind.Hamming)]
        [InlineData(SpectrumWindowKind.BlackmanHarris)]
        public void Every_window_has_the_coherent_gain_of_Hann(SpectrumWindowKind kind)
        {
            // A steady tone must read the same level whatever the window.
            var w = SpectrumWindow.Create(kind, 4096);
            Assert.Equal(SpectrumWindow.Create(SpectrumWindowKind.Hann, 4096).Average(), w.Average(), 5);
        }

        [Fact]
        public void Hann_matches_the_formula_it_replaced()
        {
            const int n = 1024;
            var w = SpectrumWindow.Create(SpectrumWindowKind.Hann, n);
            for (int i = 0; i < n; i += 97)
                Assert.Equal(0.5f * (1f - MathF.Cos(2f * MathF.PI * i / (n - 1))), w[i], 5);
        }

        [Fact]
        public void Blackman_Harris_keeps_far_side_lobes_well_below_Hann()
        {
            // A tone between two bins, 20 bins away: the leakage into the far bins.
            static double Leak(SpectrumWindowKind kind)
            {
                const int n = 1024;
                var w = SpectrumWindow.Create(kind, n);
                double f = 100.5 / n;
                double re = 0, im = 0;
                for (int i = 0; i < n; i++)
                {
                    double x = w[i] * Math.Cos(2 * Math.PI * f * i);
                    double ph = -2 * Math.PI * 120 * i / n;      // bin 120, ~20 bins from the tone
                    re += x * Math.Cos(ph); im += x * Math.Sin(ph);
                }
                return Math.Sqrt(re * re + im * im);
            }
            Assert.True(Leak(SpectrumWindowKind.BlackmanHarris) < Leak(SpectrumWindowKind.Hann) / 100);
        }
    }
}
