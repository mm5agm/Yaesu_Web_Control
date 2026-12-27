using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>
    /// The second line of defence: <see cref="OneCopy"/> lets only one copy run at all.
    /// Any number of radios may listen, but none may transmit while more than one
    /// is connected (Colin, 2026-12-27): power from one radio can destroy the
    /// receiver of another through their aerials. This covers every copy of Yaesu
    /// Web Control and Icom Web Control the user is running on this PC.
    ///
    /// Each copy with a radio connected holds a file of its own open in a folder
    /// both apps share. The system lets go of it if the copy dies, so a file left
    /// behind by a crash doesn't count. Anything that can't be found out counts as
    /// another radio.
    ///
    /// It can't see an older version of either app, another PC, a container, or a
    /// radio driven by some other program.
    /// </summary>
    public sealed class ConnectedRadios : IDisposable
    {
        private const string Extension = ".radio";
        /// <summary>How old an answer <see cref="RecentRefusal"/> may be.</summary>
        private static readonly TimeSpan Recent = TimeSpan.FromMilliseconds(500);

        private readonly string _folder;
        private readonly Func<string> _label;
        private readonly object _lock = new();
        private FileStream? _file;
        private string _path = "";
        private string _written = "";
        private long _lookedAt = long.MinValue;
        private string? _refusal;
        private IReadOnlyList<string> _others = Array.Empty<string>();

        /// <param name="folder">The same folder for every copy of both apps: <see cref="FolderFor"/>.</param>
        /// <param name="label">What this copy calls its radio, e.g. "IC-7300MK2 in Icom Web Control".</param>
        public ConnectedRadios(string folder, Func<string> label)
        {
            _folder = folder;
            _label = label;
        }

        /// <summary>
        /// Simulated radios have a folder of their own: they must not stop a real
        /// one from transmitting, nor be stopped by it.
        /// </summary>
        public static string FolderFor(bool simulated) =>
            Path.Combine(DataFolders.Shared, simulated ? "Simulated radios connected" : "Radios connected");

        /// <summary>"IC-7300MK2 in Icom Web Control", or "A radio in ..." until the model is known.</summary>
        public static string Label(string? model, string appName) =>
            $"{(string.IsNullOrWhiteSpace(model) ? "A radio" : model.Trim())} in {appName}";

        /// <summary>
        /// Says whether this copy's radio is connected. Safe to call over and over:
        /// it also puts the file back if something deleted it, and keeps the name right.
        /// </summary>
        public void SetConnected(bool connected)
        {
            lock (_lock)
            {
                if (!connected) { LetGo(); return; }
                try { Claim(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
                {
                    // Look() finds no file of ours, and refuses.
                }
            }
        }

        /// <summary>
        /// Why this copy may not transmit, looked up now, or null when it may. To be
        /// asked before every command that keys the radio, and never before one that
        /// stops it. The copy counts itself as connected first, so of two copies
        /// asking at the same moment, at least one sees the other.
        /// </summary>
        public string? Refusal()
        {
            lock (_lock)
            {
                SetConnected(true);
                return Look();
            }
        }

        /// <summary>As <see cref="Refusal"/>, but up to half a second old: for a Morse key, asked at every dot.</summary>
        public string? RecentRefusal()
        {
            lock (_lock)
            {
                return _lookedAt != long.MinValue && Environment.TickCount64 - _lookedAt < Recent.TotalMilliseconds
                    ? _refusal
                    : Refusal();
            }
        }

        /// <summary>The other radios connected, by name. Doesn't count this copy as connected.</summary>
        public IReadOnlyList<string> Others()
        {
            lock (_lock)
            {
                Look();
                return _others;
            }
        }

        private string? Look()
        {
            _refusal = LookNow();
            _lookedAt = Environment.TickCount64;
            return _refusal;
        }

        private string? LookNow()
        {
            var others = new List<string>();
            try
            {
                if (Directory.Exists(_folder))
                    foreach (var path in Directory.EnumerateFiles(_folder, "*" + Extension))
                        if (!string.Equals(Path.GetFileName(path), Path.GetFileName(_path), StringComparison.OrdinalIgnoreCase)
                            && InUse(path))
                            others.Add(ReadLabel(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _others = Array.Empty<string>();
                return CannotTell(_folder);
            }
            _others = others.OrderBy(o => o, StringComparer.Ordinal).ToList();
            if (_others.Count > 0) return Text(_others);
            return _file is null ? CannotTell(_folder) : null;
        }

        public static string Text(IReadOnlyList<string> others) =>
            $"Not transmitting: another radio is connected ({string.Join(", ", others)}). No radio can transmit while more than one is connected. " +
            "Disconnect the other one in its own window, or close its program, then try again.";

        internal static string CannotTell(string folder) =>
            $"Not transmitting: couldn't check whether another radio is connected. The folder {folder} must be one this program can write to.";

        private void Claim()
        {
            var label = _label();
            // On Linux and macOS an open file can still be deleted from its folder.
            if (_file != null && !File.Exists(_path)) LetGo();
            if (_file is null)
            {
                Directory.CreateDirectory(_folder);
                _path = Path.Combine(_folder, Guid.NewGuid().ToString("N") + Extension);
                _file = new FileStream(_path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read);
                _written = "";
            }
            if (label == _written) return;
            var bytes = Encoding.UTF8.GetBytes(label);
            _file.Position = 0;
            _file.Write(bytes);
            _file.SetLength(bytes.Length);
            _file.Flush();
            _written = label;
        }

        private void LetGo()
        {
            if (_file is null) return;
            var path = _path;
            try { _file.Dispose(); } catch (IOException) { /* closed all the same */ }
            _file = null;
            _path = "";
            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* not in use, so it won't count */ }
        }

        /// <summary>Whether a running copy holds this file. One left by a crash is deleted.</summary>
        private static bool InUse(string path)
        {
            try
            {
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }

            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* next time */ }
            return false;
        }

        private static string ReadLabel(string path)
        {
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var bytes = new byte[200];
                int read = file.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
                var text = new string(Encoding.UTF8.GetString(bytes, 0, read).Where(c => !char.IsControl(c)).ToArray()).Trim();
                if (text.Length > 0) return text;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return "name not known";
        }

        public void Dispose()
        {
            lock (_lock) LetGo();
        }
    }

    /// <summary>
    /// When to turn a radio's transmitter off because another radio has just been
    /// connected: at once, then every two seconds while it goes on transmitting.
    /// </summary>
    public sealed class SecondRadioStop
    {
        private const long AgainMs = 2000;
        private long? _sentAt;

        public bool Due(bool transmitting, bool others, long nowMs)
        {
            if (!transmitting || !others) { _sentAt = null; return false; }
            if (_sentAt is { } at && nowMs - at < AgainMs) return false;
            _sentAt = nowMs;
            return true;
        }
    }
}
