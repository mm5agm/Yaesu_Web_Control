using RadioWebControl.Core.Services.QuickSettings;

namespace RadioWebControl.Core.Tests;

/// <summary>The Quick settings list: which switches are shown, and what a change does.</summary>
public class QuickSwitchesTests
{
    private sealed class Settings { public bool Plan = true, Alerts, Alc; }

    private readonly List<bool> _told = [];
    private readonly QuickSwitches<Settings> _list;

    public QuickSwitchesTests() => _list = new(
        new("plan", "Plan", "", s => s.Plan, (s, on) => s.Plan = on, Saved: _told.Add),
        new("alerts", "Alerts", "", s => s.Alerts, (s, on) => s.Alerts = on),
        new("alc", "ALC", "", s => s.Alc, (s, on) => s.Alc = on, s => s.Alerts));

    [Fact]
    public async Task A_switch_that_does_not_apply_is_neither_listed_nor_set()
    {
        var s = new Settings();
        Assert.Equal(["plan", "alerts"], _list.List(s).Select(x => x.Id));
        Assert.False(await _list.SetAsync(s, "alc", true, _ => Task.CompletedTask));
        Assert.False(s.Alc);
        await _list.SetAsync(s, "alerts", true, _ => Task.CompletedTask);
        Assert.Equal(["plan", "alerts", "alc"], _list.List(s).Select(x => x.Id));
    }

    [Theory]
    [InlineData("nope")]
    [InlineData(null)]
    public async Task An_unknown_switch_saves_nothing(string? id)
    {
        var saves = 0;
        Assert.False(await _list.SetAsync(new Settings(), id, true, _ => { saves++; return Task.CompletedTask; }));
        Assert.Equal(0, saves);
    }

    [Fact]
    public async Task A_change_is_saved_and_then_told()
    {
        var s = new Settings();
        bool? saved = null;
        Assert.True(await _list.SetAsync(s, "plan", false, x => { saved = x.Plan; Assert.Empty(_told); return Task.CompletedTask; }));
        Assert.False(saved);
        Assert.Equal([false], _told);
        Assert.False(_list.List(s)[0].On);
    }

    [Fact]
    public async Task A_failed_save_puts_the_switch_back()
    {
        var s = new Settings();
        await Assert.ThrowsAsync<IOException>(() => _list.SetAsync(s, "plan", false, _ => throw new IOException("disk full")));
        Assert.True(s.Plan);
        Assert.Empty(_told);
    }
}
