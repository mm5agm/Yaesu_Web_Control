using System.Net.Sockets;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services.Spots;

namespace Yaesu_Web_Control.Services.N1mm
{
    /// <summary>
    /// The spot feed for N1MM Logger+'s telnet window (#394, Rick W2JAZ in
    /// CQ WW CW). N1MM takes no callsign from other programs, but it takes
    /// spots: in N1MM, Telnet window, Clusters tab, Edit Favorites, add 127.0.0.1:this
    /// port, as for CW Skimmer. A call clicked in the CW Reader is spotted on
    /// the radio's frequency, so N1MM shows it above the entry field (space
    /// pulls it into the callsign box) and in the band map. With
    /// RelayCluster on, the DX cluster's spots come through too, because
    /// N1MM's telnet window holds one connection. While the radio stays on a
    /// clicked call, relayed spots of other calls near it wait
    /// (<see cref="ClickedSpotHold"/>), so they can't take its place in N1MM.
    ///
    /// Read-only: it sends text to N1MM and never touches the radio.
    /// Settings are read every two seconds, like <see cref="N1mmCatServer"/>.
    /// </summary>
    public sealed class N1mmSpotFeed : BackgroundService
    {
        public const int DefaultPort = 7373;
        private static readonly TimeSpan SettingsPoll = TimeSpan.FromSeconds(2);

        private readonly ISettingsService _settings;
        private readonly RadioStateService _radio;
        private readonly WsjtxUdpService? _wsjtx;
        private readonly ILogger<N1mmSpotFeed> _logger;
        private readonly SpotFeedServer _server;
        private readonly ClickedSpotHold _hold = new();
        private (int Port, bool Network)? _running;
        private bool _relayCluster;
        private bool _warned;

        public N1mmSpotFeed(ISettingsService settings, RadioStateService radio, DxClusterService cluster,
            ILogger<N1mmSpotFeed> logger, WsjtxUdpService? wsjtx = null)
        {
            _settings = settings;
            _radio = radio;
            _wsjtx = wsjtx;
            _logger = logger;
            _server = new SpotFeedServer("YWC", m => _logger.LogInformation("[N1MM spots] {Message}", m));
            cluster.SpotReceived += OnClusterSpot;
        }

        public static int ClampPort(int port) => port is >= 1024 and <= 65535 ? port : DefaultPort;

        /// <summary>For the Settings page and the CW Reader: listening, port, N1MM connections.</summary>
        public (bool Listening, int Port, int Clients) Status => (_server.Listening, _server.Port, _server.Clients);

        /// <summary>
        /// Spots a call the operator clicked on the radio's current frequency
        /// and mode. False with a reason when the feed is off or no logger is
        /// connected, so the page can say so.
        /// </summary>
        public (bool Ok, string Message, string? Line) SpotClicked(string call)
        {
            var clean = new string((call ?? "").Trim().ToUpperInvariant().Where(c => char.IsAsciiLetterOrDigit(c) || c == '/').ToArray());
            if (clean.Length is < 3 or > 12 || !clean.Any(char.IsAsciiDigit) || !clean.Any(char.IsAsciiLetter))
                return (false, "That doesn't look like a callsign", null);
            if (!_server.Listening) return (false, "The N1MM spot feed is off (Settings, N1MM Logger+)", null);
            var hz = _radio.FrequencyA;
            if (hz <= 0) return (false, "The radio's frequency isn't known yet", null);
            var mode = ModeWord(_radio.ModeA);
            var now = DateTime.UtcNow;
            var line = ClusterSpotLine.Format(Spotter(), hz, clean, $"{mode} clicked in YWC".Trim(), now);
            // What an earlier click held back goes first, so this spot is the newest.
            PublishAll(_hold.Clicked(clean, hz, now));
            _server.Publish(line);
            _logger.LogInformation("[N1MM spots] Sent {Line}", line);
            return _server.Clients > 0
                ? (true, $"Sent {clean} to N1MM", line)
                : (true, $"Spotted {clean}, but N1MM isn't connected to the spot feed", line);
        }

        // N1MM reads the mode from the comment ("CW", "RTTY") or the band plan.
        public static string ModeWord(string? radioMode)
        {
            var m = (radioMode ?? "").ToUpperInvariant();
            if (m.StartsWith("CW")) return "CW";
            if (m.StartsWith("RTTY") || m.StartsWith("FSK")) return "RTTY";
            if (m.StartsWith("PSK") || m.StartsWith("DATA")) return "";
            if (m is "USB" or "LSB" or "SSB") return "SSB";
            return "";
        }

        private string Spotter()
        {
            var s = _settings.GetCachedSettings();
            var call = (s.DxClusterLoginCallsign ?? "").Trim();
            if (call.Length == 0) call = _wsjtx?.DeCall ?? "";
            // A plain call, not CALL-#: N1MM reads -# as a skimmer spot, and
            // an operator who filters skimmer spots would never see it.
            return call.Length > 0 ? call.ToUpperInvariant() : "YWC";
        }

        private void OnClusterSpot(DxSpot spot)
        {
            if (!_relayCluster || !_server.Listening) return;
            var comment = spot.Comment;
            // The cluster's own time stays at the end of the comment ("CW 1234Z"); drop it, Format adds one.
            var parts = comment.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (parts.Count > 0 && parts[^1].Length == 5 && parts[^1].EndsWith('Z') && parts[^1][..4].All(char.IsAsciiDigit))
                parts.RemoveAt(parts.Count - 1);
            var line = ClusterSpotLine.Format(spot.Spotter, spot.FrequencyHz, spot.Callsign, string.Join(' ', parts), spot.ReceivedUtc);
            PublishAll(_hold.Release(_radio.FrequencyA, DateTime.UtcNow));
            if (!_hold.TryHold(spot.Callsign, spot.FrequencyHz, line)) _server.Publish(line);
        }

        private void PublishAll(IReadOnlyList<string> lines)
        {
            foreach (var l in lines) _server.Publish(l);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    Reconcile();
                    if (_server.Listening) PublishAll(_hold.Release(_radio.FrequencyA, DateTime.UtcNow));
                    await Task.Delay(SettingsPoll, stoppingToken);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                _server.Stop();
            }
        }

        private void Reconcile()
        {
            (int, bool)? wanted = null;
            try
            {
                var s = _settings.GetCachedSettings();
                _relayCluster = s.N1mmSpotFeedRelayCluster;
                if (s.N1mmSpotFeedEnabled) wanted = (ClampPort(s.N1mmSpotFeedPort), s.N1mmCatServerAllowNetwork);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "N1MM spot feed: settings not readable yet");
                return;
            }

            if (wanted == _running && _server.Listening == (wanted is not null)) return;
            _server.Stop();
            _running = null;
            if (wanted is not { } w) return;
            try
            {
                _server.Start(w.Item1, w.Item2);
                _running = w;
                _warned = false;
            }
            catch (SocketException ex)
            {
                if (!_warned)
                    _logger.LogWarning("N1MM spot feed couldn't listen on port {Port}: {Message}. Choose another port in Settings.", w.Item1, ex.Message);
                _warned = true;
            }
        }

        public override void Dispose()
        {
            _server.Dispose();
            base.Dispose();
        }
    }
}
