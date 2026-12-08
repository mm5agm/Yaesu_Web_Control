using Xunit;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

public class SdrSpectrumProcessorTests
{
    [Fact]
    public void SnapshotDb_BeforeFirstFrame_IsNull()
    {
        var p = new SpectrumProcessor();
        Assert.Null(p.SnapshotDb());
    }

    [Fact]
    public void PowerAveraging_DoesNotUnderReportWhiteNoiseFloor()
    {
        // Averaging in dB biases Rayleigh-distributed noise ~2.5 dB low (-EulerGamma * 10/ln(10)).
        // Linear power averaging converges to the true mean noise power.
        const int n = 1024;
        var p = new SpectrumProcessor { DbFloor = -160f, DbCeiling = 0f, AverageSeconds = 2.0 };
        var rng = new Random(12345);
        var iq = new float[n * 2];
        double totalPower = 0;
        const int frames = 40;
        for (int f = 0; f < frames; f++)
        {
            for (int i = 0; i < n; i++)
            {
                // Box-Muller complex Gaussian noise with variance 0.01 per component
                double u1 = Math.Max(1e-12, rng.NextDouble());
                double u2 = rng.NextDouble();
                double r = Math.Sqrt(-2.0 * Math.Log(u1)) * 0.1;
                float re = (float)(r * Math.Cos(2 * Math.PI * u2));
                float im = (float)(r * Math.Sin(2 * Math.PI * u2));
                iq[i * 2] = re;
                iq[i * 2 + 1] = im;
                totalPower += re * re + im * im;
            }
            p.AddFrame(iq, n, 0.01);
        }
        var bins = p.SnapshotDb()!;
        // Expected per-bin mean power under Hann window: (mean |x|^2) * (sum w^2 / N^2)
        double meanSamplePower = totalPower / (frames * n);
        double hannEnbwPower = 0.375 / n; // sum(w^2)/N^2 = 3/8 / N
        double expectedDb = 10.0 * Math.Log10(meanSamplePower * hannEnbwPower);
        double measuredMeanPower = bins.Select(db => Math.Pow(10.0, db / 10.0)).Average();
        double measuredDb = 10.0 * Math.Log10(measuredMeanPower);
        Assert.InRange(measuredDb, expectedDb - 0.5, expectedDb + 0.5);
    }

    [Fact]
    public void TimeConstant_IsIndependentOfFrameRate()
    {
        const int n = 256;
        static float[] Tone(float amp)
        {
            var iq = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                double ph = 2 * Math.PI * 32 * i / n;
                iq[i * 2] = (float)(amp * Math.Cos(ph));
                iq[i * 2 + 1] = (float)(amp * Math.Sin(ph));
            }
            return iq;
        }
        var quiet = new float[n * 2];
        var loud = Tone(0.5f);

        float Run(int stepsPerTau)
        {
            var p = new SpectrumProcessor { DbFloor = -160f, DbCeiling = 0f, AverageSeconds = 0.1 };
            for (int i = 0; i < 200; i++) p.AddFrame(quiet, n, 0.01);
            for (int i = 0; i < stepsPerTau; i++) p.AddFrame(loud, n, 0.1 / stepsPerTau);
            return p.SnapshotDb()![n / 2 + 32];
        }

        Assert.InRange(Math.Abs(Run(5) - Run(50)), 0f, 0.2f);
    }
}
