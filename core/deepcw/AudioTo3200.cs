namespace RadioWebControl.DeepCw
{
    /// <summary>
    /// Brings the apps' audio (any whole multiple of 1600 Hz, normally 48 kHz)
    /// down to the 3200 Hz the model was trained on, filtering first so nothing
    /// above 1600 Hz folds back onto the CW. When the operator's pitch is near
    /// the edge of the 400-1200 Hz the model looks at, or outside it, the audio
    /// is also moved so the pitch lands in the middle.
    /// </summary>
    internal sealed class AudioTo3200
    {
        public const int OutputRate = 3200;
        private const double Centre = 800.0;

        private readonly int _up, _down;
        private readonly float[] _taps;          // designed at inputRate * _up
        private readonly float[] _ring;
        private int _ringPos;
        private int _phase;

        private readonly bool _shift;
        private readonly double _downStep, _upStep;
        private double _downPhase, _upPhase;
        private readonly float[] _shiftTaps = Array.Empty<float>();
        private readonly float[] _iRing = Array.Empty<float>(), _qRing = Array.Empty<float>();
        private int _iqPos;

        public AudioTo3200(int inputRate, double pitchHz)
        {
            if (inputRate < OutputRate) throw new ArgumentOutOfRangeException(nameof(inputRate));
            int g = Gcd(inputRate, OutputRate);
            _up   = OutputRate / g;
            _down = inputRate / g;
            if (_up > 32) throw new ArgumentException($"cannot resample {inputRate} Hz audio simply", nameof(inputRate));

            // Passes the model's band (to 1200 Hz) flat, well down by 2000 Hz,
            // which is where folding would first reach 1200 Hz.
            double designRate = (double)inputRate * _up;
            _taps = LowPass(1600.0 / designRate, (int)(designRate / 800.0 * 5.5) | 1, _up);
            _ring = new float[(_taps.Length + _up - 1) / _up];

            _shift = pitchHz < 500.0 || pitchHz > 1100.0;
            if (_shift)
            {
                _downStep  = 2.0 * Math.PI * pitchHz / OutputRate;
                _upStep    = 2.0 * Math.PI * Centre  / OutputRate;
                _shiftTaps = LowPass(300.0 / OutputRate, 65, 1);
                _iRing     = new float[_shiftTaps.Length];
                _qRing     = new float[_shiftTaps.Length];
            }
        }

        public void Process(ReadOnlySpan<float> input, List<float> output)
        {
            foreach (float x in input)
            {
                _ring[_ringPos] = x;
                int newest = _ringPos;
                _ringPos = (_ringPos + 1) % _ring.Length;

                for (; _phase < _up; _phase += _down)
                {
                    double sum = 0;
                    int at = newest;
                    for (int t = _phase; t < _taps.Length; t += _up)
                    {
                        sum += _taps[t] * _ring[at];
                        if (--at < 0) at = _ring.Length - 1;
                    }
                    output.Add(_shift ? Shift((float)sum) : (float)sum);
                }
                _phase -= _up;
            }
        }

        // Down to zero, filter to one side, back up to the centre of the band.
        private float Shift(float x)
        {
            _iRing[_iqPos] = (float)(x * Math.Cos(_downPhase));
            _qRing[_iqPos] = (float)(-x * Math.Sin(_downPhase));
            _downPhase = (_downPhase + _downStep) % (2.0 * Math.PI);

            double i = 0, q = 0;
            int at = _iqPos;
            foreach (float tap in _shiftTaps)
            {
                i += tap * _iRing[at];
                q += tap * _qRing[at];
                if (--at < 0) at = _iRing.Length - 1;
            }
            _iqPos = (_iqPos + 1) % _iRing.Length;

            double y = 2.0 * (i * Math.Cos(_upPhase) - q * Math.Sin(_upPhase));
            _upPhase = (_upPhase + _upStep) % (2.0 * Math.PI);
            return (float)y;
        }

        // Blackman-windowed sinc. cutoff is a fraction of the sample rate.
        private static float[] LowPass(double cutoff, int length, double gain)
        {
            var h = new double[length];
            double mid = (length - 1) / 2.0, sum = 0;
            for (int n = 0; n < length; n++)
            {
                double x = n - mid;
                double sinc = Math.Abs(x) < 1e-9 ? 2.0 * cutoff : Math.Sin(2.0 * Math.PI * cutoff * x) / (Math.PI * x);
                double w = 0.42 - 0.5 * Math.Cos(2.0 * Math.PI * n / (length - 1)) + 0.08 * Math.Cos(4.0 * Math.PI * n / (length - 1));
                sum += h[n] = sinc * w;
            }
            return Array.ConvertAll(h, v => (float)(v / sum * gain));
        }

        private static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
    }
}
