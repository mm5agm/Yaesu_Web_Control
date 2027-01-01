using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using CwCompare;
using NAudio.Wave;

// The CW Reader's decoder and DeepCW side by side.
//
//   CwCompare                       a page in the browser
//   CwCompare score file [file...]  a table, with the sent text if there is one
//   CwCompare score --noise -4 ...  the same with hiss added
//
// It only listens: to a recording, or to a sound input. It opens no COM port
// and plays nothing into a radio.

string bench = FindBench();
string model = Path.Combine(bench, "deepcw", "model.onnx");
if (!File.Exists(model))
{
    Console.Error.WriteLine($"The DeepCW model is missing. Put model.onnx and model.onnx.json in {Path.GetDirectoryName(model)}");
    return 1;
}

if (args.Length > 0 && args[0] == "score") return ScoreFiles(args[1..]);

var files = Directory.EnumerateFiles(bench, "*.wav", SearchOption.AllDirectories)
    .Select(f => Path.GetRelativePath(bench, f).Replace('\\', '/')).OrderBy(f => f).ToArray();
var gate = new object();
byte[]? playing = null;
Comparison? live = null;
WaveInEvent? input = null;
Channel<float[]>? queue = null;
string? liveError = null;

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
var app = builder.Build();
const string Url = "http://127.0.0.1:5099";
app.Urls.Add(Url);

app.MapGet("/", () => Results.Stream(typeof(Comparison).Assembly.GetManifestResourceStream("page.html")!, "text/html; charset=utf-8"));

app.MapGet("/choices", () => new
{
    files,
    devices = Enumerable.Range(0, WaveInEvent.DeviceCount).Select(i => WaveInEvent.GetCapabilities(i).ProductName),
});

app.MapGet("/file", (string name, double? pitch, double? noise) =>
{
    if (!files.Contains(name)) return Results.NotFound();
    string path = Path.Combine(bench, name);
    var audio = AudioFile.Read(path);
    double tone = pitch ?? AudioFile.FindPitch(audio);
    if (noise is double db) AudioFile.AddNoise(audio, db, tone);
    using var c = new Comparison(model, tone);
    c.Push(audio);
    c.Finish();
    lock (gate) playing = AudioFile.ToWav(audio);
    string? sent = SentText(path);
    return Results.Json(new
    {
        pitch = tone, sent, ours = c.Ours, deep = c.Deep, raw = c.DeepUnguarded,
        oursScore = sent == null ? (double?)null : Comparison.Score(sent, c.Ours),
        deepScore = sent == null ? (double?)null : Comparison.Score(sent, c.Deep),
    });
});

app.MapGet("/audio", () => { lock (gate) return playing == null ? Results.NotFound() : Results.File(playing, "audio/wav", enableRangeProcessing: true); });

app.MapPost("/live/start", (int device, double pitch) =>
{
    StopLive();
    lock (gate)
    {
        liveError = null;
        var comparison = live = new Comparison(model, pitch);
        var frames = queue = Channel.CreateBounded<float[]>(new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropOldest });
        input = new WaveInEvent { DeviceNumber = device, WaveFormat = new WaveFormat(AudioFile.Rate, 16, 1), BufferMilliseconds = 50 };
        input.DataAvailable += (_, e) =>
        {
            var x = new float[e.BytesRecorded / 2];
            for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(e.Buffer, i * 2) / 32768f;
            frames.Writer.TryWrite(x);
        };
        input.RecordingStopped += (_, e) => { if (e.Exception != null) liveError = e.Exception.Message; };
        _ = Task.Run(async () =>
        {
            try { await foreach (var x in frames.Reader.ReadAllAsync()) { comparison.Push(x); Meter.Set(x); } }
            catch (Exception ex) { liveError = ex.Message; }
            finally { comparison.Dispose(); }
        });
        try { input.StartRecording(); }
        catch (Exception ex) { liveError = ex.Message; }
    }
    return Results.Json(new { error = liveError });
});
app.MapPost("/live/stop", () => { StopLive(); return Results.Ok(); });
app.MapGet("/live", (int ours, int deep, int raw) =>
    Results.Json(new { error = liveError, level = Meter.Db, text = live?.Since(ours, deep, raw) }));

await app.StartAsync();
Console.WriteLine($"CW comparison is at {Url}  Close this window to stop it.");
if (!args.Contains("--no-browser"))
    Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
await app.WaitForShutdownAsync();
StopLive();
return 0;

void StopLive()
{
    lock (gate)
    {
        input?.Dispose();
        input = null;
        queue?.Writer.TryComplete();
        queue = null;
    }
}

int ScoreFiles(string[] list)
{
    double? noise = null;
    if (list.Length > 1 && list[0] == "--noise")
    {
        noise = double.Parse(list[1], CultureInfo.InvariantCulture);
        list = list[2..];
    }
    var lines = new string[list.Length];
    Parallel.For(0, list.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
    {
        string path = File.Exists(list[i]) ? list[i] : Path.Combine(bench, list[i]);
        var audio = AudioFile.Read(path);
        double pitch = AudioFile.FindPitch(audio);
        if (noise is double db) AudioFile.AddNoise(audio, db, pitch);
        using var c = new Comparison(model, pitch);
        c.Push(audio);
        c.Finish();
        string? sent = SentText(path);
        string Mark(List<Piece> p) => sent == null ? $"{p.Sum(x => x.S.Count(ch => ch != ' ')),5} ch" : $"{Comparison.Score(sent, p),5:F1} {Comparison.WordScore(sent, p),5:F1}";
        lines[i] = $"{Path.GetFileNameWithoutExtension(path),-38} {pitch,5:F0} Hz {Mark(c.Ours),12} {Mark(c.Deep),12} {Mark(c.DeepUnguarded),12}";
    });
    Console.WriteLine("Per cent right: letters, then whole words.");
    Console.WriteLine($"{"",-38} {"tone",8} {"ours",12} {"DeepCW",12} {"no guard",12}");
    foreach (var l in lines) Console.WriteLine(l);
    return 0;
}

static string? SentText(string wav)
{
    string stem = Path.ChangeExtension(wav, null);
    foreach (string s in new[] { stem, stem.Replace("WPM", "") })
        if (File.Exists(s + ".txt"))
        {
            // Beside most recordings is a page of notes, which names the wav.
            // Only a file without that is the text that was sent.
            string text = File.ReadAllText(s + ".txt");
            return text.Contains(".wav", StringComparison.OrdinalIgnoreCase) ? null : text;
        }
    return null;
}

static string FindBench()
{
    foreach (string from in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        for (var d = new DirectoryInfo(from); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "bench", "deepcw"))) return Path.Combine(d.FullName, "bench");
    return Path.Combine(Environment.CurrentDirectory, "bench");
}

internal static class Meter
{
    public static double Db { get; private set; } = -99;
    public static void Set(float[] x)
    {
        double sum = 0;
        foreach (float v in x) sum += v * (double)v;
        Db = Math.Round(Math.Max(-99, 10 * Math.Log10(sum / Math.Max(1, x.Length) + 1e-12)), 0);
    }
}
