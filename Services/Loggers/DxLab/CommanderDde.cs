using System.Globalization;
using System.Text;

namespace RadioWebControl.Core.Services.Loggers.DxLab
{
    /// <summary>
    /// What the app knows about the radio, as the Commander stand-in hands it
    /// to DXLab. Hz throughout; Mode is the app's own mode name (USB, CW-U,
    /// DATA-L and so on).
    /// </summary>
    public sealed record CommanderSnapshot(
        long RxHz,
        long TxHz,
        bool Split,
        string? Mode,
        string RadioModel,
        bool Transmitting,
        DateTime LastUpdateUtc)
    {
        public static readonly CommanderSnapshot Empty =
            new(0, 0, false, null, "", false, DateTime.MinValue);
    }

    /// <summary>
    /// The message formats of DXLab's DDE interface, as far as the stand-in
    /// for DXLab Commander needs them. DXKeeper and SpotCollector take the
    /// radio's frequency and mode only from Commander, over DDE, and
    /// Commander can't open the radio's COM port while the app holds it
    /// (Rick W2JAZ, 2026-12-08: a 20 m CW QSO logged as 40 m). So the app
    /// answers to Commander's DDE name itself.
    ///
    /// The names come from DXLab's DXLabTest sample (DDEClientModule.bas,
    /// DDECommon.bas) and Commander's enhancement list. DDE service name =
    /// the program's exe name; topic "DDEServer" holds the values and takes
    /// execute strings "NNNcommand&lt;field:len&gt;value...", NNN being a
    /// three-digit server id. Nothing here talks to a radio, and nothing
    /// here can key one: transmit requests are refused by the server.
    /// </summary>
    public static class CommanderDde
    {
        public const string ServiceName = "CI-V Commander";
        public const string ServerTopic = "DDEServer";
        public const string UiTopic = "CIV_CommanderUI";

        /// <summary>Every DXLab app has a DDEClient topic; executing "NNNstart"
        /// on its RequestDDEConnection item makes it connect to the sender.</summary>
        public const string ClientTopic = "DDEClient";
        public const string ConnectItem = "RequestDDEConnection";

        public const string DxKeeperService = "DXKeeper";
        public const string SpotCollectorService = "SpotCollector";

        /// <summary>DXLab server ids: 0 = transceiver control (Commander),
        /// 1 = log (DXKeeper), 4 = spots (SpotCollector).</summary>
        public const int CommanderId = 0;
        public const int SpotCollectorId = 4;

        public static readonly string[] Topics = [ServerTopic, UiTopic];

        public static bool IsOurTopic(string? topic) =>
            topic is not null && Topics.Any(t => t.Equals(topic, StringComparison.OrdinalIgnoreCase));

        /// <summary>The announcement a starting DXLab server sends to each client.</summary>
        public static string StartCommand() => CommanderId.ToString("000", CultureInfo.InvariantCulture) + "start";

        /// <summary>One DXLab field: &lt;name:length&gt;value.</summary>
        public static string EncodeField(string name, string value) =>
            "<" + name + ":" + value.Length.ToString(CultureInfo.InvariantCulture) + ">" + value;

        /// <summary>
        /// DXKeeper's newentry directive, the one SpotCollector uses to put a
        /// clicked spot in the Capture window. Sent as SpotCollector would send
        /// it. Null when there is no usable call.
        /// </summary>
        public static string? NewEntryCommand(string? call, long hz, string? appMode, CultureInfo? culture = null)
        {
            var clean = Log4omRemoteControl.CleanCallsign(call);
            if (clean is null) return null;
            var sb = new StringBuilder();
            sb.Append(SpotCollectorId.ToString("000", CultureInfo.InvariantCulture)).Append("newentry");
            sb.Append(EncodeField("entrycallsign", clean));
            if (hz > 0) sb.Append(EncodeField("entryfreq", FormatKhz(hz, culture)));
            var mode = AdifMode(appMode);
            if (mode is not null) sb.Append(EncodeField("entrymode", mode));
            return sb.ToString();
        }

        /// <summary>
        /// The mode as DXKeeper logs it (ADIF): SSB for USB and LSB, CW for
        /// both CW sidebands, RTTY for both RTTY shifts, AM, FM. DXKeeper's
        /// Capture window leaves its mode box empty for a radio mode such as
        /// USB (bench test 2026-12-11). Null for data modes, because the radio
        /// can't say whether it's FT8, PSK or something else, and an empty box
        /// is better than a wrong one.
        /// </summary>
        public static string? AdifMode(string? appMode) => MapMode(appMode) switch
        {
            "USB" or "LSB" => "SSB",
            "CW" or "CW-R" => "CW",
            "RTTY" or "RTTY-R" => "RTTY",
            "AM" => "AM",
            "FM" or "WBFM" => "FM",
            _ => null,
        };

        /// <summary>
        /// kHz with three decimals and no thousands separator, "14025.000".
        /// The decimal mark is the PC's own, as a VB6 program writes and reads
        /// it (Val/CDbl). The DXLabTest sample runs the value through
        /// Format(x, "###,##0.00"), so it's a bare number in kHz.
        /// </summary>
        public static string FormatKhz(long hz, CultureInfo? culture = null)
        {
            if (hz <= 0) return "";
            var nf = (NumberFormatInfo)(culture ?? CultureInfo.CurrentCulture).NumberFormat.Clone();
            nf.NumberGroupSeparator = "";
            return (hz / 1000.0).ToString("0.000", nf);
        }

        /// <summary>A kHz value from DXLab in Hz, either decimal mark. 0 when it isn't one.</summary>
        public static long ParseKhz(string? text)
        {
            var t = (text ?? "").Trim().Replace(" ", "");
            if (t.Length == 0) return 0;
            // One mark: decimal point either way. Both: the last one is the decimal.
            var lastDot = t.LastIndexOf('.');
            var lastComma = t.LastIndexOf(',');
            if (lastDot >= 0 && lastComma >= 0)
            {
                t = lastDot > lastComma ? t.Replace(",", "") : t.Replace(".", "").Replace(',', '.');
            }
            else t = t.Replace(',', '.');
            return double.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var khz)
                   && khz > 0 && khz < 1e8
                ? (long)Math.Round(khz * 1000.0)
                : 0;
        }

        /// <summary>
        /// The app's mode names to Commander's: AM, CW, CW-R, DATA-L, DATA-U,
        /// FM, LSB, USB, RTTY, RTTY-R, WBFM. Yaesu and Icom name CW by its
        /// sideband (CW-U normal, CW-L reverse) and RTTY the other way round
        /// (RTTY-L normal, RTTY-U reverse), the same as the rigctld tables.
        /// </summary>
        public static string MapMode(string? appMode)
        {
            var m = (appMode ?? "").Trim().ToUpperInvariant();
            return m switch
            {
                "" => "",
                "CW" or "CW-U" or "CWU" => "CW",
                "CW-L" or "CWL" or "CW-R" => "CW-R",
                "RTTY" or "RTTY-L" or "RTTYL" => "RTTY",
                "RTTY-U" or "RTTYU" or "RTTY-R" => "RTTY-R",
                "DATA-U" or "DATA-USB" or "PKTUSB" or "PSK" or "DATA" => "DATA-U",
                "DATA-L" or "DATA-LSB" or "PKTLSB" => "DATA-L",
                "DATA-FM" or "DATA-FMN" or "FM" or "FM-N" or "C4FM" or "DV" or "PKTFM" => "FM",
                "AM" or "AM-N" => "AM",
                "WFM" or "WBFM" => "WBFM",
                "USB" or "LSB" => m,
                _ => m,
            };
        }

        /// <summary>Commander's mode names back to the app's, for a mode change
        /// asked over DDE. Null for a mode the app shouldn't set.</summary>
        public static string? AppMode(string? commanderMode)
        {
            var m = (commanderMode ?? "").Trim().ToUpperInvariant();
            return m switch
            {
                "CW" => "CW-U",
                "CW-R" or "CWR" => "CW-L",
                "RTTY" => "RTTY-L",
                "RTTY-R" or "RTTYR" => "RTTY-U",
                "DATA-U" or "DIGU" or "PKT" => "DATA-U",
                "DATA-L" or "DIGL" => "DATA-L",
                "USB" or "LSB" or "AM" or "FM" => m,
                "WBFM" => "WFM",
                _ => null,
            };
        }

        /// <summary>
        /// The text of one DDE item. Unknown items read as "" rather than
        /// failing, because a VB6 client treats a refused link as Commander
        /// being broken; the server logs the names it doesn't know.
        /// Known reports whether the name was one of ours.
        /// </summary>
        public static string ItemValue(string item, CommanderSnapshot s, out bool known, CultureInfo? culture = null)
        {
            known = true;
            var rx = s.RxHz;
            var tx = s.Split && s.TxHz > 0 ? s.TxHz : s.RxHz;
            var mode = MapMode(s.Mode);
            switch ((item ?? "").Trim().ToUpperInvariant())
            {
                case "FREQDISPLAY":
                case "FREQ":
                case "FREQUENCY":
                case "RCVFREQ":
                    return FormatKhz(rx, culture);
                case "ALTFREQDISPLAY":
                    return FormatKhz(s.TxHz > 0 ? s.TxHz : rx, culture);
                case "XMITFREQ":
                    return FormatKhz(tx, culture);
                case "MODE":
                case "RADIOMODE":
                    return mode;
                case "RADIOSPLIT":
                    return s.Split ? "1" : "0";
                case "RADIOVFO":
                    return "A";
                case "RADIOSTATE":
                    return s.Transmitting ? "TX" : "RX";
                case "RADIOMODEL":
                case "RADIONAME":
                    return s.RadioModel ?? "";
                case "RADIOLASTUPDATE":
                    return s.LastUpdateUtc == DateTime.MinValue
                        ? ""
                        : s.LastUpdateUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                case "DDECOMMAND":
                    return "";
                default:
                    known = false;
                    return "";
            }
        }

        /// <summary>A DDE execute string taken apart: the sender's id, the
        /// command (lower case) and its fields.</summary>
        public sealed record Execute(int SenderId, string Command, IReadOnlyDictionary<string, string> Fields, string Rest);

        /// <summary>
        /// "000xcvrfreqmode&lt;xcvrfreq:8&gt;14025.00&lt;xcvrmode:2&gt;CW" into its parts.
        /// Rest is whatever follows the command when it isn't fields
        /// ("000qsy14025" has Rest "14025"). Null when the text has no id.
        /// </summary>
        public static Execute? ParseExecute(string? text)
        {
            var t = (text ?? "").TrimEnd('\0', '\r', '\n');
            if (t.Length < 4 || !int.TryParse(t.AsSpan(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                return null;
            var body = t[3..];
            var lt = body.IndexOf('<');
            var head = lt < 0 ? body : body[..lt];
            var cmdLen = 0;
            while (cmdLen < head.Length && char.IsAsciiLetter(head[cmdLen])) cmdLen++;
            var command = head[..cmdLen].ToLowerInvariant();
            var rest = head[cmdLen..];
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var pos = lt < 0 ? body.Length : lt;
            while (pos < body.Length && body[pos] == '<')
            {
                var colon = body.IndexOf(':', pos);
                var close = body.IndexOf('>', pos);
                if (colon < 0 || close < 0 || colon > close) break;
                var name = body[(pos + 1)..colon];
                if (!int.TryParse(body.AsSpan(colon + 1, close - colon - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var len)
                    || close + 1 + len > body.Length) break;
                fields[name] = body.Substring(close + 1, len);
                pos = close + 1 + len;
            }
            return new Execute(id, command, fields, rest);
        }

        /// <summary>What a DDE execute asks of the radio.</summary>
        public enum RequestKind { None, Tune, Transmit, Other }

        /// <summary>
        /// Sorts an execute: a frequency/mode change the app may carry out
        /// (xcvrfreqmode, qsy, setmode, setrxfreq), a transmit request the
        /// server must refuse, or anything else (acknowledged, logged, ignored).
        /// </summary>
        public static RequestKind Classify(Execute e, out long hz, out string? appMode)
        {
            hz = 0;
            appMode = null;
            switch (e.Command)
            {
                case "xcvrfreqmode":
                    hz = ParseKhz(e.Fields.GetValueOrDefault("xcvrfreq"));
                    appMode = AppMode(e.Fields.GetValueOrDefault("xcvrmode"));
                    return hz > 0 || appMode is not null ? RequestKind.Tune : RequestKind.Other;
                case "qsy":
                    hz = ParseKhz(e.Rest.Length > 0 ? e.Rest : e.Fields.Values.FirstOrDefault());
                    return hz > 0 ? RequestKind.Tune : RequestKind.Other;
                case "setrxfreq":
                    hz = ParseKhz(e.Fields.Values.FirstOrDefault() ?? e.Rest);
                    return hz > 0 ? RequestKind.Tune : RequestKind.Other;
                case "setmode":
                    appMode = AppMode(e.Fields.Values.FirstOrDefault() ?? e.Rest);
                    return appMode is not null ? RequestKind.Tune : RequestKind.Other;
                case "transmit":
                case "tx":
                case "ptt":
                case "sendcw":
                case "sendcwmacro":
                case "tune":
                    return RequestKind.Transmit;
                default:
                    return RequestKind.Other;
            }
        }
    }
}
