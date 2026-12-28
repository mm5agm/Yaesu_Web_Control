using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Audio;

namespace Yaesu_Web_Control.Hubs
{
    public class RadioHub : Hub
    {
        private readonly ILogger<RadioHub> _logger;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly RadioStateService _radioState;
        private readonly ISettingsService _settings;
        private readonly FilterSpectrumService _filterSpectrum;
        private readonly BrowserPresence _presence;
        private readonly Services.Cw.CwKeyingService _cwKeying;
        // Registered on Windows only, with the ACC board's reader; null elsewhere.
        private readonly Services.Sdr.AccAudioService? _accAudio;
        private readonly AudioWaterfallService? _audioWaterfall;
        private readonly CatClientPresence? _catClients;

        // Every currently open SignalR connection, and the whole of what the
        // host means by "a browser is watching". Presence used to mean a
        // connection that had called Heartbeat(), which only the pages using
        // _Layout do -- site.js is what starts that timer. Remote Audio and
        // Radio Display set Layout = null, so neither heartbeated, and a
        // listener sitting on one of them with no other tab open had the host
        // exit underneath them 30s later. Counting the connection itself asks
        // nothing of a new page beyond connecting to this hub, which any page
        // wanting live state does anyway.
        // The value is whether the page is on this PC, not a tablet or another computer.
        private static readonly ConcurrentDictionary<string, bool> _connections = new();

        /// <summary>A page is open in a browser on this PC.</summary>
        internal static bool PageOpenHere => _connections.Values.Contains(true);

        private bool IsOnThisPc()
        {
            var c = Context.GetHttpContext()?.Connection;
            return c?.RemoteIpAddress is { } from && (System.Net.IPAddress.IsLoopback(from) || from.Equals(c.LocalIpAddress));
        }

        // Grace-period shutdown: starts when the last connection drops,
        // cancelled if any client reconnects within the window.
        private static readonly TimeSpan ShutdownGrace = TimeSpan.FromSeconds(30);
        private static CancellationTokenSource? _shutdownCts;
        private static readonly object _shutdownLock = new();
        // Set when the countdown found WSJT-X or N1MM still connected, so the
        // log says so once rather than every 30 s.
        private static bool _keptForCatClients;

        // Told when browsers come and go, so web/voice TX unkeys when the last one closes.
        private readonly RadioWebControl.Core.Services.TxSafety.TxWatchdog? _txWatchdog;

        public RadioHub(
            ILogger<RadioHub> logger,
            IHostApplicationLifetime lifetime,
            RadioStateService radioState,
            ISettingsService settings,
            FilterSpectrumService filterSpectrum,
            BrowserPresence presence,
            Services.Cw.CwKeyingService cwKeying,
            IServiceProvider services)
        {
            _accAudio = services.GetService<Services.Sdr.AccAudioService>();
            _audioWaterfall = services.GetService<AudioWaterfallService>();
            _catClients = services.GetService<CatClientPresence>();
            _txWatchdog = services.GetService<RadioWebControl.Core.Services.TxSafety.TxWatchdog>();
            _presence = presence;
            _cwKeying = cwKeying;
            _logger   = logger;
            _lifetime = lifetime ?? throw new ArgumentNullException(nameof(lifetime));
            _radioState = radioState;
            _settings = settings;
            _filterSpectrum = filterSpectrum;
        }

        /// <summary>
        /// Key events from a paddle keyer running in the browser, played on
        /// this PC after a jitter buffer. Reports come back on "CwKeyReport".
        /// The key line is the dry run until CwSetKeyLine chooses a port.
        /// </summary>
        public void CwKey(RadioWebControl.Core.Services.Cw.CwKeyPacket packet) =>
            _cwKeying.Receive(Context.ConnectionId, packet);

        /// <summary>The paddle key line now, the CAT port, and the COM ports, for the test page.</summary>
        public object CwKeyLineStatus() => _cwKeying.LineStatus();

        /// <summary>
        /// Chooses the paddle key line: a COM port keyed by DTR or RTS (the
        /// radio's Standard port), or null for the dry run. Returns null when
        /// done, or why not.
        /// </summary>
        public string? CwSetKeyLine(string? port, string? signal) => _cwKeying.SetKeyPort(port, signal);

        /// <summary>
        /// What the paddle page's keyer sent, read back as text there, passed
        /// to the other pages for the CW Send log. Whether it reached the radio
        /// is the server's word, not the page's: is a key line chosen.
        /// </summary>
        public Task CwPaddleText(string? text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 16) return Task.CompletedTask;
            return Clients.Others.SendAsync("CwPaddleText", text, _cwKeying.Live);
        }

        /// <summary>
        /// Ask for the host-side spectrum of the radio's RX audio (the
        /// Filter Function Display's green bars). Returns null when frames
        /// will follow on RadioStateUpdate as property "FilterSpectrum", or
        /// the reason they will not. The capture is opened on the first
        /// subscriber and closed when the last connection drops.
        /// </summary>
        public async Task<string?> SubscribeFilterSpectrum()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, FilterSpectrumService.GroupName);
            return await _filterSpectrum.SubscribeAsync(Context.ConnectionId);
        }

        private static readonly ConcurrentDictionary<string, byte> _spectrumSubsA = new();
        private static readonly ConcurrentDictionary<string, byte> _spectrumSubsB = new();

        public static string SpectrumGroup(string sdrId) => "spectrum-" + sdrId;

        public static bool HasSpectrumSubscribers(string sdrId) =>
            sdrId == "B" ? !_spectrumSubsB.IsEmpty : !_spectrumSubsA.IsEmpty;

        /// <summary>The SDR streams this connection draws: SpectrumUpdate goes to these only.</summary>
        public async Task SubscribeSpectrum(string[] sdrIds)
        {
            foreach (var id in new[] { "A", "B" })
            {
                var set = id == "B" ? _spectrumSubsB : _spectrumSubsA;
                if (sdrIds.Contains(id))
                {
                    set.TryAdd(Context.ConnectionId, 0);
                    await Groups.AddToGroupAsync(Context.ConnectionId, SpectrumGroup(id));
                }
                else
                {
                    set.TryRemove(Context.ConnectionId, out _);
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, SpectrumGroup(id));
                }
            }
        }

        /// <summary>
        /// Ask for the FTdx101's audio scope from the ACC board (the MULTI
        /// group's AF-FFT and oscilloscope). Returns null when frames will
        /// follow on RadioStateUpdate as property "AccAudio", or the reason
        /// they will not. The board is let go when the last page leaves.
        /// </summary>
        public async Task<string?> SubscribeAccAudio()
        {
            if (_accAudio is null)
                return "The ACC audio scope needs YWC on Windows.";
            await Groups.AddToGroupAsync(Context.ConnectionId, Services.Sdr.AccAudioService.GroupName);
            return _accAudio.Subscribe(Context.ConnectionId);
        }

        /// <summary>The page has closed its MULTI group, or it's off screen.</summary>
        public async Task UnsubscribeAccAudio()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, Services.Sdr.AccAudioService.GroupName);
            _accAudio?.Unsubscribe(Context.ConnectionId);
        }

        /// <summary>
        /// Ask for the radio audio waterfall: the USB RX audio WSJT-X decodes,
        /// 0 to 4 kHz, with a mode guess for each signal. Returns null when
        /// frames will follow on RadioStateUpdate as "AudioWaterfall" (and the
        /// guesses as "AudioWaterfallModes"), or the reason they won't.
        /// </summary>
        public async Task<string?> SubscribeAudioWaterfall()
        {
            if (_audioWaterfall is null)
                return "The audio waterfall isn't available.";
            await Groups.AddToGroupAsync(Context.ConnectionId, AudioWaterfallService.GroupName);
            return await _audioWaterfall.SubscribeAsync(Context.ConnectionId);
        }

        /// <summary>The page has closed its audio waterfall, or it's off screen.</summary>
        public async Task UnsubscribeAudioWaterfall()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, AudioWaterfallService.GroupName);
            _audioWaterfall?.Unsubscribe(Context.ConnectionId);
        }

        public override async Task OnConnectedAsync()
        {
            if (_connections.TryAdd(Context.ConnectionId, IsOnThisPc()))
                _txWatchdog?.BrowserConnected();
            _presence.Report(true);
            CancelShutdown("browser connected");

            // Replay the full state snapshot to this client only. Regular
            // broadcasts fire on change, so without this a browser that
            // connects after startup (second tab, another computer) keeps the
            // frontend JS defaults for everything not server-rendered in the
            // Razor page — most visibly ActiveVfo/TxVfo/SplitMode, which made
            // VFO A always appear active on late-joining clients.
            await SendStateSnapshotAsync();

            await base.OnConnectedAsync();
        }

        /// <summary>
        /// Re-send the full state snapshot to the calling client on demand.
        /// The snapshot is otherwise sent once, at connect, and broadcasts
        /// fire only on change — so a panel that mounts after that moment (a
        /// Flex UI VFO tab that was not selected on load, or one reopened
        /// from the Panels menu) would otherwise hold its page-load values
        /// until each property next changed. The frontend asks for this the
        /// first time such a panel mounts.
        /// </summary>
        public Task RequestState() => SendStateSnapshotAsync();

        private async Task SendStateSnapshotAsync()
        {
            foreach (var (property, value) in _radioState.GetClientStateSnapshot())
            {
                await Clients.Caller.SendAsync("RadioStateUpdate", new { property, value });
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_connections.TryRemove(Context.ConnectionId, out _))
                _txWatchdog?.BrowserDisconnected();
            _spectrumSubsA.TryRemove(Context.ConnectionId, out _);
            _spectrumSubsB.TryRemove(Context.ConnectionId, out _);
            _filterSpectrum.Unsubscribe(Context.ConnectionId);
            _accAudio?.Unsubscribe(Context.ConnectionId);
            _audioWaterfall?.Unsubscribe(Context.ConnectionId);
            _cwKeying.Disconnected(Context.ConnectionId);

            // A navigation or a closed tab arrives with no exception. A
            // connection the server gave up on -- one that sent nothing
            // within ClientTimeoutInterval -- arrives with one. On 2026-09-19
            // that distinction was the whole question and the log could not
            // answer it: an idle About page was dropped after 24 minutes and
            // the host exited 30 seconds later, with nothing recorded to say
            // which end let go first. Logged now so the next one explains
            // itself.
            if (exception is not null)
            {
                _logger.LogWarning(exception,
                    "Browser connection {ConnectionId} ended with an error rather than a clean close.",
                    Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);

            // Only trigger the shutdown countdown when the last connection of
            // any kind has gone — and only when the AutoShutdownWhenNoBrowsers
            // setting is enabled (default true).
            if (_connections.IsEmpty)
            {
                _presence.Report(false);
                var settings = await _settings.GetSettingsAsync();
                // Containers must stay up as a headless CAT controller even if
                // the user left AutoShutdown enabled in a copied settings file.
                if (!settings.AutoShutdownWhenNoBrowsers || HostRuntime.IsContainer)
                {
                    _logger.LogInformation(
                        "All browser tabs closed — auto-shutdown disabled; host keeps running.");
                    return;
                }

                // This fires on every page change too: the page being left
                // drops its connection a moment before the new page opens its
                // own, and the cancel below follows within a second. Worded so
                // a log reader does not take the routine case for a fault
                // (issue #143 -- it was read as the app deciding to quit).
                _logger.LogInformation(
                    "Last live browser connection dropped (page change or tab closed). Shutting down in {s}s unless one reconnects.",
                    ShutdownGrace.TotalSeconds);
                ScheduleShutdown();
            }
        }

        // Called by site.js every 5 seconds (and once immediately on connect).
        // Presence is the connection itself now, so this no longer decides
        // whether the host lives — but it is kept, and kept cancelling,
        // because a page that connects before the previous tab's
        // OnDisconnectedAsync runs would otherwise miss the cancel in
        // OnConnectedAsync and let that disconnect arm the timer.
        public Task Heartbeat()
        {
            CancelShutdown("browser heartbeat");
            return Task.CompletedTask;
        }

        // ── Shutdown helpers ──────────────────────────────────────────────────

        private void ScheduleShutdown()
        {
            lock (_shutdownLock)
            {
                _shutdownCts?.Cancel();
                _shutdownCts?.Dispose();
                _shutdownCts = new CancellationTokenSource();
                var token = _shutdownCts.Token;

                Task.Delay(ShutdownGrace, token).ContinueWith(t =>
                {
                    if (!t.IsCanceled && _connections.IsEmpty)
                    {
                        // WSJT-X, a logger or N1MM still using the radio through
                        // YWC: closing now would cut it off (W2JAZ, 2026-11-27).
                        // Look again in another ShutdownGrace.
                        if (_catClients is { Any: true } cat)
                        {
                            if (!_keptForCatClients)
                            {
                                _keptForCatClients = true;
                                _logger.LogInformation(
                                    "No browser tabs open, but {Programs} connected to YWC, so YWC keeps running. It closes about {s}s after they disconnect, unless a browser reconnects.",
                                    cat.Describe(), ShutdownGrace.TotalSeconds);
                            }
                            ScheduleShutdown();
                            return;
                        }
                        _logger.LogInformation("No clients reconnected — stopping application.");
                        _lifetime.StopApplication();
                    }
                }, TaskScheduler.Default);
            }
        }

        // Logged when there was a countdown to cancel, so the log can tell
        // "timer cancelled by a reconnect" from "timer fired and the process
        // went" -- without this a navigation and a shutdown started the same
        // way and only one of them wrote a second line.
        private void CancelShutdown(string reason)
        {
            lock (_shutdownLock)
            {
                _keptForCatClients = false;
                if (_shutdownCts is not null)
                {
                    _shutdownCts.Cancel();
                    _shutdownCts.Dispose();
                    _shutdownCts = null;
                    _logger.LogInformation("Shutdown countdown cancelled ({Reason}).", reason);
                }
            }
        }

        public async Task SendInitializationStatus(string status)
        {
            await Clients.All.SendAsync("InitializationStatus", status);
        }
    }
}
