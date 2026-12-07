// Worker host — the runtime loop for one SDR.
//
// Lifecycle:
//   1. Open a TCP listener on the chosen port (localhost only).
//   2. Wait for YWC main to connect (single client).
//   3. Open the SDR device (sdrplay or soapy).
//   4. Configure it (IF freq, sample rate, hop size).
//   5. Start streaming.
//   6. Loop: TryReadIqFrame → overlap window → FFT → crop → frame-write.
//   7. On client disconnect, cancellation, or SDR error: clean up and exit.
//
// Designed for one-shot use. If anything goes wrong, the process exits with
// a non-zero code; YWC's SdrManager (step 2 of the dual-SDR work) supervises
// and restarts. Keeping the worker dumb keeps the supervisor sensible.

using System.Buffers;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using RadioWebControl.Core.Services.Spectrum;
using Yaesu_Web_Control.Services.Sdr;

namespace Yaesu_Web_Control.Workers.Sdr;

internal sealed class WorkerHost
{
    private readonly WorkerOptions     _opts;
    private readonly SpectrumProcessor _processor = new();

    // The slice of the FFT that goes on the wire, or null for the whole
    // stream. Written by the control reader's thread, read by the streaming
    // loop; a stale read costs one frame at the old window, so a volatile
    // reference to an immutable object is enough (a nullable struct cannot
    // be volatile, hence the tiny class).
    private sealed record ViewWindow(long CentreHz, long SpanHz);
    private volatile ViewWindow? _view;

    // Most bins one frame may carry. A browser canvas is at most a couple of
    // thousand pixels wide, and every bin is a JSON number in a SignalR
    // message to every client, so a 16k-point FFT must be thinned before it
    // leaves here. SpectrumZoom keeps the peak of each group, so a CW carrier
    // survives the thinning.
    private const int MaxWireBins = 65536;

    // May arrive before the device is open; kept and applied after Configure.
    private readonly object _gainLock = new();
    private GainSettingsPayload? _gain;
    private ISdrDevice? _gainDevice;

    private void OnGainReceived(GainSettingsPayload g)
    {
        ISdrDevice? dev;
        lock (_gainLock) { _gain = g; dev = _gainDevice; }
        if (dev is not null) Report("gain", dev.ApplyGain(g));
    }

    private Action<string, string?> _report = (_, _) => { };
    private void Report(string kind, string? error) => _report(kind, error);

    private void AttachGainDevice(ISdrDevice device)
    {
        GainSettingsPayload? g;
        CorrectionSettingsPayload? c;
        lock (_gainLock) { _gainDevice = device; g = _gain; c = _correction; }
        if (g is { } v) Report("gain", device.ApplyGain(v));
        if (c is { } w) Report("correction", device.ApplyCorrection(w));
    }

    private CorrectionSettingsPayload? _correction;

    private void OnCorrectionReceived(CorrectionSettingsPayload c)
    {
        ISdrDevice? dev;
        lock (_gainLock) { _correction = c; dev = _gainDevice; }
        if (dev is not null) Report("correction", dev.ApplyCorrection(c));
    }

    // Settings may arrive before the device is open; rebuilt when either side changes.
    // SDR profiles are evaluated synchronously in the worker against the live device
    // tune/rate/IF state so span, IF mode, or reconnect never applies a stale frequency model.
    private readonly object _spurLock = new();
    private readonly SpurProfileStore _spurStore = new();
    private string[] _spurSdrProfileIds = Array.Empty<string>();
    private SpurModel.RfLine[] _spurExternal = Array.Empty<SpurModel.RfLine>();
    private SpurFilter? _spurs;
    private string _deviceLabel = string.Empty;
    private int    _activeIfKHz;
    private double _activeHardwareRateHz;
    private double _tuneHz;

    private void RebuildSpurs(bool reloadStore = false)
    {
        lock (_spurLock)
        {
            var spurs = _spurs;
            if (spurs is null) return;
            if (reloadStore) _spurStore.Reload();
            var sdrProfiles = _spurSdrProfileIds
                .Select(id => _spurStore.TryGet(id))
                .OfType<SpurProfileDefinition>()
                .ToArray();
            var sdrCtx = new SpurSdrContext(
                _deviceLabel, _opts.DeviceKey, _tuneHz,
                spurs.SampleRateHz, _activeHardwareRateHz, _activeIfKHz);
            var sdrLines = SpurProfileEvaluator.EvaluateSdrProfiles(sdrProfiles, sdrCtx);
            var extLines = SpurModel.ToBaseband(_spurExternal, _tuneHz);
            spurs.SetLines(sdrLines.Concat(extLines));
            Log($"spur filter: {spurs.Lines.Count} line(s) in band (sdrProfiles={sdrProfiles.Length}, if={_activeIfKHz}kHz, external={_spurExternal.Length})");
        }
    }

    public WorkerHost(WorkerOptions opts) => _opts = opts;

    public async Task<int> RunAsync(CancellationToken stoppingToken)
    {
        if (_opts.ViewSpanHz > 0)
            _view = new ViewWindow(_opts.ViewCentreHz, _opts.ViewSpanHz);

        Log($"starting (deviceKey={_opts.DeviceKey}, vfo={_opts.Vfo}, port={_opts.Port}, " +
            $"ifHz={_opts.IfFrequencyHz}" + (_opts.TrimHz != 0 ? $"{_opts.TrimHz:+#;-#} trim" : "") +
            $", sr={_opts.SampleRateHz}, fft={_opts.FftSize}, hop={_opts.HopSize}" +
            (_view is { } v0 ? $", view={v0.CentreHz}±{v0.SpanHz / 2}" : "") + ")");

        // 1. Open TCP listener on localhost only.
        var listener = new TcpListener(IPAddress.Loopback, _opts.Port);
        try { listener.Start(); }
        catch (SocketException ex)
        {
            Log($"FATAL: could not bind localhost:{_opts.Port} — {ex.Message}");
            return 2;
        }
        Log($"listening on localhost:{_opts.Port}, waiting for client…");

        TcpClient? client;
        try
        {
            client = await listener.AcceptTcpClientAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Log("cancelled before client connected — exiting cleanly");
            listener.Stop();
            return 0;
        }
        finally
        {
            // Stop accepting further connections — single-client design.
            listener.Stop();
        }
        Log($"client connected from {client.Client.RemoteEndPoint}");

        // 2. Open the SDR and stream.
        var stream = client.GetStream();
        var writer = new FrameWriter(stream);
        ISdrDevice? device = null;
        int exit = 0;

        // Background reader for main → worker DSP knob updates. Runs for the
        // lifetime of the connection; exceptions are logged but don't kill
        // the FFT pipeline.
        var controlReader = new ControlReader(stream);
        controlReader.DspSettingsReceived += s =>
        {
            _processor.GainLinear = s.GainLinear;
            _processor.DbFloor    = s.DbFloor;
            _processor.DbCeiling  = s.DbCeiling;
        };
        _report = (kind, error) => _ = writer.WriteApplyResultAsync(kind, error, stoppingToken)
            .ContinueWith(t => Log($"apply result not sent: {t.Exception?.GetBaseException().Message}"), TaskContinuationOptions.OnlyOnFaulted);
        controlReader.GainSettingsReceived += OnGainReceived;
        controlReader.CorrectionSettingsReceived += OnCorrectionReceived;
        controlReader.FftSettingsReceived += f =>
        {
            var nextWindow = (SpectrumWindowKind)f.Window;
            if (_processor.Window != nextWindow)
            {
                _processor.Window = nextWindow;
                _processor.ResetSmoothing();
            }
            _processor.AverageSeconds = f.AverageMs / 1000.0;
            Log($"fft settings -> window {nextWindow}, average {f.AverageMs} ms");
        };
        controlReader.SpurSettingsReceived += s =>
        {
            lock (_spurLock) { _spurSdrProfileIds = s.SdrProfileIds; _spurExternal = s.Lines; }
            RebuildSpurs(reloadStore: true);
        };
        controlReader.ViewWindowReceived += v =>
        {
            // Span 0 means "the whole stream". The crop is applied per frame
            // from _view, so this takes effect on the next FFT with no
            // stream restart — the whole point of a software zoom.
            _view = v.SpanHz > 0 ? new ViewWindow(v.CentreHz, v.SpanHz) : null;
            Log($"view window -> {(v.SpanHz > 0 ? $"{v.CentreHz}±{v.SpanHz / 2} Hz" : "full span")}");
        };
        _ = Task.Run(async () =>
        {
            try { await controlReader.RunAsync(stoppingToken).ConfigureAwait(false); }
            catch (Exception ex) { Log($"control reader exited: {ex.Message}"); }
        }, stoppingToken);

        // The radio's own scope is not an SDR: no IQ, no FFT, no tuning. It
        // shares only the connection and the frame format with the path
        // below, so it has a loop of its own rather than a branch in that one.
        if (Ft710ScopeFrame.IsScopeKey(_opts.DeviceKey))
        {
            int rc = await RunRadioScopeAsync(writer, stoppingToken).ConfigureAwait(false);
            try { stream.Dispose(); } catch { }
            client.Dispose();
            Log($"exit code {rc}");
            return rc;
        }

        try
        {
            await writer.WriteStatusAsync("connecting", stoppingToken).ConfigureAwait(false);

            device = CreateDevice(_opts.DeviceKey);
            if (device is SdrplayDevice sdrplay) sdrplay.Tune = SdrTuneOverride.Parse(_opts.Tune);
            // The device delivers one hop of samples per read; the FFT runs
            // over a sliding window of FftSize samples that each hop advances.
            // With hop == FftSize this is exactly the old one-FFT-per-frame
            // behaviour.
            // The trim is the one place the hardware and the labels part
            // company: the dongle is tuned off the nominal IF by its own
            // crystal error, and every frame is still labelled nominal.
            device.Configure(_opts.IfFrequencyHz + _opts.TrimHz, _opts.SampleRateHz, _opts.HopSize);
            device.StartStreaming();
            // After the start, so a value the API refuses is reported and does not stop the stream.
            AttachGainDevice(device);

            lock (_spurLock)
            {
                _tuneHz               = _opts.IfFrequencyHz + _opts.TrimHz;
                _deviceLabel          = device.Label;
                _activeIfKHz          = device is SdrplayDevice sdrDev ? sdrDev.ActiveIfKHz : 0;
                _activeHardwareRateHz = device is SdrplayDevice sdrDev2 ? sdrDev2.ActiveHardwareRateHz : device.ActualSampleRateHz;
                _spurs                = new SpurFilter(device.ActualSampleRateHz);
                _processor.Spurs      = _spurs;
            }
            RebuildSpurs();

            await writer.WriteStatusAsync("streaming", stoppingToken).ConfigureAwait(false);
            Log($"streaming '{device.Label}'");

            // Reported on start and on change (the overload guard moves the gain).
            string? lastInfo = null;
            var     infoClock = System.Diagnostics.Stopwatch.StartNew();
            async Task ReportDeviceAsync()
            {
                string? now = device.DescribeState();
                if (now is null || now == lastInfo) return;
                lastInfo = now;
                await writer.WriteDeviceInfoAsync(now, stoppingToken).ConfigureAwait(false);
            }
            await ReportDeviceAsync().ConfigureAwait(false);

            float[] iqBuffer = new float[_opts.HopSize * 2];
            long    samplesPushed = 0;   // stream position, for the spur tone trackers
            var     window   = new SpectrumZoom.OverlapBuffer(_opts.FftSize);
            double  hzPerBin = device.ActualSampleRateHz / _opts.FftSize;

            // Averages a few seconds of IQ once, then logs the filter shape and
            // the level of the centre bin — neither of which can be read off
            // the display, whose bins are clamped and smoothed. See
            // SpectrumProbe.cs.
            var probe = new SpectrumProbe(_opts.FftSize);

            // FrameIntervalMs is enforced by the SDR's read-availability — we
            // pull as fast as the device emits and let TryReadIqFrameAsync block.
            const int frameTimeoutMs = 200;

            // Cap what goes on the wire, not what gets computed.
            //
            // Frames are produced at sampleRate/fftSize, so a correctly-reported
            // 2 MHz span emits 1953 a second. Every one of them was being
            // broadcast to the browser as a separate SignalR message carrying
            // 1024 numbers; SdrManager deliberately fire-and-forgets those so the
            // read loop never blocks, which means nothing upstream was applying
            // back-pressure and the client simply drowned.
            //
            // AddFrame runs on every frame so the average covers the whole stream.
            const int maxSendsPerSecond = 25;

            // Which FFTs go out is decided by signal time, not the PC's clock:
            // one per 1/25 s of samples. The SDRplay API hands IQ over in
            // bunches (about three hops every 100 ms at 125 kHz), so a clock
            // gate could pass only one or two of each bunch and the trace
            // jumped about ten times a second. The chosen frames go to a
            // sender that spaces them evenly. Its queue holds three; if it
            // ever fills, the oldest goes, so the delay stays bounded.
            // Stream time one FFT frame advances: the hop, not the FFT length.
            double frameSeconds   = _opts.HopSize / device.ActualSampleRateHz;
            long samplesPerSend   = Math.Max(1L, (long)(device.ActualSampleRateHz / maxSendsPerSecond));
            long samplesSinceSend = samplesPerSend;
            var  outbox = Channel.CreateBounded<QueuedFrame>(
                new BoundedChannelOptions(3)
                {
                    FullMode     = BoundedChannelFullMode.DropOldest,
                    SingleReader = true,
                    SingleWriter = true,
                },
                static dropped => ArrayPool<short>.Shared.Return(dropped.Bins));
            using var sendStop = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            Task sender = SendSpacedAsync(writer, outbox.Reader, sendStop.Token);
            float[]? snapBuf = null;

            while (!stoppingToken.IsCancellationRequested && !sender.IsCompleted)
            {
                if (infoClock.ElapsedMilliseconds >= 1000)
                {
                    infoClock.Restart();
                    await ReportDeviceAsync().ConfigureAwait(false);
                }
                bool got = await device.TryReadIqFrameAsync(iqBuffer, frameTimeoutMs, stoppingToken)
                    .ConfigureAwait(false);
                if (!got) continue;

                window.Push(iqBuffer);
                samplesPushed += _opts.HopSize;
                if (!window.IsFull) continue;

                // Screen edges as offsets from the tuned centre, to skip invisible spurs.
                var    shown = _view;
                double hzHalf = device.ActualSampleRateHz / 2;
                double visLo = shown is { } vw ? vw.CentreHz - _opts.IfFrequencyHz - vw.SpanHz / 2.0 : -hzHalf;
                double visHi = shown is { } vw2 ? vw2.CentreHz - _opts.IfFrequencyHz + vw2.SpanHz / 2.0 : hzHalf;

                _processor.AddFrame(window.Window, _opts.FftSize, frameSeconds, samplesPushed - _opts.FftSize, visLo, visHi);

                // After AddFrame, so the probe subtracts the same DC
                // estimate the display just used and therefore measures the
                // corrected stream rather than the raw one.
                var (dcI, dcQ) = _processor.DcEstimate;
                if (probe.Add(window.Window, dcI, dcQ))
                    foreach (string line in probe.Format(device.ActualSampleRateHz, _opts.IfFrequencyHz))
                        Log(line);

                samplesSinceSend += _opts.HopSize;
                if (samplesSinceSend < samplesPerSend) continue;
                samplesSinceSend = Math.Min(samplesSinceSend - samplesPerSend, samplesPerSend);

                float[]? bins = _processor.SnapshotDb(ref snapBuf);
                if (bins is null) continue;

                // Cut the wanted window out of the full spectrum, or thin the
                // full spectrum to the wire cap when no window is set. Either
                // way the frame carries the centre and width of what it
                // actually holds, so the browser draws its axis from that.
                long tuneHz   = _opts.IfFrequencyHz;
                long fullSpan = (long)device.ActualSampleRateHz;
                var  view     = _view;
                SpectrumZoom.View cut = view is { } w
                    ? SpectrumZoom.Crop(bins, hzPerBin, tuneHz, w.CentreHz, w.SpanHz, MaxWireBins)
                    : bins.Length <= MaxWireBins
                        ? SpectrumZoom.FullView(bins, hzPerBin, tuneHz, fullSpan)
                        : SpectrumZoom.Crop(bins, hzPerBin, tuneHz, tuneHz, fullSpan, MaxWireBins);

                // Quantise into a pooled int16 tenths-of-dB buffer (exact 0.1 dB wire
                // precision, zero per-frame LOH allocation, half the IPC bandwidth).
                int nBins = cut.Bins.Length;
                short[] wire = ArrayPool<short>.Shared.Rent(nBins);
                for (int i = 0; i < nBins; i++)
                    wire[i] = FrameWriter.QuantizeDbToTenths(cut.Bins[i]);

                if (!outbox.Writer.TryWrite(new QueuedFrame(wire, nBins, cut.CentreHz, cut.SpanHz)))
                    ArrayPool<short>.Shared.Return(wire);
            }

            outbox.Writer.TryComplete();
            try { await sender.ConfigureAwait(false); }
            catch (IOException ex) { Log($"client disconnected: {ex.Message}"); }
            catch (OperationCanceledException) { }
        }
        catch (OperationCanceledException)
        {
            Log("cancelled — exiting cleanly");
        }
        catch (DllNotFoundException ex)
        {
            Log($"FATAL: required DLL not found — {ex.Message}");
            try { await writer.WriteStatusAsync("nodll", CancellationToken.None); } catch { }
            try { await writer.WriteErrorAsync(ex.Message, CancellationToken.None); } catch { }
            exit = 3;
        }
        catch (Exception ex)
        {
            Log($"FATAL: streaming error — {ex.GetType().Name}: {ex.Message}");
            try { await writer.WriteStatusAsync("disconnected", CancellationToken.None); } catch { }
            try { await writer.WriteErrorAsync(ex.Message, CancellationToken.None); } catch { }
            exit = 4;
        }
        finally
        {
            lock (_gainLock) _gainDevice = null;   // no live gain writes into a closing device
            try { device?.Stop(); } catch { }
            device?.Dispose();
            try { stream.Dispose(); } catch { }
            client.Dispose();
        }

        Log($"exit code {exit}");
        return exit;
    }

    // How long the first FT4222 open may take before it is given up. Nexus
    // saw one hang for minutes on a bridge that had just appeared; every
    // later open was instant. Giving up exits the worker, and SdrManager
    // starts a fresh one after its usual retry pause.
    private const int ScopeOpenTimeoutMs = 20_000;

    // The FT-710 produces about 84 frames a second. The panel needs far
    // fewer, and every frame sent is a SignalR message to every browser.
    private const int ScopeSendsPerSecond = 20;

    /// <summary>
    /// Streams the FT-710's own scope from its internal FT4222. Each frame
    /// goes out as a SpectrumFrame whose centre and span are ZERO: the worker
    /// has no CAT, so it cannot know where the row sits. SdrManager fills
    /// both in from the radio's scope settings before anything reaches a
    /// browser. Bins are in the radio's order, low to high frequency.
    /// </summary>
    /// <summary>
    /// Sends queued spectrum frames at most one per 38 ms, on a running
    /// schedule, so frames computed in a bunch reach the browser spread out.
    /// The schedule (not "38 ms after the last send") keeps the average right
    /// even though Task.Delay on Windows can overshoot by up to ~15 ms.
    /// </summary>
    private readonly record struct QueuedFrame(short[] Bins, int Count, long CentreHz, long SpanHz);

    private static async Task SendSpacedAsync(FrameWriter writer, ChannelReader<QueuedFrame> frames, CancellationToken ct)
    {
        long  spacing  = Stopwatch.Frequency * 38 / 1000;
        long  slack    = Stopwatch.Frequency * 16 / 1000;
        var   clock    = Stopwatch.StartNew();
        long  next     = 0;
        ulong sequence = 0;
        await foreach (var cut in frames.ReadAllAsync(ct).ConfigureAwait(false))
        {
            try
            {
                long now = clock.ElapsedTicks;
                if (next > now)
                    await Task.Delay(TimeSpan.FromSeconds((double)(next - now) / Stopwatch.Frequency), ct).ConfigureAwait(false);
                // Never closer than spacing less the timer's overshoot, so a bunch
                // can't go out together, and never drifting late on overshoot.
                next = Math.Max(next + spacing, clock.ElapsedTicks + spacing - slack);
                await writer.WriteSpectrum16Async(++sequence, cut.CentreHz, cut.SpanHz, cut.Bins.AsMemory(0, cut.Count), ct).ConfigureAwait(false);
            }
            finally
            {
                ArrayPool<short>.Shared.Return(cut.Bins);
            }
        }
    }

    private async Task<int> RunRadioScopeAsync(FrameWriter writer, CancellationToken ct)
    {
        Ft4222Bridge? bridge = null;
        try
        {
            await writer.WriteStatusAsync("connecting", ct).ConfigureAwait(false);

            bridge = await Task.Run(() => Ft4222Bridge.Open(Log), ct)
                .WaitAsync(TimeSpan.FromMilliseconds(ScopeOpenTimeoutMs), ct).ConfigureAwait(false);
            Log($"FT4222 open: '{bridge.Description}'");
            await writer.WriteStatusAsync("streaming", ct).ConfigureAwait(false);

            var   assembler = new Ft710ScopeFrame.Assembler();
            long  interval  = Stopwatch.Frequency / ScopeSendsPerSecond;
            var   clock     = Stopwatch.StartNew();
            long  lastSend  = -interval;
            ulong sequence  = 0;
            int   misses    = 0;

            while (!ct.IsCancellationRequested)
            {
                // Pace the reads rather than drain all 84 frames a second:
                // chip-select is released after each read (see Ft4222Bridge),
                // so a pause costs nothing and the next read resynchronises
                // on the trailer.
                long wait = lastSend + interval - clock.ElapsedTicks;
                if (wait > 0)
                    await Task.Delay(TimeSpan.FromSeconds((double)wait / Stopwatch.Frequency), ct).ConfigureAwait(false);

                byte[]? frame = assembler.Push(bridge.Read());
                if (frame is null)
                {
                    // One miss is the stream's rotation; a long run of them
                    // is a stream that is not FT-710 scope data at all.
                    if (++misses == 50)
                        Log("no frame trailer in 50 reads — is SCU-LAN10 ON and is this an FT-710?");
                    continue;
                }
                misses = 0;
                lastSend = clock.ElapsedTicks;

                float[] bins = Ft710ScopeFrame.ParseMainRowDb(frame);
                try
                {
                    await writer.WriteSpectrumAsync(++sequence, 0, 0, bins, ct).ConfigureAwait(false);
                }
                catch (IOException ex)
                {
                    Log($"client disconnected: {ex.Message}");
                    break;
                }
            }
            return 0;
        }
        catch (OperationCanceledException)
        {
            Log("cancelled — exiting cleanly");
            return 0;
        }
        catch (DllNotFoundException ex)
        {
            Log($"FATAL: FTDI library not found — {ex.Message}");
            try { await writer.WriteStatusAsync("noft4222", CancellationToken.None); } catch { }
            try { await writer.WriteErrorAsync(Ft4222Libraries.MissingMessage, CancellationToken.None); } catch { }
            return 3;
        }
        catch (TimeoutException)
        {
            Log($"FATAL: FT4222 open did not finish in {ScopeOpenTimeoutMs / 1000} s");
            try { await writer.WriteStatusAsync("disconnected", CancellationToken.None); } catch { }
            try { await writer.WriteErrorAsync("The FT-710 scope did not open in time. Retrying.", CancellationToken.None); } catch { }
            return 4;
        }
        catch (Exception ex)
        {
            Log($"FATAL: FT-710 scope error — {ex.GetType().Name}: {ex.Message}");
            try { await writer.WriteStatusAsync("disconnected", CancellationToken.None); } catch { }
            try { await writer.WriteErrorAsync(ex.Message, CancellationToken.None); } catch { }
            return 4;
        }
        finally
        {
            bridge?.Dispose();
        }
    }

    private ISdrDevice CreateDevice(string key)
    {
        if (key.StartsWith(SdrplayDevice.KeyPrefix, StringComparison.OrdinalIgnoreCase))
            return new SdrplayDevice(key);

        // Everything else is treated as a SoapySDR kwargs string. Opening it
        // makes SoapySDR load the plugin for its driver, so the shipped
        // runtime DLLs go in first — see PreloadSoapySdrRuntime (#164).
        foreach (var line in SdrplayDllResolver.PreloadSoapySdrRuntime())
            Log($"preload {line}");
        return new SoapySdrDevice(key);
    }

    // Log to stderr with a [SdrWorker A] prefix so YWC's Serilog file-sink (step 2)
    // can route worker output into the main log cleanly.
    private void Log(string msg) =>
        Console.Error.WriteLine($"[SdrWorker {_opts.Vfo}] {DateTime.UtcNow:HH:mm:ss.fff}  {msg}");
}

internal sealed record WorkerOptions(
    string DeviceKey,
    string Vfo,            // "A" or "B"
    int    Port,           // localhost TCP port to listen on
    long   IfFrequencyHz,
    int    TrimHz,         // hardware tune offset from IfFrequencyHz; frames stay labelled IfFrequencyHz
    double SampleRateHz,
    int    FftSize,
    int    HopSize,        // samples read per FFT; == FftSize means no overlap
    long   ViewCentreHz,   // initial crop window; 0/0 sends the whole span
    long   ViewSpanHz,
    string Tune = "");      // SDRplay only: investigation override (SdrTuneOverride.ToArg)
