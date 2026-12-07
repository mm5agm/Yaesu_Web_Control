using System.Net;
using System.Net.Sockets;
using RadioWebControl.Core.Services.Spectrum;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

// Spur positions, wire format and filter on/off. Positions come from measurements.
public sealed class SdrSpurTests
{
    private static long[] Hz(IEnumerable<SpurModel.RfLine> l) => l.Select(x => x.Hz).ToArray();

    // ── RSP1B ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(10_000_000)]
    [InlineData(8_000_000)]
    [InlineData(6_000_000)]
    [InlineData(2_000_000)]
    [InlineData(1_000_000)]
    public void Rsp1b_ClockHarmonicAndItsMirrorAreOfferedAtTheMeasuredRates(double fs)
    {
        var l = Rsp1bSpurs.Lines(69_200_000, fs).ToArray();
        Assert.Contains(new SpurModel.RfLine(72_000_000, SpurKind.Tone), l);
        Assert.Contains(new SpurModel.RfLine(66_400_000, SpurKind.Replace), l);   // 2 f_c - 72 MHz
    }

    [Theory]
    [InlineData(125_000)]
    [InlineData(250_000)]
    [InlineData(500_000)]
    public void Rsp1b_NothingAtRatesItWasNotMeasuredAt(double fs)
        => Assert.Empty(Rsp1bSpurs.Lines(66_300_000, fs));

    [Fact]
    public void Rsp1b_LowIf2048_OffersVerifiedTuningDependentLinesOnlyInLowIf()
    {
        // f_c = 69.450 MHz -> 4*fc - 208 MHz = 69.800 MHz, 3*fc - 138 MHz = 70.350 MHz
        var lif = Rsp1bSpurs.Lines(69_450_000, 2_000_000, ifKHz: 2048).ToArray();
        Assert.Contains(new SpurModel.RfLine(69_800_000, SpurKind.Tone), lif);
        Assert.Contains(new SpurModel.RfLine(70_350_000, SpurKind.Tone), lif);

        // Moves 4x and 3x with tuning: f_c = 69.350 -> 69.400 MHz and 70.050 MHz
        var shifted = Rsp1bSpurs.Lines(69_350_000, 2_000_000, ifKHz: 2048).ToArray();
        Assert.Contains(new SpurModel.RfLine(69_400_000, SpurKind.Tone), shifted);
        Assert.Contains(new SpurModel.RfLine(70_050_000, SpurKind.Tone), shifted);

        // Absent in zero-IF (ifKHz = 0), even at 8 MHz hardware sample rate
        var zif8 = Rsp1bSpurs.Lines(69_450_000, 8_000_000, ifKHz: 0).ToArray();
        Assert.DoesNotContain(69_800_000L, Hz(zif8));
        Assert.DoesNotContain(70_350_000L, Hz(zif8));

        // Absent outside the measured IF neighbourhood
        var outOfRange = Rsp1bSpurs.Lines(66_300_000, 2_000_000, ifKHz: 2048).ToArray();
        Assert.DoesNotContain(4 * 66_300_000L - 208_000_000, Hz(outOfRange));
    }

    [Fact]
    public void Rsp1b_LowIf450_OffersVerifiedTuningDependentLineOnlyInLowIf450()
    {
        // f_c = 69.450 MHz -> 4*fc - 208.2 MHz = 69.600 MHz; f_c = 69.350 -> 69.200 MHz
        Assert.Contains(new SpurModel.RfLine(69_600_000, SpurKind.Tone), Rsp1bSpurs.Lines(69_450_000, 500_000, ifKHz: 450));
        Assert.Contains(new SpurModel.RfLine(69_200_000, SpurKind.Tone), Rsp1bSpurs.Lines(69_350_000, 500_000, ifKHz: 450));
        Assert.DoesNotContain(69_600_000L, Hz(Rsp1bSpurs.Lines(69_450_000, 500_000, ifKHz: 0)));
    }

    [Fact]
    public void Rsp1b_MixingLine_FollowsTheTuning_InsideTheMeasuredWindowOnly()
    {
        // 8 f_c - 464 MHz: f_c = 66.300 gives 66.400, and the line moves 8 Hz per Hz of tuning.
        Assert.Contains(66_400_000L, Hz(Rsp1bSpurs.Lines(66_300_000, 2_000_000)));
        Assert.Contains(66_800_000L, Hz(Rsp1bSpurs.Lines(66_350_000, 1_000_000)));

        Assert.DoesNotContain(8 * 66_100_000L - 464_000_000, Hz(Rsp1bSpurs.Lines(66_100_000, 2_000_000)));   // tuned outside 66.24-66.36
        Assert.DoesNotContain(8 * 66_300_000L - 464_000_000, Hz(Rsp1bSpurs.Lines(66_300_000, 10_000_000)));  // 10 Msps: not measured
        Assert.DoesNotContain(8 * 69_450_000L - 464_000_000, Hz(Rsp1bSpurs.Lines(69_450_000, 2_000_000)));   // the FT-991A tap
    }

    [Fact]
    public void Rsp1b_MirrorMovesTwiceAsFastAsTheTuning()
    {
        long m1 = Rsp1bSpurs.Lines(69_000_000, 10_000_000).Single(x => x.Kind == SpurKind.Replace).Hz;
        long m2 = Rsp1bSpurs.Lines(69_100_000, 10_000_000).Single(x => x.Kind == SpurKind.Replace).Hz;
        Assert.Equal(200_000, m2 - m1);
    }

    // ── FT-991A ──────────────────────────────────────────────────────────

    private static long Leak(string mode, long vfo, int ifShift = 0, int dataOffset = 0) =>
        Ft991aSpurs.Lines(vfo, mode, ifShift, 170, dataOffset).Single(x => x.Hz != 69_000_000).Hz;

    // Measured, raw IF relative to VFO + 69.450 MHz; about -24 Hz reference error. DATA-U: menu 064 = +1500.
    [Theory]
    [InlineData("USB",       0,  1476)]
    [InlineData("DATA-U", 1500,  1476)]
    [InlineData("LSB",       0, -1523)]
    [InlineData("CW-U",      0,   -24)]
    [InlineData("CW-L",      0,   -24)]
    [InlineData("AM",        0,   -24)]
    [InlineData("FM",        0,   -24)]
    [InlineData("C4FM",      0,   -24)]
    public void Ft991a_FirstLoLeakage_MatchesTheRecording(string mode, int dataOffset, int measured)
    {
        long expected = 3_730_000 + 69_450_000 + measured;
        Assert.InRange(Leak(mode, 3_730_000, dataOffset: dataOffset), expected - 30, expected + 30);
    }

    // Leakage not measured here; expected values come from the measured dial positions.
    [Theory]
    [InlineData("USB",     300,    0,  1800)]
    [InlineData("LSB",     300,    0, -1800)]
    [InlineData("CW-U",   -300,    0,  -300)]
    [InlineData("CW-L",    300,    0,  -300)]
    [InlineData("AM",      300,    0,     0)]   // IF SHIFT does not move AM
    [InlineData("DATA-U",    0,    0,     0)]   // PSK, or OTHERS with 064 at 0
    [InlineData("DATA-U",  300, 1500,  1800)]
    public void Ft991a_FirstLoLeakage_FollowsIfShiftAndMenu064(string mode, int ifShift, int dataOffset, int dialAt)
        => Assert.Equal(5_000_000 + 69_450_000 + dialAt, Leak(mode, 5_000_000, ifShift, dataOffset));

    [Fact]
    public void Ft991a_LeakageMovesOneForOneWithTheVfo()
        => Assert.Equal(250, Leak("USB", 1_000_250) - Leak("USB", 1_000_000));

    [Theory]
    [InlineData("DATA-L",   0, 1500, -1500)]
    [InlineData("RTTY-L",   0,    0,   -85)]
    [InlineData("RTTY-U",   0,    0,   -85)]
    [InlineData("RTTY-L", 300,    0,  -385)]
    [InlineData("RTTY-U", 300,    0,   215)]
    public void Ft991a_FirstLoLeakage_CoversDataLAndRtty(string mode, int ifShift, int dataOffset, int dialAt)
        => Assert.Equal(1_800_000 + 69_450_000 + dialAt, Leak(mode, 1_800_000, ifShift, dataOffset));

    [Theory]
    [InlineData("DATA-FM")]
    [InlineData("")]
    public void Ft991a_UnmeasuredModes_OnlyTheFixedSecondLo(string mode)
        => Assert.Equal(new[] { 69_000_000L }, Hz(Ft991aSpurs.Lines(3_700_000, mode, 0, 170, 0)));

    [Theory]
    [InlineData("DATA-U", false, true)]
    [InlineData("DATA-L", false, true)]
    [InlineData("RTTY-L", true, false)]
    [InlineData("RTTY-U", true, false)]
    public void Ft991a_UnknownMenuOffset_SkipsFirstLoToAvoidWrongSuppression(
        string mode, bool dataOffsetKnown, bool rttyShiftKnown)
        => Assert.Equal(
            new[] { 69_000_000L },
            Hz(Ft991aSpurs.Lines(1_850_000, mode, 0, 170, 1500, dataOffsetKnown, rttyShiftKnown)));

    [Theory]
    [InlineData("USB")]
    [InlineData("LSB")]
    public void Ft991a_NonMenuModes_EmitFirstLoEvenWhenMenuOffsetsUnknown(string mode)
        => Assert.Equal(2, Ft991aSpurs.Lines(1_850_000, mode, 0, 170, 0, dataOffsetKnown: false, rttyShiftKnown: false).Count());

    [Fact]
    public void ToBaseband_IsRelativeToThePhysicalTunedCentre()
    {
        var b = SpurModel.ToBaseband(new[] { new SpurModel.RfLine(69_000_000, SpurKind.Tone) }, 69_450_100).Single();
        Assert.Equal(-450_100, b.BasebandHz);
    }

    // ── wire ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task SpurSettings_SurviveTheWire()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        using var client = new TcpClient();
        var accept = listener.AcceptTcpClientAsync();
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
        using var server = await accept; listener.Stop();

        var got = new TaskCompletionSource<SpurSettingsPayload>();
        var reader = new ControlReader(server.GetStream());
        reader.SpurSettingsReceived += p => got.TrySetResult(p);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        _ = reader.RunAsync(cts.Token);

        var sent = new SpurSettingsPayload(
            new[] { "sdrplay-rsp1b", "custom-psu" },
            new[]
            {
                new SpurModel.RfLine(69_000_000, SpurKind.Tone),
                new SpurModel.RfLine(73_151_476, SpurKind.Tone),
                new SpurModel.RfLine(66_400_000, SpurKind.Replace),
            });
        await new FrameWriter(client.GetStream()).WriteSpurSettingsAsync(sent, cts.Token);

        var back = await got.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(sent.SdrProfileIds, back.SdrProfileIds);
        Assert.Equal(sent.Lines, back.Lines);

        await new FrameWriter(client.GetStream()).WriteSpurSettingsAsync(
            new SpurSettingsPayload(Array.Empty<string>(), Array.Empty<SpurModel.RfLine>()), cts.Token);
        cts.Cancel();
    }

    // ── the picture ──────────────────────────────────────────────────────

    private const int N = 4096;
    private const double Fs = 2_000_000;

    private static float[] Stream(long start, double lineHz, double amp, double noise, Random rng)
    {
        var x = new float[2 * N];
        for (int i = 0; i < N; i++)
        {
            double ph = 2 * Math.PI * lineHz * (start + i) / Fs;
            x[2 * i]     = (float)(noise * (rng.NextDouble() - 0.5) + amp * Math.Cos(ph));
            x[2 * i + 1] = (float)(noise * (rng.NextDouble() - 0.5) + amp * Math.Sin(ph));
        }
        return x;
    }

    private static int BinOf(double offsetHz) => (int)Math.Round(offsetHz / (Fs / N)) + N / 2;

    [Fact]
    public void WithNoLines_TheSpectrumIsBitForBitTheLegacyOne()
    {
        var legacy = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0 };
        var filtered = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0, Spurs = new SpurFilter(Fs) };
        var rng1 = new Random(7); var rng2 = new Random(7);
        for (int k = 0; k < 20; k++)
        {
            long s = (long)k * N;
            legacy.AddFrame(Stream(s, 300_000, 0.05, 0.01, rng1), N, N / Fs);
            filtered.AddFrame(Stream(s, 300_000, 0.05, 0.01, rng2), N, N / Fs, s);
            var a = legacy.SnapshotDb()!; var b = filtered.SnapshotDb()!;
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void ATone_IsRemovedFromTheDisplay_AndTheCallersSamplesAreNotTouched()
    {
        var p      = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0 };
        var legacy = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0 };
        var filter = new SpurFilter(Fs);
        filter.SetLines(new[] { new SpurLine(250_000, SpurKind.Tone) });
        p.Spurs = filter;
        var rng = new Random(8);
        float[] bins = null!, before = null!, raw = null!, copy = null!;
        for (int k = 0; k < 300; k++)
        {
            long s = (long)k * N;
            raw = Stream(s, 250_040, 0.05, 0.002, rng); copy = (float[])raw.Clone();   // 40 Hz off the nominal line
            legacy.AddFrame(raw, N, N / Fs); before = legacy.SnapshotDb()!;
            p.AddFrame(raw, N, N / Fs, s);   bins = p.SnapshotDb()!;
        }
        Assert.Equal(copy, raw);                                  // the raw path is untouched
        int k0 = BinOf(250_000);
        float Peak(float[] b) => Enumerable.Range(k0 - 2, 5).Max(i => b[i]);
        Assert.True(Peak(before) - Peak(bins) > 30, $"only {Peak(before) - Peak(bins):F1} dB removed");
        float floorB = bins.Skip(k0 + 20).Take(100).Average(), floorA = before.Skip(k0 + 20).Take(100).Average();
        Assert.InRange(floorB - floorA, -0.5, 0.5);               // the rest of the picture is not touched
    }

    [Fact]
    public void AReplaceLine_IsLevelledToItsNeighbours_AndTheRestIsLeftAlone()
    {
        var withLine = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0 };
        var legacy   = new SpectrumProcessor { DbFloor = -160f, AverageSeconds = 0 };
        var filter = new SpurFilter(Fs);
        filter.SetLines(new[] { new SpurLine(-300_000, SpurKind.Replace) });
        withLine.Spurs = filter;

        var x = Stream(0, -300_000, 0.01, 0.002, new Random(9));
        legacy.AddFrame(x, N, N / Fs);   var a = legacy.SnapshotDb()!;
        withLine.AddFrame(x, N, N / Fs, 0);   var b = withLine.SnapshotDb()!;

        int k0 = BinOf(-300_000);
        Assert.True(a[k0] - b[k0] > 20, "the line bin is still high");
        for (int i = 0; i < N; i++)
            if (Math.Abs(i - k0) > 1) Assert.Equal(a[i], b[i]);   // only its three bins changed
    }

    // ── Generic Spur Profiles (embedded JSON equivalence + validation + custom lifecycle) ──

    [Fact]
    public void BuiltInProfiles_LoadFromEmbeddedJsonResources()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), $"ywc-spur-empty-{Guid.NewGuid():N}");
        var store = new SpurProfileStore(tmpDir);
        var rsp1b = store.TryGet("sdrplay-rsp1b");
        var ft991a = store.TryGet("yaesu-ft991a");
        Assert.NotNull(rsp1b);
        Assert.NotNull(ft991a);
        Assert.True(rsp1b!.IsBuiltIn);
        Assert.True(ft991a!.IsBuiltIn);
        Assert.Equal(SpurProfileScope.Sdr, rsp1b.ParsedScope);
        Assert.Equal(SpurProfileScope.Radio, ft991a.ParsedScope);
    }

    // hwHz is the ADC rate: the effective rate times the decimation of the tune plan (ZIF 1 and 2 Msps run at 2 MHz, LIF 1 and 2 Msps at 8 MHz, LIF 500 kHz at 2 MHz).
    [Theory]
    [InlineData(69_200_000, 10_000_000, 10_000_000, 0)]
    [InlineData(69_450_000,  8_000_000,  8_000_000, 0)]
    [InlineData(69_450_000,  6_000_000,  6_000_000, 0)]
    [InlineData(69_450_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(69_350_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(69_550_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(69_450_000,  1_000_000,  8_000_000, 2048)]
    [InlineData(69_450_000,    500_000,  2_000_000, 450)]
    [InlineData(69_350_000,    500_000,  2_000_000, 450)]
    [InlineData(66_300_000,  2_000_000,  2_000_000, 0)]
    [InlineData(66_350_000,  1_000_000,  2_000_000, 0)]
    // Outside the measured conditions: tuned beyond 69.35-69.55 MHz, the ZIF mixing line in low-IF or at wrong ADC rate,
    // a low-IF line at the wrong ADC rate or an unmeasured effective rate / internal decimation (e.g. 250 kHz LIF uses ÷4 instead of ÷2).
    [InlineData(69_300_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(69_600_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(69_300_000,    500_000,  2_000_000, 450)]
    [InlineData(69_400_000,    250_000,  2_000_000, 450)]
    [InlineData(69_450_000,    500_000,  8_000_000, 2048)]
    [InlineData(66_300_000,  2_000_000,  8_000_000, 2048)]
    [InlineData(66_300_000,  2_000_000,  8_000_000, 0)]
    [InlineData(69_450_000,  2_000_000,  2_000_000, 2048)]
    [InlineData(69_450_000,    500_000,  8_000_000, 450)]
    public void BuiltInRsp1bJsonProfile_MatchesSpurModelOneToOne(double tuneHz, double rateHz, double hwHz, int ifKHz)
    {
        var store = new SpurProfileStore(Path.Combine(Path.GetTempPath(), $"ywc-spur-eq-{Guid.NewGuid():N}"));
        var profile = store.TryGet("sdrplay-rsp1b")!;
        var expected = SpurModel.ToBaseband(Rsp1bSpurs.Lines(tuneHz, rateHz, ifKHz, hwHz), tuneHz).ToArray();
        var actual = SpurProfileEvaluator.EvaluateSdrProfiles(
            new[] { profile },
            new SpurSdrContext("SDRplay RSP1B (240521A260)", "sdrplay:hw6-240521A260", tuneHz, rateHz, hwHz, ifKHz)).ToArray();
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("USB",    1_850_000,    0,  170,    0, true,  true)]
    [InlineData("LSB",    1_850_000,  300,  170,    0, true,  true)]
    [InlineData("DATA-U", 1_850_000,    0,  170, 1500, true,  true)]
    [InlineData("DATA-U", 1_850_000,    0,  170, 1500, false, true)]
    [InlineData("RTTY-L", 1_850_000, -300,  425,    0, true,  true)]
    [InlineData("RTTY-L", 1_850_000,    0,  170,    0, true,  false)]
    [InlineData("AM",     1_850_000,    0,  170,    0, true,  true)]
    [InlineData("DATA-FM",1_850_000,    0,  170,    0, true,  true)]
    public void BuiltInFt991aJsonProfile_MatchesFt991aSpursOneToOne(
        string mode, long vfoHz, int ifShift, int rttyShift, int dataOffset, bool dataKnown, bool rttyKnown)
    {
        var store = new SpurProfileStore(Path.Combine(Path.GetTempPath(), $"ywc-spur-eq2-{Guid.NewGuid():N}"));
        var profile = store.TryGet("yaesu-ft991a")!;
        var expected = Ft991aSpurs.Lines(vfoHz, mode, ifShift, rttyShift, dataOffset, dataKnown, rttyKnown).ToArray();
        var ctx = new SpurRadioContext(
            "FT-991A", "A", IfOutTapInUse: true, vfoHz, mode, ifShift, rttyShift, dataOffset, dataKnown, rttyKnown,
            () => YaesuIfOutOffset.DialIfHz("FT-991A", "A", mode, null, ifShift, 0, rttyShiftHz: rttyShift, dataOffsetHz: dataOffset));
        var actual = SpurProfileEvaluator.EvaluateRadioProfiles(new[] { profile }, ctx).ToArray();
        Assert.Equal(expected, actual);
    }

    private const string OneRule = """{"type":"rfFixed","freqHz":70000000,"kind":"tone"}""";

    private static string ProfileJson(string id, string extra = "") =>
        $$"""{"schemaVersion":1,"id":"{{id}}","name":"P {{id}}","scope":"sdr",{{extra}}"rules":[{{OneRule}}]}""";

    [Fact]
    public void ProfileId_WithATrailingNewline_IsInvalid()
    {
        Assert.True(SpurProfileValidator.IsValidId("shack-psu"));
        Assert.False(SpurProfileValidator.IsValidId("shack-psu\n"));
        Assert.False(SpurProfileValidator.IsValidId("shack psu"));
    }

    [Fact]
    public void ProfileJson_WithAnUnknownMember_IsRejected()
    {
        Assert.True(SpurProfileValidator.TryParseAndValidate(ProfileJson("ok"), false, out _, out _));
        Assert.False(SpurProfileValidator.TryParseAndValidate(ProfileJson("typo", "\"descripton\":\"x\","), false, out _, out var err));
        Assert.Contains("descripton", err);
    }

    [Fact]
    public void SpurProfileStore_DeletesTheFileThatHoldsTheId_AndWritesAtomically()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-spur-map-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "my-copy.json"), ProfileJson("hand-made"));   // file name != id
            var store = new SpurProfileStore(dir);
            Assert.NotNull(store.TryGet("hand-made"));

            // Importing the same id replaces that file instead of creating a second one with the same id.
            Assert.True(store.TryImportCustom(ProfileJson("hand-made"), out _, out var err), err);
            Assert.Equal(new[] { "my-copy.json" }, Directory.GetFiles(dir).Select(Path.GetFileName).ToArray());
            Assert.Empty(store.GetInvalid());

            Assert.True(store.TryDeleteCustom("hand-made", out err), err);
            Assert.Empty(Directory.GetFiles(dir));
            Assert.Null(store.TryGet("hand-made"));
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void SpurProfileStore_ReloadIfChanged_RereadsOnlyAfterTheFolderChanged()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-spur-stamp-{Guid.NewGuid():N}");
        try
        {
            var store = new SpurProfileStore(dir);
            Assert.False(store.ReloadIfChanged());
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "late.json"), ProfileJson("late"));
            Assert.True(store.ReloadIfChanged());
            Assert.NotNull(store.TryGet("late"));
            Assert.False(store.ReloadIfChanged());
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void SpurProfileStore_ImportsEvaluatesAndDeletesCustomProfile_AndRejectsInvalidInputs()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), $"ywc-spur-custom-{Guid.NewGuid():N}");
        try
        {
            var store = new SpurProfileStore(tmpDir);

            // Reject path traversal, built-in collision, unknown type, bad schemaVersion
            Assert.False(store.TryImportCustom("""{"schemaVersion":1,"id":"../evil","name":"Bad","scope":"sdr","rules":[{"type":"rfFixed","freqHz":70000000,"kind":"tone"}]}""", out _, out _));
            Assert.False(store.TryImportCustom("""{"schemaVersion":1,"id":"sdrplay-rsp1b","name":"Clash","scope":"sdr","rules":[{"type":"rfFixed","freqHz":70000000,"kind":"tone"}]}""", out _, out _));
            Assert.False(store.TryImportCustom("""{"schemaVersion":2,"id":"bad-ver","name":"Bad","scope":"sdr","rules":[{"type":"rfFixed","freqHz":70000000,"kind":"tone"}]}""", out _, out _));
            Assert.False(store.TryImportCustom("""{"schemaVersion":1,"id":"bad-type","name":"Bad","scope":"sdr","rules":[{"type":"scriptEval","freqHz":70000000,"kind":"tone"}]}""", out _, out _));

            // Import valid custom profile with basebandFixed + rfFixed
            string validJson = """
            {
              "schemaVersion": 1,
              "id": "shack-psu-birdies",
              "name": "Shack PSU Birdies",
              "scope": "sdr",
              "rules": [
                { "id": "bb1", "type": "basebandFixed", "offsetHz": 125000, "kind": "tone" },
                { "id": "rf1", "type": "rfFixed", "freqHz": 69550000, "kind": "replace" }
              ]
            }
            """;
            Assert.True(store.TryImportCustom(validJson, out var imported, out var err), err);
            Assert.NotNull(imported);
            Assert.False(imported!.IsBuiltIn);

            var lines = SpurProfileEvaluator.EvaluateSdrProfiles(
                new[] { imported },
                new SpurSdrContext("Any SDR", "soapy:rtlsdr", 69_450_000, 2_000_000, 2_000_000, 0));
            Assert.Equal(2, lines.Count);
            Assert.Equal(new SpurLine(125_000, SpurKind.Tone), lines[0]);
            Assert.Equal(new SpurLine(100_000, SpurKind.Replace), lines[1]);

            // Built-in cannot be deleted; custom can be deleted
            Assert.False(store.TryDeleteCustom("sdrplay-rsp1b", out _));
            Assert.True(store.TryDeleteCustom("shack-psu-birdies", out _));
            Assert.Null(store.TryGet("shack-psu-birdies"));
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, recursive: true);
        }
    }
}
