using Yaesu_Web_Control.Services.Sdr;
using Xunit;

namespace YaesuWebControl.Tests;

// #364 (Kevin): "No SDRplay install auto-detected". Auto-detect only looked
// in the two Program Files folders; it now asks the SDRplay installer's
// registry entry first, and keeps the defaults as the fallback.
public class SdrplayInstallDirsTests
{
    [Fact]
    public void Defaults_are_always_in_the_list_once()
    {
        var dirs = SdrplayDllResolver.StandardInstallDirs();
        Assert.Contains(@"C:\Program Files\SDRplay\API", dirs, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(@"C:\Program Files (x86)\SDRplay\API", dirs, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(dirs.Count, dirs.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
