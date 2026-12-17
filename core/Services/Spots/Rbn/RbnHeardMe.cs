using System.Text.RegularExpressions;
using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>One receiver's latest report of the operator on one band. Grid is empty when the receiver isn't in the network's list.</summary>
    public sealed record RbnReport(long Seq, string Receiver, string Grid, long FrequencyHz, string Mode, int? Db, int? Speed, DateTime Utc);

    /// <summary>
    /// Who heard the operator: the Reverse Beacon Network's reports of their
    /// own callsign, for the Spot Map. Unlike <see cref="RbnSpotStore"/> every
    /// receiver counts, and the DX Spots filters play no part. Kept for a day,
    /// in memory only.
    /// </summary>
    public sealed partial class RbnHeardMe
    {
        public const int Capacity = 2000;
        private static readonly TimeSpan Life = TimeSpan.FromHours(24);

        [GeneratedRegex(@"^(\S+)\s+(?:(-?\d+)\s*dB)?(?:\s+(\d+)\s*(?:WPM|BPS))?", RegexOptions.IgnoreCase)]
        private static partial Regex Details();

        private readonly object _lock = new();
        private readonly HashSet<string> _watched = [];
        private readonly Dictionary<(string Call, string Receiver, string Band), RbnReport> _reports = [];
        private long _seq;

        /// <summary>Different each time the app starts, so a page knows the numbers began again.</summary>
        public string Run { get; } = Guid.NewGuid().ToString("N")[..8];

        /// <summary>Keeps reports of this callsign from now on.</summary>
        public void Watch(string? callsign)
        {
            var call = Home(callsign);
            if (call.Length >= 3) lock (_lock) if (_watched.Count < 20) _watched.Add(call);
        }

        /// <summary>Keeps the report if it is of a watched callsign, portable or not.</summary>
        public bool Add(DxSpot spot, string? grid)
        {
            var call = Home(spot.Callsign);
            lock (_lock)
            {
                if (!_watched.Contains(call)) return false;
                var d = Details().Match(spot.Comment ?? "");
                var report = new RbnReport(++_seq, spot.Spotter, grid ?? "", spot.FrequencyHz, d.Groups[1].Value.ToUpperInvariant(),
                    Number(d.Groups[2]), Number(d.Groups[3]), spot.ReceivedUtc);
                // Whole MHz tells the bands apart well enough to keep one report of each.
                _reports[(call, spot.Spotter, (spot.FrequencyHz / 1_000_000).ToString())] = report;
                foreach (var (key, old) in _reports.ToList())
                    if (old.Utc < spot.ReceivedUtc - Life) _reports.Remove(key);
                if (_reports.Count > Capacity) _reports.Remove(_reports.MinBy(r => r.Value.Seq).Key);
                return true;
            }
        }

        /// <summary>The reports of a callsign after a number, oldest first, and the number to ask from next time.</summary>
        public (long Seq, List<RbnReport> Reports) Since(string? callsign, long seq)
        {
            var call = Home(callsign);
            lock (_lock)
                return (_seq, _reports.Where(r => r.Key.Call == call && r.Value.Seq > seq).Select(r => r.Value).OrderBy(r => r.Seq).ToList());
        }

        private static int? Number(Group g) => int.TryParse(g.Value, out var n) ? n : null;

        // EA8/AA9ZZZ/P and the login AA9ZZZ-2 are all AA9ZZZ.
        private static string Home(string? callsign) =>
            (callsign ?? "").Trim().ToUpperInvariant().Split('-')[0].Split('/').MaxBy(p => p.Length) ?? "";
    }
}
