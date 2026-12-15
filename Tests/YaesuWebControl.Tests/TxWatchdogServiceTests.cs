using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// Web TX keep-alive (review 2026-12-10 item 1): the service that acts on the
/// core TxWatchdog's trips, and the wiring from pages, controller, voice and hub.
/// The rules themselves are tested in the core (TxWatchdogTests). Nothing here
/// touches a radio: unkey is a counter.
/// </summary>
public class TxWatchdogServiceTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static DateTimeOffset At(double s) => T0.AddSeconds(s);

    private static string Repo(params string[] parts)
    {
        var dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "Yaesu_Web_Control.csproj")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return Path.Combine(new[] { dir! }.Concat(parts).ToArray());
    }

    [Fact]
    public async Task Nothing_sent_when_the_app_did_not_key()
    {
        var w = new TxWatchdog();
        int unkeys = 0;
        var svc = new TxWatchdogService(w, () => true, _ => { unkeys++; return Task.CompletedTask; }, NullLogger<TxWatchdogService>.Instance);

        Assert.Equal(TxWatchdogTrip.None, await svc.TickAsync(At(600), default));
        Assert.Equal(0, unkeys);
    }

    [Fact]
    public async Task Missed_keepalives_send_tx_off_once()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.Keyed(TxKeySource.WebPage, T0);
        int unkeys = 0;
        var svc = new TxWatchdogService(w, () => true, _ => { unkeys++; return Task.CompletedTask; }, NullLogger<TxWatchdogService>.Instance);

        Assert.Equal(TxWatchdogTrip.None, await svc.TickAsync(At(7), default));
        Assert.Equal(TxWatchdogTrip.NoKeepAlive, await svc.TickAsync(At(8.5), default));
        Assert.Equal(TxWatchdogTrip.None, await svc.TickAsync(At(9), default));
        Assert.Equal(1, unkeys);
    }

    [Fact]
    public async Task Failed_unkey_retries_then_gives_up()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.Keyed(TxKeySource.WebPage, T0);
        int tries = 0;
        var svc = new TxWatchdogService(w, () => true, _ => { tries++; throw new IOException("port gone"); }, NullLogger<TxWatchdogService>.Instance);

        Assert.Equal(TxWatchdogTrip.NoKeepAlive, await svc.TickAsync(At(9), default));
        for (int i = 1; i <= 10; i++)
            await svc.TickAsync(At(9 + i * 0.5), default);

        // First try plus five retries, then it stops and logs "check the radio".
        Assert.Equal(6, tries);
        Assert.False(w.Armed);
    }

    [Fact]
    public async Task Retry_succeeds_on_the_next_look()
    {
        var w = new TxWatchdog();
        w.BrowserConnected();
        w.Keyed(TxKeySource.WebPage, T0);
        int tries = 0;
        var svc = new TxWatchdogService(w, () => true, _ =>
        {
            if (++tries == 1) throw new IOException("busy");
            return Task.CompletedTask;
        }, NullLogger<TxWatchdogService>.Instance);

        await svc.TickAsync(At(9), default);
        Assert.Equal(TxWatchdogTrip.TooLong, await svc.TickAsync(At(9.5), default));
        Assert.Equal(TxWatchdogTrip.None, await svc.TickAsync(At(10), default));
        Assert.Equal(2, tries);
    }

    [Fact]
    public void Controller_keys_unkeys_and_answers_keepalive()
    {
        var src = File.ReadAllText(Repo("Controllers", "CatController.cs"));
        Assert.Contains("[HttpPost(\"tx/keepalive\")]", src);
        Assert.Contains("_txWatchdog?.Keyed(RadioWebControl.Core.Services.TxSafety.TxKeySource.WebPage", src);
        Assert.Contains("_txWatchdog?.Unkeyed();", src);
    }

    [Fact]
    public void Voice_and_hub_report_to_the_watchdog()
    {
        var voice = File.ReadAllText(Repo("Services", "Voice", "IntentDispatcher.cs"));
        Assert.Contains("TxKeySource.Voice", voice);
        Assert.Contains("_txWatchdog?.Unkeyed();", voice);

        var hub = File.ReadAllText(Repo("RadioHub.cs"));
        Assert.Contains("_txWatchdog?.BrowserConnected();", hub);
        Assert.Contains("_txWatchdog?.BrowserDisconnected();", hub);

        var program = File.ReadAllText(Repo("Program.cs"));
        Assert.Contains("AddHostedService(sp => sp.GetRequiredService<TxWatchdogService>())", program);
    }

    [Theory]
    [InlineData("Pages", "Shared", "_Layout.cshtml")]
    [InlineData("Pages", "Shared", "_FlexLayout.cshtml")]
    [InlineData("Pages", "RemoteAudio.cshtml")]
    [InlineData("Pages", "RadioPanel.cshtml")]
    public void Every_page_that_can_key_loads_the_keepalive(params string[] page)
    {
        Assert.Contains("~/js/ui/tx-keepalive.js", File.ReadAllText(Repo(page)));
    }

    [Fact]
    public void Keepalive_script_posts_every_two_seconds_to_the_endpoint()
    {
        var js = File.ReadAllText(Repo("core", "js", "ui", "tx-keepalive.js"));
        Assert.Contains("/api/cat/tx/keepalive", js);
        Assert.Contains("2000", js);
    }
}
