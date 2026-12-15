using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using RadioWebControl.Core.Services.Loggers.DxLab;

namespace RadioWebControl.Core.Tests.Loggers;

/// <summary>
/// The Commander stand-in over real Windows DDE: a fake DXKeeper on a
/// thread of its own registers "DXKeeper", takes the stand-in's "start" and
/// newentry commands, links to Commander's values like DXKeeper does, and
/// tries a transmit that must be refused. Windows only; elsewhere these
/// tests pass without doing anything.
/// </summary>
[Collection("DXLab DDE")]
public class CommanderDdeServerTests
{
    private sealed class FakeRadio : ICommanderRadio
    {
        public volatile CommanderSnapshot Now = new(14_025_000, 0, false, "CW-U", "FTDX101MP", false, DateTime.UtcNow);
        public readonly ConcurrentQueue<(long Hz, string? Mode)> Tunes = new();
        public CommanderSnapshot Snapshot() => Now;
        public void RequestTune(long hz, string? appMode) => Tunes.Enqueue((hz, appMode));
    }

    private static string Khz(long hz) => CommanderDde.FormatKhz(hz, CultureInfo.CurrentCulture);

    private static bool WaitFor(Func<bool> condition, int ms = 5000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < until)
        {
            if (condition()) return true;
            Thread.Sleep(25);
        }
        return condition();
    }

    [Fact]
    public void DxKeeper_IsToldCommanderStarted_AndGetsTheSpotCall()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var keeper = new FakeDxLabApp("DXKeeper");
        var log = new ConcurrentQueue<string>();
        using var server = new CommanderDdeServer(new FakeRadio(), log.Enqueue);
        Assert.True(server.Start(), server.StartError);

        Assert.True(WaitFor(() => keeper.Executes.Contains("000start")), "no start: " + string.Join(" / ", log));

        server.SendNewEntry("vp8pj", 14_025_000, "CW-U");
        var expected = "004newentry<entrycallsign:5>VP8PJ<entryfreq:" + Khz(14_025_000).Length + ">" + Khz(14_025_000) + "<entrymode:2>CW";
        Assert.True(WaitFor(() => keeper.Executes.Contains(expected)), string.Join(" / ", keeper.Executes) + " | " + string.Join(" / ", log));
    }

    [Fact]
    public void DxKeeper_ReadsAndFollowsTheFrequency_AndCantTransmit()
    {
        if (!OperatingSystem.IsWindows()) return;
        var radio = new FakeRadio();
        var log = new ConcurrentQueue<string>();
        using var server = new CommanderDdeServer(radio, log.Enqueue, allowTune: () => true);
        Assert.True(server.Start(), server.StartError);
        using var keeper = new FakeDxLabApp("DXKeeperTest");

        Assert.True(keeper.Connect("CI-V Commander", "DDEServer"));
        Assert.Equal(Khz(14_025_000), keeper.Request("RcvFreq"));
        Assert.Equal("CW", keeper.Request("Mode"));
        Assert.Equal("", keeper.Request("NotAnItem"));
        Assert.True(WaitFor(() => server.ClientCount == 1));

        Assert.True(keeper.Advise("RcvFreq"));
        radio.Now = radio.Now with { RxHz = 7_025_000 };
        Assert.True(WaitFor(() => keeper.Advised.TryGetValue("RcvFreq", out var v) && v == Khz(7_025_000)),
            "advised: " + string.Join(", ", keeper.Advised.Select(kv => kv.Key + "=" + kv.Value)));

        Assert.False(keeper.Execute("000transmit"), "a transmit request must be refused");
        Assert.Contains(log, l => l.Contains("REFUSED", StringComparison.Ordinal));

        Assert.True(keeper.Execute("000xcvrfreqmode<xcvrfreq:5>21074<xcvrmode:6>DATA-U"));
        Assert.True(WaitFor(() => radio.Tunes.Contains((21_074_000, "DATA-U"))));
    }

    [Fact]
    public void TuneRequests_AreIgnoredWhenNotAllowed()
    {
        if (!OperatingSystem.IsWindows()) return;
        var radio = new FakeRadio();
        using var server = new CommanderDdeServer(radio, _ => { });
        Assert.True(server.Start(), server.StartError);
        using var keeper = new FakeDxLabApp("DXKeeperTest2");
        Assert.True(keeper.Connect("CI-V Commander", "DDEServer"));
        Assert.True(keeper.Execute("000qsy7074"));
        Thread.Sleep(300);
        Assert.Empty(radio.Tunes);
    }

    [Fact]
    public void ASecondStandIn_DoesntStart()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var first = new CommanderDdeServer(new FakeRadio(), _ => { });
        Assert.True(first.Start(), first.StartError);
        using var second = new CommanderDdeServer(new FakeRadio(), _ => { });
        Assert.False(second.Start());
        Assert.Contains("already running", second.StartError);
    }

    /// <summary>A minimal DXLab program over DDEML: serves DDEClient and
    /// DDEServer topics under its name and records executes; can also act as
    /// a client of the Commander stand-in. All DDE calls run on its own thread.</summary>
    private sealed class FakeDxLabApp : IDisposable
    {
        public readonly ConcurrentBag<string> Executes = [];
        public readonly ConcurrentDictionary<string, string> Advised = new();
        private readonly BlockingCollection<Action> _work = [];
        private readonly Thread _thread;
        private readonly string _name;
        private uint _inst;
        private uint _threadId;
        private IntPtr _hszName, _conv;
        private N.Callback? _cb;

        public FakeDxLabApp(string name)
        {
            _name = name;
            using var ready = new ManualResetEventSlim();
            _thread = new Thread(() => Run(ready)) { IsBackground = true };
            _thread.Start();
            ready.Wait(5000);
        }

        private void Run(ManualResetEventSlim ready)
        {
            _threadId = N.GetCurrentThreadId();
            _cb = Callback;
            N.DdeInitializeA(ref _inst, _cb, 0, 0);
            _hszName = Hsz(_name);
            N.DdeNameService(_inst, _hszName, IntPtr.Zero, 1);
            var timer = N.SetTimer(IntPtr.Zero, UIntPtr.Zero, 20, IntPtr.Zero);
            ready.Set();
            while (N.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                while (_work.TryTake(out var a)) a();
                N.TranslateMessage(ref msg);
                N.DispatchMessage(ref msg);
            }
            N.KillTimer(IntPtr.Zero, timer);
            if (_conv != IntPtr.Zero) N.DdeDisconnect(_conv);
            N.DdeNameService(_inst, _hszName, IntPtr.Zero, 2);
            N.DdeUninitialize(_inst);
        }

        private T On<T>(Func<T> f)
        {
            var tcs = new TaskCompletionSource<T>();
            _work.Add(() => { try { tcs.SetResult(f()); } catch (Exception ex) { tcs.SetException(ex); } });
            return tcs.Task.Wait(8000) ? tcs.Task.Result : throw new TimeoutException();
        }

        public bool Connect(string service, string topic) => On(() =>
        {
            _conv = N.DdeConnect(_inst, Hsz(service), Hsz(topic), IntPtr.Zero);
            return _conv != IntPtr.Zero;
        });

        public string? Request(string item) => On(() =>
        {
            var h = N.DdeClientTransaction(null, 0, _conv, Hsz(item), 1, 0x20B0, 3000, out _);
            if (h == IntPtr.Zero) return null;
            var s = Data(h);
            N.DdeFreeDataHandle(h);
            return s;
        });

        public bool Advise(string item) => On(() =>
            N.DdeClientTransaction(null, 0, _conv, Hsz(item), 1, 0x1030, 3000, out _) != IntPtr.Zero);

        public bool Execute(string text) => On(() =>
        {
            var b = Encoding.Latin1.GetBytes(text + "\0");
            return N.DdeClientTransaction(b, (uint)b.Length, _conv, IntPtr.Zero, 1, 0x4050, 3000, out _) != IntPtr.Zero;
        });

        private IntPtr Callback(uint type, uint fmt, IntPtr conv, IntPtr hsz1, IntPtr hsz2, IntPtr data, UIntPtr d1, UIntPtr d2)
        {
            switch (type)
            {
                case 0x1062: // CONNECT
                    var topic = Query(hsz1);
                    return topic is "DDEClient" or "DDEServer" ? 1 : 0;
                case 0x4050: // EXECUTE
                    Executes.Add(Data(data));
                    return 0x8000;
                case 0x4010: // ADVDATA
                    Advised[Query(hsz2)] = Data(data);
                    return 0x8000;
                default:
                    return 0;
            }
        }

        private static string Data(IntPtr h)
        {
            var n = N.DdeGetData(h, null, 0, 0);
            var b = new byte[n];
            N.DdeGetData(h, b, n, 0);
            return Encoding.Latin1.GetString(b).TrimEnd('\0');
        }

        private IntPtr Hsz(string s) => N.DdeCreateStringHandleA(_inst, s, 1004);

        private string Query(IntPtr h)
        {
            var b = new byte[256];
            var n = N.DdeQueryStringA(_inst, h, b, 256, 1004);
            return Encoding.Latin1.GetString(b, 0, (int)n);
        }

        public void Dispose()
        {
            N.PostThreadMessage(_threadId, 0x0012, UIntPtr.Zero, IntPtr.Zero);
            _thread.Join(5000);
        }

        private static class N
        {
            public delegate IntPtr Callback(uint t, uint f, IntPtr c, IntPtr h1, IntPtr h2, IntPtr d, UIntPtr d1, UIntPtr d2);

            [StructLayout(LayoutKind.Sequential)]
            public struct MSG { public IntPtr hwnd; public uint message; public UIntPtr wParam; public IntPtr lParam; public uint time; public int x, y; public uint p; }

            [DllImport("user32.dll", CharSet = CharSet.Ansi)] public static extern uint DdeInitializeA(ref uint inst, Callback cb, uint cmd, uint res);
            [DllImport("user32.dll")] public static extern bool DdeUninitialize(uint inst);
            [DllImport("user32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr DdeCreateStringHandleA(uint inst, string s, int cp);
            [DllImport("user32.dll")] public static extern uint DdeQueryStringA(uint inst, IntPtr h, byte[] s, uint max, int cp);
            [DllImport("user32.dll")] public static extern IntPtr DdeNameService(uint inst, IntPtr h1, IntPtr h2, uint cmd);
            [DllImport("user32.dll")] public static extern IntPtr DdeConnect(uint inst, IntPtr svc, IntPtr topic, IntPtr cc);
            [DllImport("user32.dll")] public static extern bool DdeDisconnect(IntPtr conv);
            [DllImport("user32.dll")] public static extern IntPtr DdeClientTransaction(byte[]? data, uint cb, IntPtr conv, IntPtr item, uint fmt, uint type, uint timeout, out uint result);
            [DllImport("user32.dll")] public static extern uint DdeGetData(IntPtr h, byte[]? dst, uint max, uint off);
            [DllImport("user32.dll")] public static extern bool DdeFreeDataHandle(IntPtr h);
            [DllImport("user32.dll")] public static extern UIntPtr SetTimer(IntPtr w, UIntPtr id, uint ms, IntPtr fn);
            [DllImport("user32.dll")] public static extern bool KillTimer(IntPtr w, UIntPtr id);
            [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr w, uint a, uint b);
            [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
            [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
            [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint id, uint msg, UIntPtr w, IntPtr l);
            [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        }
    }
}
