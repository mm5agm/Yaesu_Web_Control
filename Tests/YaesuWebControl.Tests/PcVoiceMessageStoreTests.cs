using Yaesu_Web_Control.Services.VoiceKeyer;

namespace YaesuWebControl.Tests;

/// <summary>The PC voice keyer's messages on disk: names, order, and ids that can't reach outside the folder.</summary>
public class PcVoiceMessageStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "YaesuWebControl.Tests", "pcvs-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private string AddOne(PcVoiceMessageStore store, string? name)
    {
        var (id, path) = store.NewFile();
        File.WriteAllBytes(path, new byte[] { 1 });
        store.Add(id, name, 2.04, -6.66);
        return id;
    }

    [Fact]
    public void KeepsNamesAndOrderAcrossARestart()
    {
        var store = new PcVoiceMessageStore(_dir);
        var a = AddOne(store, "CQ contest");
        var b = AddOne(store, "  ");
        Assert.True(store.Rename(a, "CQ   CQ\nde MM5AGM"));

        var again = new PcVoiceMessageStore(_dir).List();
        Assert.Equal(new[] { a, b }, again.Select(m => m.Id));
        Assert.Equal(new[] { "CQ CQ de MM5AGM", "Message 2" }, again.Select(m => m.Name));
        Assert.Equal(2.0, again[0].Seconds);
        Assert.Equal(-6.7, again[0].PeakDb);
    }

    [Fact]
    public void AMessageWhoseFileHasGoneIsDropped()
    {
        var store = new PcVoiceMessageStore(_dir);
        var a = AddOne(store, "one");
        AddOne(store, "two");
        File.Delete(store.PathFor(a));
        Assert.Equal(new[] { "two" }, new PcVoiceMessageStore(_dir).List().Select(m => m.Name));
    }

    [Fact]
    public void DeleteRemovesTheFileToo()
    {
        var store = new PcVoiceMessageStore(_dir);
        var a = AddOne(store, "one");
        Assert.True(store.Delete(a));
        Assert.False(File.Exists(store.PathFor(a)));
        Assert.False(store.Delete(a));
        Assert.Empty(store.List());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("../../x")]
    [InlineData("m12345678901")]
    [InlineData("m1234567890ab0")]
    [InlineData("M1234567890AB")]
    public void OnlyItsOwnIdsAreAccepted(string? id)
    {
        var store = new PcVoiceMessageStore(_dir);
        Assert.Null(store.Find(id));
        if (id is not null) Assert.Throws<ArgumentException>(() => store.PathFor(id));
    }

    [Fact]
    public void NamesAreCutToThirtyTwo()
    {
        Assert.Equal(PcVoiceMessageStore.MaxNameLength, PcVoiceMessageStore.CleanName(new string('a', 50), 1).Length);
        Assert.Equal("Message 3", PcVoiceMessageStore.CleanName(null, 3));
    }

    [Fact]
    public void HoldsFiftyAtMost()
    {
        var store = new PcVoiceMessageStore(_dir);
        for (int i = 0; i < PcVoiceMessageStore.MaxMessages; i++) AddOne(store, null);
        Assert.True(store.IsFull);
        var (id, path) = store.NewFile();
        File.WriteAllBytes(path, new byte[] { 1 });
        Assert.Throws<InvalidOperationException>(() => store.Add(id, "one too many", 1, -6));
    }
}
