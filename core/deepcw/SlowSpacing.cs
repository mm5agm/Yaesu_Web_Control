namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// Takes out the spaces DeepCW puts inside words on slow Morse.
    ///
    /// At about 12 wpm and below the model reads the letters but takes the gaps
    /// between them for spaces ("AA 9 Z Z Z"), so callsigns fall apart. It also
    /// says when it heard each letter, at the letter's end. From one to the next is the gap
    /// plus the length of the second letter, which Morse fixes, so the last few
    /// letters give the speed and the usual gap between letters. A gap between
    /// words is 7/3 of that, whether or not the letters are sent faster than
    /// their spacing, as learners' Morse is.
    ///
    /// Whole words right, measured on 2027-01-01 with the letters all right
    /// already: 70 to 94 % at 8 wpm, and 16 to 92 % on ARRL's 5 wpm practice.
    /// It only removes spaces. With long gaps the model also leaves some out,
    /// which this does not mend. Very uneven sending it mostly leaves alone, and
    /// the first six letters always: it has nothing to judge them by.
    /// </summary>
    internal sealed class SlowSpacing
    {
        private const int    Fewest = 6, Most = 20;    // letters to judge by
        private const double LongestSeconds = 12.0;    // longer is a pause, not a gap
        private const double ShortestGap    = 0.25;    // seconds; quicker sending needs no help
        private const double WordGap   = 7.0 / 3.0;    // all three in letter gaps
        private const double NotAWord  = 1.55;
        private const double NoFit     = 1 / 1.5;
        private const double GoodFit   = 0.30;
        private const double StretchedPenalty = 0.04;  // ordinary spacing is likelier

        private static readonly double[] Dits = Enumerable.Range(0, 32).Select(i => 0.0424 * Math.Pow(1.06, i)).ToArray();
        private static readonly double[] GapsInDits = { 3, 3.6, 4.3, 5.2, 6.2, 7.5, 9, 11 };

        /// <summary>How long each letter is in dits, without the gap after it.</summary>
        internal static readonly Dictionary<char, int> Lengths = new[]
        {
            "A.-", "B-...", "C-.-.", "D-..", "E.", "F..-.", "G--.", "H....", "I..", "J.---", "K-.-", "L.-..", "M--",
            "N-.", "O---", "P.--.", "Q--.-", "R.-.", "S...", "T-", "U..-", "V...-", "W.--", "X-..-", "Y-.--", "Z--..",
            "0-----", "1.----", "2..---", "3...--", "4....-", "5.....", "6-....", "7--...", "8---..", "9----.",
            "/-..-.", "?..--..", "..-.-.-", ",--..--",
        }.ToDictionary(m => m[0], m => m[1..].Sum(e => e == '.' ? 1 : 3) + m.Length - 2);

        private readonly record struct Step(double Seconds, int Length, bool Space);

        private readonly List<Step> _recent = new();
        private double? _previous;

        /// <summary>Look at newly read characters, in order, and correct them in place.</summary>
        public void Fix(List<DeepCwCharacter> characters)
        {
            for (int i = 0; i < characters.Count; i++)
            {
                var c = characters[i];
                double? seconds = c.StartSeconds - _previous;
                _previous = c.StartSeconds;
                if (seconds is not double s || s > LongestSeconds || !Lengths.TryGetValue(c.Character, out int length)) continue;

                _recent.Add(new Step(s, length, c.SpaceBefore));
                if (_recent.Count > Most) _recent.RemoveAt(0);
                if (c.SpaceBefore && Fit() is var (dit, gap) && (s - length * dit) / gap < NotAWord)
                    characters[i] = c with { SpaceBefore = false };
            }
        }

        // The dit and the gap between letters, in seconds, that best explain the
        // recent letters. Null if the sending is not slow or nothing explains them.
        private (double Dit, double Gap)? Fit()
        {
            if (_recent.Count < Fewest) return null;
            double best = double.MaxValue, bestDit = 0, bestGap = 0;
            foreach (double dit in Dits)
                foreach (double dits in GapsInDits)
                {
                    double gap = dit * dits, error = dits > 3 ? StretchedPenalty : 0;
                    foreach (var r in _recent) error += Error(r, dit, gap) / _recent.Count;
                    // On a near tie the longer gap, which makes them letter gaps.
                    if (error < best || (error < best + 0.01 && gap > bestGap))
                        (best, bestDit, bestGap) = (Math.Min(error, best), dit, gap);
                }
            return best <= GoodFit && bestGap >= ShortestGap ? (bestDit, bestGap) : null;
        }

        private static double Error(Step step, double dit, double letterGap)
        {
            double gap = (step.Seconds - step.Length * dit) / letterGap;
            double off = Math.Abs(gap - 1);
            if (step.Space) off = Math.Min(off, Math.Abs(gap - WordGap));
            return Math.Min(1.0, off / NoFit);
        }
    }
}
