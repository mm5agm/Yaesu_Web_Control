using System.Text.RegularExpressions;

namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// Is there anything in this text that an operator sends? Only for deciding
    /// when a new line on the list of stations is worth showing: noise and the
    /// edges of strong signals also come out as letters, and a line of those
    /// tells nobody anything.
    ///
    /// Never for taking a line away, or for changing one. Real copy off the air
    /// is a good part garbage, with the callsigns standing correct in between.
    /// </summary>
    internal static class CwSense
    {
        private static readonly Regex Call   = new(@"^(?:[A-Z]{1,2}|[0-9][A-Z])[0-9]{1,3}[A-Z]{1,4}$", RegexOptions.Compiled);
        private static readonly Regex Report = new(@"^(?:5NN|599)[0-9]*$", RegexOptions.Compiled);

        // Ordinary words of a contact, of three letters and more. Somebody met
        // in the middle of a long over may not give a callsign for minutes. One
        // can be chance; two different ones are not.
        private static readonly HashSet<string> Words = new(StringComparer.Ordinal)
        {
            "NAME", "QTH", "RST", "RPT", "UFB", "FER", "TNX", "TKS", "THX", "ANT", "RIG", "PWR", "WATT", "WATTS",
            "DIPOLE", "VERTICAL", "YAGI", "WIRE", "QRZ", "QRP", "QRM", "QRN", "QSB", "QSL", "QSO", "QRS", "QRV",
            "AGE", "YEARS", "TEMP", "CLOUDY", "SUNNY", "RAIN", "COLD", "HPE", "CUAGN", "AGN", "BEST", "GOOD",
            "DEAR", "HERE", "SOLID", "COPY", "CALL", "INFO", "BAND", "THE", "AND", "FOR", "YOUR", "FROM", "WITH",
            "VERY", "ALL", "NOW", "NICE", "WELL", "BUT", "NOT", "ARE", "HAVE", "WAS", "OLD", "MNI", "VY",
        };

        public static bool Any(string text)
        {
            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            string? ordinary = null;
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Contains("CQ", StringComparison.Ordinal) || w == "TEST" || Report.IsMatch(w)) return true;
                if (w.Split('/').Any(p => Call.IsMatch(p)) && (Distinct(w) || Array.IndexOf(words, w, 0, i) >= 0)) return true;
                if (!Words.Contains(w)) continue;
                if (ordinary != null && ordinary != w) return true;
                ordinary = w;
            }
            return false;
        }

        /// <summary>
        /// Noise makes the letters that are all dots or a single dash, and E5HI
        /// has the shape of a callsign. One of only those has to come twice.
        /// </summary>
        private static bool Distinct(string call) => call.Count(c => c is >= 'A' and <= 'Z' && !"EISHT".Contains(c)) >= 2;
    }
}
