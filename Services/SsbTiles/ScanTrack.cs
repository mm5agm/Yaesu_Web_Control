namespace Yaesu_Web_Control.Services.SsbTiles
{
    // The arithmetic of an SSB Tiles scan, with no radio and no clock: the
    // service passes the time in. A scan moves the dial steadily at a rate in
    // Hz a second until Stop or an edge. Stop goes back a few seconds, because
    // an operator who works by switch hears the station a few seconds before
    // the click on Stop arrives (#332). Back goes 2 seconds further each time.
    public sealed class ScanTrack
    {
        // Seconds of history kept: enough for the longest Stop delay plus
        // several Back clicks.
        public const double KeepSeconds = 60;
        public const double BackStepSeconds = 2;

        private readonly List<(double T, long Hz)> _history = new();
        private double _exactHz;
        private double _stopT;
        private int _backN;

        public int Direction { get; private set; }
        public int RateHzPerSecond { get; private set; }
        public long LoHz { get; private set; }
        public long HiHz { get; private set; }
        public bool Running => Direction != 0;
        public bool CanGoBack => _history.Count > 0 && !Running;

        public void Start(double now, long fromHz, int direction, int rateHzPerSecond, long loHz, long hiHz)
        {
            Direction = Math.Sign(direction);
            RateHzPerSecond = rateHzPerSecond;
            LoHz = Math.Min(loHz, hiHz);
            HiHz = Math.Max(loHz, hiHz);
            _exactHz = Math.Clamp(fromHz, LoHz, HiHz);
            _history.Clear();
            _history.Add((now, (long)Math.Round(_exactHz)));
            _backN = 0;
        }

        // The next dial frequency, dt seconds after the last step, or null if
        // the scan has stopped. AtEdge is true when this step reached an edge;
        // the scan stops there and the frequency returned is the edge.
        public long? Step(double now, double dt, out bool atEdge)
        {
            atEdge = false;
            if (!Running) return null;
            _exactHz += Direction * RateHzPerSecond * dt;
            if (_exactHz >= HiHz || _exactHz <= LoHz)
            {
                _exactHz = _exactHz >= HiHz ? HiHz : LoHz;
                atEdge = true;
            }
            long hz = (long)Math.Round(_exactHz);
            _history.Add((now, hz));
            while (_history.Count > 1 && _history[0].T < now - KeepSeconds) _history.RemoveAt(0);
            if (atEdge)
            {
                Direction = 0;
                _stopT = now;
                _backN = 0;
            }
            return hz;
        }

        // Stop, going back backSeconds to where the dial was then.
        public long Stop(double now, double backSeconds)
        {
            Direction = 0;
            _stopT = now - Math.Max(0, backSeconds);
            _backN = 0;
            return At(_stopT);
        }

        // Each Back goes BackStepSeconds further back from the Stop. Null when
        // there has been no scan. AtStart is true when it has reached where the
        // scan began and can go no further.
        public long? Back(out bool atStart)
        {
            atStart = false;
            if (!CanGoBack) return null;
            _backN++;
            double t = _stopT - _backN * BackStepSeconds;
            atStart = t <= _history[0].T;
            return At(t);
        }

        // Seconds back from the Stop click to where Back now is.
        public double BackSeconds(double stopDelay) => stopDelay + _backN * BackStepSeconds;

        // Where the dial was at time t: the last step at or before t.
        public long At(double t)
        {
            if (_history.Count == 0) return (long)Math.Round(_exactHz);
            var k = _history[0];
            foreach (var h in _history)
            {
                if (h.T > t) break;
                k = h;
            }
            return k.Hz;
        }

        public void Forget()
        {
            Direction = 0;
            _history.Clear();
            _backN = 0;
        }
    }
}
