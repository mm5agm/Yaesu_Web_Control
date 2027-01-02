using System.Numerics.Tensors;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RadioWebControl.DeepCw
{
    /// <summary>A letter from one of the stations, in seconds since the last restart.</summary>
    internal readonly record struct StationLetter(int Station, DeepCwCharacter Letter);

    /// <summary>A station being followed: where it is now and how strong.</summary>
    internal readonly record struct StationTone(int Station, double ToneHz, double SnrDb);

    /// <summary>The part of the decoder its thread uses, so tests can stand in for it.</summary>
    internal interface IDeepCwStations : IDisposable
    {
        /// <summary>The most stations to follow at once. Lowering it drops the weakest.</summary>
        int Max { get; set; }
        IReadOnlyList<StationTone> Stations { get; }
        IReadOnlyList<StationLetter> Process(ReadOnlySpan<float> samples);
        /// <summary>Forget everything heard, as when the radio is tuned elsewhere.</summary>
        void Restart();
    }

    /// <summary>
    /// Finds every Morse station in the receiver's passband and runs the DeepCW
    /// model on each.
    ///
    /// The model was trained on one station in a quiet passband, so each is
    /// shown to it alone: the few tones around the station, put in the middle
    /// of made-up receiver hiss of the same strength as the real noise. One
    /// set of tones serves every station, so a station costs one run of the
    /// model each second, or every other second when there are many.
    ///
    /// Measured on 2027-01-02 on made-up bands of 10 and 20 stations: every
    /// callsign read from about 6 dB up, and about half of one PC core.
    /// A strong station's key clicks and harmonics go on and off with it, which
    /// is how most are told from stations. Not all are.
    ///
    /// Not thread-safe, and it runs the model: never call it on an audio callback.
    /// </summary>
    internal sealed class DeepCwStations : IDeepCwStations
    {
        public const int MostStations = 24;

        // Tones 12.5 Hz apart, looked at every 15 ms, as the model's own are.
        private const double BinHz          = 12.5;
        private const double FrameSeconds   = 0.015;
        private const double LowestHz       = 200, HighestHz = 3400;
        private const int    KeepFrames     = 900;     // 13.5 s: the model's longest look
        private const int    SearchFrames   = 400;     // 6 s to find a station in
        private const int    FirstLook      = 134, LookEvery = 66;
        private const int    GoneAfter      = 1000;    // 15 s unheard
        private const int    AlternateAbove = 6;       // stations
        private const int    HissFrames     = 2000;

        private const double MinSnrDb       = 7;
        private const double MinApartHz     = 50;
        private const double MinKeyedDb     = 9;       // on against off; a steady carrier has none
        private const int    BinsEachSide   = 4;

        private sealed class Station
        {
            public int Id, Bin, StartFrame, LastSeen, EchoLooks;
            public double Hz, SnrDb;
            public float Noise;
            public float[] Keying = [];
            public required PosteriorStitcher Stitcher;
            public readonly SlowSpacing Spacing = new();
            public readonly DeepCwGuard Guard = new();
        }

        private readonly DeepCwMetadata _meta;
        private readonly InferenceSession _session;
        private readonly Decimator _decimator;
        private readonly double _hop;
        private readonly int _window, _bins;
        private readonly float[] _cos, _sin;           // windowed, bins x window
        private readonly float[] _hiss;                // HissFrames x model bins, of unit strength

        private readonly List<float> _audio = new();
        private double _next;                          // where in _audio the next frame starts
        private readonly List<float[]> _frames = new();
        private int _frameBase, _nextLook = FirstLook, _looks, _ids;
        private readonly List<Station> _stations = new();

        public DeepCwStations(string modelPath, int sampleRate)
        {
            _meta = DeepCwMetadata.Load(modelPath + ".json");
            using var options = new SessionOptions { IntraOpNumThreads = 1, InterOpNumThreads = 1 };
            _session = new InferenceSession(modelPath, options);

            _decimator = new Decimator(sampleRate);
            double rate = _decimator.OutputRate;
            _window = (int)Math.Round(rate * _meta.FftLength / _meta.SampleRate);
            _hop    = rate * _meta.HopLength / _meta.SampleRate;
            _bins   = (int)(HighestHz / BinHz) + 8;
            _cos = new float[_bins * _window];
            _sin = new float[_bins * _window];
            for (int b = 0; b < _bins; b++)
                for (int i = 0; i < _window; i++)
                {
                    double w = Hann(i, _window), a = 2 * Math.PI * b * BinHz * i / rate;
                    _cos[b * _window + i] = (float)(w * Math.Cos(a));
                    _sin[b * _window + i] = (float)(w * Math.Sin(a));
                }
            _hiss = MakeHiss(_meta);
        }

        public int Max { get; set; } = MostStations;

        public IReadOnlyList<StationTone> Stations
            => _stations.Select(s => new StationTone(s.Id, s.Hz, s.SnrDb)).ToArray();

        public void Restart()
        {
            _decimator.Reset();
            _audio.Clear();
            _next = 0;
            _frames.Clear();
            _frameBase = 0;
            _nextLook = FirstLook;
            _stations.Clear();                         // ids are never used twice
        }

        public IReadOnlyList<StationLetter> Process(ReadOnlySpan<float> samples)
        {
            _decimator.Process(samples, _audio);
            List<StationLetter>? letters = null;
            var audio = CollectionsMarshal.AsSpan(_audio);
            for (; (int)_next + _window <= audio.Length; _next += _hop)
            {
                var part = audio.Slice((int)_next, _window);
                var tones = new float[_bins];
                for (int b = 0; b < _bins; b++)
                {
                    float re = TensorPrimitives.Dot(part, _cos.AsSpan(b * _window, _window));
                    float im = TensorPrimitives.Dot(part, _sin.AsSpan(b * _window, _window));
                    tones[b] = MathF.Sqrt(re * re + im * im) + 1e-9f;
                }
                _frames.Add(tones);
                if (_frameBase + _frames.Count < _nextLook) continue;
                _nextLook += LookEvery;
                Look(letters ??= new());
                int spare = _frames.Count - KeepFrames;
                if (spare > 0) { _frames.RemoveRange(0, spare); _frameBase += spare; }
            }
            int used = Math.Min((int)_next, _audio.Count);
            _audio.RemoveRange(0, used);
            _next -= used;
            return letters ?? (IReadOnlyList<StationLetter>)Array.Empty<StationLetter>();
        }

        public void Dispose() => _session.Dispose();

        private int End => _frameBase + _frames.Count;

        private void Look(List<StationLetter> letters)
        {
            Find();
            _looks++;
            foreach (var s in _stations)
                if (_stations.Count <= AlternateAbove || ((s.Id + _looks) & 1) == 0) Read(s, false, letters);
            foreach (var s in _stations.Where(s => End - s.LastSeen > GoneAfter).ToArray())
            {
                Read(s, true, letters);
                _stations.Remove(s);
            }
        }

        // ── Finding them ─────────────────────────────────────────────────────

        private void Find()
        {
            int n = Math.Min(_frames.Count, SearchFrames), from = _frames.Count - n;

            // Each tone with its key up, and with it down.
            float[] up = new float[_bins], down = new float[_bins], column = new float[n];
            for (int b = 0; b < _bins; b++)
            {
                for (int f = 0; f < n; f++) column[f] = _frames[from + f][b];
                Array.Sort(column);
                up[b]   = column[n / 4] / 0.7585f;     // the quarter point of hiss, to its strength
                down[b] = column[(int)(n * 0.92)];
            }
            var noise = new float[_bins];
            for (int b = 0; b < _bins; b++)
            {
                var around = up[Math.Max(0, b - 10)..Math.Min(_bins, b + 11)];
                Array.Sort(around);
                noise[b] = Math.Max(around[around.Length * 2 / 5], 1e-7f);
            }

            var peaks = new List<(int Bin, double Hz, double Db)>();
            for (int b = (int)(LowestHz / BinHz); b <= (int)(HighestHz / BinHz); b++)
            {
                if (down[b] < down[b - 1] || down[b] <= down[b + 1]) continue;
                double db = 20 * Math.Log10(down[b] / (noise[b] * 2.25));   // 2.25: where hiss alone would be
                if (db < MinSnrDb - 3 || 20 * Math.Log10(down[b] / up[b]) < MinKeyedDb) continue;
                double l = Math.Log(down[b - 1]), c = Math.Log(down[b]), r = Math.Log(down[b + 1]);
                peaks.Add((b, (b + Math.Clamp((l - r) / (2 * (l - 2 * c + r) - 1e-9), -0.5, 0.5)) * BinHz, db));
            }

            int end = End;
            foreach (var p in peaks.OrderByDescending(p => p.Db))
            {
                var known = _stations.Where(s => Math.Abs(s.Hz - p.Hz) < MinApartHz * 0.6).MinBy(s => Math.Abs(s.Hz - p.Hz));
                if (known != null)
                {
                    if (known.LastSeen == end) continue;
                    known.LastSeen = end;
                    known.Hz      += 0.3 * (p.Hz - known.Hz);
                    known.SnrDb    = p.Db;
                    known.Bin      = (int)Math.Round(known.Hz / BinHz);
                    known.Keying   = Keying(known.Bin, from, n);
                    continue;
                }
                if (p.Db < MinSnrDb || _stations.Count >= Max || _stations.Any(s => Math.Abs(s.Hz - p.Hz) < MinApartHz)) continue;
                var keying = Keying(p.Bin, from, n);
                if (_stations.Any(s => IsEcho(s, p.Hz, p.Db, keying))) continue;
                int start = Math.Max(_frameBase, end - SearchFrames);
                _stations.Add(new Station
                {
                    Id = ++_ids, Hz = p.Hz, SnrDb = p.Db, Bin = p.Bin, LastSeen = end, Keying = keying,
                    StartFrame = start + (start & 1),
                    Stitcher = new PosteriorStitcher(_meta),
                });
            }

            foreach (var s in _stations)
            {
                s.Noise = noise[s.Bin];
                s.EchoLooks = _stations.Any(o => o != s && IsEcho(o, s.Hz, s.SnrDb, s.Keying)) ? s.EchoLooks + 1 : 0;
            }
            _stations.RemoveAll(s => s.EchoLooks >= 2);
            while (_stations.Count > Max) _stations.Remove(_stations.MinBy(s => s.SnrDb)!);
        }

        // Only a much stronger station's key clicks, skirts or harmonics?
        private static bool IsEcho(Station strong, double hz, double db, float[] keying)
        {
            if (strong.SnrDb < db + 6 || strong.Keying.Length != keying.Length) return false;
            double times = Math.Round(hz / strong.Hz);
            bool harmonic = times >= 2 && Math.Abs(hz - times * strong.Hz) < 15;
            bool beside   = Math.Abs(hz - strong.Hz) < 200 && strong.SnrDb > db + 12;
            return Alike(strong.Keying, keying) > (harmonic || beside ? 0.45 : 0.75);
        }

        private float[] Keying(int bin, int from, int n)
        {
            var k = new float[n];
            for (int f = 0; f < n; f++) k[f] = MathF.Log(_frames[from + f][bin]);
            return k;
        }

        private static double Alike(float[] a, float[] b)
        {
            double ma = a.Average(), mb = b.Average(), ab = 0, aa = 0, bb = 0;
            for (int i = 0; i < a.Length; i++)
            {
                double x = a[i] - ma, y = b[i] - mb;
                ab += x * y; aa += x * x; bb += y * y;
            }
            return ab / Math.Sqrt(aa * bb + 1e-12);
        }

        // ── Reading one ──────────────────────────────────────────────────────

        private void Read(Station s, bool final, List<StationLetter> letters)
        {
            var stitcher = s.Stitcher;
            int available = (End - s.StartFrame) / 2;      // the model answers every second frame
            int start = Math.Max(final ? stitcher.ContextStartFrame : stitcher.WindowStartFrame(available * stitcher.Hop),
                                 (int)Math.Ceiling((_frameBase - s.StartFrame) / 2.0));
            int frames = (available - start) * 2;
            if (frames >= 40)
            {
                var input = InputFor(s, s.StartFrame + start * 2, frames);
                var tensor = new DenseTensor<float>(input, new[] { 1, 1, frames, _meta.Bins });
                using var results = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(_meta.InputName, tensor) },
                                                 new[] { _meta.OutputName });
                stitcher.AddWindow(start, results[0].AsEnumerable<float>().ToArray(), final);
            }
            else if (final) stitcher.AddWindow(start, default, true);
            else return;

            var read = new List<DeepCwCharacter>();
            stitcher.Take(final, read);
            s.Spacing.Fix(read);
            double offset = s.StartFrame * FrameSeconds;
            foreach (var c in s.Guard.Push(read))
                letters.Add(new StationLetter(s.Id, c with { StartSeconds = c.StartSeconds + offset, EndSeconds = c.EndSeconds + offset }));
        }

        // The station's own tones in the middle of hiss as strong as its noise.
        private float[] InputFor(Station s, int first, int frames)
        {
            int bins = _meta.Bins, middle = bins / 2, left = BinsEachSide, right = BinsEachSide;
            foreach (var o in _stations)                   // share the gap with a close neighbour
            {
                int apart = o.Bin - s.Bin;
                if (o == s || Math.Abs(apart) >= 9) continue;
                if (apart > 0) right = Math.Min(right, Math.Max(1, apart / 2));
                else           left  = Math.Min(left,  Math.Max(1, -apart / 2));
            }

            var input = new float[frames * bins];
            for (int f = 0; f < frames; f++)
            {
                var row = input.AsSpan(f * bins, bins);
                TensorPrimitives.Multiply(_hiss.AsSpan((first + f) % HissFrames * bins, bins), s.Noise, row);
                var tones = _frames[first + f - _frameBase];
                for (int d = -left; d <= right; d++)
                    if (s.Bin + d >= 0 && s.Bin + d < _bins) row[middle + d] = tones[s.Bin + d];
            }
            var sorted = (float[])input.Clone();
            Array.Sort(sorted);
            double q = _meta.NoiseQuantile;
            double noise = Math.Max(1e-9, Math.Max(sorted[(int)(q * (sorted.Length - 1))] / Math.Sqrt(-2 * Math.Log(1 - q)),
                                                   sorted[^1] * 1e-3));
            for (int i = 0; i < input.Length; i++) input[i] = MathF.Log(1 + input[i] / (float)noise);
            return input;
        }

        // Receiver hiss as the model's own tones would show it, the same every time.
        private static float[] MakeHiss(DeepCwMetadata m)
        {
            int n = m.FftLength;
            var random = new Random(1);
            var audio = new float[HissFrames * m.HopLength + n];
            for (int i = 0; i < audio.Length; i++)
                audio[i] = (float)(Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));

            var hiss = new float[HissFrames * m.Bins];
            float[] cos = new float[n], sin = new float[n];
            double power = 0;
            for (int b = 0; b < m.Bins; b++)
            {
                for (int i = 0; i < n; i++)
                {
                    double a = 2 * Math.PI * ((b + m.FirstBin) * i % n) / n;
                    cos[i] = (float)(Hann(i, n) * Math.Cos(a));
                    sin[i] = (float)(Hann(i, n) * Math.Sin(a));
                }
                for (int f = 0; f < HissFrames; f++)
                {
                    var part = audio.AsSpan(f * m.HopLength, n);
                    float re = TensorPrimitives.Dot(part, cos), im = TensorPrimitives.Dot(part, sin);
                    power += re * re + im * im;
                    hiss[f * m.Bins + b] = MathF.Sqrt(re * re + im * im);
                }
            }
            TensorPrimitives.Divide(hiss, (float)Math.Sqrt(power / hiss.Length / 2), hiss);
            return hiss;
        }

        private static double Hann(int i, int n) => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n);

        /// <summary>
        /// Takes audio down to about 8 kHz, which is all the passband needs and
        /// a sixth of the work at 48 kHz.
        /// </summary>
        private sealed class Decimator
        {
            private readonly int _step;
            private readonly float[] _taps;
            private readonly List<float> _in = new();

            public Decimator(int rate)
            {
                _step = Math.Max(1, rate / 8000);
                OutputRate = (double)rate / _step;
                int n = _step == 1 ? 1 : 24 * _step + 1;
                _taps = new float[n];
                double sum = 0;
                for (int i = 0; i < n; i++)
                {
                    double x = i - (n - 1) / 2.0, w = n == 1 ? 1 : 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (n - 1));
                    double t = Math.PI * x / _step;
                    sum += _taps[i] = (float)(w * (x == 0 ? 1 : Math.Sin(t) / t));
                }
                for (int i = 0; i < n; i++) _taps[i] /= (float)sum;
            }

            public double OutputRate { get; }

            public void Reset() => _in.Clear();

            public void Process(ReadOnlySpan<float> samples, List<float> output)
            {
                if (_step == 1) { output.AddRange(samples); return; }
                _in.AddRange(samples);
                var all = CollectionsMarshal.AsSpan(_in);
                int at = 0;
                for (; at + _taps.Length <= all.Length; at += _step)
                    output.Add(TensorPrimitives.Dot(all.Slice(at, _taps.Length), _taps));
                _in.RemoveRange(0, at);
            }
        }
    }
}
