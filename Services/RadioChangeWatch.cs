using System.Text;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Writes two kinds of log line, and sends nothing to the radio.
    ///
    /// 1. When the radio goes into transmit, or its split or transmit VFO
    ///    changes: whether a CAT command from YWC, or from a program connected
    ///    through YWC (N1MM, HRD, rigctld, WSJT-X), could have caused it.
    /// 2. Once a minute: the messages from the radio that no read of YWC's was
    ///    waiting for, by kind.
    ///
    /// A program sharing the port through a splitter (VK2RT, 2026-12-19: Flrig
    /// through VSPE) sends its commands straight to the radio, so YWC never
    /// sees them. It does see what they do, and a splitter usually passes the
    /// radio's answers to them on to YWC as well.
    /// </summary>
    public sealed class RadioChangeWatch
    {
        /// <summary>How far back a command counts as the cause of a change.</summary>
        public const int CauseWindowMs = 10_000;
        public const int SummaryEveryMs = 60_000;

        // Sets that can start or stop transmit: TX, tuner start, voice
        // keyer, CW keyer text, VOX.
        private static readonly string[] TxCauses = { "TX", "AC", "PB", "KY", "VX" };
        // Sets that can change split or the transmit VFO.
        private static readonly string[] SplitCauses = { "ST", "FT", "FR", "VS", "SV", "QS" };

        private readonly ILogger _logger;
        private readonly Func<long> _now;
        private readonly object _gate = new();
        private readonly Dictionary<string, (string Command, long At)> _lastSent = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, int> _unasked = new(StringComparer.Ordinal);
        private long _windowStart;
        private long _txStartedAt = -1;

        public RadioChangeWatch(ILogger logger, Func<long>? now = null)
        {
            _logger = logger;
            _now = now ?? (() => Environment.TickCount64);
            _windowStart = _now();
        }

        /// <summary>Every command written to the radio passes through here.</summary>
        public void NoteSent(string command)
        {
            var body = command.Trim().TrimEnd(';');
            // A bare read ("TX;", "FT;") changes nothing.
            if (body.Length <= 2) return;
            var prefix = body.Substring(0, 2).ToUpperInvariant();
            if (Array.IndexOf(TxCauses, prefix) < 0 && Array.IndexOf(SplitCauses, prefix) < 0) return;
            lock (_gate) _lastSent[prefix] = (body, _now());
        }

        public void OnTransmitChanged(bool on)
        {
            if (on)
            {
                _txStartedAt = _now();
                var (text, ours) = Explain("The radio went into transmit", TxCauses);
                _logger.Log(ours ? LogLevel.Information : LogLevel.Warning, "[RadioChange] {Text}", text);
            }
            else
            {
                var secs = _txStartedAt < 0 ? (double?)null : (_now() - _txStartedAt) / 1000.0;
                _txStartedAt = -1;
                _logger.LogInformation("[RadioChange] {Text}", secs is double s
                    ? $"The radio went back to receive after {s:0.0} s of transmit."
                    : "The radio went back to receive.");
            }
        }

        public void OnSplitChanged(int mode)
        {
            // Information either way: pressing SPLIT or A/B on the radio is normal.
            _logger.LogInformation("[RadioChange] {Text}", Explain(mode == 0 ? "Split went off" : $"Split went on (ST{mode})", SplitCauses).Text);
        }

        public void OnTxVfoChanged(int vfo)
        {
            _logger.LogInformation("[RadioChange] {Text}", Explain($"The radio now transmits on VFO {(vfo == 1 ? "B" : "A")}", SplitCauses).Text);
        }

        internal (string Text, bool FromYwc) Explain(string change, string[] causes)
        {
            var now = _now();
            (string Command, long At)? best = null;
            lock (_gate)
            {
                foreach (var p in causes)
                    if (_lastSent.TryGetValue(p, out var s) && (best is null || s.At > best.Value.At))
                        best = s;
            }
            if (best is { } b && now - b.At <= CauseWindowMs)
                return ($"{change}. Last CAT command that could do this, from YWC or a program connected through it: {b.Command}; {(now - b.At) / 1000.0:0.0} s before.", true);
            return ($"{change}, with no CAT command that could do this from YWC or a program connected through it in the last {CauseWindowMs / 1000} s. Another program sharing the radio's port, or the radio's own controls, did it.", false);
        }

        /// <summary>A message from the radio that no read was waiting for.</summary>
        public void NoteUnasked(string message)
        {
            if (message.Length < 2) return;
            var key = CatMultiplexerService.ReplyKey(message.TrimEnd(';'));
            string? summary;
            lock (_gate)
            {
                _unasked[key] = _unasked.TryGetValue(key, out var n) ? n + 1 : 1;
                summary = TakeSummaryLocked(force: false);
            }
            if (summary != null) _logger.LogInformation("[RadioChange] {Text}", summary);
        }

        /// <summary>The summary line if a minute has passed since the last one, else null.</summary>
        internal string? TakeSummary(bool force)
        {
            lock (_gate) return TakeSummaryLocked(force);
        }

        private string? TakeSummaryLocked(bool force)
        {
            var now = _now();
            if (!force && now - _windowStart < SummaryEveryMs) return null;
            var secs = (now - _windowStart) / 1000;
            _windowStart = now;
            if (_unasked.Count == 0) return null;
            var sb = new StringBuilder();
            foreach (var (key, count) in _unasked)
                sb.Append(sb.Length == 0 ? "" : ", ").Append(key).Append(" x").Append(count);
            _unasked.Clear();
            return $"Messages from the radio that YWC didn't ask for, in the last {secs} s: {sb}. "
                + "They are the radio reporting its own changes, late answers to YWC, or answers to another program sharing the port.";
        }
    }
}
