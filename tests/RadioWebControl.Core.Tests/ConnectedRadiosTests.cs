using RadioWebControl.Core.Services.TxSafety;

namespace RadioWebControl.Core.Tests;

public sealed class ConnectedRadiosTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ConnectedRadiosTests", Guid.NewGuid().ToString("N"));
    private readonly List<ConnectedRadios> _made = new();

    private ConnectedRadios Copy(string label)
    {
        var c = new ConnectedRadios(_folder, () => label);
        _made.Add(c);
        return c;
    }

    public void Dispose()
    {
        foreach (var c in _made) c.Dispose();
        try { Directory.Delete(_folder, true); } catch (IOException) { }
    }

    [Fact]
    public void One_radio_may_transmit()
    {
        var a = Copy("A");
        a.SetConnected(true);
        Assert.Null(a.Refusal());
        Assert.Null(a.RecentRefusal());
        Assert.Empty(a.Others());
    }

    [Fact]
    public void Two_connected_and_neither_may_transmit_until_one_goes()
    {
        var a = Copy("FT-991A in Yaesu Web Control");
        var b = Copy("IC-7100 in Icom Web Control");
        a.SetConnected(true);
        b.SetConnected(true);
        Assert.Contains("IC-7100 in Icom Web Control", a.Refusal());
        Assert.Contains("FT-991A in Yaesu Web Control", b.Refusal());

        b.SetConnected(false);
        Assert.Null(a.Refusal());
    }

    [Fact]
    public void Three_connected_names_both_others()
    {
        var a = Copy("A"); var b = Copy("B"); var c = Copy("C");
        foreach (var r in new[] { a, b, c }) r.SetConnected(true);
        Assert.Equal(new[] { "B", "C" }, a.Others());
    }

    [Fact]
    public void Two_asking_at_once_are_never_both_allowed()
    {
        for (int i = 0; i < 50; i++)
        {
            using var a = new ConnectedRadios(_folder, () => "A");
            using var b = new ConnectedRadios(_folder, () => "B");
            string? ra = null, rb = null;
            using var together = new Barrier(2);
            var ta = new Thread(() => { together.SignalAndWait(); ra = a.Refusal(); });
            var tb = new Thread(() => { together.SignalAndWait(); rb = b.Refusal(); });
            ta.Start(); tb.Start(); ta.Join(); tb.Join();
            Assert.False(ra is null && rb is null, $"round {i}: both were allowed");
        }
    }

    [Fact]
    public void A_file_left_by_a_crash_does_not_count_and_is_cleared()
    {
        Directory.CreateDirectory(_folder);
        var left = Path.Combine(_folder, "old.radio");
        File.WriteAllText(left, "Gone");
        var a = Copy("A");
        Assert.Null(a.Refusal());
        Assert.False(File.Exists(left));
    }

    [Fact]
    public void Looking_does_not_count_this_copy_as_connected()
    {
        var a = Copy("A");
        a.SetConnected(true);
        var b = Copy("B");
        Assert.Equal(new[] { "A" }, b.Others());
        Assert.Null(a.Refusal());
    }

    [Fact]
    public void The_name_follows_the_radio()
    {
        var model = "";
        var a = new ConnectedRadios(_folder, () => ConnectedRadios.Label(model, "Icom Web Control"));
        _made.Add(a);
        var b = Copy("B");
        a.SetConnected(true);
        Assert.Equal(new[] { "A radio in Icom Web Control" }, b.Others());
        model = "IC-705";
        a.SetConnected(true);
        Assert.Equal(new[] { "IC-705 in Icom Web Control" }, b.Others());
    }

    [Fact]
    public void A_folder_it_cannot_use_means_no()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_folder)!);
        File.WriteAllText(_folder, "a file where the folder should be");
        try
        {
            var a = Copy("A");
            a.SetConnected(true);
            Assert.Contains("couldn't check", a.Refusal());
        }
        finally { File.Delete(_folder); }
    }

    [Fact]
    public void Simulated_radios_are_kept_apart() =>
        Assert.NotEqual(ConnectedRadios.FolderFor(true), ConnectedRadios.FolderFor(false));

    [Fact]
    public void A_transmission_is_stopped_at_once_then_every_two_seconds()
    {
        var s = new SecondRadioStop();
        Assert.False(s.Due(true, others: false, 0));
        Assert.True(s.Due(true, others: true, 100));
        Assert.False(s.Due(true, others: true, 1500));
        Assert.True(s.Due(true, others: true, 2100));
        Assert.False(s.Due(false, others: true, 2200));
        Assert.True(s.Due(true, others: true, 2300));
    }
}
