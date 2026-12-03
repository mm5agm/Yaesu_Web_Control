using RadioWebControl.Core.Services.Propagation;

namespace RadioWebControl.Core.Tests.Propagation;

public sealed class SolarReportTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    // Trimmed copy of hamqsl.com/solarxml.php as served on 2026-12-03.
    private const string Feed = """
        <?xml version="1.0" encoding="UTF-8" ?>
        <solar>
        	<solardata>
        		<source url="http://www.hamqsl.com/solar.html">N0NBH</source>
        		<updated> 03 Dec 2026 0951 GMT</updated>
        		<solarflux>114</solarflux>
        		<aindex> 5</aindex>
        		<kindex> 1</kindex>
        		<xray>B6.2</xray>
        		<sunspots>80</sunspots>
        		<solarwind>430.5</solarwind>
        		<magneticfield>  4.2</magneticfield>
        		<calculatedconditions>
        			<band name="80m-40m" time="day">Fair</band>
        			<band name="30m-20m" time="day">Good</band>
        			<band name="17m-15m" time="day">Fair</band>
        			<band name="12m-10m" time="day">Poor</band>
        			<band name="80m-40m" time="night">Good</band>
        			<band name="30m-20m" time="night">Good</band>
        			<band name="17m-15m" time="night">Fair</band>
        			<band name="12m-10m" time="night">Poor</band>
        		</calculatedconditions>
        		<calculatedvhfconditions>
        			<phenomenon name="vhf-aurora" location="northern_hemi">Band Closed</phenomenon>
        			<phenomenon name="E-Skip" location="europe_6m">Band Closed</phenomenon>
        		</calculatedvhfconditions>
        		<geomagfield>VR QUIET</geomagfield>
        		<signalnoise>S0-S1</signalnoise>
        		<fof2></fof2>
        		<muf>NoRpt</muf>
        	</solardata>
        </solar>
        """;

    [Fact]
    public void Reads_the_numbers_and_bands()
    {
        var r = SolarXmlParser.Parse(Feed, T0)!;
        Assert.Equal("03 Dec 2026 0951 GMT", r.Updated);
        Assert.Equal(114, r.SolarFlux);
        Assert.Equal(80, r.Sunspots);
        Assert.Equal(5, r.AIndex);
        Assert.Equal(1, r.KIndex);
        Assert.Equal("B6.2", r.XRay);
        Assert.Equal(430.5, r.SolarWind);
        Assert.Equal(4.2, r.MagneticField);
        Assert.Equal("VR QUIET", r.GeomagField);
        Assert.Equal("S0-S1", r.SignalNoise);
        Assert.Equal("", r.Muf);   // NoRpt
        Assert.Equal(T0, r.FetchedUtc);

        Assert.Equal(4, r.Bands.Count);
        Assert.Equal(new BandCondition("80m-40m", "Fair", "Good"), r.Bands[0]);
        Assert.Equal(new BandCondition("12m-10m", "Poor", "Poor"), r.Bands[3]);
        Assert.Equal(new VhfCondition("E-Skip", "europe_6m", "Band Closed"), r.Vhf[1]);
    }

    [Fact]
    public void Missing_numbers_are_null_not_zero()
    {
        var r = SolarXmlParser.Parse("<solar><solardata><kindex>No Report</kindex></solardata></solar>", T0)!;
        Assert.Null(r.KIndex);
        Assert.Null(r.SolarFlux);
        Assert.Empty(r.Bands);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Service unavailable</html>")]
    [InlineData("not xml at all")]
    [InlineData("<!DOCTYPE solar [<!ENTITY x \"y\">]><solar><solardata/></solar>")]
    public void Anything_else_is_null(string body) => Assert.Null(SolarXmlParser.Parse(body, T0));

    [Fact]
    public async Task Fetches_once_an_hour_however_often_it_is_asked()
    {
        var now = T0;
        var fetches = 0;
        var cache = new SolarDataCache(_ => { fetches++; return Task.FromResult(Feed); }, () => now);

        Assert.NotNull(await cache.GetAsync());
        now = T0.AddMinutes(59);
        Assert.NotNull(await cache.GetAsync());
        Assert.Equal(1, fetches);

        now = T0.AddMinutes(61);
        Assert.NotNull(await cache.GetAsync());
        Assert.Equal(2, fetches);
    }

    [Fact]
    public async Task A_failed_fetch_keeps_the_last_report_and_waits_five_minutes()
    {
        var now = T0;
        var fetches = 0;
        var fail = false;
        var cache = new SolarDataCache(_ =>
        {
            fetches++;
            return fail ? throw new HttpRequestException("down") : Task.FromResult(Feed);
        }, () => now);

        var first = await cache.GetAsync();
        fail = true;
        now = T0.AddHours(2);
        Assert.Same(first, await cache.GetAsync());
        now = now.AddMinutes(4);
        Assert.Same(first, await cache.GetAsync());
        Assert.Equal(2, fetches);   // no retry inside five minutes

        fail = false;
        now = now.AddMinutes(2);
        Assert.NotSame(first, await cache.GetAsync());
        Assert.Equal(3, fetches);
    }

    [Fact]
    public async Task Nothing_before_the_first_good_fetch()
    {
        var cache = new SolarDataCache(_ => Task.FromResult("<html/>"), () => T0);
        Assert.Null(await cache.GetAsync());
    }
}
