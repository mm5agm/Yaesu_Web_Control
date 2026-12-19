using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// VK2RT's radio went into transmit and split with YWC running, and Flrig was
// sharing the port through VSPE. YWC can't see another program's commands,
// so it logs whether a change had a cause on its own side, and which radio
// messages arrived that it never asked for.
public sealed class RadioChangeWatchTests
{
    private long _clock = 1_000_000;
    private RadioChangeWatch NewWatch(ILogger? logger = null) =>
        new(logger ?? NullLogger.Instance, () => _clock);

    [Fact]
    public void Transmit_WithARecentTx1_IsPutDownToYwc()
    {
        var w = NewWatch();
        w.NoteSent("TX1;");
        _clock += 400;
        var (text, ours) = w.Explain("The radio went into transmit", new[] { "TX" });
        Assert.True(ours);
        Assert.Contains("TX1", text);
        Assert.Contains("0.4 s before", text);
    }

    [Fact]
    public void Transmit_WithNoCommand_IsPutDownToSomethingElse()
    {
        var w = NewWatch();
        var (text, ours) = w.Explain("The radio went into transmit", new[] { "TX" });
        Assert.False(ours);
        Assert.Contains("Another program", text);
    }

    [Fact]
    public void ACommand_OlderThanTheWindow_DoesNotCount()
    {
        var w = NewWatch();
        w.NoteSent("FT1;");
        _clock += RadioChangeWatch.CauseWindowMs + 1;
        Assert.False(w.Explain("Split went on", new[] { "FT", "ST" }).FromYwc);
    }

    [Fact]
    public void ABareRead_IsNotACause()
    {
        var w = NewWatch();
        w.NoteSent("TX;");
        w.NoteSent("ST;");
        Assert.False(w.Explain("x", new[] { "TX", "ST" }).FromYwc);
    }

    [Fact]
    public void UnaskedMessages_AreSummedByKind_OnceAMinute()
    {
        var w = NewWatch();
        w.NoteUnasked("TX0;");
        w.NoteUnasked("TX0;");
        w.NoteUnasked("FA014074000;");
        w.NoteUnasked("SM0120;");
        Assert.Null(w.TakeSummary(force: false));
        _clock += RadioChangeWatch.SummaryEveryMs;
        var line = w.TakeSummary(force: false);
        Assert.NotNull(line);
        Assert.Contains("FA x1, SM0 x1, TX x2", line);
        Assert.Contains("in the last 60 s", line);
        // Counted once only.
        _clock += RadioChangeWatch.SummaryEveryMs;
        Assert.Null(w.TakeSummary(force: false));
    }

    [Fact]
    public void Multiplexer_LogsTransmitItDidNotCause_AndCountsUnaskedReplies()
    {
        var log = new ListLogger();
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var buffer = new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance);
        var mux = new CatMultiplexerService(log, buffer, dispatcher, state);
        mux.AttachTransport(new StubRadio(state.RadioModel, "TEST", 38400));
        state.IsInitialized = true;

        state.IsTransmitting = true;
        Assert.Contains(log.Lines, l => l.Level == LogLevel.Warning && l.Text.Contains("went into transmit") && l.Text.Contains("Another program"));

        buffer.AppendData("SM0100;");
        Assert.Contains("SM0 x1", mux.ChangeWatch.TakeSummary(force: true));
    }

    private sealed class ListLogger : ILogger<CatMultiplexerService>
    {
        public List<(LogLevel Level, string Text)> Lines { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Lines) Lines.Add((logLevel, formatter(state, exception)));
        }
    }
}
