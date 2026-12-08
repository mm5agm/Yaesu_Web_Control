using System;

namespace RadioWebControl.Core.Services.Spectrum
{
    /// <summary>Window applied to the samples before an FFT.</summary>
    public enum SpectrumWindowKind
    {
        /// <summary>Hann. The default: 1.5 bins wide, -31 dB first side lobe.</summary>
        Hann = 0,
        /// <summary>Hamming. A little narrower than Hann, -43 dB side lobes that do not fall away.</summary>
        Hamming = 1,
        /// <summary>4-term Blackman-Harris: 2.0 bins wide, side lobes below -92 dB.</summary>
        BlackmanHarris = 2,
    }

    public static class SpectrumWindow
    {
        /// <summary>Symmetric window scaled to a coherent gain of 0.5, so a tone reads the same in every window.</summary>
        public static float[] Create(SpectrumWindowKind kind, int size)
        {
            if (size < 2) throw new ArgumentOutOfRangeException(nameof(size));
            var w = new double[size];
            double sum = 0, hannSum = 0;
            for (int i = 0; i < size; i++)
            {
                double x = 2.0 * Math.PI * i / (size - 1);
                w[i] = kind switch
                {
                    SpectrumWindowKind.Hann           => 0.5 - 0.5 * Math.Cos(x),
                    SpectrumWindowKind.Hamming        => 0.54 - 0.46 * Math.Cos(x),
                    SpectrumWindowKind.BlackmanHarris =>
                        0.35875 - 0.48829 * Math.Cos(x) + 0.14128 * Math.Cos(2 * x) - 0.01168 * Math.Cos(3 * x),
                    _ => throw new ArgumentOutOfRangeException(nameof(kind)),
                };
                sum += w[i];
                hannSum += 0.5 - 0.5 * Math.Cos(x);
            }
            double scale = hannSum / sum;
            var result = new float[size];
            for (int i = 0; i < size; i++) result[i] = (float)(w[i] * scale);
            return result;
        }
    }
}
