using System.Net;
using System.Net.Sockets;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

// Receiver override and limits, device report, correction and the receiver controls.

public sealed class SdrTuneOverrideTests
{
    [Theory]
    [InlineData("lif")]
    [InlineData("zif")]
    [InlineData("8000000,2048,5000,2")]
    [InlineData("2000000,450,600,1")]
    [InlineData("10000000,0,8000,1")]   // above 8 MS/s: investigation only
    [InlineData("2000000,0,5000,1")]
    public void Valid_RoundTripsThroughTheWorkerArgument(string arg)
        => Assert.Equal(arg, SdrTuneOverride.Parse(arg)!.ToArg());

    [Theory]
    [InlineData("auto")]
    [InlineData("11000000,0,8000,1")]
    [InlineData("2000000,0,1000,1")]    // no such filter
    [InlineData("2000000,0,5000,3")]    // no such decimation
    [InlineData("8000000,0,200,64")]    // the API refuses above 32
    [InlineData("6000000,450,600,1")]   // not a low-IF setting
    [InlineData("6000000,1620,1536,1")] // output rate not measured
    [InlineData("abc,0,5000,1")]        // not a number: an error, not a FormatException
    [InlineData("2000000,x,5000,1")]
    public void Unsupported_IsAnError(string arg)
        => Assert.Throws<ArgumentException>(() => SdrTuneOverride.Parse(arg));

    [Theory]
    [InlineData(6_000_000)]
    [InlineData(8_000_000)]
    public void LowIf_WhereThereIsNone_IsAnError(double rate)
        => Assert.Throws<InvalidOperationException>(() => SdrplayDevice.PlanFor(rate, new SdrTuneOverride("lif")));

    [Fact]
    public void SettingsThatCannotCarryTheSpan_AreAnError()
        => Assert.Throws<InvalidOperationException>(
            () => SdrplayDevice.PlanFor(2_000_000, new SdrTuneOverride(null, 2_000_000, 450, 600, 1)));

    [Fact]
    public void Explicit_IsRunAsGiven()
    {
        var plan = SdrplayDevice.PlanFor(2_000_000, new SdrTuneOverride(null, 10_000_000, 0, 8000, 4));
        Assert.Equal((10_000_000d, 0, 8000, 2_500_000d), (plan.HardwareRateHz, plan.IfType, plan.BwType, plan.AchievedRateHz));
    }

    [Theory]
    [InlineData(125_000)]
    [InlineData(2_000_000)]
    public void ZeroIf_DeliversTheRateAsked(double rate)
    {
        var plan = SdrplayDevice.PlanFor(rate, new SdrTuneOverride("zif"));
        Assert.Equal((rate, 0), (plan.AchievedRateHz, plan.IfType));
    }

    [Fact]
    public void ZeroIf_KeepsTheFiveMegahertzFilterAtTwoMsps()
    {
        var plan = SdrplayDevice.PlanFor(2_000_000, new SdrTuneOverride("zif"));
        Assert.Equal((2_000_000d, 5000), (plan.HardwareRateHz, plan.BwType));
    }
}

public sealed class SdrplayLimitsTests
{
    [Theory]
    [InlineData(6,   9_000_000,   6)]
    [InlineData(6,   100_000_000, 9)]
    [InlineData(6,   1_200_000_000, 8)]
    [InlineData(255, 55_000_000,  6)]
    [InlineData(1,   9_000_000,   3)]
    [InlineData(2,   500_000_000, 5)]
    public void LnaStates_DependOnModelAndFrequency(byte hwVer, double rfHz, int max)
        => Assert.Equal(max, SdrplayLimits.MaxLnaState(hwVer, rfHz));

    [Theory]
    [InlineData(2_000_000,  -60)]
    [InlineData(8_000_000,  -60)]
    [InlineData(10_000_000, -48)]
    public void AgcSetPoint_IsValidForTheRate(double fs, int setPoint)
        => Assert.Equal(setPoint, SdrplayLimits.AgcSetPointDbfs(fs));

    [Theory]
    [InlineData(6_000_000,  14)]
    [InlineData(8_000_000,  12)]
    [InlineData(10_000_000, 8)]
    public void AdcBits_FollowTheRate(double fs, int bits)
        => Assert.Equal(bits, SdrplayLimits.AdcBits(6, fs));

    [Theory]
    [InlineData("gain|", "gain", null)]
    [InlineData("correction|refused (error 5)", "correction", "refused (error 5)")]
    public void ApplyResult_Parses(string wire, string kind, string? error)
        => Assert.Equal(new ApplyResultMsg(kind, error), FrameReader.ParseApplyResult(wire));
}

public sealed class SdrDeviceInfoWireTests
{
    private static async Task<(NetworkStream server, NetworkStream client, IDisposable cleanup)> Pair()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var client = new TcpClient();
        var accept = listener.AcceptTcpClientAsync();
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
        var server = await accept;
        listener.Stop();
        return (server.GetStream(), client.GetStream(), new Both(server, client));
    }

    private sealed record Both(TcpClient A, TcpClient B) : IDisposable
    {
        public void Dispose() { A.Dispose(); B.Dispose(); }
    }

    [Fact]
    public async Task DeviceInfo_RoundTripsWithItsJson()
    {
        var (s, c, cleanup) = await Pair();
        using var _ = cleanup;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        const string json = "{\"device\":\"RSP1B\",\"fsHz\":8000000,\"ifMode\":\"lif\",\"note\":\"é日本\"}";
        await new FrameWriter(s).WriteDeviceInfoAsync(json, cts.Token);
        var msg = await new FrameReader(c).ReadAsync(cts.Token);
        Assert.Equal(new DeviceInfoMsg(json), msg);
    }

    // The spectrum sender, the status messages and the device report share one stream.
    [Fact]
    public async Task ConcurrentWriters_DoNotCorruptTheFraming()
    {
        var (s, c, cleanup) = await Pair();
        using var _ = cleanup;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var w = new FrameWriter(s);
        const int each = 150;
        var bins = Enumerable.Range(0, 2048).Select(i => (float)i).ToArray();

        var writers = new[]
        {
            Task.Run(async () => { for (int i = 0; i < each; i++) await w.WriteSpectrumAsync((ulong)i, 9_000_000, 2_000_000, bins, cts.Token); }),
            Task.Run(async () => { for (int i = 0; i < each; i++) await w.WriteStatusAsync("streaming", cts.Token); }),
            Task.Run(async () => { for (int i = 0; i < each; i++) await w.WriteDeviceInfoAsync("{\"i\":" + i + "}", cts.Token); }),
        };

        var reader = new FrameReader(c);
        int frames = 0, status = 0, info = 0;
        for (int n = 0; n < each * 3; n++)
        {
            switch (await reader.ReadAsync(cts.Token))
            {
                case SpectrumFrameMsg f: frames++; Assert.Equal(bins.Length, f.Bins.Length); break;
                case StatusUpdateMsg m:  status++; Assert.Equal("streaming", m.Status); break;
                case DeviceInfoMsg d:    info++;   Assert.StartsWith("{\"i\":", d.Json); break;
                default: Assert.Fail("framing lost"); break;
            }
        }
        await Task.WhenAll(writers);
        Assert.Equal((each, each, each), (frames, status, info));
    }
}

public sealed class SdrCorrectionTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(-1, false)]
    public void DcCal_IsZeroToThree(int dcCal, bool valid)
        => Assert.Equal(valid, new CorrectionSettingsPayload(true, true, dcCal).IsValid);

    [Fact]
    public void Default_IsTheApiDefault()
        => Assert.Equal(new CorrectionSettingsPayload(true, true, 3), CorrectionSettingsPayload.Default);

    [Fact]
    public void Stored_PerVfo_AndFallsBackToDefaultWhenInvalid()
    {
        var s = new Yaesu_Web_Control.Models.ApplicationSettings { SdrDcEnableA = false, SdrDcCalA = 1, SdrIqEnableB = false, SdrDcCalB = 9 };
        Assert.Equal(new CorrectionSettingsPayload(false, true, 1), SdrManager.CorrectionFor("A", s));
        Assert.Equal(CorrectionSettingsPayload.Default, SdrManager.CorrectionFor("B", s));
    }

    [Fact]
    public async Task OverTheWire_TheWorkerReceivesWhatMainSent()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new TcpClient();
        var accept = listener.AcceptTcpClientAsync();
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
        using var server = await accept;
        listener.Stop();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var got = new TaskCompletionSource<CorrectionSettingsPayload>();
        var reader = new ControlReader(client.GetStream());
        reader.CorrectionSettingsReceived += c => got.TrySetResult(c);
        _ = reader.RunAsync(cts.Token);

        var sent = new CorrectionSettingsPayload(false, true, 2);
        await new FrameWriter(server.GetStream()).WriteCorrectionSettingsAsync(sent, cts.Token);
        Assert.Equal(sent, await got.Task.WaitAsync(cts.Token));
    }
}

// Fails when a view lacks the receiver controls.
public sealed class SdrExposureTests
{
    private static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }

    private static string Read(string rel) => File.ReadAllText(Path.Combine(Root(), rel));

    private const string ReceiverModule = "/js/sdr/sdr-receiver-controls.js";

    public static TheoryData<string> Views() => RefineEveryViewTests.Views();

    [Theory]
    [MemberData(nameof(Views))]
    public void A_view_that_draws_the_spectrum_has_the_receiver_controls(string view)
        => Assert.True(Read(view).Contains(ReceiverModule),
            $"{view} draws the spectrum but has no receiver controls. Add the RX button from {ReceiverModule} " +
            "(addReceiverTo for a tool strip, receiverButton for a page's own markup).");
}

public sealed class SdrApplyAndRollbackTests
{
    [Fact]
    public async Task Live_gain_refusal_returns_error_and_does_not_save()
    {
        await using var env = await FakeWorkerEnv.StartAsync(gainError: _ => "LNA state refused (error 5)");
        var (applied, error) = await env.Manager.ApplyGainAsync("A", new GainSettingsPayload(GainMode.Fixed, 30, 8));
        Assert.False(applied);
        Assert.Equal("LNA state refused (error 5)", error);
        Assert.Equal(40, env.Settings.Current.SdrGrDbA);
        Assert.Equal(0, env.Settings.Current.SdrLnaStateA);
    }

    [Fact]
    public async Task Live_gain_acceptance_succeeds_and_saves()
    {
        await using var env = await FakeWorkerEnv.StartAsync(gainError: _ => null);
        var (applied, error) = await env.Manager.ApplyGainAsync("A", new GainSettingsPayload(GainMode.Fixed, 35, 2));
        Assert.True(applied);
        Assert.Null(error);
        Assert.Equal(35, env.Settings.Current.SdrGrDbA);
        Assert.Equal(2, env.Settings.Current.SdrLnaStateA);
    }

    [Fact]
    public async Task Live_correction_refusal_returns_error_and_does_not_save()
    {
        await using var env = await FakeWorkerEnv.StartAsync(corrError: _ => "Correction refused (error 5)");
        var (applied, error) = await env.Manager.ApplyCorrectionAsync("A", new CorrectionSettingsPayload(false, false, 1));
        Assert.False(applied);
        Assert.Equal("Correction refused (error 5)", error);
        Assert.True(env.Settings.Current.SdrDcEnableA);
        Assert.True(env.Settings.Current.SdrIqEnableA);
        Assert.Equal(3, env.Settings.Current.SdrDcCalA);
    }

    [Fact]
    public async Task Failed_fft_restart_returns_error_and_restores_all_fft_settings()
    {
        await using var env = await FakeWorkerEnv.StartAsync(failOnStartCount: n => n >= 2 ? "Device failed to reopen" : null);
        var (_, _, _, error) = await env.Manager.ApplyFftAsync(new FftSettingsPayload(2, 400), zoomFftSize: 32768, wideFftSize: 4096);
        Assert.Equal("Device failed to reopen", error);
        Assert.Equal(1024, env.Settings.Current.SdrFftSize);
        Assert.Equal(16384, env.Settings.Current.SdrZoomFftSize);
        Assert.Equal(0, env.Settings.Current.SdrFftWindow);
        Assert.Equal(100, env.Settings.Current.SdrAverageMs);
    }

    [Fact]
    public async Task Failed_tune_restart_returns_error_and_restores_previous_tune()
    {
        await using var env = await FakeWorkerEnv.StartAsync(failOnStartCount: n => n >= 2 ? "Tune rejected" : null);
        string? error = await env.Manager.ApplyTuneAsync("A", new SdrTuneOverride("zif"));
        Assert.Equal("Tune rejected", error);
        Assert.Null(env.Manager.TuneFor("A"));
    }

    [Fact]
    public async Task Failed_settings_sdr_restart_restores_previous_settings()
    {
        await using var env = await FakeWorkerEnv.StartAsync(failOnStartCount: n => n >= 2 ? "Device unavailable" : null);
        var previous = Yaesu_Web_Control.Pages.SettingsModel.SdrSettingsSnapshot.Capture(env.Settings.Current);
        var updated = env.Settings.Current;
        updated.SdrSampleRateHzA = 8_000_000;
        updated.SdrFftSize = 4096;
        await env.Settings.SaveSettingsAsync(updated);

        var outcome = await Yaesu_Web_Control.Pages.SettingsModel.ApplySdrRestartOrRollbackAsync(
            env.Manager, env.Settings, updated, previous, changedA: true, changedB: false);

        Assert.Equal("Device unavailable", outcome.Error);
        Assert.True(outcome.RolledBack);
        Assert.Equal(2_000_000, env.Settings.Current.SdrSampleRateHzA);
        Assert.Equal(1024, env.Settings.Current.SdrFftSize);
    }

    [Theory]
    [InlineData("SDRplay device '2405242660' (hwVer 6) not found. Check it is connected.")]
    [InlineData("sdrplay_api_Open failed (error 2). Is the SDRplay API service running?")]
    [InlineData("SoapySDR: could not open device 'driver=rtlsdr'")]
    public async Task Missing_device_on_settings_save_keeps_new_settings_without_rollback(string missingError)
    {
        await using var env = await FakeWorkerEnv.StartAsync(failOnStartCount: n => n >= 2 ? missingError : null);
        var previous = Yaesu_Web_Control.Pages.SettingsModel.SdrSettingsSnapshot.Capture(env.Settings.Current);
        var updated = env.Settings.Current;
        updated.SdrDeviceKeyA = "sdrplay:hw6-2405242660";
        updated.SdrSampleRateHzA = 8_000_000;
        await env.Settings.SaveSettingsAsync(updated);

        var outcome = await Yaesu_Web_Control.Pages.SettingsModel.ApplySdrRestartOrRollbackAsync(
            env.Manager, env.Settings, updated, previous, changedA: true, changedB: false);

        Assert.Equal(missingError, outcome.Error);
        Assert.False(outcome.RolledBack);
        Assert.Equal("sdrplay:hw6-2405242660", env.Settings.Current.SdrDeviceKeyA);
        Assert.Equal(8_000_000, env.Settings.Current.SdrSampleRateHzA);
    }

    // The FT-710's own scope sends no device info, only status and frames.
    // Its "streaming" status must count as started, or every settings save
    // that picks it waits out the start timeout and is undone (F1EZG, 2026-12-22).
    private static async Task<(SdrManager Manager, InMemorySettings Settings)> StartFt710ScopeAsync(bool sendStreaming)
    {
        var settings = new InMemorySettings(new Yaesu_Web_Control.Models.ApplicationSettings
        {
            RadioModel       = "FT-710",
            SdrDeviceKeyA    = "sdrplay:hw6-TEST",
            SdrSampleRateHzA = 2_000_000,
            SdrFftSize       = 1024,
        });
        var acc = new AccScopeService(Microsoft.Extensions.Logging.Abstractions.NullLogger<AccScopeService>.Instance);
        var state = (Yaesu_Web_Control.Services.RadioStateService)
            System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Yaesu_Web_Control.Services.RadioStateService));
        var manager = new SdrManager(settings, new NullHubContext(), state, null!,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<SdrManager>.Instance,
            new Yaesu_Web_Control.Services.BrowserPresence(), acc)
        {
            StartTimeoutMs = 1500,
        };
        var firstConnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        manager.WorkerConnector = async (vfo, key, plan, tune, ct) =>
        {
            firstConnected.TrySetResult();
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var client = new TcpClient();
            var accept = listener.AcceptTcpClientAsync(ct);
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, ct);
            var server = await accept;
            listener.Stop();
            _ = Task.Run(async () =>
            {
                try
                {
                    var writer = new FrameWriter(server.GetStream());
                    await writer.WriteStatusAsync("connecting", ct);
                    if (sendStreaming) await writer.WriteStatusAsync("streaming", ct);
                    await Task.Delay(Timeout.Infinite, ct);
                }
                catch { }
                finally { server.Dispose(); }
            }, CancellationToken.None);
            return client.GetStream();
        };
        await manager.StartAsync(CancellationToken.None);
        // A real save comes long after start-up: let the first session settle.
        await firstConnected.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(200);
        return (manager, settings);
    }

    [Fact]
    public async Task Ft710_scope_streaming_status_counts_as_started()
    {
        var (manager, settings) = await StartFt710ScopeAsync(sendStreaming: true);
        try
        {
            var previous = Yaesu_Web_Control.Pages.SettingsModel.SdrSettingsSnapshot.Capture(settings.Current);
            var updated = settings.Current;
            updated.SdrDeviceKeyA = Ft710ScopeFrame.Ft710Key;
            await settings.SaveSettingsAsync(updated);

            var outcome = await Yaesu_Web_Control.Pages.SettingsModel.ApplySdrRestartOrRollbackAsync(
                manager, settings, updated, previous, changedA: true, changedB: false);

            Assert.Null(outcome.Error);
            Assert.Equal(Ft710ScopeFrame.Ft710Key, settings.Current.SdrDeviceKeyA);
        }
        finally { await manager.StopAsync(CancellationToken.None); manager.Dispose(); }
    }

    [Fact]
    public async Task Ft710_scope_slow_first_open_keeps_the_choice()
    {
        var (manager, settings) = await StartFt710ScopeAsync(sendStreaming: false);
        try
        {
            var previous = Yaesu_Web_Control.Pages.SettingsModel.SdrSettingsSnapshot.Capture(settings.Current);
            var updated = settings.Current;
            updated.SdrDeviceKeyA = Ft710ScopeFrame.Ft710Key;
            await settings.SaveSettingsAsync(updated);

            var outcome = await Yaesu_Web_Control.Pages.SettingsModel.ApplySdrRestartOrRollbackAsync(
                manager, settings, updated, previous, changedA: true, changedB: false);

            Assert.Equal(SdrManager.StartTimedOut, outcome.Error);
            Assert.False(outcome.RolledBack);
            Assert.Equal(Ft710ScopeFrame.Ft710Key, settings.Current.SdrDeviceKeyA);
        }
        finally { await manager.StopAsync(CancellationToken.None); manager.Dispose(); }
    }

    private sealed class FakeWorkerEnv : IAsyncDisposable
    {
        public required InMemorySettings Settings { get; init; }
        public required SdrManager Manager { get; init; }
        private readonly List<IDisposable> _disposables = [];

        public static async Task<FakeWorkerEnv> StartAsync(
            Func<GainSettingsPayload, string?>? gainError = null,
            Func<CorrectionSettingsPayload, string?>? corrError = null,
            Func<int, string?>? failOnStartCount = null)
        {
            var settings = new InMemorySettings(new Yaesu_Web_Control.Models.ApplicationSettings
            {
                SdrDeviceKeyA    = "sdrplay:hw6-TEST",
                SdrSampleRateHzA = 2_000_000,
                SdrFftSize       = 1024,
                SdrZoomFftSize   = 16384,
                SdrFftWindow     = 0,
                SdrAverageMs     = 100,
                SdrGrDbA         = 40,
                SdrLnaStateA     = 0,
                SdrDcEnableA     = true,
                SdrIqEnableA     = true,
                SdrDcCalA        = 3,
            });
            var acc = new AccScopeService(Microsoft.Extensions.Logging.Abstractions.NullLogger<AccScopeService>.Instance);
            var hub = new NullHubContext();
            var state = (Yaesu_Web_Control.Services.RadioStateService)
                System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Yaesu_Web_Control.Services.RadioStateService));
            var manager = new SdrManager(
                settings,
                hub,
                state,
                null!,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<SdrManager>.Instance,
                new Yaesu_Web_Control.Services.BrowserPresence(),
                acc)
            {
                ApplyTimeoutMs = 2000,
                StartTimeoutMs = 2000,
            };

            var env = new FakeWorkerEnv { Settings = settings, Manager = manager };
            env._disposables.Add(acc);

            int starts = 0;
            var firstReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            manager.WorkerConnector = async (vfo, key, plan, tune, ct) =>
            {
                int n = Interlocked.Increment(ref starts);
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                var client = new TcpClient();
                var accept = listener.AcceptTcpClientAsync(ct);
                await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, ct);
                var server = await accept;
                listener.Stop();
                lock (env._disposables) { env._disposables.Add(client); env._disposables.Add(server); }

                _ = Task.Run(async () =>
                {
                    try
                    {
                        var ws = server.GetStream();
                        var writer = new FrameWriter(ws);
                        string? fail = failOnStartCount?.Invoke(n);
                        if (fail is not null)
                        {
                            await writer.WriteErrorAsync(fail, ct);
                            server.Client.Shutdown(SocketShutdown.Send);
                            await Task.Delay(50, ct);
                            server.Close();
                            return;
                        }
                        await writer.WriteDeviceInfoAsync("{\"device\":\"RSP1B\"}", ct);
                        var cr = new ControlReader(ws);
                        bool sawInitialGain = false, sawInitialCorr = false;
                        cr.GainSettingsReceived += g =>
                        {
                            string? err = sawInitialGain ? gainError?.Invoke(g) : null;
                            sawInitialGain = true;
                            _ = writer.WriteApplyResultAsync("gain", err, ct);
                        };
                        cr.CorrectionSettingsReceived += c =>
                        {
                            string? err = sawInitialCorr ? corrError?.Invoke(c) : null;
                            sawInitialCorr = true;
                            _ = writer.WriteApplyResultAsync("correction", err, ct);
                        };
                        firstReady.TrySetResult();
                        await cr.RunAsync(ct);
                    }
                    catch { }
                }, CancellationToken.None);

                return client.GetStream();
            };

            await manager.StartAsync(CancellationToken.None);
            await firstReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
            // Wait until SdrManager has processed DeviceInfoMsg and registered _deviceInfo["A"].
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (manager.DeviceInfo("A") is null && DateTime.UtcNow < deadline)
                await Task.Delay(10);
            Assert.NotNull(manager.DeviceInfo("A"));
            // Wait briefly for initial gain/correction handshake to settle.
            await Task.Delay(50);
            return env;
        }

        public async ValueTask DisposeAsync()
        {
            await Manager.StopAsync(CancellationToken.None);
            Manager.Dispose();
            lock (_disposables)
                foreach (var d in _disposables) try { d.Dispose(); } catch { }
        }
    }

    // F1EZG, groups.io 2026-12-23: on the FT-710 scope the span list did
    // nothing. The span now goes to the radio over CAT as SS05, P1 fixed 0.
    [Theory]
    [InlineData('0', "SS0500000;")]
    [InlineData('7', "SS0570000;")]
    [InlineData('9', "SS0590000;")]
    public async Task Ft710ScopeSpan_SendsSs05ToTheRadio(char digit, string expected)
    {
        var cat = SpanCat.Create(out var fake);
        using var manager = NewManagerWithCat(cat);

        Assert.True(await manager.TrySetFt710ScopeSpanAsync(digit));
        Assert.Equal(new[] { expected }, fake.Sent);
    }

    [Fact]
    public async Task Ft710ScopeSpan_RadioNotConnected_SendsNothing()
    {
        var cat = SpanCat.Create(out var fake);
        fake.Connected = false;
        using var manager = NewManagerWithCat(cat);

        Assert.False(await manager.TrySetFt710ScopeSpanAsync('5'));
        Assert.Empty(fake.Sent);
    }

    private static SdrManager NewManagerWithCat(Yaesu_Web_Control.Services.ICatClient cat)
    {
        var settings = new InMemorySettings(new Yaesu_Web_Control.Models.ApplicationSettings { RadioModel = "FT-710" });
        var acc = new AccScopeService(Microsoft.Extensions.Logging.Abstractions.NullLogger<AccScopeService>.Instance);
        var state = (Yaesu_Web_Control.Services.RadioStateService)
            System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Yaesu_Web_Control.Services.RadioStateService));
        return new SdrManager(settings, new NullHubContext(), state, cat,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<SdrManager>.Instance,
            new Yaesu_Web_Control.Services.BrowserPresence(), acc);
    }

    /// <summary>A CAT client that records what is sent without a reply.</summary>
    public class SpanCat : System.Reflection.DispatchProxy
    {
        private readonly List<string> _sent = new();
        public bool Connected { get; set; } = true;
        public List<string> Sent { get { lock (_sent) return _sent.ToList(); } }

        public static Yaesu_Web_Control.Services.ICatClient Create(out SpanCat fake)
        {
            var proxy = Create<Yaesu_Web_Control.Services.ICatClient, SpanCat>();
            fake = (SpanCat)(object)proxy;
            return proxy;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected": return Connected;
                case nameof(Yaesu_Web_Control.Services.ICatClient.SendWithoutReplyAsync):
                    lock (_sent) _sent.Add((string)args![0]!);
                    return Task.CompletedTask;
            }
            throw new NotSupportedException(method.Name);
        }
    }

    private sealed class InMemorySettings : Yaesu_Web_Control.Services.ISettingsService
    {
        public Yaesu_Web_Control.Models.ApplicationSettings Current { get; private set; }
        public InMemorySettings(Yaesu_Web_Control.Models.ApplicationSettings initial) => Current = initial;
        public Task<Yaesu_Web_Control.Models.ApplicationSettings> GetSettingsAsync() => Task.FromResult(Current);
        public Task SaveSettingsAsync(Yaesu_Web_Control.Models.ApplicationSettings settings) { Current = settings; return Task.CompletedTask; }
        public Yaesu_Web_Control.Models.ApplicationSettings GetCachedSettings() => Current;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    private sealed class NullHubContext : Microsoft.AspNetCore.SignalR.IHubContext<Yaesu_Web_Control.Hubs.RadioHub>
    {
        public Microsoft.AspNetCore.SignalR.IHubClients Clients { get; } = new NullClients();
        public Microsoft.AspNetCore.SignalR.IGroupManager Groups => throw new NotImplementedException();

        private sealed class NullClients : Microsoft.AspNetCore.SignalR.IHubClients
        {
            private static readonly NullProxy Proxy = new();
            public Microsoft.AspNetCore.SignalR.IClientProxy All => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy Client(string connectionId) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy Group(string groupName) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy User(string userId) => Proxy;
            public Microsoft.AspNetCore.SignalR.IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
        }

        private sealed class NullProxy : Microsoft.AspNetCore.SignalR.IClientProxy
        {
            public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default) => Task.CompletedTask;
        }
    }
}
