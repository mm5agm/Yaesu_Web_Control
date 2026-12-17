using System.Text.RegularExpressions;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>
    /// The two public lists the filters need, read from web pages: where each
    /// skimmer is (reversebeacon.net) and which stations are in the World Wide
    /// Award (hamaward.cloud). Neither request carries anything about the
    /// operator.
    /// </summary>
    public static partial class RbnLists
    {
        public const string SkimmersUrl = "https://www.reversebeacon.net/cont_includes/status.php?t=skt";
        public const string WwaUrl = "https://hamaward.cloud/wwa/teams";

        [GeneratedRegex(@"<tr\b[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex Row();

        [GeneratedRegex(@"<td\b[^>]*>(.*?)</td>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
        private static partial Regex Cell();

        [GeneratedRegex(@"<[^>]+>")]
        private static partial Regex Tag();

        [GeneratedRegex(@"^[A-R]{2}\d\d([A-X]{2})?$", RegexOptions.IgnoreCase)]
        private static partial Regex Grid();

        // A team's callsign is in bold; its operators' callsigns are not.
        [GeneratedRegex(@"font-weight:\s*bold;?""\s*>\s*<a\s+href=""https://www\.qrz\.com/db/([A-Z0-9/]+)""", RegexOptions.IgnoreCase)]
        private static partial Regex Team();

        /// <summary>Skimmer callsign to position. The callsign is the first cell of a row, the locator one of the next few.</summary>
        public static Dictionary<string, (double Lat, double Lon)> ParseSkimmers(string html)
        {
            var found = new Dictionary<string, (double, double)>(StringComparer.OrdinalIgnoreCase);
            foreach (Match row in Row().Matches(html))
            {
                var cells = Cell().Matches(row.Groups[1].Value).Select(c => Tag().Replace(c.Groups[1].Value, "").Trim()).ToList();
                if (cells.Count < 2 || cells[0].Length is 0 or > 15) continue;
                var grid = cells.Skip(1).FirstOrDefault(c => Grid().IsMatch(c));
                if (GridSquare.ToLatLon(grid) is { } at) found[cells[0]] = at;
            }
            return found;
        }

        public static HashSet<string> ParseWwaStations(string html) =>
            Team().Matches(html).Select(m => m.Groups[1].Value.ToUpperInvariant()).ToHashSet();
    }
}
