using System.Text;
using System.Text.RegularExpressions;
using RadioWebControl.Core.Services.Cw;
using RadioWebControl.DeepCw;

namespace CwCompare;

/// <summary>A piece of text and the moment it would have appeared.</summary>
internal sealed record Piece(double T, string S);

/// <summary>Both decoders on the same audio, in the 10 ms frames the apps use.</summary>
internal sealed class Comparison : IDisposable
{
    private readonly CwDecoderEngine _ours;
    private readonly DeepCwDecoder _deep;
    private readonly DeepCwGuard _guard = new();
    private readonly object _gate = new();
    private long _samples;

    public List<Piece> Ours { get; } = new();
    public List<Piece> Deep { get; } = new();
    public List<Piece> DeepUnguarded { get; } = new();

    public Comparison(string model, double pitchHz)
    {
        _ours = new CwDecoderEngine(new CwDecoderOptions { InputSampleRate = AudioFile.Rate, PitchHz = pitchHz });
        _deep = new DeepCwDecoder(model, AudioFile.Rate, pitchHz);
    }

    public void Push(ReadOnlySpan<float> audio)
    {
        const int frame = AudioFile.Rate / 100;
        for (int i = 0; i < audio.Length; i += frame)
        {
            var part = audio.Slice(i, Math.Min(frame, audio.Length - i));
            _samples += part.Length;
            Add(_ours.ProcessFrame(part), _deep.Process(part));
        }
    }

    public void Finish() => Add(_ours.Flush(), _deep.Flush());

    public object Since(int ours, int deep, int raw)
    {
        lock (_gate)
            return new { ours = Ours.Skip(ours).ToArray(), deep = Deep.Skip(deep).ToArray(), raw = DeepUnguarded.Skip(raw).ToArray() };
    }

    private void Add(string ours, IReadOnlyList<DeepCwCharacter> raw)
    {
        if (ours.Length == 0 && raw.Count == 0) return;
        double t = Math.Round((double)_samples / AudioFile.Rate, 2);
        var shown = _guard.Push(raw);
        lock (_gate)
        {
            if (ours.Length > 0) Ours.Add(new Piece(t, ours));
            if (shown.Count > 0) Deep.Add(new Piece(t, Text(shown)));
            if (raw.Count > 0) DeepUnguarded.Add(new Piece(t, Text(raw)));
        }
    }

    private static string Text(IEnumerable<DeepCwCharacter> characters)
    {
        var sb = new StringBuilder();
        foreach (var c in characters) { if (c.SpaceBefore) sb.Append(' '); sb.Append(c.Character); }
        return sb.ToString();
    }

    public void Dispose() => _deep.Dispose();

    /// <summary>
    /// Letters right, as a percentage of those sent. Missed, wrong and extra
    /// letters all count against it; spaces and BT, AR and the like do not.
    /// </summary>
    public static double Score(string sent, IEnumerable<Piece> read)
    {
        string a = Plain(sent), b = Plain(string.Concat(read.Select(p => p.S)));
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = Math.Min(diagonal + (a[i - 1] == b[j - 1] ? 0 : 1), Math.Min(row[j], row[j - 1]) + 1);
                diagonal = row[j];
                row[j] = cost;
            }
        }
        return Math.Max(0.0, 100.0 * (1.0 - row[b.Length] / (double)Math.Max(1, a.Length)));
    }

    /// <summary>
    /// Whole words right, as a percentage of those sent: every letter of the
    /// word and the space at each end. This is what a callsign needs.
    /// </summary>
    public static double WordScore(string sent, IEnumerable<Piece> read)
    {
        string[] a = Words(sent), b = Words(string.Concat(read.Select(p => p.S)));
        var best = new int[a.Length + 1, b.Length + 1];
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                best[i, j] = a[i - 1] == b[j - 1] ? best[i - 1, j - 1] + 1 : Math.Max(best[i - 1, j], best[i, j - 1]);
        return 100.0 * best[a.Length, b.Length] / Math.Max(1, a.Length);
    }

    private static string[] Words(string s)
        => Regex.Replace(Regex.Replace(s.ToUpperInvariant(), "<[^>]*>|\\b(BT|AR|SK)\\b", " "), "[^A-Z0-9/? \\s]", "")
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static string Plain(string s)
    {
        s = Regex.Replace(s.ToUpperInvariant(), "<[^>]*>", " ");
        s = Regex.Replace(s, @"\b(BT|AR|SK)\b", " ");
        return Regex.Replace(s, "[^A-Z0-9/?]", "");
    }
}
