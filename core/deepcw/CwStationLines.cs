using System.Text;
using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// The lines the operator reads: one for each station, with the last of
    /// what it sent.
    ///
    /// Stations stop to listen, and the decoder forgets one it has not heard
    /// for a quarter of a minute. Its line stays longer, and is carried on if a
    /// station comes back at the same tone, so that both halves of a contact
    /// do not turn into a fresh line at every over.
    ///
    /// A line is kept back until <see cref="CwSense"/> finds something in it
    /// that an operator sends. From then on it stays, whatever follows.
    ///
    /// Not thread-safe.
    /// </summary>
    internal sealed class CwStationLines
    {
        internal const int MostText = 240;
        private const double SameToneHz = 30;
        private const double KeepMs     = 90_000;      // after its last letter
        private const double KeepFewMs  = 20_000;      // ...or if it sent hardly anything
        private const int    Few        = 6;
        private const double SendingMs  = 4_000;       // longer than the gap between two slow words
        private const int    SpeedFrom  = 24;          // letters

        private sealed class Line
        {
            public int Id, Track;                      // Track: the decoder's own number for it
            public double ToneHz, SnrDb, LastLetterMs;
            public bool Quiet, MakesSense;
            public readonly StringBuilder Text = new();
            public double? LastLetterAt;               // in the decoder's seconds
            public readonly Queue<double> Dits = new();
        }

        private readonly List<Line> _lines = new();
        private int _ids;
        private double _now;

        public void Clear() => _lines.Clear();

        public void Update(IReadOnlyList<StationLetter> letters, IReadOnlyList<StationTone> heard, double nowMs)
        {
            _now = nowMs;
            foreach (var l in _lines) l.Quiet = true;
            foreach (var t in heard)
            {
                var line = _lines.Find(l => l.Track == t.Station);
                if (line == null)
                {
                    line = _lines.Where(l => !heard.Any(h => h.Station == l.Track) && Math.Abs(l.ToneHz - t.ToneHz) < SameToneHz)
                                 .MinBy(l => Math.Abs(l.ToneHz - t.ToneHz));
                    if (line == null) _lines.Add(line = new Line { Id = ++_ids, LastLetterMs = nowMs });
                    line.Track = t.Station;
                    line.LastLetterAt = null;
                    line.SnrDb = t.SnrDb;
                }
                line.ToneHz = t.ToneHz;
                line.Quiet  = false;
            }

            foreach (var (track, c) in letters)
                if (_lines.Find(l => l.Track == track) is { } line) Add(line, c, nowMs);

            // Between overs there is only the band's noise to measure, so the
            // figure stays at what it was while the station was sending.
            foreach (var t in heard)
                if (_lines.Find(l => l.Track == t.Station) is { } line && Sending(line, nowMs)) line.SnrDb = t.SnrDb;

            _lines.RemoveAll(l => l.Quiet && (l.Text.Length == 0 || TooOld(l, nowMs)));
        }

        /// <summary>The decoder has begun again and numbers its stations afresh: none of these is being heard.</summary>
        public void AllQuiet() { foreach (var l in _lines) l.Quiet = true; }

        private static bool TooOld(Line l, double nowMs) => nowMs - l.LastLetterMs > (l.Text.Length < Few ? KeepFewMs : KeepMs);
        private static bool Sending(Line l, double nowMs) => !l.Quiet && l.Text.Length > 0 && nowMs - l.LastLetterMs < SendingMs;

        private static void Add(Line line, DeepCwCharacter c, double nowMs)
        {
            bool carriedOn = line.LastLetterAt == null;
            if (line.Text.Length > 0 && (c.SpaceBefore || carriedOn)) line.Text.Append(' ');
            line.Text.Append(c.Character);
            if (line.Text.Length > MostText) line.Text.Remove(0, line.Text.Length - MostText);

            // Within a word, one letter's end to the next is the gap of three
            // dits and the letter.
            if (!c.SpaceBefore && line.LastLetterAt is double last && c.StartSeconds > last
                && SlowSpacing.Lengths.TryGetValue(c.Character, out int length))
            {
                line.Dits.Enqueue((c.StartSeconds - last) / (length + 3));
                if (line.Dits.Count > SpeedFrom) line.Dits.Dequeue();
            }
            line.LastLetterAt = c.StartSeconds;
            line.LastLetterMs = nowMs;
            line.MakesSense = line.MakesSense || CwSense.Any(line.Text.ToString());
        }

        /// <param name="nowMs">The time now, if it is later than the last update.</param>
        public IReadOnlyList<CwStation> List(double? nowMs = null)
        {
            double now = Math.Max(_now, nowMs ?? _now);
            return _lines.Where(l => l.MakesSense && !(l.Quiet && TooOld(l, now))).OrderBy(l => l.ToneHz)
                         .Select(l => new CwStation(l.Id, l.ToneHz, l.SnrDb, Speed(l), l.Text.ToString(), l.Quiet, Sending(l, now))).ToArray();
        }

        private static int? Speed(Line line)
        {
            if (line.Dits.Count < 5) return null;
            double dit = line.Dits.Order().ElementAt(line.Dits.Count / 2);
            return (int)Math.Round(Math.Clamp(1.2 / dit, 5, 60));
        }
    }
}
