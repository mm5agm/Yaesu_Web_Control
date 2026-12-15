using RadioWebControl.Core.Services.Spectrum;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

// Synthetic IQ only.
public sealed class SdrSpectrumProcessorTests
{
    private const int N = 1024;

    private static float[] Tone(int bin, float amplitude)
    {
        var iq = new float[N * 2];
        for (int i = 0; i < N; i++)
        {
            double ph = 2 * Math.PI * bin * i / N;
            iq[2 * i]     = (float)(amplitude * Math.Cos(ph));
            iq[2 * i + 1] = (float)(amplitude * Math.Sin(ph));
        }
        return iq;
    }

    [Theory]
    [InlineData(SpectrumWindowKind.Hann)]
    [InlineData(SpectrumWindowKind.Hamming)]
    [InlineData(SpectrumWindowKind.BlackmanHarris)]
    public void A_tone_reads_the_same_level_in_every_window(SpectrumWindowKind kind)
    {
        var p = new SpectrumProcessor { Window = kind, DbFloor = -160f };
        // The DC blocker settles on the tone's mean (0), so a few frames are enough.
        for (int i = 0; i < 5; i++) p.AddFrame(Tone(100, 0.1f), N, 0.001);
        var db = p.SnapshotDb()!;
        int peak = Array.IndexOf(db, db.Max());
        Assert.Equal(N / 2 + 100, peak);                       // FFT-shifted: bin 0 is -SR/2
        Assert.Equal(20 * Math.Log10(0.1 * 0.5), db[peak], 0.3);   // amplitude x coherent gain 0.5
    }

    [Fact]
    public void Noise_reads_its_true_power_after_averaging()
    {
        // Complex Gaussian noise, power sigma^2 * 2 per sample. The mean of the
        // dB of single FFTs would read about 2.5 dB low; the power average does not.
        var rng = new Random(1);
        double sigma = 0.01;
        double Gauss() => Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        var p = new SpectrumProcessor { AverageSeconds = 10, DbFloor = -160f };
        var iq = new float[N * 2];
        for (int f = 0; f < 400; f++)
        {
            for (int i = 0; i < iq.Length; i++) iq[i] = (float)(sigma * Gauss());
            p.AddFrame(iq, N, 0.001);
        }
        var db = p.SnapshotDb()!;
        // Per bin: sample power 2*sigma^2 times the sum of window^2 over N^2.
        var w = SpectrumWindow.Create(SpectrumWindowKind.Hann, N);
        double expected = 10 * Math.Log10(2 * sigma * sigma * w.Sum(x => (double)x * x) / ((double)N * N));
        Assert.Equal(expected, db.Average(), 0.15);
    }

    [Fact]
    public void Gain_floor_and_ceiling_apply_to_the_average_not_to_each_frame()
    {
        var p = new SpectrumProcessor { DbFloor = -60f, DbCeiling = -20f };
        p.AddFrame(Tone(10, 0.01f), N, 0.001);                 // peak near -46 dB
        var db = p.SnapshotDb()!;
        Assert.All(db, x => Assert.InRange(x, -60f, -20f));
        p.GainLinear = 10f;                                    // +20 dB, applied at the next snapshot
        Assert.Equal(db.Max() + 20f, p.SnapshotDb()!.Max(), 0.1);
        p.GainLinear = 1000f;                                  // +60 dB: the peak is pinned at the ceiling
        Assert.Equal(-20f, p.SnapshotDb()!.Max());
    }

    [Fact]
    public void Nothing_to_send_before_the_first_frame()
        => Assert.Null(new SpectrumProcessor().SnapshotDb());

    [Theory]
    [InlineData(0, 100, true)]
    [InlineData(2, 0, true)]
    [InlineData(2, 5000, true)]
    [InlineData(3, 100, false)]
    [InlineData(-1, 100, false)]
    [InlineData(0, 5001, false)]
    [InlineData(0, -1, false)]
    public void FftSettings_ValidRanges(int window, int ms, bool valid)
        => Assert.Equal(valid, new FftSettingsPayload(window, ms).IsValid);

    [Theory]
    [InlineData(4096, true)]
    [InlineData(16384, true)]
    [InlineData(65536, true)]
    [InlineData(2048, false)]       // shorter than one hop
    [InlineData(131072, false)]
    [InlineData(20000, false)]      // not a power of two
    public void ZoomFftSize_IsAPowerOfTwoFromOneHopToSixtyFiveK(int n, bool valid)
        => Assert.Equal(valid, SpectrumSpanPlan.IsValidZoomFftSize(n));

    [Fact]
    public void Zoom_plan_uses_the_chosen_fft_length_and_the_same_hop()
    {
        var plan = SpectrumSpanPlan.For(10_000, 1024, 69_450_000, zoomFftSize: 65536);
        Assert.Equal(65536, plan.FftSize);
        Assert.Equal(SpectrumSpanPlan.ZoomHopSize, plan.HopSize);
        Assert.False(plan.SameHardwareAs(SpectrumSpanPlan.For(10_000, 1024, 69_450_000)));
        // The wide regime ignores it.
        Assert.Equal(1024, SpectrumSpanPlan.For(1_000_000, 1024, 69_450_000, zoomFftSize: 65536).FftSize);
    }
}
