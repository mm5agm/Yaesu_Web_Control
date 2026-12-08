using System;
using System.Numerics;

namespace RadioWebControl.Core.Services.Spectrum
{
    /// <summary>Time-averages FFT power spectra with a time constant in seconds.</summary>
    /// <remarks>Averages power, not dB: a mean of dB reads noise about 2.5 dB low.</remarks>
    public sealed class SpectrumAverager
    {
        private float[]? _avg;
        private long _frames;
        private volatile bool _reset;

        /// <summary>Seconds. 0 keeps only the latest frame.</summary>
        public double TimeConstantSeconds { get; set; }

        public SpectrumAverager(double timeConstantSeconds = 0.1) => TimeConstantSeconds = timeConstantSeconds;

        /// <summary>Forget the history (safe to call from another thread; takes effect at the next Add).</summary>
        public void Reset() => _reset = true;

        /// <summary>Adds one frame's power; <paramref name="dtSeconds"/> is the hop, not the FFT length.</summary>
        public void Add(float[] power, double dtSeconds)
        {
            if (_reset || _avg is null || _avg.Length != power.Length)
            {
                _reset = false;
                _avg = new float[power.Length];
                _frames = 0;
            }
            double tau = TimeConstantSeconds;
            double wTime = tau <= 0 ? 1.0 : 1.0 - Math.Exp(-dtSeconds / tau);
            float w = (float)Math.Max(wTime, 1.0 / (_frames + 1));
            var avg = _avg;
            if (_frames == 0)
            {
                Array.Copy(power, avg, power.Length);
            }
            else
            {
                int i = 0, len = avg.Length;
                if (Vector.IsHardwareAccelerated && len >= Vector<float>.Count)
                {
                    int vCount = Vector<float>.Count;
                    var vW = new Vector<float>(w);
                    for (; i <= len - vCount; i += vCount)
                    {
                        var vAvg = new Vector<float>(avg, i);
                        var vPow = new Vector<float>(power, i);
                        (vAvg + vW * (vPow - vAvg)).CopyTo(avg, i);
                    }
                }
                for (; i < len; i++) avg[i] += w * (power[i] - avg[i]);
            }
            _frames++;
        }

        /// <summary>The average so far, or null before the first frame. The array is live: copy it to keep it.</summary>
        public float[]? Average => _avg;
    }
}
