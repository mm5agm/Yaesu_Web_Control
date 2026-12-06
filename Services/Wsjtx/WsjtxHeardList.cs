using System.Text.RegularExpressions;

namespace Yaesu_Web_Control.Services.Wsjtx
{
    /// <summary>One station WSJT-X/WS decoded, for the Spot Map's "I heard".</summary>
    public sealed record HeardStation(
        long Seq,
        string Call,
        string Grid,
        long UnixSeconds,
        long FrequencyHz,
        string Mode,
        int Snr,
        double DeltaTime,
        string State = "",
        string To = "");

    /// <summary>
    /// Every station WSJT-X/WS decodes, kept for the Spot Map so "I heard" shows
    /// up a second or two after each period instead of waiting for PSK Reporter:
    /// WSJT-X uploads to PSK Reporter in batches a few minutes apart.
    /// A station needs a grid to go on the map. Its own message gives one only
    /// in a CQ or a first reply ("K1ABC W9XYZ EN52"), so grids are remembered
    /// for the session. A station whose grid isn't known yet is passed on with
    /// an empty grid: the map may know it from a PSK Reporter spot.
    /// Each item also says what the station was doing (State): "cq" for CQ or
    /// QRZ, "you" when calling the operator, "qso" when in a QSO with someone
    /// else (To), "fin" when it has just sent RR73, RRR or 73.
    /// The latest decode of each station is kept, so the Spot Map can ask
    /// WSJT-X to answer it (a Reply has to echo the decode exactly). Thread-safe.
    /// </summary>
    public sealed class WsjtxHeardList
    {
        private static readonly Regex GridPattern = new(@"^[A-R]{2}[0-9]{2}([A-X]{2})?$", RegexOptions.Compiled);
        private const int MaxItems = 3000;
        private const int MaxGrids = 20000;
        private static readonly TimeSpan Keep = TimeSpan.FromHours(1);

        private readonly object _lock = new();
        private readonly List<HeardStation> _items = new();
        private readonly Dictionary<string, string> _grids = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, (WsjtxDecode Decode, DateTime Utc)> _latest = new(StringComparer.OrdinalIgnoreCase);
        private long _seq;

        /// <summary>
        /// The dial frequency to put decodes on: WSJT-X's own, or the radio's
        /// VFO A when WSJT-X reports 0. WS (WSJT-X Improved) sends 0 in every
        /// Status while its rig control goes through YWC's rigctld (seen
        /// 2026-12-06), which left every decode without a band, so the Spot
        /// Map's Bands panel said "No spots yet". rigctld only sets VFO A.
        /// </summary>
        public static long DialFor(long wsjtxDialHz, long radioVfoAHz) =>
            wsjtxDialHz > 0 ? wsjtxDialHz : Math.Max(0, radioVfoAHz);

        /// <summary>
        /// Adds one decode. dialHz is WSJT-X's dial frequency; the decode's audio
        /// offset is added to it. Own messages, replays and decodes from a file
        /// are left out.
        /// </summary>
        public void Add(WsjtxDecode decode, long dialHz, string statusMode, string myCall, DateTime nowUtc)
        {
            if (!decode.IsNew || decode.OffAir) return;
            var sender = Sender(decode.Message, myCall);
            if (sender is null) return;
            var (call, grid) = sender.Value;
            var (state, to) = StateOf(decode.Message, myCall);
            long unix = (long)(nowUtc - DateTime.UnixEpoch).TotalSeconds;
            long hz = dialHz > 0 ? dialHz + decode.DeltaFrequency : 0;
            string mode = WsjtxUdpService.DecodeModeName(decode.Mode, statusMode);
            lock (_lock)
            {
                if (grid.Length > 0)
                {
                    if (_grids.Count >= MaxGrids) _grids.Clear();
                    _grids[call] = grid;
                }
                else _grids.TryGetValue(call, out grid!);
                grid ??= "";
                if (_latest.Count >= MaxGrids) _latest.Clear();
                _latest[call] = (decode, nowUtc);
                Publish(new HeardStation(0, call, grid, unix, hz, mode, decode.Snr, decode.DeltaTime, state, to));
                Trim(nowUtc);
            }
        }

        private void Publish(HeardStation h)
        {
            _items.Add(h with { Seq = ++_seq });
        }

        private void Trim(DateTime nowUtc)
        {
            long oldest = (long)(nowUtc - Keep - DateTime.UnixEpoch).TotalSeconds;
            int drop = 0;
            while (drop < _items.Count && (_items[drop].UnixSeconds < oldest || _items.Count - drop > MaxItems)) drop++;
            if (drop > 0) _items.RemoveRange(0, drop);
        }

        /// <summary>Stations added after the given sequence number, oldest first.</summary>
        public (long Seq, IReadOnlyList<HeardStation> Items) Since(long seq)
        {
            lock (_lock)
                return (_seq, _items.Where(i => i.Seq > seq).ToList());
        }

        /// <summary>A station's latest decode and when it came, if it was heard this session.</summary>
        public bool TryGetLatest(string call, out WsjtxDecode? decode, out DateTime receivedUtc)
        {
            lock (_lock)
            {
                if (_latest.TryGetValue(call.Trim(), out var hit)) { decode = hit.Decode; receivedUtc = hit.Utc; return true; }
                decode = null;
                receivedUtc = default;
                return false;
            }
        }

        public void Clear()
        {
            lock (_lock) { _items.Clear(); _latest.Clear(); }
        }

        /// <summary>
        /// What the sender of a message was doing: ("cq", ""), ("you", ""),
        /// ("qso", the other station), ("fin", the other station), or ("", "").
        /// </summary>
        internal static (string State, string To) StateOf(string message, string myCall)
        {
            var parsed = WsjtxCallList.Classify(message, myCall ?? "");
            if (parsed is null) return ("", "");
            var (_, kind, _, busy) = parsed.Value;
            var first = message.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            var to = WsjtxCallList.Unhash(first);
            if (busy) return ("qso", to);
            return kind switch
            {
                CallKind.Cq => ("cq", ""),
                CallKind.CallingYou => ("you", ""),
                CallKind.Finished => ("fin", to),
                _ => ("", ""),
            };
        }

        /// <summary>
        /// Who sent a message, and their grid if the message gives one.
        /// "CQ K1ABC FN42", "CQ DX K1ABC FN42", "W9XYZ K1ABC FN42", "W9XYZ K1ABC R FN42",
        /// "W9XYZ K1ABC -10", "W9XYZ K1ABC RR73": all sent by K1ABC.
        /// Null for free text and for the operator's own messages.
        /// </summary>
        internal static (string Call, string Grid)? Sender(string message, string myCall)
        {
            var t = message.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 2) return null;
            myCall = (myCall ?? "").ToUpperInvariant();
            int i;
            if (t[0] == "CQ" || t[0] == "QRZ")
                i = t.Length >= 3 && !WsjtxCallList.IsCallsign(t[1]) && WsjtxCallList.IsCallsign(WsjtxCallList.Unhash(t[2])) ? 2 : 1;
            else
                i = 1;
            var call = WsjtxCallList.Unhash(t[i]);
            if (!WsjtxCallList.IsCallsign(call) || call == myCall) return null;
            int g = i + 1;
            if (g < t.Length && t[g] == "R") g++;
            string grid = g < t.Length && t[g] != "RR73" && GridPattern.IsMatch(t[g]) ? t[g][..4] : "";
            return (call, grid);
        }
    }
}
