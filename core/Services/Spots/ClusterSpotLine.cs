using System.Globalization;

namespace RadioWebControl.Core.Services.Spots
{
    /// <summary>
    /// One DX cluster spot line, in the layout DXSpider, AR-Cluster and
    /// CW Skimmer send, which loggers such as N1MM Logger+ read:
    /// <code>DX de MM5AGM:    14025.0  DL1ABC       CW clicked in YWC              1234Z</code>
    /// </summary>
    public static class ClusterSpotLine
    {
        /// <summary>The longest comment a cluster line carries.</summary>
        public const int CommentWidth = 30;

        public static string Format(string spotter, long frequencyHz, string call, string comment, DateTime utc)
        {
            var spotterField = (Clean(spotter, 12) is { Length: > 0 } s ? s : "SPOTTER") + ":";
            var kHz = (frequencyHz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
            var text = Clean(comment, CommentWidth, keepSpaces: true);
            return $"DX de {spotterField,-10}{kHz,8}  {Clean(call, 12),-12} {text,-CommentWidth} {utc:HHmm}Z";
        }

        // Upper case, printable ASCII only, so a line can never carry a
        // control character or a second line to the logger.
        private static string Clean(string? value, int max, bool keepSpaces = false)
        {
            var chars = (value ?? "").Trim()
                .Where(c => c > ' ' && c < 127 || keepSpaces && c == ' ')
                .Take(max).ToArray();
            var s = new string(chars);
            return keepSpaces ? s : s.ToUpperInvariant();
        }
    }
}
