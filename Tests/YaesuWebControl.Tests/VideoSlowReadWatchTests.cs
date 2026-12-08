using Yaesu_Web_Control.Services.Video;

namespace YaesuWebControl.Tests;

public sealed class VideoSlowReadWatchTests
{
    private static VideoSlowReadWatch NewWatch() => new(slowMs: 750, giveUpAfter: 4);

    [Fact]
    public void FirstRead_IsDeviceStartUp_NeverCounts()
    {
        // Rick W2JAZ's capture box: the first picture took 929-983 ms on five
        // Starts out of six, and the display stopped every time.
        var watch = NewWatch();
        Assert.False(watch.Observe(983));
        Assert.Equal(0, watch.Streak);
    }

    [Fact]
    public void OneLateFrame_AfterStartUp_IsNotAnUnplug()
    {
        var watch = NewWatch();
        watch.Observe(980);
        Assert.False(watch.Observe(40));
        Assert.False(watch.Observe(900));
        Assert.False(watch.Observe(40));
        Assert.Equal(0, watch.Streak);
    }

    [Fact]
    public void StalledDevice_GivesUpAfterFourSlowReadsInARow()
    {
        var watch = NewWatch();
        watch.Observe(30);
        Assert.False(watch.Observe(1000));
        Assert.False(watch.Observe(1000));
        Assert.False(watch.Observe(1000));
        Assert.True(watch.Observe(1000));
        Assert.Equal(4, watch.Streak);
    }

    [Fact]
    public void ReadAtThreshold_CountsAsSlow()
    {
        var watch = NewWatch();
        watch.Observe(30);
        watch.Observe(750);
        Assert.Equal(1, watch.Streak);
    }
}
