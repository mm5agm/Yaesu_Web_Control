using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// A set the radio refuses is answered "?;" (FT-991A, 6-26 ms after the write,
// docs/06). SendSetAsync has to turn that into an exception, and must not
// blame a set for a "?;" that came before it.
public sealed class CatSetRefusalTests
{
    // Answers to a set come inside the write itself, not on a timer: on a busy
    // build machine a 10 ms timer ran past the 45 ms observation window and the
    // refusal was missed (GitHub, 2026-12-26). The window has its own test.
    private const int DuringWrite = 0;

    [Fact]
    public async Task Set_WaitsOutTheObservationWindow()
    {
        var (mux, _) = NewMultiplexer();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        await mux.SendSetAsync("MD02;");

        // 20 ms of slack for a coarse system timer; a slow machine only takes longer.
        Assert.True(sw.ElapsedMilliseconds >= CatMultiplexerService.SetObservationMs - 20, $"took {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task SetAnsweredWithQuestionMark_Throws()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MD12;"] = ("?;", DuringWrite);

        var ex = await Assert.ThrowsAsync<CatRejectedException>(() => mux.SendSetAsync("MD12;"));

        Assert.Equal("MD12;", ex.Command);
        Assert.Equal(new[] { "MD12;" }, link.Written);
    }

    [Fact]
    public async Task SetThatGetsNoAnswer_Succeeds()
    {
        var (mux, link) = NewMultiplexer();

        await mux.SendSetAsync("MD02;");

        Assert.Equal(new[] { "MD02;" }, link.Written);
    }

    [Fact]
    public async Task SetEchoedByAutoInformation_Succeeds()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MD02;"] = ("MD02;", DuringWrite);

        await mux.SendSetAsync("MD02;");
    }

    // FT-991A, MD03; (bench 2026-12-06): applied, with a "?;" inside the burst.
    [Fact]
    public async Task QuestionMarkInsideTheRadiosOwnBurst_IsNotARefusal()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MD03;"] = ("CO000001;GT03;MD03;?;NA01;SH010;", DuringWrite);

        await mux.SendSetAsync("MD03;");
    }

    [Fact]
    public async Task QuestionMarkBeforeTheSet_IsNotBlamedOnIt()
    {
        var (mux, link) = NewMultiplexer();
        link.Raise("?;");
        await Task.Delay(30);

        await mux.SendSetAsync("MD02;");
    }

    [Fact]
    public async Task SetAfterARefusedOne_IsJudgedOnItsOwn()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MD12;"] = ("?;", DuringWrite);

        await Assert.ThrowsAsync<CatRejectedException>(() => mux.SendSetAsync("MD12;"));
        await mux.SendSetAsync("MD02;");
    }

    // Memory scans (2026-12-21): an empty channel's MR read is answered "?;",
    // which must end the read at once instead of waiting out its timeout.
    [Fact]
    public async Task RefusableRead_AnsweredWithQuestionMark_ReturnsAtOnce()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MR006;"] = ("?;", 10);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var reply = await mux.SendReadOrRefusalAsync("MR006;", CancellationToken.None, timeoutMs: 2000);

        Assert.Equal("?", reply);
        Assert.True(sw.ElapsedMilliseconds < 1000, $"took {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task RefusableRead_GetsARealReply()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MR005;"] = ("MR005007040900+000000300000;", 10);

        var reply = await mux.SendReadOrRefusalAsync("MR005;", CancellationToken.None, timeoutMs: 2000);

        Assert.Equal("MR005007040900+000000300000", reply);
    }

    // A plain read still ignores "?;", as before: only the refusable read takes it.
    [Fact]
    public async Task PlainRead_StillIgnoresQuestionMark()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MR006;"] = ("?;", 10);

        var reply = await mux.SendCommandAsync("MR006;", "test", CancellationToken.None, timeoutMs: 200);

        Assert.Null(reply);
    }

    // A refused set after a refusable read is still reported as refused.
    [Fact]
    public async Task SetAfterRefusableRead_StillReportsRefusal()
    {
        var (mux, link) = NewMultiplexer();
        link.Script["MR006;"] = ("?;", 10);
        link.Script["MW006;"] = ("?;", DuringWrite);

        await mux.SendReadOrRefusalAsync("MR006;", CancellationToken.None, timeoutMs: 2000);
        await Assert.ThrowsAsync<CatRejectedException>(() => mux.SendSetAsync("MW006;"));
    }

    [Fact]
    public async Task ClientDefault_SendsThroughSendCommand()
    {
        var fake = new RecordingClient();

        await ((ICatClient)fake).SendSetAsync("MD02;", "WebUI");

        Assert.Equal(new[] { "MD02;" }, fake.Sent);
    }

    private static (CatMultiplexerService Mux, ScriptedLink Link) NewMultiplexer()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(
            NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance),
            dispatcher,
            state);
        var link = new ScriptedLink();
        mux.AttachTransport(link);
        return (mux, link);
    }

    // A link that answers what a script says, a given time after the write,
    // or before the write returns when the delay is DuringWrite.
    private sealed class ScriptedLink : ICatTransport
    {
        public Dictionary<string, (string Reply, int DelayMs)> Script { get; } = new();
        public List<string> Written { get; } = new();

        public string PortName => "TEST";
        public int BaudRate => 38400;
        public bool IsOpen { get; private set; }
        public int BytesToRead => 0;
        public event Action<string>? DataReceived;

        public void Open() => IsOpen = true;
        public string ReadExisting() => string.Empty;
        public void Close() => IsOpen = false;
        public void Dispose() => Close();
        public void Raise(string text) => DataReceived?.Invoke(text);

        public void Write(byte[] buffer, int offset, int count)
        {
            var command = System.Text.Encoding.ASCII.GetString(buffer, offset, count);
            lock (Written) Written.Add(command);
            if (!Script.TryGetValue(command, out var answer))
                return;
            if (answer.DelayMs == DuringWrite)
                Raise(answer.Reply);
            else
                _ = Task.Run(async () => { await Task.Delay(answer.DelayMs); Raise(answer.Reply); });
        }
    }

    private sealed class RecordingClient : ICatClient
    {
        public List<string> Sent { get; } = new();
        public bool IsConnected => true;
        public Task<string> SendCommandAsync(string command, string clientId, CancellationToken cancellationToken = default, int timeoutMs = 150)
        {
            Sent.Add(command);
            return Task.FromResult(string.Empty);
        }

        public Task<bool> ConnectAsync(string portName, int baudRate = 38400) => throw new NotSupportedException();
        public Task DisconnectAsync() => throw new NotSupportedException();
        public Task SendCommandAndDispatchAsync(string command, string clientId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SendWithoutReplyAsync(string command, string clientId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<long> ReadFrequencyAsync() => throw new NotSupportedException();
        public Task<long> ReadFrequencyAAsync() => throw new NotSupportedException();
        public Task<bool> SetFrequencyAAsync(long frequencyHz) => throw new NotSupportedException();
        public Task<int> ReadSMeterAsync() => throw new NotSupportedException();
        public Task<int> ReadSMeterMainAsync() => throw new NotSupportedException();
        public Task<string> ReadModeAsync() => throw new NotSupportedException();
        public Task<string> ReadModeMainAsync() => throw new NotSupportedException();
        public Task<bool> SetModeMainAsync(string mode) => throw new NotSupportedException();
        public Task<long> QueryFrequencyAAsync(string clientId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<long> ReadFrequencyBAsync() => throw new NotSupportedException();
        public Task<bool> SetFrequencyBAsync(long frequencyHz) => throw new NotSupportedException();
        public Task<int> ReadSMeterSubAsync() => throw new NotSupportedException();
        public Task<string> ReadModeSubAsync() => throw new NotSupportedException();
        public Task<bool> SetModeSubAsync(string mode) => throw new NotSupportedException();
        public Task<long> QueryFrequencyBAsync(string clientId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> ReadTransmitStatusAsync() => throw new NotSupportedException();
        public void Dispose() { }
    }
}
