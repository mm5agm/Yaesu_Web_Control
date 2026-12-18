using System.Net.Sockets;
using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>What the feed needs from the app, read again every few seconds so changes take effect.</summary>
    public sealed record RbnContext(RbnSettings Settings, string Callsign, int SpotAgeMinutes, Func<string, bool> IsWatched);

    /// <summary>
    /// The app's own connection to the Reverse Beacon Network: CW and RTTY
    /// stations calling CQ, as heard by automatic receivers round the world.
    /// Serves three things, each with its own switch and off until then: the DX
    /// Spots list, the same stations on the Spot Map, and who hears the operator
    /// on the Spot Map. Logs in with the callsign set for the DX cluster, filters here rather than in the browser (a contest sends
    /// dozens of lines a second), and reconnects on its own.
    ///
    /// Only listens. The app passes the events on to its browsers.
    /// </summary>
    public sealed class RbnFeed(Func<Task<RbnContext>> readContext, HttpClient http, Action<string>? log = null)
    {
        public string Host { get; init; } = "telnet.reversebeacon.net";
        public int Port { get; init; } = 7000;      // CW and RTTY; 7001 is FT8
        public TimeSpan LoginDelay { get; init; } = TimeSpan.FromSeconds(1.5);
        public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(30);

        // A quiet spell this long means the link has died without saying so.
        private static readonly TimeSpan Silence = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ListLife = TimeSpan.FromHours(24);
        private static readonly TimeSpan ListRetry = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ContextLife = TimeSpan.FromSeconds(5);

        /// <summary>A spot for the browsers; the flag is true for a station that wasn't already listed.</summary>
        public Func<DxSpot, bool, Task>? SpotReady { get; set; }
        /// <summary>The filters changed, or the feed was switched on or off: the browsers should read the whole list again.</summary>
        public Func<Task>? ListChanged { get; set; }
        public Func<Task>? StatusChanged { get; set; }

        /// <summary>"off", "connecting", "connected" or "disconnected", as for the DX cluster.</summary>
        public string Status { get; private set; } = "off";
        public string Detail { get; private set; } = "";
        public int NearSkimmers => _filter.NearCount;
        public int KnownSkimmers => _skimmers.Count;
        public int KnownWwa => _wwa.Count;

        /// <summary>The spots that pass the filters, held while the DX Spots list or the Spot Map wants them.</summary>
        public RbnSpotStore Spots { get; } = new();

        /// <summary>The spots for the DX Spots list: none while only the Spot Map wants them.</summary>
        public List<DxSpot> Listed => _ctx?.Settings.Enabled == true ? Spots.All() : [];

        /// <summary>Who heard the operator, for the Spot Map.</summary>
        public RbnHeardMe HeardMe { get; } = new();

        private Dictionary<string, string> _skimmers = [];
        private HashSet<string> _wwa = [];
        private DateTime _skimmersDue, _wwaDue;
        private volatile RbnFilter _filter = new(new RbnSettings(), new Dictionary<string, string>(), new HashSet<string>());
        private RbnContext? _ctx;
        private readonly SemaphoreSlim _wake = new(0, 1);
        private CancellationTokenSource? _session;
        private readonly SemaphoreSlim _applying = new(1, 1);

        /// <summary>Call after saving changed settings: puts them into effect now.</summary>
        public async Task RefreshAsync()
        {
            await ApplyAsync(changed: true);
            try { _wake.Release(); } catch (SemaphoreFullException) { }
        }

        public async Task RunAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var ctx = await ApplyAsync(changed: false);
                    if (!ctx.Settings.Connects) await SetStatusAsync("off", "");
                    else if (ctx.Callsign.Length == 0) await SetStatusAsync("off", "No callsign set");
                    else await RunSessionAsync(ctx, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    log?.Invoke($"RBN: {ex.Message}");
                    await SetStatusAsync("disconnected", ex is OperationCanceledException ? "No answer" : ex.Message);
                }
                try { await _wake.WaitAsync(RetryDelay, ct); }
                catch (OperationCanceledException) { break; }
            }
        }

        // Reads the settings, fetches a list the filters now need, and, when
        // changed, has the browsers read the list again.
        private async Task<RbnContext> ApplyAsync(bool changed)
        {
            await _applying.WaitAsync();
            try
            {
                var old = _ctx;
                var ctx = await readContext();
                ctx = ctx with { Settings = ctx.Settings.Cleaned(), Callsign = ctx.Callsign.Trim().ToUpperInvariant() };
                _ctx = ctx;
                HeardMe.Watch(ctx.Callsign);
                bool lists = await UpdateListsAsync(ctx.Settings);
                if (changed || old is null || lists || !Same(old.Settings, ctx.Settings))
                    _filter = new RbnFilter(ctx.Settings, _skimmers, _wwa);
                if (old is not null && (!ctx.Settings.Connects || ctx.Callsign != old.Callsign))
                    try { _session?.Cancel(); } catch (ObjectDisposedException) { /* just ended */ }

                if (changed)
                {
                    var filter = _filter;
                    Spots.RemoveWhere(s => !ctx.Settings.WantsSpots || !filter.Passes(s));
                    if (ListChanged is { } listChanged) await listChanged();
                    if (StatusChanged is { } statusChanged) await statusChanged();
                }
                return ctx;
            }
            finally { _applying.Release(); }
        }

        private static bool Same(RbnSettings a, RbnSettings b) =>
            a.Continent == b.Continent && a.ContinentOfSkimmer == b.ContinentOfSkimmer
            && a.WwaOnly == b.WwaOnly && a.NearMiles == b.NearMiles && a.Grid == b.Grid;

        private async Task<bool> UpdateListsAsync(RbnSettings s)
        {
            bool changed = false;
            var now = DateTime.UtcNow;
            if ((s.HeardMe || (s.WantsSpots && s.NearMiles > 0)) && now >= _skimmersDue)
            {
                var got = await ReadListAsync(RbnLists.SkimmersUrl, RbnLists.ParseSkimmers);
                _skimmersDue = now + (got is { Count: > 0 } ? ListLife : ListRetry);
                if (got is { Count: > 0 }) { _skimmers = got; changed = true; }
            }
            if (s.WantsSpots && s.WwaOnly && now >= _wwaDue)
            {
                var got = await ReadListAsync(RbnLists.WwaUrl, RbnLists.ParseWwaStations);
                _wwaDue = now + (got is { Count: > 0 } ? ListLife : ListRetry);
                if (got is { Count: > 0 }) { _wwa = got; changed = true; }
            }
            return changed;
        }

        private async Task<T?> ReadListAsync<T>(string url, Func<string, T> parse) where T : class
        {
            try { return parse(await http.GetStringAsync(url)); }
            catch (Exception ex)
            {
                log?.Invoke($"RBN: could not read {url}: {ex.Message}");
                return null;
            }
        }

        private async Task RunSessionAsync(RbnContext ctx, CancellationToken ct)
        {
            using var session = CancellationTokenSource.CreateLinkedTokenSource(ct);
            using var client = new TcpClient();
            // Closing the socket is what ends a read on Windows; see DxClusterService.
            using var close = session.Token.Register(() => { try { client.Close(); } catch { /* already closed */ } });
            _session = session;
            try
            {
                await SetStatusAsync("connecting", "");
                session.CancelAfter(TimeSpan.FromSeconds(20));
                await client.ConnectAsync(Host, Port, session.Token);
                session.CancelAfter(Silence);

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream);
                await using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };
                // "Please enter your call: " has no line end, so it can't be waited for.
                await Task.Delay(LoginDelay, session.Token);
                await writer.WriteLineAsync(ctx.Callsign.AsMemory(), session.Token);
                await SetStatusAsync("connected", "");

                var contextDue = DateTime.UtcNow + ContextLife;
                while (await reader.ReadLineAsync(session.Token) is { } line)
                {
                    session.CancelAfter(Silence);
                    var now = DateTime.UtcNow;
                    if (now >= contextDue)
                    {
                        ctx = await ApplyAsync(changed: false);
                        contextDue = now + ContextLife;
                        if (ctx.SpotAgeMinutes > 0) Spots.AgeOff(now.AddMinutes(-ctx.SpotAgeMinutes));
                    }
                    if (RbnLine.Parse(line, now) is not { } spot) continue;
                    var settings = _ctx!.Settings;
                    if (settings.HeardMe) HeardMe.Add(spot, GridOf(spot.Spotter));
                    if (settings.WantsSpots && _filter.Passes(spot)) await AddAsync(spot);
                }
                await SetStatusAsync("disconnected", "The network closed the connection");
            }
            catch (Exception) when (session.IsCancellationRequested && !ct.IsCancellationRequested && _ctx is { } latest
                                    && (!latest.Settings.Connects || latest.Callsign != ctx.Callsign))
            {
                // Switched off, or a new callsign: the next turn of RunAsync sees to it.
                await SetStatusAsync(latest.Settings.Connects ? "connecting" : "off", "");
            }
            finally { _session = null; }
        }

        private string? GridOf(string skimmer) =>
            _skimmers.GetValueOrDefault(skimmer) ?? _skimmers.GetValueOrDefault(RbnFilter.SkimmerCall(skimmer));

        private async Task AddAsync(DxSpot spot)
        {
            spot.IsWatched = _ctx!.IsWatched(spot.Callsign);
            var (kept, send, isNew) = Spots.Add(spot);
            // For the Spot Map alone it is only held: the map asks for it.
            if (send && _ctx!.Settings.Enabled && SpotReady is { } ready) await ready(kept, isNew);
        }

        private async Task SetStatusAsync(string status, string detail)
        {
            if (Status == status && Detail == detail) return;
            (Status, Detail) = (status, detail);
            log?.Invoke($"RBN: {status}{(detail.Length > 0 ? $" ({detail})" : "")}");
            if (StatusChanged is { } changed) await changed();
        }
    }
}
