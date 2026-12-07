using System.Globalization;
using System.Text.RegularExpressions;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

public sealed class SdrWideSpanPlanTests
{
    public static TheoryData<double> Spans()
    {
        var d = new TheoryData<double>();
        foreach (var s in SpectrumSpanPlan.ValidSpans) d.Add(s);
        return d;
    }

    [Theory]
    [MemberData(nameof(Spans))]
    public void EverySpan_IsDeliveredByTheDevice(double span)
    {
        var plan = SpectrumSpanPlan.For(span, 16384, 9_000_000);
        Assert.True(plan.HardwareRateHz >= span, $"{span} Hz: rate {plan.HardwareRateHz}");
        Assert.Equal(plan.HardwareRateHz, SdrplayDevice.PlanFor(plan.HardwareRateHz).AchievedRateHz);
    }

    [Fact]
    public void FiveMegahertz_IsCroppedOutOfSixMsps()
    {
        var plan = SpectrumSpanPlan.For(5_000_000, 16384, 9_000_000);
        Assert.Equal(6_000_000, plan.HardwareRateHz);
        Assert.Equal(5_000_000, plan.ViewSpanHz);
        Assert.True(plan.Crops);
    }

    [Fact]
    public void EightMegahertz_SendsTheWholeStream()
    {
        var plan = SpectrumSpanPlan.For(8_000_000, 16384, 9_000_000);
        Assert.Equal(8_000_000, plan.HardwareRateHz);
        Assert.False(plan.Crops);
    }

    // The receiver configuration of every span in normal operation: ADC rate, IF kHz, filter kHz, IQ rate.
    [Theory]
    [InlineData(1_000, 2_000_000, 450, 200, 125_000)]
    [InlineData(100_000, 2_000_000, 450, 200, 125_000)]
    [InlineData(200_000, 2_000_000, 450, 300, 250_000)]
    [InlineData(500_000, 2_000_000, 450, 600, 500_000)]
    [InlineData(1_000_000, 8_000_000, 2048, 5000, 1_000_000)]
    [InlineData(2_000_000, 8_000_000, 2048, 5000, 2_000_000)]
    [InlineData(5_000_000, 6_000_000, 0, 5000, 6_000_000)]
    [InlineData(8_000_000, 8_000_000, 0, 8000, 8_000_000)]
    public void Span_RunsTheReceiverAsListed(double span, double fs, int ifKHz, int bwKHz, double iqRate)
    {
        var tune = SdrplayDevice.PlanFor(SpectrumSpanPlan.For(span, 1024, 9_000_000).HardwareRateHz);
        Assert.Equal((fs, ifKHz, bwKHz, iqRate), (tune.HardwareRateHz, tune.IfType, tune.BwType, tune.AchievedRateHz));
    }

    [Theory]
    [MemberData(nameof(Spans))]
    public void NoSpan_RunsTheAdcAboveEightMsps(double span)
        => Assert.True(SdrplayDevice.PlanFor(SpectrumSpanPlan.For(span, 1024, 9_000_000).HardwareRateHz).HardwareRateHz <= 8_000_000);

    // Every bin of the view reaches the browser: the wire cap covers the longest FFT.
    [Theory]
    [InlineData(2048)]
    [InlineData(2049)]
    [InlineData(65536)]
    public void Frame_KeepsEveryBin(int n)
    {
        var bins = Enumerable.Range(0, n).Select(i => -150f + i % 1000 * 0.1f).ToArray();
        object packed = SdrManager.PackBins(bins.ToArray());
        if (n <= 2048) { Assert.Equal(n, Assert.IsType<float[]>(packed).Length); return; }
        var bytes = Assert.IsType<byte[]>(packed);
        Assert.Equal(n * 2, bytes.Length);
        for (int i = 0; i < n; i += 997)
            Assert.Equal(bins[i], BitConverter.ToInt16(bytes, i * 2) / 10f, 0.051f);
    }

    [Theory]
    [InlineData(512, true)]
    [InlineData(16384, true)]
    [InlineData(65536, true)]
    [InlineData(256, false)]
    [InlineData(131072, false)]
    [InlineData(3000, false)]
    public void WideFftSize_IsAPowerOfTwoFrom512To65536(int n, bool valid)
        => Assert.Equal(valid, SpectrumSpanPlan.IsValidWideFftSize(n));
}

// Fails when a view lacks a span.
public sealed class SdrSpanExposureTests
{
    private static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }

    private static string Read(string rel) => File.ReadAllText(Path.Combine(Root(), rel));

    public static TheoryData<double> Spans()
    {
        var d = new TheoryData<double>();
        foreach (var s in SpectrumSpanPlan.ValidSpans) d.Add(s);
        return d;
    }

    [Theory]
    [MemberData(nameof(Spans))]
    public void Settings_OffersEverySpan(double span)
        => Assert.Matches($"<option value=\"{span:0}\">", Read("Pages/Settings.cshtml"));

    // Classic's and Experimental's buttons leave out 15, 30 and 40 kHz for room (see SpectrumSpanPlan).
    [Theory]
    [MemberData(nameof(Spans))]
    public void SpanButtons_CoverEverySpanButTheThreeLeftOut(double span)
    {
        if (span is 15_000 or 30_000 or 40_000) return;
        foreach (var file in new[] { "Pages/Index.cshtml", "Pages/FlexPartials/_SpectrumA.cshtml", "Pages/FlexPartials/_SpectrumB.cshtml" })
        {
            var text = Read(file);
            var vfos = file.EndsWith("_SpectrumA.cshtml") ? new[] { "A" }
                     : file.EndsWith("_SpectrumB.cshtml") ? new[] { "B" } : new[] { "A", "B" };
            foreach (var v in vfos)
                Assert.True(Regex.IsMatch(text, $"data-hz=\"{span:0}\" data-vfo=\"{v}\""), $"{file}: no {span} Hz button for VFO {v}");
        }
    }

    [Theory]
    [InlineData("wwwroot/js/ui/radio-panel-yaesu.js")]
    [InlineData("wwwroot/js/ui/radio-spectrum-yaesu.js")]
    [InlineData("wwwroot/js/ui/rtty-contest-yaesu.js")]
    public void ViewScripts_ListEverySpan(string file)
    {
        var m = Regex.Match(Read(file), @"\[(1e3,[^\]]*)\]");
        Assert.True(m.Success, $"{file}: no span list");
        var listed = m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries)
            .Select(x => double.Parse(x, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(SpectrumSpanPlan.ValidSpans, listed);
    }
}
