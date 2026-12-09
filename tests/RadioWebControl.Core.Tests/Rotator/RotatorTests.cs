using RadioWebControl.Core.Services.Rotator;

namespace RadioWebControl.Core.Tests.Rotator;

public class Gs232Tests
{
    [Theory]
    [InlineData(0, "M000\r")]
    [InlineData(7, "M007\r")]
    [InlineData(359, "M359\r")]
    [InlineData(360, "M000\r")]
    [InlineData(-10, "M350\r")]
    [InlineData(725, "M005\r")]
    public void Turn_is_three_digits_wrapped(int bearing, string expected) =>
        Assert.Equal(expected, Gs232.Turn(bearing));

    [Fact]
    public void Query_and_stop_are_single_letters() =>
        Assert.Equal(("C\r", "S\r"), (Gs232.Query, Gs232.Stop));

    [Theory]
    [InlineData("AZ=123", 123)]
    [InlineData("AZ=005", 5)]
    [InlineData("AZ=123  EL=045", 123)]
    [InlineData("az = 90", 90)]
    [InlineData("+0123", 123)]
    [InlineData("+0123+0045", 123)]
    [InlineData("  +0000", 0)]
    [InlineData("AZ=400", 40)]   // 450 degree rotator, in the overlap
    [InlineData("+0450", 90)]
    public void Reads_both_reply_styles(string line, int heading)
    {
        Assert.True(Gs232.TryParseHeading(line, out var h));
        Assert.Equal(heading, h);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("?>")]
    [InlineData("M123")]
    [InlineData("C")]
    [InlineData("AZ=999")]
    public void Ignores_lines_without_a_heading(string? line) =>
        Assert.False(Gs232.TryParseHeading(line, out _));

    [Theory]
    [InlineData(10, 350, 20)]
    [InlineData(0, 180, 180)]
    [InlineData(90, 95, 5)]
    public void Distance_is_the_short_way_round(int a, int b, int d) =>
        Assert.Equal(d, RotatorService.Distance(a, b));
}

public sealed class RotatorServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-rotator-" + Guid.NewGuid().ToString("N"));
    private readonly FakePort _fake = new();
    private DateTime _now = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
    private int _opens;
    private Exception? _openThrows;
    private readonly List<string> _log = new();

    private RotatorService Make(string port = "COM9", int baud = 9600)
    {
        var store = new RotatorSettingsStore(Path.Combine(_dir, "rotator.json"));
        if (port.Length > 0) store.Save(port, baud);
        return new RotatorService(store, (p, b) =>
        {
            _opens++;
            if (_openThrows is not null) throw _openThrows;
            _fake.Port = p; _fake.Baud = b;
            return _fake;
        }, () => _now, _log.Add);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void With_no_port_nothing_is_opened_and_turn_is_refused()
    {
        using var r = Make(port: "");
        r.PollOnce();
        Assert.Equal(0, _opens);
        Assert.NotNull(r.Turn(90));
        Assert.Empty(_fake.Written);
    }

    [Fact]
    public void A_poll_only_asks_for_the_heading()
    {
        using var r = Make();
        _fake.Replies.Enqueue("AZ=123");
        r.PollOnce();
        Assert.Equal(new[] { "C\r" }, _fake.Written);
        Assert.Equal(123, r.Status.Heading);
        Assert.True(r.Status.Connected);
        Assert.Equal(("COM9", 9600), (_fake.Port, _fake.Baud));
    }

    [Fact]
    public void Turn_sends_M_then_the_query_and_clears_the_target_on_arrival()
    {
        using var r = Make();
        Assert.Null(r.Turn(-45));
        _fake.Replies.Enqueue("+0100");
        r.PollOnce();
        Assert.Equal(new[] { "M315\r", "C\r" }, _fake.Written);
        Assert.Equal(315, r.Status.Target);

        _fake.Replies.Enqueue("+0313");
        r.PollOnce();
        Assert.Null(r.Status.Target);
        Assert.Equal(313, r.Status.Heading);
    }

    [Fact]
    public void Stop_sends_S_and_forgets_the_target()
    {
        using var r = Make();
        r.Turn(200);
        r.Stop();
        _fake.Replies.Enqueue("AZ=150");
        r.PollOnce();
        Assert.Equal(new[] { "S\r", "C\r" }, _fake.Written);
        Assert.Null(r.Status.Target);
    }

    [Fact]
    public void An_echo_before_the_heading_is_skipped()
    {
        using var r = Make();
        _fake.Replies.Enqueue("C");
        _fake.Replies.Enqueue("AZ=045");
        r.PollOnce();
        Assert.Equal(45, r.Status.Heading);
    }

    [Fact]
    public void Three_silent_polls_say_so()
    {
        using var r = Make();
        r.PollOnce(); r.PollOnce();
        Assert.Null(r.Status.Error);
        r.PollOnce();
        Assert.Contains("No answer", r.Status.Error);
        Assert.False(r.Status.Connected);
    }

    [Fact]
    public void A_port_in_use_is_retried_after_a_wait()
    {
        using var r = Make();
        _openThrows = new UnauthorizedAccessException();
        r.PollOnce();
        Assert.Contains("in use", r.Status.Error);
        r.PollOnce();
        Assert.Equal(1, _opens);
        _now = _now.AddMilliseconds(RotatorService.ReopenMs + 1);
        _openThrows = null;
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        Assert.Equal(2, _opens);
        Assert.Equal(10, r.Status.Heading);
    }

    [Fact]
    public void Changes_of_state_go_in_the_log_once_each()
    {
        using var r = Make();
        _openThrows = new UnauthorizedAccessException();
        r.PollOnce();
        _now = _now.AddMilliseconds(RotatorService.ReopenMs + 1);
        r.PollOnce();   // the same error again: not logged twice
        Assert.Single(_log);
        Assert.Contains("COM9 is in use", _log[0]);

        _now = _now.AddMilliseconds(RotatorService.ReopenMs + 1);
        _openThrows = null;
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        _fake.Replies.Enqueue("AZ=011");
        r.PollOnce();   // still answering: nothing new
        Assert.Equal(2, _log.Count);
        Assert.Contains("answering on COM9 at 9600 baud, heading 10", _log[1]);

        r.PollOnce(); r.PollOnce(); r.PollOnce();   // silent controller
        Assert.Equal(3, _log.Count);
        Assert.Contains("No answer", _log[2]);
    }

    [Fact]
    public void A_new_port_closes_the_old_one()
    {
        using var r = Make();
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        r.Configure("COM4", 4800);
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        Assert.True(_fake.Disposed);
        Assert.Equal(("COM4", 4800), (_fake.Port, _fake.Baud));
    }

    [Fact]
    public void Settings_survive_a_restart_and_odd_bauds_fall_back()
    {
        var path = Path.Combine(_dir, "rotator.json");
        new RotatorSettingsStore(path).Save(" COM5 ", 1234);
        Assert.Equal(new RotatorSettings("COM5", 9600), new RotatorSettingsStore(path).Load());
    }

    [Fact]
    public void Turn_on_call_is_off_by_default_even_in_an_old_settings_file()
    {
        var path = Path.Combine(_dir, "rotator.json");
        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, "{\"Port\":\"COM1\",\"Baud\":9600}");
        Assert.False(new RotatorSettingsStore(path).Load().TurnOnCall);
        Assert.False(new RotatorSettingsStore(Path.Combine(_dir, "none.json")).Load().TurnOnCall);
    }

    [Fact]
    public void Turn_on_call_survives_a_restart_and_a_port_change_keeps_it()
    {
        var path = Path.Combine(_dir, "rotator.json");
        new RotatorSettingsStore(path).Save("COM5", 9600, turnOnCall: true);
        var store = new RotatorSettingsStore(path);
        Assert.Equal(new RotatorSettings("COM5", 9600, true), store.Load());
        store.Save("COM6", 4800);   // no choice given: keep it
        Assert.True(new RotatorSettingsStore(path).Load().TurnOnCall);
        store.Save("COM6", 4800, turnOnCall: false);
        Assert.False(new RotatorSettingsStore(path).Load().TurnOnCall);
    }

    [Fact]
    public void Status_shows_turn_on_call_and_setting_it_never_turns_the_rotator()
    {
        using var r = Make();
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        Assert.False(r.Status.TurnOnCall);
        r.Configure("COM3", 9600, turnOnCall: true);
        _fake.Replies.Enqueue("AZ=010");
        r.PollOnce();
        Assert.True(r.Status.TurnOnCall);
        Assert.Null(r.Status.Target);
        Assert.DoesNotContain(_fake.Written, w => w.StartsWith("M") || w.StartsWith("W"));
    }

    private sealed class FakePort : IRotatorPort
    {
        public string Port = "";
        public int Baud;
        public bool Disposed;
        public readonly List<string> Written = new();
        public readonly Queue<string> Replies = new();
        public void Write(string text) => Written.Add(text);
        public string? ReadLine(int timeoutMs) => Replies.Count > 0 ? Replies.Dequeue() : null;
        public void Dispose() => Disposed = true;
    }
}
