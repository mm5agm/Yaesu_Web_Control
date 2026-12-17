using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Models;
using RadioWebControl.Core.Services.Spots.Rbn;

namespace Yaesu_Web_Control.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DxClusterController : ControllerBase
    {
        private readonly DxClusterService _dxCluster;
        private readonly ISettingsService _settings;
        private readonly DxClusterCredentialsStore? _credentials;
        private readonly RbnSpotService? _rbn;
        private readonly WsjtxUdpService? _wsjtx;

        public DxClusterController(
            DxClusterService dxCluster,
            ISettingsService settings,
            DxClusterCredentialsStore? credentials = null,
            RbnSpotService? rbn = null,
            WsjtxUdpService? wsjtx = null)
        {
            _dxCluster = dxCluster;
            _settings = settings;
            _credentials = credentials;
            _rbn = rbn;
            _wsjtx = wsjtx;
        }

        // ── Connection test ────────────────────────────────────────────────
        // Lets the user verify a host/port/callsign combination on the
        // Settings page before saving — connects, sends the callsign, reads
        // ~10 s of output, returns the transcript so the user can see whether
        // they reached the cluster and what it said.

        public class TestRequest
        {
            public string Host { get; set; } = "";
            public int Port { get; set; } = 7300;
            public string LoginCallsign { get; set; } = "";
            public string Password { get; set; } = "";
            public bool ClearPassword { get; set; }
        }

        public class TestResult
        {
            public bool Success { get; set; }
            public string Status { get; set; } = "";
            public string Transcript { get; set; } = "";
            public int LinesReceived { get; set; }
        }

        [HttpPost("test")]
        public async Task<IActionResult> TestCluster([FromBody] TestRequest req, CancellationToken ct)
        {
            req ??= new TestRequest();
            req.Host = (req.Host ?? "").Trim();
            if (req.Host.Length == 0)
                return Ok(new TestResult { Success = false, Status = "No host given." });
            if (req.Port <= 0 || req.Port > 65535)
                return Ok(new TestResult { Success = false, Status = $"Invalid port {req.Port}." });

            var sb = new StringBuilder();
            int lineCount = 0;

            using var overallCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            overallCts.CancelAfter(TimeSpan.FromSeconds(12));

            using var client = new TcpClient();
            try
            {
                using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(overallCts.Token))
                {
                    connectCts.CancelAfter(TimeSpan.FromSeconds(6));
                    await client.ConnectAsync(req.Host, req.Port, connectCts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                return Ok(new TestResult
                {
                    Success = false,
                    Status = $"Could not connect to {req.Host}:{req.Port} within 6 seconds. " +
                             "The host may be down, the port wrong, or your firewall blocking the outbound connection.",
                });
            }
            catch (SocketException ex)
            {
                return Ok(new TestResult
                {
                    Success = false,
                    Status = $"Connection refused: {ex.SocketErrorCode}. The host is reachable but nothing is listening on port {req.Port}.",
                });
            }
            catch (Exception ex)
            {
                return Ok(new TestResult
                {
                    Success = false,
                    Status = $"Connection failed: {ex.Message}",
                });
            }

            // Resolve the password to send: if the user typed one, use it; otherwise
            // reuse the stored password ONLY when testing the currently saved host
            // and port (so a test request cannot exfiltrate the stored password to an
            // arbitrary host) and the user has not ticked "Clear saved password".
            string effectivePassword = (req.Password ?? "").Trim();
            if (effectivePassword.Length == 0 && !req.ClearPassword && _credentials is not null)
            {
                var currentSettings = await _settings.GetSettingsAsync();
                if (string.Equals(req.Host, (currentSettings.DxClusterHost ?? "").Trim(), StringComparison.OrdinalIgnoreCase) &&
                    req.Port == currentSettings.DxClusterPort)
                {
                    effectivePassword = _credentials.LoadPassword();
                }
            }

            try
            {
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream);
                using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };

                // Same proactive-login pattern as the real service — many DXSpider
                // nodes prompt with "login: " (no newline) so ReadLineAsync would
                // hang. Send the callsign 1.5 s after connect.
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(1500, overallCts.Token);
                        if (!string.IsNullOrWhiteSpace(req.LoginCallsign))
                        {
                            await writer.WriteLineAsync(req.LoginCallsign.Trim().ToUpperInvariant());
                            sb.AppendLine($">> {req.LoginCallsign.Trim().ToUpperInvariant()}");
                            if (effectivePassword.Length > 0)
                            {
                                await Task.Delay(1500, overallCts.Token);
                                await writer.WriteLineAsync(effectivePassword);
                                sb.AppendLine(">> (password)");
                            }
                        }
                    }
                    catch { /* socket may already be closing — fine */ }
                }, overallCts.Token);

                // Read up to overallCts deadline, accumulating all received bytes.
                var buf = new char[4096];
                while (!overallCts.IsCancellationRequested)
                {
                    int n;
                    try { n = await reader.ReadAsync(buf.AsMemory(), overallCts.Token); }
                    catch (OperationCanceledException) { break; }
                    catch (IOException) { break; } // socket closed by remote
                    if (n <= 0) break;
                    sb.Append(buf, 0, n);
                    lineCount += new string(buf, 0, n).Count(c => c == '\n');
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"-- read error: {ex.Message} --");
            }

            string transcript = sb.ToString().Trim();
            bool gotAnything = transcript.Length > 0;
            return Ok(new TestResult
            {
                Success = gotAnything,
                Status = gotAnything
                    ? $"Connected to {req.Host}:{req.Port}. Received {transcript.Length} characters / {lineCount} lines in ~10 seconds."
                    : $"Connected to {req.Host}:{req.Port} but no data was received within 10 seconds. The host accepted the TCP connection but isn't speaking DXSpider/AR-Cluster protocol — wrong port, perhaps, or a different service.",
                Transcript = transcript,
                LinesReceived = lineCount,
            });
        }

        // ── Watched callsigns ─────────────────────────────────────────────
        //
        // Persisted in ApplicationSettings.DxClusterWatchedCallsigns as one
        // pattern per line. The popup dialog calls GET to read the list and
        // PUT to replace it. Each pattern is either an exact callsign or a
        // prefix ending in "*" (case-insensitive). Lines starting with "#"
        // are ignored.

        public class WatchedListDto { public List<string> Patterns { get; set; } = new(); }

        [HttpGet("watched")]
        public async Task<IActionResult> GetWatched()
        {
            var s = await _settings.GetSettingsAsync();
            var patterns = (s.DxClusterWatchedCallsigns ?? "")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("#"))
                .ToList();
            return Ok(new WatchedListDto { Patterns = patterns });
        }

        [HttpPut("watched")]
        public async Task<IActionResult> SaveWatched([FromBody] WatchedListDto dto)
        {
            if (dto == null) return BadRequest();
            var cleaned = (dto.Patterns ?? new List<string>())
                .Select(p => (p ?? "").Trim().ToUpperInvariant())
                .Where(p => p.Length > 0)
                .Distinct()
                .ToList();

            var s = await _settings.GetSettingsAsync();
            s.DxClusterWatchedCallsigns = string.Join("\n", cleaned);
            await _settings.SaveSettingsAsync(s);
            return Ok(new WatchedListDto { Patterns = cleaned });
        }

        /// <summary>
        /// Returns all current (non-aged-off) DX spots, newest first.
        /// Used by the frontend on page load so the spectrum overlay can
        /// render existing spots without waiting for new ones to arrive.
        /// </summary>
        [HttpGet("spots")]
        public IActionResult GetSpots() => Ok(_dxCluster.GetAllSpots()
            .Concat(_rbn?.Feed.Listed ?? []).OrderByDescending(s => s.ReceivedUtc));

        // ── Reverse Beacon Network ─────────────────────────────────────────
        // Callsign is only used when none is set yet: it is the same one the
        // DX cluster logs in with, changed on the Settings page.

        public class RbnDto : RbnSettings { public string? Callsign { get; set; } }

        [HttpGet("rbn")]
        public async Task<IActionResult> GetRbn()
        {
            var s = await _settings.GetSettingsAsync();
            var r = (s.Rbn ?? new()).Cleaned();
            var feed = _rbn?.Feed;
            return Ok(new
            {
                r.Enabled, r.OnMap, r.Continent, r.ContinentOfSkimmer, r.WwaOnly, r.NearMiles, r.Grid,
                callsign      = s.DxClusterLoginCallsign ?? "",
                suggestedGrid = _wsjtx?.DeGrid ?? "",
                status        = feed?.Status ?? "off",
                detail        = feed?.Detail ?? "",
                spotCount     = feed?.Spots.Count ?? 0,
                nearSkimmers  = feed?.NearSkimmers ?? 0,
                knownSkimmers = feed?.KnownSkimmers ?? 0,
                knownWwa      = feed?.KnownWwa ?? 0,
            });
        }

        [HttpPut("rbn")]
        public async Task<IActionResult> SaveRbn([FromBody] RbnDto dto)
        {
            var s = await _settings.GetSettingsAsync();
            var rbn = dto.Cleaned();
            rbn.HeardMe = s.Rbn?.HeardMe ?? false;      // the Spot Map's own switches
            rbn.OnMap = s.Rbn?.OnMap ?? false;
            await SaveRbn(s, rbn, dto.Callsign);
            return await GetRbn();
        }

        private async Task SaveRbn(ApplicationSettings s, RbnSettings rbn, string? callsign)
        {
            s.Rbn = rbn;
            var call = (callsign ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(s.DxClusterLoginCallsign)
                && call.Length is >= 3 and <= 15 && call.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-'))
                s.DxClusterLoginCallsign = call;
            await _settings.SaveSettingsAsync(s);
            if (_rbn is not null) await _rbn.Feed.RefreshAsync();
        }

        /// <summary>Who heard a callsign, for the Spot Map: its switch, and the reports after number since.</summary>
        [HttpGet("rbn/heard-me")]
        public async Task<IActionResult> GetRbnHeardMe([FromQuery] string? call = null, [FromQuery] long since = 0)
        {
            var s = await _settings.GetSettingsAsync();
            var feed = _rbn?.Feed;
            feed?.HeardMe.Watch(call);
            var (seq, reports) = feed?.HeardMe.Since(call, since) ?? (0, []);
            return Ok(new
            {
                enabled = s.Rbn?.HeardMe ?? false,
                status  = feed?.Status ?? "off",
                detail  = feed?.Detail ?? "",
                run     = feed?.HeardMe.Run ?? "",
                seq,
                items   = reports.Select(r => new
                {
                    r.Seq, call = r.Receiver, r.Grid, f = r.FrequencyHz, md = r.Mode, rp = r.Db, r.Speed,
                    t = new DateTimeOffset(r.Utc).ToUnixTimeSeconds(),
                }),
            });
        }

        public class RbnSwitchDto { public bool Enabled { get; set; } public string? Callsign { get; set; } }

        [HttpPut("rbn/heard-me")]
        public async Task<IActionResult> SaveRbnHeardMe([FromBody] RbnSwitchDto dto)
        {
            var s = await _settings.GetSettingsAsync();
            var rbn = (s.Rbn ?? new()).Cleaned();
            rbn.HeardMe = dto.Enabled;
            await SaveRbn(s, rbn, dto.Callsign);
            return Ok(new { enabled = rbn.HeardMe });
        }

        /// <summary>The stations calling CQ that pass the DX Spots list's filters, for the Spot Map, and its switch.</summary>
        [HttpGet("rbn/stations")]
        public async Task<IActionResult> GetRbnStations()
        {
            var s = await _settings.GetSettingsAsync();
            var r = (s.Rbn ?? new()).Cleaned();
            var feed = _rbn?.Feed;
            return Ok(new
            {
                enabled = r.OnMap,
                status  = feed?.Status ?? "off",
                detail  = feed?.Detail ?? "",
                r.Continent, r.ContinentOfSkimmer, r.WwaOnly, r.NearMiles,
                items   = (r.OnMap ? feed?.Spots.All() ?? [] : []).Select(x =>
                {
                    var (mode, db, speed) = RbnLine.Details(x.Comment);
                    return new
                    {
                        call = x.Callsign, f = x.FrequencyHz, md = mode, rp = db, speed, by = x.Spotter,
                        t = new DateTimeOffset(x.ReceivedUtc).ToUnixTimeSeconds(),
                    };
                }),
            });
        }

        [HttpPut("rbn/stations")]
        public async Task<IActionResult> SaveRbnStations([FromBody] RbnSwitchDto dto)
        {
            var s = await _settings.GetSettingsAsync();
            var rbn = (s.Rbn ?? new()).Cleaned();
            rbn.OnMap = dto.Enabled;
            await SaveRbn(s, rbn, dto.Callsign);
            return Ok(new { enabled = rbn.OnMap });
        }

        /// <summary>
        /// Returns the current cluster connection status — used by the
        /// spectrum-panel badge on page load (before the first SignalR
        /// push) and for ad-hoc diagnostics from a browser.
        /// </summary>
        [HttpGet("status")]
        public IActionResult GetStatus() => Ok(new
        {
            status    = _dxCluster.Status,
            detail    = _dxCluster.LastError,
            spotCount = _dxCluster.SpotCount,
        });

        /// <summary>
        /// Last ~100 raw lines received from the cluster, one per line.
        /// Use this in the browser to see the actual protocol exchange when
        /// diagnosing why spots are not appearing. Plain text response so it
        /// is easy to read directly.
        /// </summary>
        [HttpGet("recent")]
        [Produces("text/plain")]
        public IActionResult GetRecent()
        {
            var lines = _dxCluster.GetRecentLines();
            return Content(lines.Count == 0
                ? "(no lines received yet)"
                : string.Join('\n', lines), "text/plain");
        }
    }
}
