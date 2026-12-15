namespace Yaesu_Web_Control.Services.Video
{
    /// <summary>
    /// Decides when slow JPEG reads mean the capture device has gone (unplug
    /// stall) rather than just being slow for a moment.
    ///
    /// The first read of a new capture graph is the device starting up, and
    /// some take about a second (Rick W2JAZ's 'USB3.0 Capture', 929-983 ms on
    /// five Starts out of six, 2026-12-07). That read is never counted. After
    /// it, the device is given up only after <see cref="GiveUpAfter"/> slow
    /// reads in a row, as the OpenCV path already does, so one late frame
    /// does not stop the Radio Display.
    /// </summary>
    internal sealed class VideoSlowReadWatch
    {
        private readonly int _slowMs;
        private bool _warmedUp;
        private int _streak;

        public VideoSlowReadWatch(int slowMs, int giveUpAfter)
        {
            _slowMs = slowMs;
            GiveUpAfter = giveUpAfter;
        }

        public int GiveUpAfter { get; }

        /// <summary>Slow reads in a row so far.</summary>
        public int Streak => _streak;

        /// <summary>
        /// Report how long one successful read took. Returns true when the
        /// device should be treated as unplugged.
        /// </summary>
        public bool Observe(long readMs)
        {
            if (!_warmedUp)
            {
                _warmedUp = true;
                return false;
            }

            if (readMs < _slowMs)
            {
                _streak = 0;
                return false;
            }

            _streak++;
            return _streak >= GiveUpAfter;
        }
    }
}
