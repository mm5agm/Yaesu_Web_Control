using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;

namespace RadioWebControl.Core.Services.Loggers.DxLab
{
    /// <summary>The app's side of the Commander stand-in.</summary>
    public interface ICommanderRadio
    {
        /// <summary>The radio as it is now. Called on the DDE thread about four
        /// times a second, so it must be cheap and must not wait on the radio.</summary>
        CommanderSnapshot Snapshot();

        /// <summary>DXLab asked for a frequency and/or mode change (a spot
        /// clicked in SpotCollector, a QSO selected in DXKeeper). Fire and
        /// forget; the app checks the radio can tune there. Never a transmit.</summary>
        void RequestTune(long hz, string? appMode);
    }

    /// <summary>
    /// Answers to DXLab Commander's DDE name ("CI-V Commander") so DXKeeper
    /// and SpotCollector get the radio's frequency and mode from the app, and
    /// puts a clicked spot's call in DXKeeper's Capture window (DXKeeper's
    /// newentry directive, as SpotCollector sends it). Windows only; DDE is
    /// a Windows message protocol.
    ///
    /// Everything runs on one thread of its own: DDEML calls back on the
    /// thread that initialised it, and only while that thread pumps
    /// messages. A thread timer (250 ms) reads the radio, tells DXLab about
    /// changed values (DdePostAdvise), and sends queued newentry commands.
    ///
    /// Safety: nothing here keys the radio. Transmit-type executes are
    /// refused and logged; tune requests are passed on only when the app
    /// allows them. Every connect, link, unknown item and execute is logged,
    /// so a tester's log shows what DXLab asked for.
    /// </summary>
    public sealed class CommanderDdeServer : IDisposable
    {
        private readonly ICommanderRadio _radio;
        private readonly Action<string> _log;
        private readonly Func<bool> _allowTune;
        private readonly ConcurrentQueue<(string Call, long Hz, string? Mode)> _newEntries = new();
        private readonly ManualResetEventSlim _started = new(false);

        private Thread? _thread;
        private volatile uint _threadId;
        private volatile bool _running;
        private volatile int _clientCount;
        private string? _startError;

        // DDE thread only, from here down.
        private uint _inst;
        private Native.DdeCallback? _callback;
        private IntPtr _hszService, _hszClientTopic, _hszConnectItem;
        private readonly Dictionary<string, IntPtr> _topicHsz = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IntPtr> _itemHsz = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<IntPtr, HashSet<string>> _convAdvises = [];
        private readonly Dictionary<string, int> _adviseCounts = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _pendingAdvise = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _unknownLogged = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, bool> _announced = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<IntPtr> _oneShotConvs = [];
        private IntPtr _dxKeeperConv;
        private CommanderSnapshot _snapshot = CommanderSnapshot.Empty;
        private DateTime _nextAnnounce = DateTime.MinValue;

        public CommanderDdeServer(ICommanderRadio radio, Action<string> log, Func<bool>? allowTune = null)
        {
            _radio = radio;
            _log = log;
            _allowTune = allowTune ?? (() => false);
        }

        /// <summary>True while answering as Commander.</summary>
        public bool Running => _running;

        /// <summary>DXLab conversations open with us now.</summary>
        public int ClientCount => _clientCount;

        /// <summary>Why the last Start failed, or null.</summary>
        public string? StartError => _startError;

        /// <summary>
        /// Starts answering as Commander. False (with StartError) off Windows,
        /// when real Commander (or the other app's stand-in) already has the
        /// name, or when DDE can't start.
        /// </summary>
        public bool Start()
        {
            if (_thread is not null) return _running;
            if (!OperatingSystem.IsWindows())
            {
                _startError = "DDE is Windows only.";
                return false;
            }
            _started.Reset();
            _thread = new Thread(Run) { IsBackground = true, Name = "DXLab Commander DDE" };
            _thread.Start();
            _started.Wait(TimeSpan.FromSeconds(5));
            return _running;
        }

        /// <summary>Queues a spot's call for DXKeeper's Capture window.</summary>
        public void SendNewEntry(string call, long hz, string? appMode)
        {
            if (_running) _newEntries.Enqueue((call, hz, appMode));
        }

        public void Stop()
        {
            var t = _thread;
            if (t is null) return;
            if (_threadId != 0) Native.PostThreadMessage(_threadId, Native.WM_QUIT, UIntPtr.Zero, IntPtr.Zero);
            t.Join(TimeSpan.FromSeconds(5));
            _thread = null;
        }

        public void Dispose()
        {
            Stop();
            _started.Dispose();
        }

        private void Run()
        {
            _threadId = Native.GetCurrentThreadId();
            try
            {
                if (!Initialise())
                {
                    Cleanup();
                    _started.Set();
                    return;
                }
                _running = true;
                _log("DXLab: answering as DXLab Commander (DDE \"" + CommanderDde.ServiceName + "\").");
                _started.Set();

                var timer = Native.SetTimer(IntPtr.Zero, UIntPtr.Zero, 250, IntPtr.Zero);
                Tick();
                while (Native.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
                {
                    if (msg.message == Native.WM_TIMER && msg.hwnd == IntPtr.Zero)
                    {
                        Tick();
                        continue;
                    }
                    Native.TranslateMessage(ref msg);
                    Native.DispatchMessage(ref msg);
                }
                if (timer != UIntPtr.Zero) Native.KillTimer(IntPtr.Zero, timer);
            }
            catch (Exception ex)
            {
                _startError ??= ex.Message;
                _log("DXLab: DDE thread stopped: " + ex.Message);
            }
            finally
            {
                var wasRunning = _running;
                _running = false;
                Cleanup();
                _started.Set();
                if (wasRunning) _log("DXLab: stopped answering as DXLab Commander.");
            }
        }

        private bool Initialise()
        {
            _callback = Callback;
            uint inst = 0;
            var rc = Native.DdeInitializeA(ref inst, _callback,
                Native.APPCLASS_STANDARD | Native.CBF_FAIL_POKES | Native.CBF_SKIP_REGISTRATIONS | Native.CBF_SKIP_UNREGISTRATIONS, 0);
            if (rc != 0)
            {
                _startError = "DDE didn't start (error " + rc + ").";
                return false;
            }
            _inst = inst;
            _hszService = Hsz(CommanderDde.ServiceName);
            _hszClientTopic = Hsz(CommanderDde.ClientTopic);
            _hszConnectItem = Hsz(CommanderDde.ConnectItem);
            foreach (var t in CommanderDde.Topics) _topicHsz[t] = Hsz(t);

            // Real Commander, or the other app's stand-in, already answering?
            var probe = Native.DdeConnect(_inst, _hszService, _topicHsz[CommanderDde.ServerTopic], IntPtr.Zero);
            if (probe != IntPtr.Zero)
            {
                Native.DdeDisconnect(probe);
                _startError = "DXLab Commander (or another program standing in for it) is already running.";
                _log("DXLab: not starting: " + _startError);
                return false;
            }
            if (Native.DdeNameService(_inst, _hszService, IntPtr.Zero, Native.DNS_REGISTER) == IntPtr.Zero)
            {
                _startError = "Couldn't register the DDE name (error " + Native.DdeGetLastError(_inst) + ").";
                return false;
            }
            return true;
        }

        private void Cleanup()
        {
            if (_inst == 0) return;
            try
            {
                if (_dxKeeperConv != IntPtr.Zero) Native.DdeDisconnect(_dxKeeperConv);
                foreach (var c in _oneShotConvs) Native.DdeDisconnect(c);
                Native.DdeNameService(_inst, _hszService, IntPtr.Zero, Native.DNS_UNREGISTER);
                foreach (var h in _topicHsz.Values.Concat(_itemHsz.Values)
                             .Concat([_hszService, _hszClientTopic, _hszConnectItem]))
                    if (h != IntPtr.Zero) Native.DdeFreeStringHandle(_inst, h);
                Native.DdeUninitialize(_inst);
            }
            catch { /* shutting down */ }
            _inst = 0;
            _dxKeeperConv = IntPtr.Zero;
            _oneShotConvs.Clear();
            _topicHsz.Clear();
            _itemHsz.Clear();
            _convAdvises.Clear();
            _adviseCounts.Clear();
            _clientCount = 0;
        }

        private void Tick()
        {
            try { _snapshot = _radio.Snapshot() ?? CommanderSnapshot.Empty; }
            catch (Exception ex) { _log("DXLab: couldn't read the radio state: " + ex.Message); }

            // Tell DXLab about every linked value that changed, and about new
            // links (VB6 shows a hot link's first value only when it's advised).
            foreach (var key in _adviseCounts.Keys.ToList())
            {
                var (topic, item) = Split(key);
                var value = CommanderDde.ItemValue(item, _snapshot, out _);
                var changed = !_values.TryGetValue(key, out var old) || old != value;
                _values[key] = value;
                if ((changed || _pendingAdvise.Contains(key))
                    && _topicHsz.TryGetValue(topic, out var hTopic) && _itemHsz.TryGetValue(item, out var hItem))
                    Native.DdePostAdvise(_inst, hTopic, hItem);
            }
            _pendingAdvise.Clear();

            while (_newEntries.TryDequeue(out var e)) SendNewEntryNow(e.Call, e.Hz, e.Mode);

            var now = DateTime.UtcNow;
            if (now >= _nextAnnounce)
            {
                _nextAnnounce = now.AddSeconds(10);
                Announce(CommanderDde.DxKeeperService);
                Announce(CommanderDde.SpotCollectorService);
            }
        }

        /// <summary>
        /// A newly started DXLab server tells each client program it's there:
        /// "000start" on the client's DDEClient topic makes it connect back.
        /// Done once each time DXKeeper or SpotCollector is found running, so
        /// it works whichever of the programs starts first.
        /// </summary>
        private void Announce(string app)
        {
            var hApp = Hsz(app);
            try
            {
                var conv = Native.DdeConnect(_inst, hApp, _hszClientTopic, IntPtr.Zero);
                if (conv == IntPtr.Zero)
                {
                    _announced[app] = false;
                    return;
                }
                if (_announced.GetValueOrDefault(app))
                {
                    Native.DdeDisconnect(conv);
                    return;
                }
                _announced[app] = true;
                if (ExecuteAsync(conv, CommanderDde.StartCommand(), _hszConnectItem))
                {
                    _oneShotConvs.Add(conv);
                    _log("DXLab: told " + app + " that Commander is running.");
                }
                else
                {
                    Native.DdeDisconnect(conv);
                    _log("DXLab: couldn't tell " + app + " that Commander is running (DDE error " + Native.DdeGetLastError(_inst) + ").");
                }
            }
            finally { Native.DdeFreeStringHandle(_inst, hApp); }
        }

        private void SendNewEntryNow(string call, long hz, string? appMode)
        {
            var command = CommanderDde.NewEntryCommand(call, hz, appMode);
            if (command is null) return;
            if (_dxKeeperConv == IntPtr.Zero)
            {
                var hApp = Hsz(CommanderDde.DxKeeperService);
                try { _dxKeeperConv = Native.DdeConnect(_inst, hApp, _topicHsz[CommanderDde.ServerTopic], IntPtr.Zero); }
                finally { Native.DdeFreeStringHandle(_inst, hApp); }
                if (_dxKeeperConv == IntPtr.Zero)
                {
                    _log("DXLab: DXKeeper isn't running, so " + call + " wasn't sent to it.");
                    return;
                }
            }
            if (ExecuteAsync(_dxKeeperConv, command, IntPtr.Zero))
                _log("DXLab: sent " + call + " to DXKeeper's Capture window.");
            else
            {
                _log("DXLab: DXKeeper didn't take " + call + " (DDE error " + Native.DdeGetLastError(_inst) + ").");
                Native.DdeDisconnect(_dxKeeperConv);
                _dxKeeperConv = IntPtr.Zero;
            }
        }

        private bool ExecuteAsync(IntPtr conv, string text, IntPtr hszItem)
        {
            var bytes = Encoding.Latin1.GetBytes(text + "\0");
            var r = Native.DdeClientTransaction(bytes, (uint)bytes.Length, conv, hszItem,
                Native.CF_TEXT, Native.XTYP_EXECUTE, Native.TIMEOUT_ASYNC, out _);
            return r != IntPtr.Zero;
        }

        private IntPtr Callback(uint uType, uint uFmt, IntPtr hconv, IntPtr hsz1, IntPtr hsz2,
            IntPtr hdata, UIntPtr dwData1, UIntPtr dwData2)
        {
            try
            {
                switch (uType)
                {
                    case Native.XTYP_CONNECT:
                        return CommanderDde.IsOurTopic(Query(hsz1)) ? (IntPtr)1 : IntPtr.Zero;

                    case Native.XTYP_CONNECT_CONFIRM:
                        _convAdvises[hconv] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        _clientCount = _convAdvises.Count;
                        _log("DXLab: a DXLab program connected (topic " + Query(hsz1) + ").");
                        return IntPtr.Zero;

                    case Native.XTYP_DISCONNECT:
                        OnDisconnect(hconv);
                        return IntPtr.Zero;

                    case Native.XTYP_ADVSTART:
                    {
                        if (uFmt != Native.CF_TEXT) return IntPtr.Zero;
                        var topic = Query(hsz1);
                        var item = Query(hsz2);
                        if (!CommanderDde.IsOurTopic(topic) || item.Length == 0) return IntPtr.Zero;
                        var key = Key(topic, item);
                        if (!_itemHsz.ContainsKey(item)) _itemHsz[item] = Hsz(item);
                        if (_convAdvises.TryGetValue(hconv, out var set) && set.Add(key))
                            _adviseCounts[key] = _adviseCounts.GetValueOrDefault(key) + 1;
                        _pendingAdvise.Add(key);
                        CommanderDde.ItemValue(item, _snapshot, out var known);
                        _log("DXLab: link to " + topic + "|" + item + (known ? "" : " (an item YWC/IWC doesn't know; it reads as empty)") + ".");
                        return (IntPtr)1;
                    }

                    case Native.XTYP_ADVSTOP:
                    {
                        var key = Key(Query(hsz1), Query(hsz2));
                        if (_convAdvises.TryGetValue(hconv, out var set) && set.Remove(key)) Unlink(key);
                        return IntPtr.Zero;
                    }

                    case Native.XTYP_REQUEST:
                    case Native.XTYP_ADVREQ:
                    {
                        if (uFmt != Native.CF_TEXT) return IntPtr.Zero;
                        var topic = Query(hsz1);
                        if (!CommanderDde.IsOurTopic(topic)) return IntPtr.Zero;
                        var item = Query(hsz2);
                        var value = CommanderDde.ItemValue(item, _snapshot, out var known);
                        if (!known && _unknownLogged.Add(item))
                            _log("DXLab: asked for " + topic + "|" + item + ", which YWC/IWC doesn't know; it reads as empty.");
                        var bytes = Encoding.Latin1.GetBytes(value + "\0");
                        return Native.DdeCreateDataHandle(_inst, bytes, (uint)bytes.Length, 0, hsz2, Native.CF_TEXT, 0);
                    }

                    case Native.XTYP_EXECUTE:
                        return OnExecute(Query(hsz1), hdata);

                    case Native.XTYP_XACT_COMPLETE:
                        if (_oneShotConvs.Remove(hconv)) Native.DdeDisconnect(hconv);
                        return IntPtr.Zero;

                    default:
                        return IntPtr.Zero;
                }
            }
            catch (Exception ex)
            {
                _log("DXLab: DDE callback error: " + ex.Message);
                return IntPtr.Zero;
            }
        }

        private IntPtr OnExecute(string topic, IntPtr hdata)
        {
            var size = Native.DdeGetData(hdata, null, 0, 0);
            var buffer = new byte[size];
            if (size > 0) Native.DdeGetData(hdata, buffer, size, 0);
            var text = Encoding.Latin1.GetString(buffer).TrimEnd('\0');
            var e = CommanderDde.ParseExecute(text);
            if (e is null)
            {
                _log("DXLab: ignored a DDE command it couldn't read: \"" + Trim(text) + "\".");
                return (IntPtr)Native.DDE_FACK;
            }
            switch (CommanderDde.Classify(e, out var hz, out var mode))
            {
                case CommanderDde.RequestKind.Transmit:
                    _log("DXLab: REFUSED \"" + e.Command + "\": YWC/IWC never transmits for another program over DDE.");
                    return (IntPtr)Native.DDE_FNOTPROCESSED;
                case CommanderDde.RequestKind.Tune:
                    if (_allowTune())
                    {
                        _log("DXLab: " + e.Command + " → " + (hz > 0 ? hz + " Hz " : "") + (mode ?? ""));
                        _radio.RequestTune(hz, mode);
                    }
                    else _log("DXLab: ignored " + e.Command + " (tuning from DXLab is switched off).");
                    return (IntPtr)Native.DDE_FACK;
                default:
                    _log("DXLab: ignored DDE command \"" + Trim(text) + "\" on " + topic + ".");
                    return (IntPtr)Native.DDE_FACK;
            }
        }

        private void OnDisconnect(IntPtr hconv)
        {
            if (hconv == _dxKeeperConv) _dxKeeperConv = IntPtr.Zero;
            _oneShotConvs.Remove(hconv);
            if (_convAdvises.Remove(hconv, out var set))
            {
                foreach (var key in set) Unlink(key);
                _clientCount = _convAdvises.Count;
                _log("DXLab: a DXLab program disconnected.");
            }
        }

        private void Unlink(string key)
        {
            var n = _adviseCounts.GetValueOrDefault(key) - 1;
            if (n <= 0) _adviseCounts.Remove(key);
            else _adviseCounts[key] = n;
        }

        private static string Trim(string s) => s.Length > 200 ? s[..200] + "…" : s;
        private static string Key(string topic, string item) => topic + "|" + item;

        private static (string Topic, string Item) Split(string key)
        {
            var i = key.IndexOf('|');
            return (key[..i], key[(i + 1)..]);
        }

        private IntPtr Hsz(string s) => Native.DdeCreateStringHandleA(_inst, s, Native.CP_WINANSI);

        private string Query(IntPtr hsz)
        {
            if (hsz == IntPtr.Zero) return "";
            var buf = new byte[256];
            var n = Native.DdeQueryStringA(_inst, hsz, buf, (uint)buf.Length, Native.CP_WINANSI);
            return n == 0 ? "" : Encoding.Latin1.GetString(buf, 0, (int)Math.Min(n, (uint)buf.Length - 1));
        }

        private static class Native
        {
            public delegate IntPtr DdeCallback(uint uType, uint uFmt, IntPtr hconv, IntPtr hsz1, IntPtr hsz2,
                IntPtr hdata, UIntPtr dwData1, UIntPtr dwData2);

            public const uint APPCLASS_STANDARD = 0;
            public const uint CBF_FAIL_POKES = 0x00010000;
            public const uint CBF_SKIP_REGISTRATIONS = 0x00080000;
            public const uint CBF_SKIP_UNREGISTRATIONS = 0x00100000;
            public const uint DNS_REGISTER = 0x0001;
            public const uint DNS_UNREGISTER = 0x0002;
            public const int CP_WINANSI = 1004;
            public const uint CF_TEXT = 1;
            public const uint TIMEOUT_ASYNC = 0xFFFFFFFF;
            public const int DDE_FACK = 0x8000;
            public const int DDE_FNOTPROCESSED = 0;

            public const uint XTYP_ADVREQ = 0x2022;
            public const uint XTYP_ADVSTART = 0x1030;
            public const uint XTYP_ADVSTOP = 0x8040;
            public const uint XTYP_EXECUTE = 0x4050;
            public const uint XTYP_CONNECT = 0x1062;
            public const uint XTYP_CONNECT_CONFIRM = 0x8072;
            public const uint XTYP_XACT_COMPLETE = 0x8080;
            public const uint XTYP_REQUEST = 0x20B0;
            public const uint XTYP_DISCONNECT = 0x80C2;

            public const uint WM_TIMER = 0x0113;
            public const uint WM_QUIT = 0x0012;

            [StructLayout(LayoutKind.Sequential)]
            public struct MSG
            {
                public IntPtr hwnd;
                public uint message;
                public UIntPtr wParam;
                public IntPtr lParam;
                public uint time;
                public int ptX;
                public int ptY;
                public uint lPrivate;
            }

            [DllImport("user32.dll", CharSet = CharSet.Ansi)]
            public static extern uint DdeInitializeA(ref uint pidInst, DdeCallback pfnCallback, uint afCmd, uint ulRes);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool DdeUninitialize(uint idInst);

            [DllImport("user32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)]
            public static extern IntPtr DdeCreateStringHandleA(uint idInst, string psz, int iCodePage);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool DdeFreeStringHandle(uint idInst, IntPtr hsz);

            [DllImport("user32.dll")]
            public static extern uint DdeQueryStringA(uint idInst, IntPtr hsz, byte[] psz, uint cchMax, int iCodePage);

            [DllImport("user32.dll")]
            public static extern IntPtr DdeNameService(uint idInst, IntPtr hsz1, IntPtr hsz2, uint afCmd);

            [DllImport("user32.dll")]
            public static extern IntPtr DdeCreateDataHandle(uint idInst, byte[] pSrc, uint cb, uint cbOff, IntPtr hszItem, uint wFmt, uint afCmd);

            [DllImport("user32.dll")]
            public static extern uint DdeGetData(IntPtr hData, byte[]? pDst, uint cbMax, uint cbOff);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool DdePostAdvise(uint idInst, IntPtr hszTopic, IntPtr hszItem);

            [DllImport("user32.dll")]
            public static extern IntPtr DdeConnect(uint idInst, IntPtr hszService, IntPtr hszTopic, IntPtr pCC);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool DdeDisconnect(IntPtr hConv);

            [DllImport("user32.dll")]
            public static extern IntPtr DdeClientTransaction(byte[] pData, uint cbData, IntPtr hConv, IntPtr hszItem,
                uint wFmt, uint wType, uint dwTimeout, out uint pdwResult);

            [DllImport("user32.dll")]
            public static extern uint DdeGetLastError(uint idInst);

            [DllImport("user32.dll")]
            public static extern UIntPtr SetTimer(IntPtr hWnd, UIntPtr nIDEvent, uint uElapse, IntPtr lpTimerFunc);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool KillTimer(IntPtr hWnd, UIntPtr uIDEvent);

            [DllImport("user32.dll")]
            public static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool TranslateMessage(ref MSG lpMsg);

            [DllImport("user32.dll")]
            public static extern IntPtr DispatchMessage(ref MSG lpMsg);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool PostThreadMessage(uint idThread, uint msg, UIntPtr wParam, IntPtr lParam);

            [DllImport("kernel32.dll")]
            public static extern uint GetCurrentThreadId();
        }
    }
}
