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
    /// </summary>
    public static class AcLogProtocol
    {
        public const string End = "</CMD>";

        /// <summary>"&lt;CMD&gt;&lt;SENDRIGPOLL&gt;&lt;FREQ&gt;14.074000&lt;/FREQ&gt;&lt;MODE&gt;DIG&lt;/MODE&gt;&lt;/CMD&gt;" + CR LF.</summary>
        public static string SendRigPoll(long hz, string ywcMode) =>
            "<CMD><SENDRIGPOLL><FREQ>" + FormatMhz(hz) + "</FREQ><MODE>" + MapMode(ywcMode) + "</MODE></CMD>\r\n";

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
