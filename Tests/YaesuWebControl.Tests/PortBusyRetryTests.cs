using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// #460: a COM port held by another program is "in use", not "radio off",
/// and YWC keeps trying in the background instead of giving up after one go.
/// </summary>
public class PortBusyRetryTests
{
    [Fact]
    public void Access_denied_is_port_in_use()
    {
        Assert.Equal(ConnectFailure.PortInUse, ConnectFailureText.Classify(new UnauthorizedAccessException("Access to the path 'COM4' is denied.")));
        Assert.Equal(ConnectFailure.PortInUse, ConnectFailureText.Classify(new IOException("The port is in use by another application.")));
        Assert.Equal(ConnectFailure.Other, ConnectFailureText.Classify(new IOException("The semaphore timeout period has expired.")));
    }

    [Theory]
    [InlineData(ConnectFailure.PortInUse, "port_busy")]
    [InlineData(ConnectFailure.PortMissing, "port_missing")]
    [InlineData(ConnectFailure.Other, "port_error")]
    public void Each_failure_has_its_own_status(ConnectFailure failure, string status) =>
        Assert.Equal(status, ConnectFailureText.Status(failure));

    [Fact]
    public void Port_in_use_message_names_the_port_and_the_way_out()
    {
        var text = ConnectFailureText.Describe(ConnectFailure.PortInUse, "COM4");
        Assert.Contains("COM4 is in use by another program", text);
        Assert.Contains("rigctld", text);
        Assert.Contains("keeps trying", text);
    }

    [Fact]
    public async Task A_port_that_is_not_there_is_reported_as_missing()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        using var mux = new CatMultiplexerService(
            NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance),
            dispatcher,
            state);
        Assert.False(await mux.ConnectAsync("COM987", 38400, quiet: true));
        Assert.Equal(ConnectFailure.PortMissing, mux.LastConnectFailure);
        Assert.False(mux.IsConnected);
    }

    [Fact]
    public void A_failed_open_retries_in_the_background_and_does_not_try_power_on()
    {
        var src = Read("Services", "RadioInitializationService.cs");
        var notOpened = Regex.Match(src, @"if \(!opened\)\s*\{(?<body>.*?)\n                \}", RegexOptions.Singleline);
        Assert.True(notOpened.Success);
        Assert.Contains("StartRetryLoop()", notOpened.Groups["body"].Value);
        Assert.DoesNotContain("PS1", notOpened.Groups["body"].Value);
    }

    [Fact]
    public void The_retry_loop_never_transmits()
    {
        var src = Read("Services", "RadioInitializationService.cs");
        var loop = Regex.Match(src, @"private async Task RetryLoopAsync\(.*?\n        \}\r?\n", RegexOptions.Singleline).Value;
        Assert.NotEmpty(loop);
        // It opens the port quietly and reads the dial; nothing else goes to the radio.
        Assert.Contains("quiet: true", loop);
        var sent = Regex.Matches(loop, @"SendCommandAsync\(""([^""]+)""").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(["FA;"], sent);
        Assert.DoesNotContain("TX1", loop);
        Assert.DoesNotContain("Dtr", loop);
        Assert.DoesNotContain("Rts", loop);
    }

    [Fact]
    public void Pages_show_the_message_and_a_Reconnect_now_key()
    {
        foreach (var page in new[] { new[] { "wwwroot", "js", "ui", "site.js" }, new[] { "wwwroot", "js", "flexui", "site.js" }, new[] { "wwwroot", "js", "ui", "radio-panel-yaesu.js" } })
        {
            var js = Read(page);
            Assert.Contains("/api/status/reconnect", js);
            Assert.Contains("port_", js);
        }
        Assert.Contains("/api/status/reconnect", Read("Program.cs"));
    }

    private static string Read(params string[] parts) =>
        File.ReadAllText(Path.Combine([RepoRoot(), .. parts]));

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
