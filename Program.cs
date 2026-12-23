using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Yaesu_Web_Control.Services;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
#if WINDOWS
using System.Windows.Forms;
#endif

// OpenCV's AVFoundation backend tries to spin the AppKit run loop to show the
// Camera TCC prompt. That only works on the main thread; from the Radio Display
// capture thread it logs "can not spin main run loop" and leaves the device
// half-open (IsOpened true, Read hangs, black MJPEG). Skip that path — the
// .app Info.plist + System Settings prompt already handle authorization.
if (OperatingSystem.IsMacOS())
    Environment.SetEnvironmentVariable("OPENCV_AVFOUNDATION_SKIP_AUTH", "1");

LaunchPage.ReadFrom(args);

// ── Single-instance guard ────────────────────────────────────────────────────
const string MutexName = "Global\\Yaesu_Web_Control_SingleInstance";
var mutex = new Mutex(initiallyOwned: true, name: MutexName, out bool createdNew);

if (!createdNew)
{
#if WINDOWS
    // An OK-only "already running" box is a dead end when the running copy is a
    // stuck one: the operator sees no window, closes nothing, and every relaunch
    // hits the same box with Task Manager the only way out. Offer the two useful
    // actions instead: go to the running copy, or end it and start fresh.
#pragma warning disable CA1416
    var me = Process.GetCurrentProcess();
    Process[] others;
    try   { others = Process.GetProcessesByName(me.ProcessName).Where(p => p.Id != me.Id).ToArray(); }
    catch { others = Array.Empty<Process>(); }

    int existingPort = LoadConfiguredHttpPort();
    string url = LaunchPage.At($"http://{LoadConfiguredUrlHost()}:{existingPort}");
    string who = others.Length > 0
        ? $"(process ID {string.Join(", ", others.Select(p => p.Id))})"
        : "(its window may be minimised to the system tray)";

    var choice = MessageBox.Show(
        $"Yaesu Web Control is already running {who}.\n\n" +
        $"Yes\t— open the running copy at {url}\n" +
        "No\t— close the running copy and start a new one\n" +
        "Cancel\t— do nothing",
        "Already Running",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Information);

    if (choice == DialogResult.Yes)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        mutex.Dispose();
        return;
    }

    if (choice != DialogResult.No)
    {
        mutex.Dispose();
        return;
    }

    // Asked to end the running copy: request a clean close first, then force it.
    foreach (var p in others)
    {
        try
        {
            if (!p.CloseMainWindow() || !p.WaitForExit(4000))
                p.Kill(entireProcessTree: true);
            p.WaitForExit(4000);
        }
        catch { /* already gone, or access denied — the mutex retry below decides */ }
    }

    // The old process holds the mutex until it actually exits; give the handle a
    // moment to be released, then try to claim it ourselves.
    mutex.Dispose();
    Thread.Sleep(500);
    mutex = new Mutex(initiallyOwned: true, name: MutexName, out createdNew);
    if (!createdNew)
    {
        MessageBox.Show(
            "The running copy of Yaesu Web Control could not be closed.\n\n" +
            "End \"Yaesu_Web_Control.exe\" in Task Manager (Ctrl+Shift+Esc), then start it again.",
            "Still Running",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
        mutex.Dispose();
        return;
    }
#pragma warning restore CA1416
#else
    Console.Error.WriteLine("Yaesu Web Control is already running.");
    mutex.Dispose();
    return;
#endif
}

// Keep the mutex alive for the lifetime of the process
AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { mutex.ReleaseMutex(); } catch { } mutex.Dispose(); };

// ── Helpers ──────────────────────────────────────────────────────────────────
#if WINDOWS
// Host to put in the URL of the running copy: its bound address when it is a specific IP
// (a server bound to 192.168.x.x does not answer on localhost). Only the Windows
// "already running" box uses it.
static string LoadConfiguredUrlHost()
{
    var path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MM5AGM", "Yaesu Web Control", "appsettings.user.json");
    return WebBindAddress.TryLoadFromFile(path, out var bind, out _) && bind is not null ? bind.ResolveForStartup(out _).UrlHost : "localhost"; // same fallback as the running copy
}
#endif

static bool IsPortInUseException(Exception ex)
{
    var full = ex.ToString();
    return full.Contains("address already in use", StringComparison.OrdinalIgnoreCase)
        || full.Contains("Only one usage of each socket address", StringComparison.OrdinalIgnoreCase)
        || full.Contains("WSAEADDRINUSE", StringComparison.OrdinalIgnoreCase);
}

static string? GetPortOwner(int port)
{
    try
    {
        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName               = "netstat",
            Arguments              = "-ano",
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            CreateNoWindow         = true
        });
        if (proc is null) return null;

        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit();

        foreach (var line in output.Split('\n'))
        {
            if (line.Contains($":{port}") && line.Contains("LISTENING", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 1 && int.TryParse(parts[^1], out int pid))
                {
                    try   { return $"{Process.GetProcessById(pid).ProcessName} (PID {pid})"; }
                    catch { return $"PID {pid}"; }
                }
            }
        }
    }
    catch { }
    return null;
}

// Pre-startup helper: read the user's configured HTTP port from
// appsettings.user.json (if it exists) without spinning up the full DI
// container. Falls back to 8080. Bounded to a sane range. We only need
// the one field so a minimal JSON parse keeps startup fast and avoids
// circular dependencies between port resolution and DI.
static int LoadConfiguredHttpPort()
{
    try
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "appsettings.user.json");
        if (!File.Exists(path)) return 8080;
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        if (doc.RootElement.TryGetProperty("HttpPort", out var p) && p.TryGetInt32(out int port))
        {
            if (port >= 1 && port <= 65535) return port;
        }
    }
    catch { }
    return 8080;
}

static (bool enabled, int port) LoadConfiguredHttps()
{
    try
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "appsettings.user.json");
        if (!File.Exists(path)) return (false, 8443);
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        bool enabled = doc.RootElement.TryGetProperty("HttpsEnabled", out var e) && e.ValueKind == JsonValueKind.True;
        int port = 8443;
        if (doc.RootElement.TryGetProperty("HttpsPort", out var p) && p.TryGetInt32(out int hp) && hp >= 1 && hp <= 65535)
            port = hp;
        return (enabled, port);
    }
    catch { }
    return (false, 8443);
}

#if WINDOWS
// ── Suppress Windows critical-error dialogs during DLL load ─────────────────
// When SoapySDR enumerates plugins (HackRF, RTL-SDR, Airspy, etc.), Windows
// tries to resolve each plugin's import table. If a plugin's dependencies
// conflict with whatever happens to be on the user's system — e.g.
// system32 has a newer hackrf.dll that needs libusb 1.0.27+ functions while
// YWC bundles an older libusb-1.0.dll, OR vice versa — Windows pops up a
// modal "Entry Point Not Found" dialog and waits for the user to click OK.
// That's startling and unhelpful since YWC handles plugin load failures
// gracefully anyway (the affected SDR just doesn't appear in the device list).
//
// SEM_FAILCRITICALERRORS + SEM_NOOPENFILEERRORBOX suppress the dialog so the
// process can fail the DLL load silently and carry on. Reported by the user
// on v2.3.1 — the Settings-page auto-scan triggered the dialog because a
// system32 hackrf.dll from some other SDR software conflicted with YWC's
// bundled libusb.
NativeWin32.SetErrorMode(NativeWin32.SEM_FAILCRITICALERRORS | NativeWin32.SEM_NOOPENFILEERRORBOX);

// ── Native library resolver (SoapySDR + sdrplay_api) ────────────────────────
// .NET P/Invoke on Windows does not search PATH directories by default, so
// DLLs that aren't next to the app or in System32 silently fail to load.
// One resolver lambda handles both DLLs — SetDllImportResolver can only be
// called *once* per assembly, so anything we want to resolve has to share
// this single registration.
//
// SDRplay history: observed on IK2XRW Alessandro's system (#53, 2026-06-26)
// where the SDRplay install didn't add its bin folder to PATH, so the SDR
// scan returned nothing. SdrplayDllResolver.TryResolve tries the user-
// configured path, the app directory, then the standard Program Files
// locations before falling back to default search.
NativeLibrary.SetDllImportResolver(
    System.Reflection.Assembly.GetExecutingAssembly(),
    static (name, _, _) =>
    {
        if (name == "SoapySDR")
        {
            // Installed layout: <app>\SoapySDR\bin\SoapySDR.dll
            var path = Path.Combine(AppContext.BaseDirectory, "SoapySDR", "bin", "SoapySDR.dll");
            // Developer fallback: C:\SoapySDR\bin\SoapySDR.dll (build machine only)
            if (!File.Exists(path))
                path = @"C:\SoapySDR\bin\SoapySDR.dll";
            if (File.Exists(path) && NativeLibrary.TryLoad(path, out IntPtr h))
                return h;
        }
        else if (name == Yaesu_Web_Control.Services.Sdr.SdrplayDllResolver.DllName)
        {
            if (Yaesu_Web_Control.Services.Sdr.SdrplayDllResolver.TryResolve(out IntPtr h))
                return h;
        }
        return IntPtr.Zero;   // fall back to default resolution for all other DLLs
    });
#endif

// ── Serilog file logging ────────────────────────────────────────────────────
// YWC is a WinExe (no console window) so stdout-based loggers are invisible.
// Wire up Serilog with a rolling-daily file sink under %APPDATA% so we have a
// readable record of what the app did — essential for diagnosing shutdown
// hangs, CAT timeouts, SDR init failures and anything else the user can't see.
var logDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "MM5AGM", "Yaesu Web Control", "logs");
try { Directory.CreateDirectory(logDir); } catch { /* fall through, Serilog will surface the problem */ }

// Apply the saved "Detailed logging (for bug reports)" flag before the first
// line is written, so a user who ticked it gets the startup sequence captured.
// Read straight off disk — the DI container does not exist yet, and startup is
// over before it would.
Yaesu_Web_Control.Services.LogLevelController.Apply(
    Yaesu_Web_Control.Services.LogLevelController.ReadDetailedLoggingFromDisk());

const string LogOutputTemplate =
    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

Log.Logger = new LoggerConfiguration()
    // Controlled by a switch rather than fixed, so the Settings checkbox takes
    // effect immediately instead of at the next restart.
    .MinimumLevel.ControlledBy(Yaesu_Web_Control.Services.LogLevelController.Switch)
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore.SignalR", Serilog.Events.LogEventLevel.Warning)
    // Keep Hosting.Lifetime at Information so we see exactly when
    // StopApplication is called and when each hosted service's StopAsync runs
    // — invaluable for diagnosing shutdown stalls.
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    // Wrap the file sink in Serilog.Sinks.Async so log writes happen on a
    // dedicated background thread rather than on the calling thread. The bare
    // synchronous File sink — especially with shared:true (a cross-process
    // mutex taken per event) — blocks whichever thread logs, and under the
    // startup logging flood (54-command init burst + concurrent meter polling,
    // each CAT response emitting several lines) that blocked dozens of
    // thread-pool threads at once. The pool then injected replacements at only
    // ~1/sec, dilating the whole app — including the init burst's Task.Delay
    // continuations — to roughly 1 Hz, so the init sequence never reached the
    // DT0 step and the app hung at "Initializing". Intermittent because it
    // depends on disk / AV / file-lock timing (issue #73, wa6auf). Dropped
    // shared:true as well — YWC is the only writer of this file.
    //
    // Two separate files, deliberately.
    //
    // ywc-.log is the history, and it must survive: it is capped at
    // Information regardless of the switch, so turning Detailed logging on
    // cannot flood it or push older days out of the 7-day retention. That
    // matters because the whole argument for logging by default is catching
    // the intermittent fault nobody could reproduce on request — a history
    // that a stray checkbox can erase is not a history.
    //
    // ywc-detail-.log only exists while Detailed logging is on, and carries
    // everything including Debug. Measured at roughly 1,300 lines/second on a
    // live radio (~160 KB/s), which is why it gets its own file, its own size
    // cap and a short retention rather than sharing the normal budget.
    .WriteTo.Async(a => a.File(
        Path.Combine(logDir, "ywc-.log"),
        restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Information,
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        // Never trips in normal use (~1 MB/day); a backstop, not a policy.
        fileSizeLimitBytes: 25L * 1024 * 1024,
        rollOnFileSizeLimit: true,
        flushToDiskInterval: TimeSpan.FromSeconds(1),
        outputTemplate: LogOutputTemplate))
    .WriteTo.Conditional(
        _ => Yaesu_Web_Control.Services.LogLevelController.IsDetailed,
        w => w.Async(a => a.File(
            Path.Combine(logDir, "ywc-detail-.log"),
            rollingInterval: RollingInterval.Day,
            // Three files at 50 MB bounds this at 150 MB even if a user ticks
            // the box and forgets. A detailed capture is meant to be minutes
            // long, so losing the oldest of three is no loss at all.
            retainedFileCountLimit: 3,
            fileSizeLimitBytes: 50L * 1024 * 1024,
            rollOnFileSizeLimit: true,
            flushToDiskInterval: TimeSpan.FromSeconds(1),
            outputTemplate: LogOutputTemplate)))
    .CreateLogger();

Log.Information("Yaesu Web Control starting (v{Version})", Yaesu_Web_Control.AppVersion.Display);

// Record a hard crash before the process dies. ASP.NET Core catches exceptions
// thrown inside a request, and BackgroundService failures stop the host with a
// logged reason -- but a throw on a System.Threading.Timer callback, a
// SerialPort.DataReceived handler, a raw Thread or a WinForms message handler
// takes the whole process down with nothing in ywc-.log. Issue #143 (G0CER,
// 2026-09-15) was exactly that shape: the process vanished between two log
// lines and every deliberate exit path writes one, so the log could not say
// whether it had crashed or been killed. The async sink is flushed explicitly
// because the runtime terminates as soon as this handler returns.
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    var ex = e.ExceptionObject as Exception;
    Log.Fatal(ex, "[Crash] Unhandled exception on a non-request thread (terminating={Terminating}): {Message}",
        e.IsTerminating, ex?.Message ?? e.ExceptionObject?.ToString());
    Log.CloseAndFlush();
};
// Faulted tasks nobody awaited do not crash the process since .NET 4.5, but
// they are still a silent failure worth a line in the log.
TaskScheduler.UnobservedTaskException += (_, e) =>
{
    Log.Warning(e.Exception, "[Crash] Unobserved task exception (process continues): {Message}", e.Exception.Message);
    e.SetObserved();
};

// Process context for reports where the process disappears: which exe this
// was, its PID (so a Task Manager check and an Event Viewer entry can be
// matched to the log), and the OS it ran under.
try
{
    var proc = Process.GetCurrentProcess();
    Log.Information("Process {Pid}: {Exe}; OS {Os}; .NET {Runtime}",
        proc.Id, proc.MainModule?.FileName ?? "(unknown exe)",
        RuntimeInformation.OSDescription, RuntimeInformation.FrameworkDescription);
}
catch (Exception ex)
{
    Log.Debug(ex, "Could not read process details");
}

// Raise the thread-pool floor so cold start doesn't bottleneck on the pool's
// ~1/sec starvation-recovery thread injection. Startup fires many concurrent
// hosted services (radio init burst, meter polling, rigctld, SignalR) at once;
// if any of them briefly blocks a pool thread, a low floor forces new work to
// wait ~1s per thread for the pool to grow. A modest floor absorbs that spike.
// Belt-and-suspenders alongside the async logging sink above (issue #73).
{
    ThreadPool.GetMinThreads(out int minWorker, out int minIo);
    int targetWorker = Math.Max(minWorker, Math.Max(16, Environment.ProcessorCount * 2));
    int targetIo = Math.Max(minIo, 16);
    ThreadPool.SetMinThreads(targetWorker, targetIo);
    Log.Information("ThreadPool min threads set: worker {Worker} (was {OldWorker}), IO {Io} (was {OldIo}); processors={Cpu}",
        targetWorker, minWorker, targetIo, minIo, Environment.ProcessorCount);
}

// ContentRoot defaults to Directory.GetCurrentDirectory(). That is wrong when
// macOS launches the .app (cwd is "/" or ~) and can be wrong for a Windows
// shortcut whose "Start in" folder is missing — wwwroot/pictures/USER_MANUAL.md
// then resolve nowhere and the UI loads without CSS/JS. Prefer the process cwd
// when it already contains wwwroot (`dotnet run` from the repo, published exe
// started from its folder); otherwise fall back to the apphost directory.
var contentRootBaseDir = AppContext.BaseDirectory;
var contentRootCwd = Directory.GetCurrentDirectory();
var contentRoot = Directory.Exists(Path.Combine(contentRootCwd, "wwwroot"))
    ? contentRootCwd
    : Directory.Exists(Path.Combine(contentRootBaseDir, "wwwroot"))
        ? contentRootBaseDir
        : contentRootCwd;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot,
});

// Cap the host's overall shutdown timeout. Default is 30 s (which we hit on
// every tray Exit before adding this cap); 2 s is plenty for our user
// services to wind down their StopAsync routines. Tracked in the project
// todo memory.
builder.Services.Configure<HostOptions>(opts =>
{
    opts.ShutdownTimeout = TimeSpan.FromSeconds(2);
});

// Must be registered BEFORE CalibrationStorage — the storage constructor
// injects it so the median-based contributions store sits underneath the
// dev-only import path. See docs/design/calibration-contributions-port-from-iwc.md.
builder.Services.AddSingleton<CalibrationContributionsStore>();
builder.Services.AddSingleton<CalibrationStorage>();
builder.Services.AddSingleton<ICalibrationService, CalibrationService>();

// ADD SIGNALR EARLY (before services that depend on IHubContext):
builder.Services.AddSignalR(options =>
{
    // The default ClientTimeoutInterval is 30 seconds: a client that has sent
    // nothing in that time is considered gone, which arms RadioHub's shutdown
    // countdown. Everything that makes a browser "send something" -- SignalR's
    // own ping, and site.js's 5-second Heartbeat -- is a JS timer, and browsers
    // throttle and freeze timers in tabs they judge to be in the background.
    //
    // On 2026-09-19 the About page sat open and visible for 24 minutes, went
    // quiet, was dropped, and the host exited 30 seconds later while the page
    // was still on screen. Two minutes is longer than any throttling interval a
    // browser applies, so an idle tab stays counted.
    //
    // This does not delay the ordinary case. Closing a tab closes the socket,
    // which the server sees immediately -- the timeout only governs connections
    // that go silent without closing.
    options.ClientTimeoutInterval = TimeSpan.FromMinutes(2);

    // Server -> client ping. Kept well under the client's own serverTimeout
    // (100s, set in wwwroot/js/hub/hub-connection.js) so the browser does not
    // decide the server has gone while the server is perfectly happy.
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

// Register the persistence service (no hub dependency)
builder.Services.AddSingleton<RadioStatePersistenceService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RadioStatePersistenceService>());

// Band edges for the operator's own IARU region, read from
// wwwroot/bandplan.default.json — the same file the browser overlays at
// startup. RadioStateService resolves BandA/BandB through this, so the server
// and the waterfall can no longer disagree about where a band ends.
builder.Services.AddSingleton<IBandPlanService, BandPlanService>();

// Register RadioStateService and CatMessageBuffer as singletons
builder.Services.AddSingleton<RadioStateService>();
// Notes front-panel level changes so closing YWC can ask to save the radio menu.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.RadioMenu.RadioMenuSessionWatch>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.RadioMenu.RadioMenuSessionWatch>());
builder.Services.AddSingleton<BrowserPresence>();
builder.Services.AddSingleton<CatMessageBuffer>();

// Register CatMessageDispatcher as singleton
builder.Services.AddSingleton<CatMessageDispatcher>();

// Register CatMultiplexerService as singleton
builder.Services.AddSingleton<CatMultiplexerService>();

// Register the main CAT client for the web app
builder.Services.AddSingleton<ICatClient, MultiplexedCatClient>();

// Tells the browser when an external program asked for a frequency the radio
// cannot tune. Shared by RigctldServer and WsjtxUdpService so the throttle
// state is common to both.
builder.Services.AddSingleton<FrequencyRejectionNotifier>();

// Register the rigctld server as a background service
// Programs on the CAT ports (rigctld, N1MM): while any is connected,
// closing the last browser tab doesn't close YWC.
builder.Services.AddSingleton<CatClientPresence>();
// A singleton too, so the Settings page can show whether it is listening.
builder.Services.AddSingleton<RigctldServer>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RigctldServer>());
// TCP CAT port for N1MM Logger+ (off until turned on in Settings).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.N1mm.N1mmCatServer>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.N1mm.N1mmCatServer>());
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Hrd.HrdServer>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.Hrd.HrdServer>());
builder.Services.AddSingleton<Yaesu_Web_Control.Services.AcLog.AcLogClient>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.AcLog.AcLogClient>());
// DXKeeper link: each QSO WSJT-X logs goes to DXLab DXKeeper's TCP port. Off by default.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.DxKeeper.DxKeeperClient>());
// Stand-in for DXLab Commander (DDE): DXKeeper and SpotCollector follow the radio. Off by default.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.DxLab.DxLabCommanderService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.DxLab.DxLabCommanderService>());
// Spot feed for N1MM's telnet window: clicked CW Reader calls and cluster spots (off until turned on).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.N1mm.N1mmSpotFeed>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.N1mm.N1mmSpotFeed>());
// A clicked spot's call for Log4OM's callsign box (Rick W2JAZ, 2026-12-06).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Loggers.LoggerCallsignService>();
// Optional web page password (#552): the rules are in core, the hash in web-access.json.
builder.Services.AddSingleton(_ => new RadioWebControl.Core.Services.WebAccess.WebAccessGate(
    new RadioWebControl.Core.Services.WebAccess.WebAccessStore(Yaesu_Web_Control.Services.WebAccessEndpoints.DefaultStorePath()),
    Yaesu_Web_Control.Services.WebAccessEndpoints.CookieName));
// Propagation page: N0NBH's solar figures from hamqsl.com, fetched at most hourly.
builder.Services.AddSingleton(_ =>
{
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("RadioWebControl/1.0");
    return new RadioWebControl.Core.Services.Propagation.SolarDataCache(http);
});

// Callsign lookup (core): HamQTH or QRZ.com, login kept in its own file
// beside the app's other files. A plain HttpClient, so no request logging
// can write the login URL to the log.
builder.Services.AddSingleton(_ =>
{
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    http.DefaultRequestHeaders.UserAgent.ParseAdd("RadioWebControl/1.0");
    var store = new RadioWebControl.Core.Services.Callsign.CallsignLookupSettingsStore(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MM5AGM", "Yaesu Web Control", "callsign-lookup.json"));
    return new RadioWebControl.Core.Services.Callsign.CallsignLookupService(http, store);
});

// Rotator (core, GS-232): its COM port and baud rate in a file of their own.
// Made on the first /api/rotator request, so no port is opened until the
// Rotator page or a Turn rotator button asks. Let go when nothing uses it,
// and at exit.
builder.Services.AddSingleton(sp =>
{
    var store = new RadioWebControl.Core.Services.Rotator.RotatorSettingsStore(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MM5AGM", "Yaesu Web Control", "rotator.json"));
    var rotatorLog = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Yaesu_Web_Control.Rotator");
    var rotator = new RadioWebControl.Core.Services.Rotator.RotatorService(store, Yaesu_Web_Control.Services.Rotator.SerialRotatorPort.Open,
        log: line => rotatorLog.LogInformation("{Line}", line));
    rotator.Start();
    return rotator;
});

// QSO recorder: the radio's RX audio to .wav files in Music\Yaesu Web
// Control Recordings. Holds the audio capture only while recording.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Audio.QsoRecorderService>(sp =>
    new Yaesu_Web_Control.Services.Audio.QsoRecorderService(
        sp.GetRequiredService<Yaesu_Web_Control.Services.Audio.RadioAudioBridgeService>(),
        sp.GetRequiredService<Yaesu_Web_Control.Services.RadioStateService>(),
        sp.GetRequiredService<ILogger<Yaesu_Web_Control.Services.Audio.QsoRecorderService>>()));

// PC voice keyer: voice messages as .wav files on this computer, played to
// the radio's USB sound device while YWC keys it with CAT.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.VoiceKeyer.PcVoiceMessageStore>();
#if WINDOWS
builder.Services.AddSingleton<Yaesu_Web_Control.Services.VoiceKeyer.IPcVoiceAudio, Yaesu_Web_Control.Services.Voice.NAudioPcVoiceAudio>();
#else
builder.Services.AddSingleton<Yaesu_Web_Control.Services.VoiceKeyer.IPcVoiceAudio, Yaesu_Web_Control.Services.VoiceKeyer.UnavailablePcVoiceAudio>();
#endif
builder.Services.AddSingleton<Yaesu_Web_Control.Services.VoiceKeyer.PcVoiceKeyerService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.VoiceKeyer.PcVoiceKeyerService>());

// Register your settings service
builder.Services.AddSingleton<ISettingsService, SettingsService>();

// Named Flex UI workspace arrangements (flex-layouts.json). Kept out of
// ApplicationSettings deliberately — see FlexLayoutStore for why. The store is
// in core (shared with Icom Web Control), so this app hands it the path and a
// logger to report through.
builder.Services.AddSingleton<RadioWebControl.Core.Services.Flex.IFlexLayoutStore>(sp =>
{
    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("FlexLayoutStore");
    return new RadioWebControl.Core.Services.Flex.FlexLayoutStore(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "flex-layouts.json"),
        msg => log.LogWarning("{Message}", msg));
});

// The RTTY Contest view's named layouts (rtty-contest-layouts.json): the same
// store in a file of its own, so its layouts and Experimental's never mix.
// RttyContestLayoutController asks for it by this key.
builder.Services.AddKeyedSingleton<RadioWebControl.Core.Services.Flex.IFlexLayoutStore>(
    Yaesu_Web_Control.Controllers.RttyContestLayoutController.StoreKey, (sp, _) =>
{
    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("RttyContestLayoutStore");
    return new RadioWebControl.Core.Services.Flex.FlexLayoutStore(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "rtty-contest-layouts.json"),
        msg => log.LogWarning("{Message}", msg));
});

// Remote radio audio (browser ↔ USB) — opt-in; devices open only while a client is connected.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Audio.AudioSessionManager>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Audio.RadioAudioBridgeService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.Audio.RadioAudioBridgeService>());
// Host-side RX audio spectrum for the Filter Function Display (#161). Opens the
// bridge's RX-only capture on the first subscribed page, closes it on the last.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Audio.FilterSpectrumService>();
// The radio audio waterfall (0-4 kHz of the USB RX audio) and its mode guesses.
// Same capture hold as the filter display: only while a page is showing it.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Audio.AudioWaterfallService>();

// The CW reader listens to the audio bridge rather than opening the capture
// device itself, so it must be a singleton alongside it: one decoder, one
// subscription, one piece of decoded text however many browser tabs are open.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.BridgeCwAudioSource>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.CwReaderService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.CwQsoLogService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.CwReaderModeService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.CwAutoService>();
// Paddle keying from a browser (dry run: logs only, never opens a port).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Cw.CwKeyingService>();
// RTTY tuning scope: takes its own capture hold on the bridge while its dialog is open.
// The mode service is a singleton for the reason CwReaderModeService is - it holds
// what the operator had before the tuner touched it, and a per-request copy would
// lose that the moment they reloaded the page.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Rtty.RttyTunerModeService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Rtty.RttyTunerService>();
// The RTTY reader. A singleton for the same reason the CW reader is: one
// decoder, one capture hold, one piece of decoded text however many browser
// tabs are open. It takes mark, shift, reverse and speed from the tuner above
// rather than keeping a second copy of them.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Rtty.RttyReaderService>();
// The radio's own RTTY MARK/SHIFT menu items, read and written over CAT.
// Used by the tuner's "From radio" button and by the push the other way, and
// kept out of CatController because both the tuner and Auto need it.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Rtty.RttyRadioToneService>();
// RTTY Auto: four seconds of receive audio, measured. A singleton because it
// owns a one-at-a-time lock over the shared capture - two presses would both
// hear the same audio and both move the same dial.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Rtty.RttyAutoService>();
// Radio Display (USB UVC / HDMI capture → MJPEG) — opt-in; capture opens while viewers connect.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Video.VideoSessionManager>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Video.VideoCaptureService>();

// Audio filter EX address map — loaded once at startup from
// wwwroot/data/audio-filter-ex-map.json; used by the Audio Filter popout
// controller endpoints to translate per-radio menu addresses.
builder.Services.AddSingleton<AudioFilterMapService>();


// Add after existing service registrations
// Logs when YWC itself is starved of time, or the PC is busy or asleep, and
// feeds the PC and YWC load panel on the Diagnostics page (from IWC D#51).
builder.Services.AddSingleton<StarvationMonitor>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<StarvationMonitor>());
builder.Services.AddHostedService<MeterPollingService>();
// High SWR / high ALC pop-up (Discussion #257): watches the meters above, serves /api/txalert.
builder.Services.AddSingleton<TxAlertService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<TxAlertService>());
// Transmit off when the SWR goes over the user's limit, whichever program keyed the radio.
builder.Services.AddSingleton(_ => new RadioWebControl.Core.Services.TxSafety.SwrStop());
builder.Services.AddHostedService<SwrStopService>();
// Web/voice TX keep-alive, last-browser and 10-minute unkey (review 2026-12-10 item 1).
builder.Services.AddSingleton<RadioWebControl.Core.Services.TxSafety.TxWatchdog>();
builder.Services.AddSingleton<TxWatchdogService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<TxWatchdogService>());

// What the scope controls know of the AF-FFT / oscilloscope settings when the radio doesn't answer the read (#396).
// Kept on disk: the FTDX10 can't be asked for these, so after a restart the
// last values YWC set are better than 0 (ACC #83).
// On every platform: ScopeController needs it, and it runs in Docker and on
// macOS too (inside #if WINDOWS the scope API failed there).
builder.Services.AddSingleton(_ => new Yaesu_Web_Control.Services.ScopeAfFftMemory(
    Yaesu_Web_Control.Services.ScopeAfFftMemory.DefaultPath));

// On every platform: /ws/spectrum is mapped on all targets (Linux/macOS/Docker too),
// so SpectrumStreamService must be registered outside #if WINDOWS; on non-Windows
// hosts it simply accepts the socket and sends no frames.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Sdr.SpectrumStreamService>();

#if WINDOWS
// SDR spectrum display — reads IQ samples, computes FFT, broadcasts via SignalR
// Registered as singleton so the span-change API endpoint can call RequestRestart().
// AccScopeService owns the ACC board's port for both panels (FTdx101 ACC scope).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Sdr.AccScopeService>();
// AccAudioService sends the ACC audio scope (AF-FFT and oscilloscope) to the pages showing it.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Sdr.AccAudioService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Sdr.SdrManager>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.Sdr.SdrManager>());
#endif

// Register the radio state service — reuse the same singleton instance as RadioStateService
builder.Services.AddSingleton<IRadioStateService>(sp => sp.GetRequiredService<RadioStateService>());

// Register the radio initialization service
builder.Services.AddSingleton<RadioInitializationService>();

// VC Tune preselector control
builder.Services.AddSingleton<CatRequestSemaphore>();
builder.Services.AddSingleton<IVCTuneCommandBuilder, VCTuneCommandBuilder>();
builder.Services.AddSingleton<IVCTuneResponseParser, VCTuneResponseParser>();
builder.Services.AddSingleton<IVCTuneStateMachine, VCTuneStateMachine>();
builder.Services.AddSingleton<IVCTuneConfigurationStore, VCTuneConfigurationStore>();
builder.Services.AddSingleton<VCTuneDiagnostics>();
builder.Services.AddSingleton<VCTuneHelpProvider>();
builder.Services.AddSingleton<VCTuneModule>();
builder.Services.AddSingleton<VCTuneIntegrationHarness>();
builder.Services.AddSingleton<IVcTuneService, VcTuneService>();
builder.Services.AddSingleton<VCTuneViewModel>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<RadioInitializationService>());

// ADD THIS LINE for Razor Pages support:
builder.Services.AddRazorPages();

// The Memories page posts every memory row in one form, so the framework's
// default 1024-field ceiling is really a limit on how many memories the
// operator may own -- 52 of them, and then Save fails with a bare HTTP 400 and
// no explanation (#167). See WebFormLimits for what that looks like and why it
// is so hard to read.
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(
    o => o.ValueCountLimit = Yaesu_Web_Control.WebFormLimits.ValueCountLimit);
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(
    o => o.MaxModelBindingCollectionSize = Yaesu_Web_Control.WebFormLimits.ModelBindingCollectionSize);

// ── Web bind address & HTTP port resolution ─────────────────────────────────
// Honour the user's configured WebAddress (default "0.0.0.0", or "localhost",
// or a specific IPv4/IPv6 interface address). On the first run after upgrading
// from a version that ignored WebAddress, reset any non-0.0.0.0 value once so
// existing users keep network access. Unparseable values log a warning and fall
// back to 0.0.0.0 for that run instead of aborting startup.
var userSettingsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "MM5AGM", "Yaesu Web Control", "appsettings.user.json");
var bindAddress = WebBindAddress.LoadForStartup(userSettingsPath, out var migrationNotice, out var loadWarning);
if (migrationNotice is not null) Log.Information("{Message}", migrationNotice);
if (loadWarning is not null) Log.Warning("{Message}", loadWarning);

bindAddress = bindAddress.ResolveForStartup(out var bindFallbackWarning);
if (bindFallbackWarning is not null) Log.Warning("{Message}", bindFallbackWarning);

if (HostRuntime.IsContainer && bindAddress.Mode == WebBindMode.Localhost)
{
    Log.Warning("WebAddress is set to \"localhost\" inside a container; published container ports will not be reachable from the host");
}

// Pick the port BEFORE Kestrel binds, so we can fall back gracefully if the
// user's configured port (default 8080) is held by another program. We try
// the configured port plus the nine above it; whichever is free first wins.
// The chosen port is published as a singleton HttpPortInfo so the browser
// launcher, system tray, and Settings UI all read the same value (Issue #13).
int basePort = LoadConfiguredHttpPort();
int chosenPort = -1;
var triedPorts = new List<int>();
for (int candidate = basePort; candidate < basePort + 10 && candidate <= 65535; candidate++)
{
    triedPorts.Add(candidate);
    if (bindAddress.IsPortFree(candidate))
    {
        chosenPort = candidate;
        break;
    }
}
if (chosenPort < 0)
{
    var diag = string.Join("\n",
        triedPorts.Select(p => $"  {p,5} — {GetPortOwner(p) ?? "unknown / reserved"}"));
    var portMsg =
        $"Yaesu Web Control couldn't find a free TCP port to listen on.\n\n" +
        $"Tried ports {triedPorts.First()}–{triedPorts.Last()}:\n\n{diag}\n\n" +
        $"Either close one of those programs, or change HttpPort in the appsettings.user.json\n" +
        $"under the MM5AGM/Yaesu Web Control application-data folder to a free port (e.g. 9080), then restart.";
#if WINDOWS
#pragma warning disable CA1416
    MessageBox.Show(portMsg, "No free port available", MessageBoxButtons.OK, MessageBoxIcon.Error);
#pragma warning restore CA1416
#else
    Console.Error.WriteLine(portMsg);
#endif
    return;
}

// Bind the web host to the configured WebAddress and chosen port.
// Optional HTTPS (self-signed) dual-binds on the same WebAddress when enabled and a cert exists.
var (httpsWanted, httpsPortCfg) = LoadConfiguredHttps();
bool httpsActive = false;
int? httpsListenPort = null;
if (httpsWanted)
{
    if (Yaesu_Web_Control.Services.Audio.HttpsCertificateService.CertificateExists)
    {
        if (bindAddress.IsPortFree(httpsPortCfg) || httpsPortCfg == chosenPort)
        {
            httpsActive = true;
            httpsListenPort = httpsPortCfg;
        }
        else
        {
            Log.Warning("HTTPS enabled but port {Port} is in use ({Owner}); staying HTTP-only",
                httpsPortCfg, GetPortOwner(httpsPortCfg) ?? "unknown");
        }
    }
    else
    {
        Log.Warning("HTTPS enabled but no certificate at {Path}; generate one in Settings and restart",
            Yaesu_Web_Control.Services.Audio.HttpsCertificateService.CertificatePath);
    }
}

builder.WebHost.ConfigureKestrel(options =>
{
    bindAddress.ConfigureListener(options, chosenPort);
    Log.Information("HTTP listening on {BindAddress}:{Port}", bindAddress.DisplayLabel, chosenPort);
    if (httpsActive && httpsListenPort is int hp)
    {
        bindAddress.ConfigureListener(options, hp, listen =>
        {
            listen.UseHttps(Yaesu_Web_Control.Services.Audio.HttpsCertificateService.CertificatePath,
                Yaesu_Web_Control.Services.Audio.HttpsCertificateService.PfxPassword);
        });
        Log.Information("HTTPS listening on {BindAddress}:{Port}", bindAddress.DisplayLabel, hp);
    }
});

// Publish the chosen port and bind host so every consumer reads from one source of truth.
builder.Services.AddSingleton(new HttpPortInfo(chosenPort, httpsListenPort, httpsActive, bindAddress.UrlHost));

builder.Services.AddSingleton<BrowserLauncher>();
#if WINDOWS
// System tray icon — gives operators a visible "YWC is running" indicator
// and a clean Exit menu. Implemented as an STA-threaded hosted service.
builder.Services.AddHostedService<SystemTrayService>();
#else
// macOS menu-bar status item (Avalonia TrayIcon). Driven from Program.cs on
// the main thread after Kestrel StartAsync — AppKit forbids a background UI thread.
builder.Services.AddSingleton<MacSystemTrayService>();
#endif

// Exit page (POST api/app/exit): closes YWC from a browser, as the tray's Exit does.
builder.Services.AddSingleton<AppExitService>();

// SSB Tiles (/ssb-tiles): Scan and Fine move receiver A's dial from here.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.SsbTiles.SsbScanService>();

// Register WSJT-X UDP listener as a singleton so it can be injected into controllers
// Each QSO WSJT-X logs, passed on to loggers that can't hear WSJT-X
// themselves because YWC holds its UDP port (the N3FJP link).
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Wsjtx.WsjtxLoggedQsoFeed>();
builder.Services.AddSingleton<WsjtxUdpService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<WsjtxUdpService>());

// Register process status cache service for efficient process lookups
builder.Services.AddSingleton<ProcessStatusCacheService>();

// Register radio memories services. Both live in core (shared with Icom
// Web Control) and know nothing about where this app keeps its files, so the
// paths are handed in here.
var memoriesFolder = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "MM5AGM", "Yaesu Web Control");
builder.Services.AddSingleton(new RadioWebControl.Core.Services.MemoryService(
    Path.Combine(memoriesFolder, "memories.json")));
builder.Services.AddSingleton(sp => new RadioWebControl.Core.Services.MemoryBankService(
    sp.GetRequiredService<RadioWebControl.Core.Services.MemoryService>(),
    Path.Combine(memoriesFolder, "memory-banks.json")));
builder.Services.AddSingleton<Yaesu_Web_Control.Services.YaesuListScanRadio>();
builder.Services.AddSingleton(sp =>
{
    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("ListScan");
    return new RadioWebControl.Core.Services.MemoryListScanner(
        sp.GetRequiredService<RadioWebControl.Core.Services.MemoryService>(),
        sp.GetRequiredService<Yaesu_Web_Control.Services.YaesuListScanRadio>(),
        sp.GetRequiredService<RadioWebControl.Core.Services.MemoryBankService>())
    { Log = m => log.LogInformation("[Memories] {Message}", m) };
});
builder.Services.AddSingleton<Yaesu_Web_Control.Services.YaesuRadioScanLink>();
builder.Services.AddSingleton(sp =>
{
    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("RadioScan");
    var state = sp.GetRequiredService<Yaesu_Web_Control.Services.RadioStateService>();
    return new Yaesu_Web_Control.Services.YaesuRadioScan(
        sp.GetRequiredService<Yaesu_Web_Control.Services.YaesuRadioScanLink>(), () => state.RadioModel)
    { Log = m => log.LogInformation("[Memories] {Message}", m) };
});

// Register DX cluster service — single instance shared between controllers and
// the background hosted service so the API can read the spot buffer.
// DX cluster credentials live in their own file (dxcluster-credentials.json),
// separate from appsettings.user.json so settings exports, full backups and
// diagnostic logs never include the password. On the first run after upgrading,
// move any legacy DxClusterPassword out of appsettings.user.json into this store.
var dxClusterCredentials = new Yaesu_Web_Control.Services.DxClusterCredentialsStore(
    Yaesu_Web_Control.Services.DxClusterCredentialsStore.DefaultPath());
{
    var legacySettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MM5AGM", "Yaesu Web Control", "appsettings.user.json");
    if (dxClusterCredentials.MigrateFromSettingsFile(legacySettingsPath, out var dxMigErr))
        Log.Information("[DxCluster] Migrated legacy password out of appsettings.user.json into {File}",
            Yaesu_Web_Control.Services.DxClusterCredentialsStore.FileName);
    else if (dxMigErr is not null)
        Log.Warning("{Message}", dxMigErr);
}
builder.Services.AddSingleton(dxClusterCredentials);
builder.Services.AddSingleton<Yaesu_Web_Control.Services.DxClusterService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.DxClusterService>());
// Reverse Beacon Network spots: off until switched on in the DX Spots list.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.RbnSpotService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.RbnSpotService>());

// VCTuneRecognizer is needed on all platforms (VCTuneModule notifies it of
// P6 availability). The rest of the SAPI voice stack is Windows-only.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VCTuneRecognizer>();
#if WINDOWS
// Voice control (in-process SAPI). VoiceControlService is the IHostedService
// that owns the SpeechRecognitionEngine; IntentDispatcher maps recognised
// intents to CAT actions; VoiceTtsService speaks confirmation phrases;
// VoiceController exposes /api/voice/*. See docs/VoiceControl/v1-plan.md.
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.IntentDispatcher>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoiceTtsService>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoicePhraseStore>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoiceSetupProgressStore>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoiceSetupHiddenStore>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoiceSetupClipStore>();
builder.Services.AddSingleton<Yaesu_Web_Control.Services.Voice.VoiceControlService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Yaesu_Web_Control.Services.Voice.VoiceControlService>());
#endif

// Route everything through Serilog (file sink configured above). The previous
// console + filter chain is gone — it was invisible in a WinExe anyway, and
// the file sink captures Information+ globally so we can read what happened
// after the fact without a console window.
builder.Logging.ClearProviders();
builder.Host.UseSerilog();

// Set once the app has started. An exception after that is a shutdown
// problem, not a startup failure, so it must not show "Startup Error".
var appStarted = false;

try
{
    var app = builder.Build();

    // Middleware to force Content-Language: en on all responses
    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() => {
            if (!context.Response.Headers.ContainsKey("Content-Language"))
            {
                context.Response.Headers.Append("Content-Language", "en");
            }
            return System.Threading.Tasks.Task.CompletedTask;
        });
        await next();
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    // Static files must be REVALIDATED, not trusted from cache.
    //
    // Without an explicit Cache-Control, ASP.NET Core sends only Last-Modified
    // and ETag, which leaves the browser free to apply heuristic freshness —
    // commonly a tenth of the file's age. A file that was already a fortnight
    // old when the browser cached it therefore stays "fresh" for a day or more,
    // and the browser will not so much as ask whether it changed.
    //
    // Installing a new version over the top replaces the file on disk but does
    // nothing to that cached copy, so an upgrading user gets the new page with
    // the old JavaScript behind it and any fix living in that JavaScript simply
    // never arrives. Ctrl+F5 clears it, which is not something an operator
    // should have to know. This was found in IWC, where it had silently
    // swallowed both headline fixes of a release; YWC carried the same hole.
    //
    // "no-cache" does NOT mean "do not store": the browser keeps the file and
    // revalidates it, so an unchanged file costs one conditional GET answered
    // with a 304 and no body. On a localhost or LAN app that is free, and it is
    // the price of never shipping a fix that fails to arrive.
    //
    // .bin is added for the paddle adapter's firmware (wwwroot/firmware), which
    // the CW Paddle page's Install / Update box fetches: an unknown type is
    // otherwise a 404.
    // Host (DNS rebinding) guard: first in the pipeline, ahead of static files and of
    // UseForwardedHeaders, so a page cannot pass a rebound name off as localhost with
    // X-Forwarded-Host. Extra names come from Settings and are re-read per request.
    var settingsForGuard = app.Services.GetRequiredService<ISettingsService>();
    var browserGuard = new Yaesu_Web_Control.Services.BrowserRequestGuard(
        Yaesu_Web_Control.Services.BrowserRequestGuard.ParseHostList(builder.Configuration["AllowedHosts"] is string ah && ah != "*" ? ah : null),
        extraHostsSource: () =>
        {
            var s = settingsForGuard.GetCachedSettings();
            return string.Concat(s.AllowedHostNames, " ", s.HttpsSanHosts);
        });
    static async Task RejectBrowserRequestAsync(HttpContext ctx, Yaesu_Web_Control.Services.BrowserRequestGuard.GuardVerdict verdict)
    {
        Log.Warning("Blocked browser request {Method} {Path} (Host={Host}, Origin={Origin}): {Reason}",
            ctx.Request.Method, ctx.Request.Path, ctx.Request.Host.Value,
            ctx.Request.Headers.Origin.ToString(), verdict.Reason);
        ctx.Response.StatusCode = verdict.StatusCode;
        ctx.Response.ContentType = "text/plain; charset=utf-8";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        var body = verdict.StatusCode == StatusCodes.Status400BadRequest
            ? "YWC doesn't recognise the name in the address bar.\n" +
              "Open YWC by its IP address, or on this PC, and add the name under Settings -> Network -> Additional host names."
            : "Request rejected.";
        await ctx.Response.WriteAsync(body);
    }
    app.Use(async (ctx, next) =>
    {
        var verdict = browserGuard.EvaluateHost(ctx);
        if (!verdict.Allowed) { await RejectBrowserRequestAsync(ctx, verdict); return; }
        await next();
    });

    // Web page password (#552): right after the Host check and before static files
    // and UseForwardedHeaders, so it sees the real connection, not a forwarded address.
    Yaesu_Web_Control.Services.WebAccessEndpoints.UseWebAccessGate(app);
    Yaesu_Web_Control.Services.RadioMenu.TrayExitSave.InternalKey =
        app.Services.GetRequiredService<RadioWebControl.Core.Services.WebAccess.WebAccessGate>().InternalKey;

    var staticTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
    staticTypes.Mappings[".bin"] = "application/octet-stream";
    app.UseStaticFiles(new StaticFileOptions
    {
        ContentTypeProvider = staticTypes,
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache, must-revalidate";
        }
    });
    var picturesPath = System.IO.Path.Combine(app.Environment.ContentRootPath, "pictures");
    if (System.IO.Directory.Exists(picturesPath))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(picturesPath),
            RequestPath = "/pictures",
            // Same reasoning as above. These are user-supplied images, so a
            // replaced picture must not go on being served from cache either.
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.CacheControl = "no-cache, must-revalidate";
            }
        });
    }
    // Trust X-Forwarded-For / X-Forwarded-Proto / X-Forwarded-Host only from loopback
    // reverse proxies (ASP.NET Core default KnownProxies = 127.0.0.1 / ::1).
    // The Host check ran BEFORE this (above), on the Host the client really sent.
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                         | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
                         | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost,
    });

    // Origin / Sec-Fetch-Site (CSRF / CSWSH) across HTTP APIs, Razor Pages, SignalR /radioHub
    // and WebSockets (/audio, etc.); needs the forwarded scheme / host, so it runs after them.
    app.Use(async (ctx, next) =>
    {
        var verdict = browserGuard.EvaluateOrigin(ctx);
        if (!verdict.Allowed) { await RejectBrowserRequestAsync(ctx, verdict); return; }
        await next();
    });

    app.UseWebSockets();
    app.UseRouting();
    app.UseAuthorization();
    //app.MapGet("/", () => "ROOT ROUTE HIT");

    app.MapRazorPages();
    app.MapControllers();
    Yaesu_Web_Control.Services.WebAccessEndpoints.MapWebAccessEndpoints(app);

    // The view the operator last used (ApplicationSettings.LastView). This is
    // what the app opens at start-up and from the tray, so it comes back up in
    // Classic, Experimental, Radio or RTTY Contest, whichever was open last.
    // As in IWC.
    app.MapGet(Yaesu_Web_Control.Services.LaunchPage.StartPath, async (Yaesu_Web_Control.Services.ISettingsService settingsService) =>
        Results.Redirect(Yaesu_Web_Control.Models.AppViews.For((await settingsService.GetSettingsAsync()).LastView).Path));

    // MAP SIGNALR HUB:
    app.MapHub<Yaesu_Web_Control.Hubs.RadioHub>("/radioHub");

    // Binary SDR spectrum WebSocket (int16 LE frames, per-client latest-frame coalescing).
    // Scope X-Forwarded-Host / X-Forwarded-Proto to /ws/spectrum only (default loopback
    // KnownProxies = 127.0.0.1 / ::1) so same-origin WebSocket checks work behind a local
    // TLS-terminating reverse proxy without altering Request.Scheme/Host on other routes.
    app.Map("/ws/spectrum", branch =>
    {
        branch.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost
                             | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
        });
        branch.Run(ctx => ctx.RequestServices
            .GetRequiredService<Yaesu_Web_Control.Services.Sdr.SpectrumStreamService>()
            .HandleWebSocketAsync(ctx));
    });

    // Remote audio WebSocket (binary Opus/PCM frames) — not SignalR.
    app.Map("/audio", async (HttpContext ctx, Yaesu_Web_Control.Services.Audio.RadioAudioBridgeService bridge) =>
    {
        await bridge.HandleWebSocketAsync(ctx);
    });

    app.MapGet("/api/status/init", () => new
    {
        status = Yaesu_Web_Control.Services.AppStatus.InitializationStatus,
        message = Yaesu_Web_Control.Services.AppStatus.InitializationMessage,
    });
    // The pages' Reconnect now key (#460): try the port again at once.
    app.MapPost("/api/status/reconnect", (Yaesu_Web_Control.Services.RadioInitializationService init) =>
    {
        init.ReconnectNow();
        return Results.Ok(new { status = Yaesu_Web_Control.Services.AppStatus.InitializationStatus });
    });

    app.MapGet("/api/ports", () =>
    {
        // On Linux the stable /dev/serial/by-id names are offered as well.
        var ports = RadioWebControl.Core.Services.SerialPortPaths.WithById(
            System.IO.Ports.SerialPort.GetPortNames(), OperatingSystem.IsLinux() && Directory.Exists(RadioWebControl.Core.Services.SerialPortPaths.ByIdDir)
                ? Directory.GetFiles(RadioWebControl.Core.Services.SerialPortPaths.ByIdDir) : Array.Empty<string>(), p => p);
        // What each port is (the name Windows gives it, and whether it looks like a
        // Yaesu CAT port), for the Settings box. Read from names the OS already
        // has: no port is opened.
        var details = Yaesu_Web_Control.Services.SerialPortDescriptions.Describe(ports);
        return new { ports, details, com6Present = ports.Contains("COM6") };
    });

    // Serve accessible labels from AppData — copy default on first run so users can find and edit it.
    app.MapGet("/i18n/labels.json", (IWebHostEnvironment env) =>
    {
        var userPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MM5AGM", "Yaesu Web Control", "labels.json");

        if (!File.Exists(userPath))
        {
            var defaultPath = Path.Combine(env.WebRootPath, "i18n", "labels.default.json");
            Directory.CreateDirectory(Path.GetDirectoryName(userPath)!);
            File.Copy(defaultPath, userPath);
        }

        return Results.File(userPath, "application/json");
    });

#if WINDOWS
    app.MapPost("/api/sdr/span", async (
        [Microsoft.AspNetCore.Mvc.FromQuery] double hz,
        [Microsoft.AspNetCore.Mvc.FromQuery] string? sdrId,
        Yaesu_Web_Control.Services.ISettingsService settings,
        Yaesu_Web_Control.Services.Sdr.SdrManager sdr) =>
    {
        // The one list the span buttons, the Settings select and the worker
        // plan all agree on.
        if (!Yaesu_Web_Control.Services.Sdr.SpectrumSpanPlan.IsValid(hz))
            return Results.BadRequest("Invalid span value.");

        // sdrId defaults to "A" for backward compatibility with any caller
        // that doesn't supply it. v2.3.0+ frontend always sends an explicit
        // "A" or "B"; older code paths (or third-party clients) get the
        // single-SDR behaviour.
        var target = (sdrId ?? "A").ToUpperInvariant();
        if (target != "A" && target != "B") return Results.BadRequest("sdrId must be A or B.");

        var s = await settings.GetSettingsAsync();

        // The FT-710's own scope shows whatever span the radio is set to, so
        // set the radio's span over CAT (SS05). Nothing is saved or restarted:
        // respawning the worker would reopen the radio's USB bridge, the slow,
        // fragile part. The placement poll reads SS05 back within a second.
        // (F1EZG, groups.io 2026-12-23: the span list used to do nothing here.)
        if (Yaesu_Web_Control.Services.Sdr.Ft710ScopeFrame.IsScopeKey(target == "A" ? s.SdrDeviceKeyA : s.SdrDeviceKeyB))
        {
            if (Yaesu_Web_Control.Services.Sdr.AccScope.SpanDigit(hz) is not char ftDigit)
                return Results.Conflict("The radio's scope spans are 1 kHz to 1 MHz; 15 kHz, 30 kHz, 40 kHz and 2 MHz to 8 MHz are for an SDR.");
            return await sdr.TrySetFt710ScopeSpanAsync(ftDigit)
                ? Results.Ok()
                : Results.Problem("Couldn't set the radio's scope span: the radio isn't connected or is busy.", statusCode: 503);
        }

        // The ACC scope shows the radio's own span too, but on the FTdx101
        // each receiver's scope span can be set over CAT, as the Scope panel
        // does. Nothing is saved or restarted: the next frame says the span.
        var key = target == "A" ? s.SdrDeviceKeyA : s.SdrDeviceKeyB;
        if (Yaesu_Web_Control.Services.Sdr.AccScope.IsAccKey(key))
        {
            if (Yaesu_Web_Control.Services.Sdr.AccScope.SpanDigit(hz) is not char digit)
                return Results.Conflict("The radio's scope spans are 1 kHz to 1 MHz; 15 kHz, 30 kHz, 40 kHz and 2 MHz to 8 MHz are for an SDR.");
            return await sdr.TrySetAccSpanAsync(key!, digit)
                ? Results.Ok()
                : Results.Problem("Couldn't set the radio's scope span: the radio isn't connected or is busy.", statusCode: 503);
        }

        var previousSpan = target == "A" ? s.SdrSampleRateHzA : s.SdrSampleRateHzB;

        // Between two software-zoom spans the running worker is retasked
        // in place without restarting or saving first; anything else changes
        // the hardware rate and needs this VFO's worker respawned.
        if (await sdr.TrySetSpanAsync(target, hz))
        {
            if (target == "A") s.SdrSampleRateHzA = hz;
            else               s.SdrSampleRateHzB = hz;
            await settings.SaveSettingsAsync(s);
            return Results.Ok();
        }

        if (target == "A") s.SdrSampleRateHzA = hz;
        else               s.SdrSampleRateHzB = hz;
        await settings.SaveSettingsAsync(s);

        if (await sdr.RestartAndWaitAsync(target) is not { } error)
            return Results.Ok();
        s = await settings.GetSettingsAsync();
        if (target == "A") s.SdrSampleRateHzA = previousSpan;
        else               s.SdrSampleRateHzB = previousSpan;
        await settings.SaveSettingsAsync(s);
        sdr.RequestRestart(target);
        return Results.Conflict(error);
    });

    // The Refine slider on a panel showing the FTdx101's ACC scope: how much
    // the raw rows are averaged before they're drawn (AccScope.RefineWeights).
    // GET says whether the panel shows the ACC scope, so the page only shows
    // the slider there, and where the panel's spectrum comes from; POST saves the step and applies it on the next frame.
    app.MapGet("/api/sdr/refine", async (
        [Microsoft.AspNetCore.Mvc.FromQuery] string? sdrId,
        Yaesu_Web_Control.Services.ISettingsService settings,
        Yaesu_Web_Control.Services.Sdr.SdrManager sdr) =>
    {
        var target = (sdrId ?? "A").ToUpperInvariant();
        if (target != "A" && target != "B") return Results.BadRequest("sdrId must be A or B.");
        var s = await settings.GetSettingsAsync();
        var key = target == "A" ? s.SdrDeviceKeyA : s.SdrDeviceKeyB;
        var warning = Yaesu_Web_Control.Services.Sdr.AccScope.IsAccKey(key) ? sdr.AccLevelWarning(target) : null;
        int level = target == "A" ? s.AccRefineLevelA : s.AccRefineLevelB;
        if (!Yaesu_Web_Control.Services.Sdr.AccScope.IsRefineLevel(level))
            level = Yaesu_Web_Control.Services.Sdr.AccScope.DefaultRefineLevel;
        return Results.Ok(new
        {
            acc = Yaesu_Web_Control.Services.Sdr.AccScope.IsAccKey(key),
            // Where the panel's spectrum comes from, which every view says
            // on it (spectrum-refine.js addSourceTo / sourceName).
            source = Yaesu_Web_Control.Services.Sdr.AccScope.PanelSource(key, target),
            level,
            max = Yaesu_Web_Control.Services.Sdr.AccScope.MaxRefineLevel,
            // When the radio's scope LEVEL is cutting the ACC trace off: a
            // short word for the panel's label and the reason for its tooltip
            // (spectrum-refine.js watchLevel). Null when the level is fine.
            levelWarning = warning is { } w ? new { text = w.Short, detail = w.Detail } : null,
        });
    });

    app.MapPost("/api/sdr/refine", async (
        [Microsoft.AspNetCore.Mvc.FromQuery] int level,
        [Microsoft.AspNetCore.Mvc.FromQuery] string? sdrId,
        Yaesu_Web_Control.Services.ISettingsService settings,
        Yaesu_Web_Control.Services.Sdr.SdrManager sdr) =>
    {
        var target = (sdrId ?? "A").ToUpperInvariant();
        if (target != "A" && target != "B") return Results.BadRequest("sdrId must be A or B.");
        if (!Yaesu_Web_Control.Services.Sdr.AccScope.IsRefineLevel(level))
            return Results.BadRequest($"level must be 0 to {Yaesu_Web_Control.Services.Sdr.AccScope.MaxRefineLevel}.");

        var s = await settings.GetSettingsAsync();
        if (target == "A") s.AccRefineLevelA = level;
        else               s.AccRefineLevelB = level;
        await settings.SaveSettingsAsync(s);
        sdr.SetAccRefineLevel(target, level);
        return Results.Ok();
    });

    // FIXED on RTTY Contest: how far (RF Hz) the held picture sits from the
    // usual centre, so the SDR crop is cut around what the pane shows and not
    // around the dial. Without it a held view runs off the crop and the edge
    // is blank (Bruce VK2RT, Discussion #250, 2026-10-29). 0 puts it back.
    app.MapPost("/api/sdr/hold", async (
        [Microsoft.AspNetCore.Mvc.FromQuery] long rfHz,
        [Microsoft.AspNetCore.Mvc.FromQuery] string? sdrId,
        Yaesu_Web_Control.Services.Sdr.SdrManager sdr) =>
    {
        var target = (sdrId ?? "A").ToUpperInvariant();
        if (target != "A" && target != "B") return Results.BadRequest("sdrId must be A or B.");
        if (Math.Abs(rfHz) > 1_000_000) return Results.BadRequest("rfHz out of range.");
        await sdr.SetHoldAsync(target, rfHz);
        return Results.Ok();
    });
#endif

    // Open browser automatically when app starts (but not when debugging in Visual Studio)
    var browserLauncher = app.Services.GetRequiredService<BrowserLauncher>();
    var portInfo        = app.Services.GetRequiredService<HttpPortInfo>();
    var lifetime        = app.Services.GetRequiredService<IHostApplicationLifetime>();

    // Lifecycle-event log fences so we can see in the Serilog file exactly
    // when each shutdown phase fires. Helps diagnose "what's the framework
    // doing for 30 s between ApplicationStopping and the first hosted-service
    // StopAsync" — see project todo memory.
    lifetime.ApplicationStarted.Register(() => appStarted = true);
    lifetime.ApplicationStopping.Register(() => { appStarted = true; Log.Information("[Lifecycle] ApplicationStopping fired"); });
    lifetime.ApplicationStopped.Register(()  => Log.Information("[Lifecycle] ApplicationStopped fired"));

    lifetime.ApplicationStarted.Register(() =>
    {
        browserLauncher.OpenOnce(LaunchPage.At(portInfo.RootUrl));
    });

#if !WINDOWS
    if (OperatingSystem.IsMacOS())
    {
        // AppKit/Avalonia must own the process main thread. Start Kestrel first,
        // then block here on the menu-bar dispatcher until Exit / StopApplication.
        await app.StartAsync();
        Log.Information("[Lifecycle] Kestrel started; entering macOS tray main loop");
        try
        {
            app.Services.GetRequiredService<MacSystemTrayService>()
                .RunBlocking(lifetime.ApplicationStopping);
        }
        finally
        {
            Log.Information("[Lifecycle] macOS tray loop ended — stopping host");
            // Avalonia's MainLoop installs AvaloniaSynchronizationContext on this
            // thread. After MainLoop returns the dispatcher is no longer pumping,
            // so awaiting StopAsync here posts its continuations onto a dead
            // queue and hangs forever — Ctrl+C / tray Exit never finish (logs
            // stop at "tray loop ended"; only kill works). Clear the context
            // and run host shutdown on the thread pool.
            SynchronizationContext.SetSynchronizationContext(null);
            await Task.Run(() => app.StopAsync()).ConfigureAwait(false);
        }
    }
    else
    {
        app.Run();
    }
#else
    app.Run();
#endif
    Log.Information("app.Run() returned cleanly — flushing logs and exiting");
    Log.CloseAndFlush();
}
catch (Exception ex) when (appStarted)
{
    // Something threw while YWC was closing. The radio side has already been
    // handled by each service's StopAsync; log it and exit quietly.
    Log.Warning(ex, "Error while shutting down");
    Log.CloseAndFlush();
}
catch (Exception ex)
{
    var msg = $"[FATAL] Application failed to start: {ex.Message}\n{ex.StackTrace}";
    Console.Error.WriteLine(msg);
    try { File.AppendAllText("fatal_startup_error.log", $"{DateTime.Now:u} {msg}\n"); } catch { }
    Log.Fatal(ex, "Application failed to start");
    Log.CloseAndFlush();

    if (IsPortInUseException(ex))
    {
        // We pre-probed the port before configuring Kestrel, so this catch is
        // only reached if the chosen port was grabbed by another process in
        // the race window between probe and bind. Report whichever port we
        // actually chose, not the hardcoded default.
        var owner = GetPortOwner(chosenPort);
        var portMsg = owner is not null
            ? $"Port {chosenPort} is already in use by {owner}.\n\nClose that application and try again."
            : $"Port {chosenPort} is already in use by another application.\n\nClose that application and try again.";
#if WINDOWS
#pragma warning disable CA1416
        MessageBox.Show(portMsg, "Port In Use", MessageBoxButtons.OK, MessageBoxIcon.Error);
#pragma warning restore CA1416
#else
        Console.Error.WriteLine(portMsg);
#endif
    }
    else
    {
#if WINDOWS
#pragma warning disable CA1416
        MessageBox.Show(
            $"Yaesu Web Control failed to start:\n\n{ex.Message}",
            "Startup Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
#pragma warning restore CA1416
#else
        Console.Error.WriteLine($"Yaesu Web Control failed to start:\n\n{ex.Message}");
#endif
    }

    throw;
}

#if WINDOWS
// Win32 P/Invokes used during YWC startup. Kept at the end of Program.cs
// rather than scattered through the top-level statements so the bootstrap
// logic stays readable.
internal static class NativeWin32
{
    /// <summary>
    /// The system does not display the critical-error-handler message box.
    /// Failing DLL loads return an error code to the caller instead of
    /// showing the "Entry Point Not Found" / "DLL was not found" dialogs.
    /// </summary>
    public const uint SEM_FAILCRITICALERRORS = 0x0001;

    /// <summary>
    /// The OpenFile function does not display a message box when it fails
    /// to find a file. Belt-and-braces alongside SEM_FAILCRITICALERRORS.
    /// </summary>
    public const uint SEM_NOOPENFILEERRORBOX = 0x8000;

    [DllImport("kernel32.dll")]
    public static extern uint SetErrorMode(uint uMode);
}
#endif

