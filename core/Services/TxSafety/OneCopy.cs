using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>A running copy of Yaesu Web Control or Icom Web Control.</summary>
    /// <param name="PageOpen">One of its pages is open in a browser on this PC. An older version doesn't say, which reads as false.</param>
    public sealed record CopyInfo(string App, string? Rig, int ProcessId, string ProcessName, DateTime StartedUtc, string Url, bool PageOpen = false)
    {
        /// <summary>"Icom Web Control (IC-7100)".</summary>
        public string Title => RigName.Title(App, Rig);

        public bool SameProfile(CopyInfo other) =>
            App == other.App && string.Equals(Rig, other.Rig, StringComparison.OrdinalIgnoreCase);

        public static CopyInfo ThisProcess(string app)
        {
            using var me = Process.GetCurrentProcess();
            return new CopyInfo(app, RigName.Current, me.Id, me.ProcessName, me.StartTime.ToUniversalTime(), "");
        }
    }

    public enum CloseResult { Closed, Ended, StillRunning }

    /// <summary>
    /// Only one copy of Yaesu Web Control or Icom Web Control runs on a PC,
    /// whichever radio each is for (Colin, 2026-12-27): with two, two transmitters
    /// could be on at once, and power from one radio can destroy another.
    ///
    /// The copy running holds named locks. They include the ones older versions of
    /// each app take, so an older copy of either is seen, and sees us. The system
    /// frees them if the copy dies. A small file says which copy it is, and
    /// another file is how a new copy asks it to close, so that its transmitter is
    /// turned off first.
    ///
    /// It can't see another PC or a container.
    /// </summary>
    public sealed class OneCopy : IDisposable
    {
        private static readonly string[] RealLocks =
        {
            @"Global\MM5AGM_One_Radio_Program",
            @"Global\Yaesu_Web_Control_SingleInstance",
            @"Global\Icom_Web_Control_SingleInstance",
        };

        private readonly List<Mutex> _held;
        private readonly OneCopyFiles _files;
        private readonly object _writing = new();
        private CopyInfo _me;

        private OneCopy(List<Mutex> held, OneCopyFiles files, CopyInfo me)
        {
            _held = held;
            _files = files;
            _me = me;
        }

        /// <summary>
        /// Simulated radios have a lock of their own: a test copy can't transmit, so
        /// it may run beside the real one.
        /// </summary>
        public static string[] LocksFor(bool simulated) =>
            simulated ? new[] { @"Global\MM5AGM_One_Simulated_Radio_Program" } : RealLocks;

        /// <summary>Becomes the one copy running, or null when another is.</summary>
        public static OneCopy? TryTake(IReadOnlyList<string> locks, OneCopyFiles files, CopyInfo me)
        {
            var held = new List<Mutex>();
            foreach (var name in locks)
            {
                Mutex? mutex = null;
                bool createdNew = false;
                // Not being allowed to look means another user's copy has it.
                try { mutex = new Mutex(initiallyOwned: false, name, out createdNew); }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException) { }
                if (mutex != null) held.Add(mutex);
                if (createdNew) continue;
                foreach (var m in held) m.Dispose();
                return null;
            }

            files.ForgetRequest(me.ProcessId);
            files.Write(me);
            return new OneCopy(held, files, me);
        }

        /// <summary>Where this copy's pages are, once known, so another start can open them.</summary>
        public void SetUrl(string url)
        {
            lock (_writing)
            {
                _me = _me with { Url = url };
                _files.Write(_me);
            }
        }

        /// <summary>Whether a page is open on this PC, so another start doesn't open a second one.</summary>
        public void SetPageOpen(bool open)
        {
            lock (_writing)
            {
                if (_me.PageOpen == open) return;
                _me = _me with { PageOpen = open };
                _files.Write(_me);
            }
        }

        /// <summary>Whether another copy has asked this one to close, and whether to start this same radio again.</summary>
        public (bool Asked, bool SameRadio) CloseAsked() => _files.TakeRequest(_me.ProcessId);

        public void Dispose()
        {
            _files.Remove(_me);
            foreach (var m in _held) m.Dispose();
            _held.Clear();
        }
    }

    /// <summary>The files that say which copy is running and ask it to close.</summary>
    public sealed class OneCopyFiles
    {
        private const string SameRadio = "same radio";
        private readonly string _folder;
        private readonly string _details;

        public OneCopyFiles(string folder, bool simulated)
        {
            _folder = folder;
            _details = Path.Combine(folder, simulated ? "Simulated running copy.json" : "Running copy.json");
        }

        private string RequestPath(int processId) => Path.Combine(_folder, $"Close {processId}.request");

        internal void Write(CopyInfo me) => Quietly(() =>
        {
            Directory.CreateDirectory(_folder);
            var temp = _details + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(me));
            File.Move(temp, _details, overwrite: true);
        });

        internal void Remove(CopyInfo me)
        {
            if (Read()?.ProcessId == me.ProcessId) Quietly(() => File.Delete(_details));
        }

        /// <summary>
        /// The copy running, or null when the file doesn't say: an older version, or
        /// another Windows user's. A process that has only been given the number of
        /// one that died is not taken for it.
        /// </summary>
        public CopyInfo? Running()
        {
            var info = Read();
            using var process = info is null ? null : Find(info);
            return process is null ? null : info;
        }

        private CopyInfo? Read()
        {
            try { return JsonSerializer.Deserialize<CopyInfo>(File.ReadAllText(_details)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
        }

        private static Process? Find(CopyInfo info)
        {
            Process? process = null;
            try
            {
                process = Process.GetProcessById(info.ProcessId);
                if (!process.HasExited && process.ProcessName == info.ProcessName
                    && Math.Abs((process.StartTime.ToUniversalTime() - info.StartedUtc).TotalSeconds) < 2)
                    return process;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
            process?.Dispose();
            return null;
        }

        internal void ForgetRequest(int processId) => Quietly(() => File.Delete(RequestPath(processId)));

        internal (bool, bool) TakeRequest(int processId)
        {
            var path = RequestPath(processId);
            if (!File.Exists(path)) return (false, false);
            string text = "";
            Quietly(() => text = File.ReadAllText(path));
            ForgetRequest(processId);
            return (true, text == SameRadio);
        }

        /// <summary>
        /// Asks the running copy to close, which turns its transmitter off first. One
        /// that doesn't answer is ended, and the caller must say so.
        /// </summary>
        public CloseResult Close(CopyInfo running, bool sameRadio, TimeSpan patience)
        {
            using var process = Find(running);
            if (process is null) return CloseResult.Closed;
            try
            {
                Quietly(() => File.WriteAllText(RequestPath(running.ProcessId), sameRadio ? SameRadio : ""));
                if (process.WaitForExit(patience)) return CloseResult.Closed;
                process.Kill(entireProcessTree: true);
                return process.WaitForExit(TimeSpan.FromSeconds(5)) ? CloseResult.Ended : CloseResult.StillRunning;
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException)
            {
                using var left = Find(running);
                return left is null ? CloseResult.Closed : CloseResult.StillRunning;
            }
            finally { ForgetRequest(running.ProcessId); }
        }

        private static void Quietly(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
