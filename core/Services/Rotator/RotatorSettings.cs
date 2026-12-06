using System.Text.Json;

namespace RadioWebControl.Core.Services.Rotator;

/// <summary>
/// The rotator controller's COM port ("" for none) and baud rate, and whether
/// calling a station from the Spot Map also turns the beam to it (off unless
/// the operator ticks it on the Settings page's Rotator tab).
/// </summary>
public sealed record RotatorSettings(string Port, int Baud, bool TurnOnCall = false)
{
    public const int DefaultBaud = 9600;
    public static readonly int[] Bauds = { 1200, 4800, 9600, 19200, 38400, 57600, 115200 };
    public static readonly RotatorSettings None = new("", DefaultBaud);

    public bool IsSetUp => Port.Length > 0;

    public static int NormaliseBaud(int baud) => Array.IndexOf(Bauds, baud) >= 0 ? baud : DefaultBaud;
}

/// <summary>
/// Keeps <see cref="RotatorSettings"/> in a small JSON file of its own beside
/// the app's other files, so both apps share the code without touching their
/// main settings.
/// </summary>
public sealed class RotatorSettingsStore
{
    private readonly string _path;
    private readonly object _lock = new();
    private RotatorSettings? _cached;

    public RotatorSettingsStore(string path) => _path = path;

    public RotatorSettings Load()
    {
        lock (_lock)
        {
            if (_cached is not null) return _cached;
            try
            {
                if (File.Exists(_path))
                {
                    var f = JsonSerializer.Deserialize<FileShape>(File.ReadAllText(_path));
                    if (f is not null)
                        return _cached = new((f.Port ?? "").Trim(), RotatorSettings.NormaliseBaud(f.Baud), f.TurnOnCall);
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
            }
            return _cached = RotatorSettings.None;
        }
    }

    /// <summary>Saves the port and baud rate. A null turnOnCall keeps the saved choice.</summary>
    public RotatorSettings Save(string? port, int baud, bool? turnOnCall = null)
    {
        lock (_lock)
        {
            var keep = turnOnCall ?? Load().TurnOnCall;
            var next = new RotatorSettings((port ?? "").Trim(), RotatorSettings.NormaliseBaud(baud), keep);
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(new FileShape { Port = next.Port, Baud = next.Baud, TurnOnCall = next.TurnOnCall }));
            File.Move(tmp, _path, overwrite: true);
            return _cached = next;
        }
    }

    private sealed class FileShape
    {
        public string? Port { get; set; }
        public int Baud { get; set; }
        public bool TurnOnCall { get; set; }
    }
}
