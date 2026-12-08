using System;
using System.Numerics;

namespace RadioWebControl.Core.Services.Spectrum
{
    /// <summary>
    /// In-place radix-2 complex FFT on float arrays. One instance per length, one thread.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="Fft"/> because the CW decoder's bench scores depend on that one.
    /// </remarks>
    public sealed class FloatFft
    {
        // Per-stage contiguous twiddle tables: stage with butterfly half-width `half`
        // (half = 4, 8, ..., Size/2) occupies indices [half .. 2*half - 1].
        private readonly float[] _stageCos;
        private readonly float[] _stageSin;

        public int Size { get; }

        /// <summary>Where input sample i goes for <see cref="ForwardPermuted"/>.</summary>
        public int[] BitReverse { get; }

        public FloatFft(int size)
        {
            if (size < 2 || (size & (size - 1)) != 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Length must be a power of two, at least 2.");
            Size = size;
            _stageCos = new float[size];
            _stageSin = new float[size];
            for (int half = 4; half < size; half <<= 1)
            {
                double scale = Math.PI / half;   // 2*pi / (2*half)
                for (int k = 0; k < half; k++)
                {
                    double a = scale * k;
                    _stageCos[half + k] = (float)Math.Cos(a);
                    _stageSin[half + k] = (float)-Math.Sin(a);   // e^{-j...}: forward transform
                }
            }
            BitReverse = new int[size];
            int bits = 0;
            while ((1 << bits) < size) bits++;
            for (int i = 0; i < size; i++)
            {
                int r = 0, x = i;
                for (int b = 0; b < bits; b++) { r = (r << 1) | (x & 1); x >>= 1; }
                BitReverse[i] = r;
            }
        }

        /// <summary>Forward transform in natural order, unscaled.</summary>
        public void Forward(float[] re, float[] im)
        {
            Check(re, im);
            for (int i = 0; i < Size; i++)
            {
                int j = BitReverse[i];
                if (j > i)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }
            ForwardPermuted(re, im);
        }

        /// <summary>Forward transform of bit-reversed input; output in natural order.</summary>
        public void ForwardPermuted(float[] re, float[] im)
        {
            Check(re, im);
            int n = Size;

            // Stage size = 2 (half = 1, twiddle = 1)
            for (int a = 0; a < n; a += 2)
            {
                float xr = re[a + 1], xi = im[a + 1];
                re[a + 1] = re[a] - xr; im[a + 1] = im[a] - xi;
                re[a]    += xr;         im[a]    += xi;
            }
            if (n < 4) return;

            // Stage size = 4 (half = 2, twiddles = (1, 0) and (0, -1))
            for (int start = 0; start < n; start += 4)
            {
                int a0 = start, b0 = start + 2;
                float xr0 = re[b0], xi0 = im[b0];
                re[b0] = re[a0] - xr0; im[b0] = im[a0] - xi0;
                re[a0] += xr0;         im[a0] += xi0;

                int a1 = start + 1, b1 = start + 3;
                float xr1 = im[b1], xi1 = -re[b1];
                re[b1] = re[a1] - xr1; im[b1] = im[a1] - xi1;
                re[a1] += xr1;         im[a1] += xi1;
            }

            float[] stageCos = _stageCos, stageSin = _stageSin;
            int vCount = Vector<float>.Count;

            for (int size = 8; size <= n; size <<= 1)
            {
                int half = size >> 1;
                if (Vector.IsHardwareAccelerated && half >= vCount)
                {
                    for (int start = 0; start < n; start += size)
                    {
                        int a = start, b = start + half;
                        for (int k = 0; k < half; k += vCount)
                        {
                            var vRa = new Vector<float>(re, a + k);
                            var vIa = new Vector<float>(im, a + k);
                            var vRb = new Vector<float>(re, b + k);
                            var vIb = new Vector<float>(im, b + k);
                            var vWr = new Vector<float>(stageCos, half + k);
                            var vWi = new Vector<float>(stageSin, half + k);
                            var vXr = vRb * vWr - vIb * vWi;
                            var vXi = vRb * vWi + vIb * vWr;
                            (vRa - vXr).CopyTo(re, b + k);
                            (vIa - vXi).CopyTo(im, b + k);
                            (vRa + vXr).CopyTo(re, a + k);
                            (vIa + vXi).CopyTo(im, a + k);
                        }
                    }
                }
                else
                {
                    for (int start = 0; start < n; start += size)
                    {
                        int a = start, b = start + half;
                        for (int k = 0; k < half; k++)
                        {
                            float wr = stageCos[half + k], wi = stageSin[half + k];
                            float rb = re[b + k], ib = im[b + k];
                            float xr = rb * wr - ib * wi;
                            float xi = rb * wi + ib * wr;
                            re[b + k] = re[a + k] - xr; im[b + k] = im[a + k] - xi;
                            re[a + k] += xr;            im[a + k] += xi;
                        }
                    }
                }
            }
        }

        private void Check(float[] re, float[] im)
        {
            if (re.Length != Size || im.Length != Size)
                throw new ArgumentException($"Arrays must have length {Size}.");
        }
    }
}
