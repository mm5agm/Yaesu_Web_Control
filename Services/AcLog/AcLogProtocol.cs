using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Yaesu_Web_Control.Services.AcLog
{
    /// <summary>
    /// The pieces of N3FJP's TCP API (https://www.n3fjp.com/help/api.html,
    /// API 2.2) that Yaesu Web Control uses. Every message is upper case,
    /// wrapped in &lt;CMD&gt;...&lt;/CMD&gt; and ends with CR LF; frequencies
    /// are in MHz.
    ///
    /// YWC sends SENDRIGPOLL ("our software will behave just as if it was
    /// doing the polling"), and N3FJP sends CHANGEFREQ back when the user
    /// clicks a DX spot or types a frequency, once it has had a SENDRIGPOLL.
    ///
    /// SENDRIGPOLL only fills N3FJP's boxes when N3FJP's own rig interface
    /// is on, and beside YWC it's usually off (Rick W2JAZ, 2026-12-11: no
    /// frequency or mode in CW). So YWC asks RIGENABLED and, unless N3FJP
    /// names a rig, also sets band and mode with CHANGEBM and writes the
    /// frequency box with UPDATE, as the API says for that case.
    /// </summary>
    public static class AcLogProtocol
    {
        public const string End = "</CMD>";

        /// <summary>"&lt;CMD&gt;&lt;SENDRIGPOLL&gt;&lt;FREQ&gt;14.074000&lt;/FREQ&gt;&lt;MODE&gt;DIG&lt;/MODE&gt;&lt;/CMD&gt;" + CR LF.</summary>
        public static string SendRigPoll(long hz, string ywcMode) =>
            "<CMD><SENDRIGPOLL><FREQ>" + FormatMhz(hz) + "</FREQ><MODE>" + MapMode(ywcMode) + "</MODE></CMD>\r\n";

        /// <summary>"&lt;CMD&gt;&lt;RIGENABLED&gt;&lt;/CMD&gt;": N3FJP answers RIGRESPONSE with its rig interface, or None.</summary>
        public const string RigEnabled = "<CMD><RIGENABLED></CMD>\r\n";

        /// <summary>
        /// CHANGEBM: sets N3FJP's band and mode boxes. The API says it works
        /// only when N3FJP's own rig interface is off, which is the usual
        /// case beside YWC, as YWC holds the radio's COM port. Null for a
        /// frequency outside N3FJP's bands.
        /// </summary>
        public static string? ChangeBandMode(long hz, string ywcMode)
        {
            var band = BandOf(hz);
            return band is null ? null : "<CMD><CHANGEBM><BAND>" + band + "</BAND><MODE>" + MapMode(ywcMode) + "</MODE></CMD>\r\n";
        }

        /// <summary>Writes the frequency box (MHz). Never followed by ENTER, which would log a QSO.</summary>
        public static string UpdateFrequency(long hz) =>
            "<CMD><UPDATE><CONTROL>TXTENTRYFREQUENCY</CONTROL><VALUE>" + FormatMhz(hz) + "</VALUE></CMD>\r\n";

        /// <summary>
        /// Writes a clicked spot's call into the Call box. Follow it with
        /// <see cref="CallTab"/> so N3FJP looks the call up as if it had been
        /// typed. Never followed by ENTER, which would log a QSO.
        /// </summary>
        public static string UpdateCall(string call) =>
            "<CMD><UPDATE><CONTROL>TXTENTRYCALL</CONTROL><VALUE>" + call + "</VALUE></CMD>\r\n";

        /// <summary>Tabs out of the Call box, so N3FJP fills in the country, name and so on. The API asks for 5 ms after an ACTION.</summary>
        public const string CallTab = "<CMD><ACTION><VALUE>CALLTAB</VALUE></CMD>\r\n";

        private static readonly (long Lo, long Hi, string Band)[] Bands =
        {
            (135_700, 137_800, "2190"), (472_000, 479_000, "630"),
            (1_800_000, 2_000_000, "160"), (3_500_000, 4_000_000, "80"), (5_250_000, 5_450_000, "60"),
            (7_000_000, 7_300_000, "40"), (10_100_000, 10_150_000, "30"), (14_000_000, 14_350_000, "20"),
            (18_068_000, 18_168_000, "17"), (21_000_000, 21_450_000, "15"), (24_890_000, 24_990_000, "12"),
            (28_000_000, 29_700_000, "10"), (50_000_000, 54_000_000, "6"), (70_000_000, 71_000_000, "4"),
            (144_000_000, 148_000_000, "2"), (222_000_000, 225_000_000, "1.25"), (420_000_000, 450_000_000, "70CM"),
        };

        /// <summary>The amateur band N3FJP names for a frequency ("20", "6", "70CM"), or null.</summary>
        public static string? BandOf(long hz)
        {
            foreach (var b in Bands)
                if (hz >= b.Lo && hz <= b.Hi) return b.Band;
            return null;
        }

        /// <summary>A RIGRESPONSE: the rig N3FJP's own interface uses ("None" when it's off).</summary>
        public static bool TryParseRigResponse(string message, out string rig)
        {
            rig = "";
            if (MessageId(message) != "RIGRESPONSE") return false;
            rig = Tag(message, "RIG") ?? "";
            return true;
        }

        /// <summary>True when a RIGRESPONSE says N3FJP has no rig interface of its own.</summary>
        public static bool IsNoRig(string? rig) =>
            string.IsNullOrWhiteSpace(rig) || rig.Trim().Equals("NONE", StringComparison.OrdinalIgnoreCase);

        public static string FormatMhz(long hz) => (hz / 1_000_000m).ToString("0.000000", CultureInfo.InvariantCulture);

        /// <summary>
        /// YWC's mode names (as the Yaesu shows them) to N3FJP's. N3FJP's own
        /// list is CW, LSB, USB, AM, FM, RTTY; the API's own SENDRIGPOLL
        /// example uses DIG for data, so the DATA modes and PSK go as DIG.
        /// </summary>
        public static string MapMode(string? ywcMode)
        {
            var m = (ywcMode ?? "").Trim().ToUpperInvariant();
            if (m.StartsWith("CW", StringComparison.Ordinal)) return "CW";
            if (m.StartsWith("RTTY", StringComparison.Ordinal)) return "RTTY";
            if (m.StartsWith("DATA", StringComparison.Ordinal) || m == "PSK") return "DIG";
            if (m.StartsWith("AM", StringComparison.Ordinal)) return "AM";
            if (m.StartsWith("FM", StringComparison.Ordinal) || m.StartsWith("C4FM", StringComparison.Ordinal)) return "FM";
            if (m is "LSB" or "USB") return m;
            return m.Length == 0 ? "USB" : m;
        }

        /// <summary>
        /// ADDADIFRECORD (API 2.0): N3FJP adds the record straight to its log
        /// file and shows it in the recent contacts. WSJT-X's ADIF text comes
        /// with a header; only the record after &lt;EOH&gt; goes. Line breaks
        /// become spaces, as one message is one line. Null if there's no
        /// record (no &lt;EOR&gt;).
        /// </summary>
        public static string? AddAdifRecord(string adif)
        {
            var text = adif ?? "";
            int eoh = text.IndexOf("<EOH>", StringComparison.OrdinalIgnoreCase);
            if (eoh >= 0) text = text[(eoh + 5)..];
            int eor = text.IndexOf("<EOR>", StringComparison.OrdinalIgnoreCase);
            if (eor < 0) return null;
            var record = text[..eor].Replace("\r", " ").Replace("\n", " ").Trim();
            if (record.Length == 0) return null;
            return "<CMD><ADDADIFRECORD><VALUE>" + record + "<EOR></VALUE></CMD>\r\n";
        }

        /// <summary>The CALL field of an ADIF record, for the log, or "".</summary>
        public static string AdifCall(string adif)
        {
            var m = Regex.Match(adif ?? "", @"<CALL:(\d+)(?::[A-Z])?>", RegexOptions.IgnoreCase);
            if (!m.Success || !int.TryParse(m.Groups[1].Value, out var n)) return "";
            int start = m.Index + m.Length;
            return start + n <= adif!.Length ? adif.Substring(start, n) : "";
        }

        /// <summary>The message's id: "CHANGEFREQ" for &lt;CMD&gt;&lt;CHANGEFREQ&gt;..., or "" if it has none.</summary>
        public static string MessageId(string message)
        {
            var m = Regex.Match(message, @"<CMD>\s*<([A-Z0-9_]+)>", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
        }

        /// <summary>The text inside the first &lt;tag&gt;...&lt;/tag&gt;, or null.</summary>
        public static string? Tag(string message, string tag)
        {
            var m = Regex.Match(message, "<" + Regex.Escape(tag) + ">(.*?)</" + Regex.Escape(tag) + ">",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        /// <summary>A CHANGEFREQ from N3FJP (a clicked spot), in Hz.</summary>
        public static bool TryParseChangeFreq(string message, out long hz)
        {
            hz = 0;
            if (MessageId(message) != "CHANGEFREQ") return false;
            var value = Tag(message, "VALUE");
            if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var mhz)) return false;
            if (mhz <= 0 || mhz > 1_000_000) return false;
            hz = (long)Math.Round(mhz * 1_000_000m);
            return true;
        }
    }

    /// <summary>Splits N3FJP's stream into whole &lt;CMD&gt;...&lt;/CMD&gt; messages.</summary>
    public sealed class AcLogMessageReader
    {
        private const int MaxBuffered = 64 * 1024;
        private readonly StringBuilder _buffer = new();

        public void Append(string text)
        {
            _buffer.Append(text);
            // A peer that never closes a message mustn't grow this for ever.
            if (_buffer.Length > MaxBuffered) _buffer.Clear();
        }

        public bool TryTake(out string message)
        {
            message = "";
            var s = _buffer.ToString();
            int end = s.IndexOf(AcLogProtocol.End, StringComparison.OrdinalIgnoreCase);
            if (end < 0) return false;
            int stop = end + AcLogProtocol.End.Length;
            int start = s.LastIndexOf("<CMD>", end, StringComparison.OrdinalIgnoreCase);
            message = start < 0 ? s[..stop] : s[start..stop];
            _buffer.Remove(0, stop);
            message = message.Trim();
            return true;
        }
    }
}
