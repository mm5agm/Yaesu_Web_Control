using System.Globalization;
using System.Text.RegularExpressions;
using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>
    /// One line of the Reverse Beacon Network's telnet feed:
    /// <code>DX de KM3T-2-#:  14021.0  AA9ZZZ         CW    24 dB  22 WPM  CQ      1234Z</code>
    /// </summary>
    public static partial class RbnLine
    {
        [GeneratedRegex(@"^DX\s+de\s+([A-Z0-9/\-]+?)(?:-?[#@])?\s*:\s*([\d.]+)\s+([A-Z0-9/]+)\s+(.*)$", RegexOptions.IgnoreCase)]
        private static partial Regex Pattern();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        /// <summary>Null for a line that isn't a spot. The spotter keeps its own number (KM3T-2), without the feed's -#.</summary>
        public static DxSpot? Parse(string? line, DateTime utc)
        {
            var m = Pattern().Match((line ?? "").Trim());
            if (!m.Success || !double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var kHz)) return null;
            return new DxSpot
            {
                Spotter = m.Groups[1].Value.ToUpperInvariant(),
                FrequencyHz = (long)Math.Round(kHz * 1000),
                Callsign = m.Groups[3].Value.ToUpperInvariant(),
                Comment = Spaces().Replace(m.Groups[4].Value.Trim(), " "),
                ReceivedUtc = utc,
                IsRbn = true,
            };
        }
    }
}
