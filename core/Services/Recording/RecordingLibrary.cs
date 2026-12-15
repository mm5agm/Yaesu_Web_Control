using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace RadioWebControl.Core.Services.Recording;

/// <summary>One recording on disk.</summary>
public sealed record RecordingFile(string Name, long Bytes, double Seconds, DateTime StartedUtc);

/// <summary>
/// The folder of recordings: names that say when, where and what, a listing
/// for the page, and nothing outside the folder. Every name from a browser is
/// checked against <see cref="IsSafeName"/> before it touches the disk.
/// </summary>
public sealed partial class RecordingLibrary
{
    public const string Extension = ".wav";
    private readonly int _sampleRate;

    public string Folder { get; }

    public RecordingLibrary(string folder, int sampleRate)
    {
        Folder = folder;
        _sampleRate = sampleRate;
    }

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_.\-]{0,99}\.wav$")]
    private static partial Regex SafeName();

    /// <summary>True for a plain file name this library could have made: no folders, no "..".</summary>
    public static bool IsSafeName(string? name) =>
        name is not null && SafeName().IsMatch(name) && !name.Contains("..", StringComparison.Ordinal);

    /// <summary>
    /// "2026-12-03_1432Z_14.074MHz_USB_G4ABC.wav". The frequency, mode and
    /// call are left out when unknown; anything odd in them is dropped.
    /// </summary>
    public static string NameFor(DateTime startedUtc, long frequencyHz, string? mode, string? call)
    {
        var sb = new StringBuilder(startedUtc.ToString("yyyy-MM-dd'_'HHmmss'Z'", CultureInfo.InvariantCulture));
        if (frequencyHz > 0)
            sb.Append('_').Append((frequencyHz / 1_000_000.0).ToString("0.000###", CultureInfo.InvariantCulture)).Append("MHz");
        foreach (var part in new[] { mode, call })
        {
            var clean = Clean(part);
            if (clean.Length > 0) sb.Append('_').Append(clean);
        }
        return sb.Append(Extension).ToString();
    }

    private static string Clean(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder();
        foreach (var ch in s.Trim().ToUpperInvariant())
        {
            if (ch is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-') sb.Append(ch);
            else if (ch is '/' or ' ') sb.Append('-');
            if (sb.Length == 20) break;
        }
        return sb.ToString().Trim('-');
    }

    /// <summary>The full path for a safe name, or null.</summary>
    public string? PathFor(string? name)
    {
        if (!IsSafeName(name)) return null;
        var full = Path.GetFullPath(Path.Combine(Folder, name!));
        var root = Path.GetFullPath(Folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>A new file's path for this start time; adds _take2, _take3 if two start in the same second.</summary>
    public string NewPath(DateTime startedUtc, long frequencyHz, string? mode, string? call)
    {
        Directory.CreateDirectory(Folder);
        var name = NameFor(startedUtc, frequencyHz, mode, call);
        var path = Path.Combine(Folder, name);
        for (var n = 2; File.Exists(path); n++)
            path = Path.Combine(Folder, name[..^Extension.Length] + "_take" + n + Extension);
        return path;
    }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<RecordingFile> List()
    {
        if (!Directory.Exists(Folder)) return Array.Empty<RecordingFile>();
        return new DirectoryInfo(Folder).EnumerateFiles("*" + Extension)
            .Where(f => IsSafeName(f.Name))
            .Select(f => new RecordingFile(f.Name, f.Length,
                Math.Round(WavFileWriter.DurationOf(f.Length, _sampleRate).TotalSeconds, 1),
                f.CreationTimeUtc))
            .OrderByDescending(f => f.StartedUtc).ThenByDescending(f => f.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Deletes one recording. False if the name is unsafe or the file isn't there.</summary>
    public bool Delete(string? name, string? except = null)
    {
        var path = PathFor(name);
        if (path is null || !File.Exists(path)) return false;
        if (except is not null && string.Equals(Path.GetFullPath(except), path, StringComparison.OrdinalIgnoreCase)) return false;
        File.Delete(path);
        return true;
    }

    /// <summary>
    /// Deletes the oldest recordings until the folder holds at most maxBytes,
    /// never the one being written. Returns the names deleted.
    /// </summary>
    public IReadOnlyList<string> Prune(long maxBytes, string? except = null)
    {
        var gone = new List<string>();
        var files = List();
        var total = files.Sum(f => f.Bytes);
        foreach (var f in files.Reverse())
        {
            if (total <= maxBytes) break;
            if (Delete(f.Name, except))
            {
                total -= f.Bytes;
                gone.Add(f.Name);
            }
        }
        return gone;
    }
}
