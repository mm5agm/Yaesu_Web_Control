using System.Numerics;
using RadioWebControl.Core.Services.Spectrum;
using Xunit;
using Xunit.Abstractions;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

// What the SIMD pipeline must still do as the dB-EMA one did: levels, time response, and what a change leaves behind.
public sealed class SpectrumProcessorRegressionTests
{
    private readonly ITestOutputHelper _out;
    public SpectrumProcessorRegressionTests(ITestOutputHelper o) => _out = o;

    private static float[] Iq(int n, Random? rng, double noise, params (double bin, double amp)[] tones)
    {
        var iq = new float[n * 2];
        for (int i = 0; i < n; i++)
        {
            double r = 0, q = 0;
            foreach (var (bin, amp) in tones)
            {
                double ph = 2 * Math.PI * bin * i / n;
                r += amp * Math.Cos(ph); q += amp * Math.Sin(ph);
            }
            if (rng != null)
            {
                r += noise * (rng.NextDouble() - 0.5); q += noise * (rng.NextDouble() - 0.5);
            }
            iq[2 * i] = (float)r; iq[2 * i + 1] = (float)q;
        }
        return iq;
    }

    // Window, subtract the frame mean, DFT in double, |X|^2 / N^2 in dB, bin 0 at -SR/2.
    private static double[] ReferenceDb(float[] iq, int n, SpectrumWindowKind kind)
    {
        var w = SpectrumWindow.Create(kind, n);
        double mi = 0, mq = 0;
        for (int i = 0; i < n; i++) { mi += iq[2 * i]; mq += iq[2 * i + 1]; }
        mi /= n; mq /= n;
        var x = new Complex[n];
        for (int i = 0; i < n; i++) x[i] = new Complex((iq[2 * i] - mi) * w[i], (iq[2 * i + 1] - mq) * w[i]);
        var db = new double[n];
        for (int k = 0; k < n; k++)
        {
            Complex s = 0;
            for (int t = 0; t < n; t++) s += x[t] * Complex.FromPolarCoordinates(1, -2 * Math.PI * k * t / n);
            db[(k + n / 2) % n] = 10 * Math.Log10(s.Magnitude * s.Magnitude / ((double)n * n) + 1e-20);
        }
        return db;
    }

    [Theory]
    [InlineData(SpectrumWindowKind.Hann)]
    [InlineData(SpectrumWindowKind.Hamming)]
    [InlineData(SpectrumWindowKind.BlackmanHarris)]
    public void The_processor_follows_a_double_precision_reference_on_a_busy_frame(SpectrumWindowKind kind)
    {
        const int n = 1024;
        var iq = Iq(n, new Random(3), 1e-4, (100.37, 0.1), (131.6, 1e-4), (-250.5, 0.01));
        var p = new SpectrumProcessor { Window = kind, DbFloor = -200f, AverageSeconds = 0 };
        p.AddFrame(iq, n, 0.01);
        var got = p.SnapshotDb()!;
        var want = ReferenceDb(iq, n, kind);
        double worst = 0; int at = 0;
        for (int i = 0; i < n; i++) if (want[i] > -130 && Math.Abs(got[i] - want[i]) > worst) { worst = Math.Abs(got[i] - want[i]); at = i; }
        _out.WriteLine($"{kind}: largest difference {worst:0.0000} dB at bin {at}: got {got[at]:0.00}, want {want[at]:0.00}; median level {want.Order().ElementAt(n / 2):0.0} dB");
        Assert.True(worst < 0.1, $"{worst} dB");   // float32 rounding, seen only ~100 dB under the strongest tone
    }

    [Theory]
    [InlineData(SpectrumWindowKind.Hann, 1.42)]
    [InlineData(SpectrumWindowKind.Hamming, 1.75)]
    [InlineData(SpectrumWindowKind.BlackmanHarris, 0.83)]
    public void A_tone_half_a_bin_off_reads_low_by_the_scalloping_loss_only(SpectrumWindowKind kind, double loss)
    {
        const int n = 2048;
        double Peak(double bin)
        {
            var p = new SpectrumProcessor { Window = kind, AverageSeconds = 0 };
            p.AddFrame(Iq(n, null, 0, (bin, 0.1)), n, 0.01);
            return p.SnapshotDb()!.Max();
        }
        Assert.Equal(loss, Peak(300) - Peak(300.5), 0.03);
    }

    [Fact]
    public void A_step_in_level_follows_the_time_constant()
    {
        const int n = 1024; const double tau = 0.1, dt = 0.01;
        var p = new SpectrumProcessor { AverageSeconds = tau };
        for (int i = 0; i < 100; i++) p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, dt);
        double P(float[] db) => Math.Pow(10, db.Max() / 10);
        double before = P(p.SnapshotDb()!);
        for (int i = 0; i < 10; i++) p.AddFrame(Iq(n, null, 0, (100, 0.2)), n, dt);   // one tau later
        double after = P(p.SnapshotDb()!);
        double reached = (after - before) / (4 * before - before);
        Assert.Equal(1 - Math.Exp(-1), reached, 0.04);
    }

    [Fact]
    public void The_first_frame_is_shown_as_it_is_and_a_longer_average_does_not_start_from_zero()
    {
        const int n = 1024;
        var p = new SpectrumProcessor { AverageSeconds = 10 };
        p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, 0.01);
        Assert.Equal(20 * Math.Log10(0.05), p.SnapshotDb()!.Max(), 0.1);
    }

    [Fact]
    public void Changing_the_window_drops_the_average_of_the_old_one()
    {
        const int n = 1024;
        var p = new SpectrumProcessor { AverageSeconds = 10, DbFloor = -200f };
        for (int i = 0; i < 50; i++) p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, 0.01);
        p.Window = SpectrumWindowKind.BlackmanHarris;
        p.AddFrame(Iq(n, null, 0, (100, 0.01)), n, 0.01);
        Assert.Equal(20 * Math.Log10(0.005), p.SnapshotDb()!.Max(), 0.1);
    }

    [Fact]
    public void Changing_the_length_starts_a_new_average_of_the_new_length()
    {
        var p = new SpectrumProcessor { AverageSeconds = 10 };
        for (int i = 0; i < 20; i++) p.AddFrame(Iq(1024, null, 0, (100, 0.1)), 1024, 0.01);
        p.AddFrame(Iq(4096, null, 0, (400, 0.01)), 4096, 0.01);
        var db = p.SnapshotDb()!;
        Assert.Equal(4096, db.Length);
        Assert.Equal(20 * Math.Log10(0.005), db.Max(), 0.1);
    }

    [Fact]
    public void Gain_and_clamp_changes_need_no_reset_because_the_average_is_of_power()
    {
        const int n = 1024;
        var p = new SpectrumProcessor { AverageSeconds = 10 };
        for (int i = 0; i < 20; i++) p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, 0.01);
        double a = p.SnapshotDb()!.Max();
        p.GainLinear = 2f;
        Assert.Equal(a + 6.02, p.SnapshotDb()!.Max(), 0.05);
    }

    [Fact]
    public void A_non_finite_sample_neither_poisons_the_average_nor_shows_as_full_scale()
    {
        const int n = 1024;
        var p = new SpectrumProcessor { AverageSeconds = 0.1 };
        for (int i = 0; i < 20; i++) p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, 0.01);
        var bad = Iq(n, null, 0, (100, 0.1));
        bad[10] = float.NaN;
        p.AddFrame(bad, n, 0.01);
        for (int i = 0; i < 20; i++) p.AddFrame(Iq(n, null, 0, (100, 0.1)), n, 0.01);
        var db = p.SnapshotDb()!;
        Assert.All(db, x => Assert.True(float.IsFinite(x) && x <= 0f && x >= -120f));
        Assert.Equal(20 * Math.Log10(0.05), db.Max(), 0.1);
    }
}
