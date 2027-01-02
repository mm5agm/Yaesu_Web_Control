namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// Keeps DeepCW's made-up letters off the screen.
    ///
    /// The model always answers with letters, but it also says how sure it is,
    /// and on noise it is not sure: about 0.2 to 0.5 a letter, against 0.9 and
    /// up on copy that is right. So letters are held until the last few average
    /// out as likely, then shown together with the ones held just before.
    ///
    /// The plan was to ask our own detector whether a tone was there. Measured
    /// on 2027-01-01, it reports no signal on Morse that DeepCW still reads
    /// (0 to -6 dB in 500 Hz), so that guard would have thrown away the very
    /// signals DeepCW is wanted for.
    ///
    /// It cannot catch a wrong letter the model is sure of.
    /// </summary>
    public sealed class DeepCwGuard
    {
        private const int    Window       = 6;
        private const double SpanSeconds  = 10.0;
        private const double OpenAt       = 0.60;
        private const double CloseAt      = 0.50;
        private const int    Few          = 3;     // one or two letters alone...
        private const double OpenAtFew    = 0.90;  // ...have to be near certain

        private readonly List<DeepCwCharacter> _recent = new();
        private readonly List<DeepCwCharacter> _held = new();
        private bool _open;

        /// <summary>Returns the characters that may be shown now, oldest first.</summary>
        public IReadOnlyList<DeepCwCharacter> Push(IReadOnlyList<DeepCwCharacter> characters)
        {
            if (characters.Count == 0) return Array.Empty<DeepCwCharacter>();

            var shown = new List<DeepCwCharacter>();
            foreach (var c in characters)
            {
                double oldest = c.EndSeconds - SpanSeconds;
                _held.RemoveAll(h => h.EndSeconds < oldest);
                _held.Add(c);
                _recent.Add(c);
                _recent.RemoveAll(r => r.EndSeconds < oldest);
                if (_recent.Count > Window) _recent.RemoveAt(0);

                double needed = _recent.Count < Few ? OpenAtFew : _open ? CloseAt : OpenAt;
                _open = _recent.Average(r => r.Probability) >= needed;
                if (!_open) continue;
                shown.AddRange(_held);
                _held.Clear();
            }
            return shown;
        }

        public void Reset()
        {
            _recent.Clear();
            _held.Clear();
            _open = false;
        }
    }
}
