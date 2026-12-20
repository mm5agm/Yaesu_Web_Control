using Yaesu_Web_Control.Services.SsbTiles;

namespace YaesuWebControl.Tests;

// SSB Tiles Scan (#332): steady steps, stop at the edge, Stop goes back the
// operator's delay, Back goes 2 s further each time.
public class SsbScanTrackTests
{
    // Scan up from 3,700,000 at 2 kHz a second, one step each 0.1 s for `seconds`.
    private static ScanTrack ScanFor(double seconds, int rate = 2000, long lo = 3_600_000, long hi = 3_800_000)
    {
        var t = new ScanTrack();
        t.Start(0, 3_700_000, 1, rate, lo, hi);
        for (int i = 1; i <= Math.Round(seconds * 10); i++)
            t.Step(i / 10.0, 0.1, out _);
        return t;
    }

    [Fact]
    public void StepsAtTheRate()
    {
        var t = new ScanTrack();
        t.Start(0, 3_700_000, 1, 2000, 3_600_000, 3_800_000);
        Assert.Equal(3_700_200, t.Step(0.1, 0.1, out var edge));
        Assert.False(edge);
        t.Start(0, 3_700_000, -1, 250, 3_600_000, 3_800_000);
        Assert.Equal(3_699_975, t.Step(0.1, 0.1, out _));
    }

    [Fact]
    public void StopsAtTheEdge()
    {
        var t = new ScanTrack();
        t.Start(0, 3_799_900, 1, 2000, 3_600_000, 3_800_000);
        Assert.Equal(3_800_000, t.Step(0.1, 0.1, out var edge));
        Assert.True(edge);
        Assert.False(t.Running);
        Assert.Null(t.Step(0.2, 0.1, out _));
    }

    [Fact]
    public void StartOutsideTheRangeIsClampedIn()
    {
        var t = new ScanTrack();
        t.Start(0, 3_500_000, 1, 2000, 3_600_000, 3_800_000);
        Assert.Equal(3_600_200, t.Step(0.1, 0.1, out _));
    }

    [Fact]
    public void StopGoesBackTheDelay()
    {
        var t = ScanFor(10);                   // now at 3,720,000
        Assert.Equal(3_712_000, t.Stop(10, 4)); // where it was at 6 s
        Assert.False(t.Running);
    }

    [Fact]
    public void StopWithNoDelayStaysPut()
    {
        var t = ScanFor(10);
        Assert.Equal(3_720_000, t.Stop(10, 0));
    }

    [Fact]
    public void BackGoesTwoSecondsFurtherEachTime()
    {
        var t = ScanFor(10);
        t.Stop(10, 4);
        Assert.Equal(3_708_000, t.Back(out var atStart));   // 6 s back
        Assert.False(atStart);
        Assert.Equal(6, t.BackSeconds(4));
        Assert.Equal(3_704_000, t.Back(out _));             // 8 s back
        Assert.Equal(3_700_000, t.Back(out atStart));       // 10 s: where it began
        Assert.True(atStart);
        Assert.Equal(3_700_000, t.Back(out _));             // and no further
    }

    [Fact]
    public void BackWorksAfterTheEdge()
    {
        var t = new ScanTrack();
        t.Start(0, 3_799_000, 1, 2000, 3_600_000, 3_800_000);
        for (int i = 1; i <= 5; i++) t.Step(i / 10.0, 0.1, out _);   // edge at 0.5 s
        Assert.Equal(3_799_000, t.Back(out _));
    }

    [Fact]
    public void NoBackBeforeAScanOrAfterForget()
    {
        var t = new ScanTrack();
        Assert.Null(t.Back(out _));
        t = ScanFor(3);
        t.Stop(3, 2);
        t.Forget();
        Assert.Null(t.Back(out _));
    }

    [Fact]
    public void NoBackWhileStillScanning()
    {
        var t = ScanFor(3);
        Assert.Null(t.Back(out _));
    }
}
