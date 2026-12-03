using RadioWebControl.Core.Services.Callsign;

namespace RadioWebControl.Core.Tests.Callsign;

public sealed class CallsignLookupTests : IDisposable
{
    private static readonly DateTime T0 = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-callsign-" + Guid.NewGuid().ToString("N"));
    private string SettingsPath => Path.Combine(_dir, "callsign-lookup.json");

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (DirectoryNotFoundException) { }
    }

    // Shapes from hamqth.com/developers.php and the QRZ XML spec.
    private const string HamQthLogin = """
        <?xml version="1.0"?>
        <HamQTH version="2.8" xmlns="https://www.hamqth.com">
        <session><session_id>09b0ae90050be03c452ad235a1f2915ad684393c</session_id></session>
        </HamQTH>
        """;

    private const string HamQthSearch = """
        <?xml version="1.0"?>
        <HamQTH version="2.8" xmlns="https://www.hamqth.com">
        <search>
          <callsign>ok2cqr</callsign>
          <nick>Petr</nick>
          <qth>Neratovice</qth>
          <country>Czech Republic</country>
          <itu>28</itu>
          <cq>15</cq>
          <grid>jo70gg</grid>
          <adr_name>Petr Hlozek</adr_name>
          <adr_street1>17. listopadu 1065</adr_street1>
          <lotw>Y</lotw>
          <eqsl>N</eqsl>
          <email>someone@example.com</email>
          <latitude>50.07</latitude>
          <longitude>14.42</longitude>
        </search>
        </HamQTH>
        """;

    private const string HamQthExpired = """
        <?xml version="1.0"?>
        <HamQTH version="2.8" xmlns="https://www.hamqth.com">
        <session><error>Session does not exist or expired</error></session>
        </HamQTH>
        """;

    private const string HamQthNotFound = """
        <?xml version="1.0"?>
        <HamQTH version="2.8" xmlns="https://www.hamqth.com">
        <session><error>Callsign not found</error></session>
        </HamQTH>
        """;

    private const string HamQthBadLogin = """
        <?xml version="1.0"?>
        <HamQTH version="2.8" xmlns="https://www.hamqth.com">
        <session><error>Wrong user name or password</error></session>
        </HamQTH>
        """;

    private const string QrzSearch = """
        <?xml version="1.0" encoding="utf-8" ?>
        <QRZDatabase version="1.34" xmlns="http://xmldata.qrz.com">
          <Callsign>
            <call>AA7BQ</call>
            <fname>FRED L</fname>
            <name>LLOYD</name>
            <addr1>8711 E PINNACLE PEAK RD 193</addr1>
            <addr2>SCOTTSDALE</addr2>
            <state>AZ</state>
            <country>United States</country>
            <lat>34.23</lat>
            <lon>-111.34</lon>
            <grid>DM32af</grid>
            <county>Maricopa</county>
            <cqzone>3</cqzone>
            <ituzone>6</ituzone>
            <lotw>1</lotw>
            <eqsl>0</eqsl>
            <qslmgr>DIRECT</qslmgr>
          </Callsign>
          <Session>
            <Key>2331uf894c4bd29f3923f3bacf02c532d7bd9</Key>
            <Count>123</Count>
          </Session>
        </QRZDatabase>
        """;

    [Fact]
    public void HamQth_search_reads_the_station_and_leaves_out_address_and_email()
    {
        var r = CallbookXml.ParseHamQth(HamQthSearch);
        var i = r.Info!;
        Assert.Equal("OK2CQR", i.Call);
        Assert.Equal("Petr Hlozek", i.Name);
        Assert.Equal("Neratovice", i.Qth);
        Assert.Equal("Czech Republic", i.Country);
        Assert.Equal("JO70gg", i.Grid);
        Assert.Equal(15, i.CqZone);
        Assert.Equal(28, i.ItuZone);
        Assert.True(i.Lotw);
        Assert.False(i.Eqsl);
        Assert.Equal(50.07, i.Lat);
        Assert.Equal("HamQTH", i.Source);
        Assert.DoesNotContain("example.com", i.ToString());
        Assert.DoesNotContain("listopadu", i.ToString());
    }

    [Fact]
    public void HamQth_login_and_errors()
    {
        Assert.Equal("09b0ae90050be03c452ad235a1f2915ad684393c", CallbookXml.ParseHamQth(HamQthLogin).SessionKey);
        Assert.Equal("Wrong user name or password", CallbookXml.ParseHamQth(HamQthBadLogin).Error);
        Assert.NotEqual("", CallbookXml.ParseHamQth("<html>down</html>").Error);
        Assert.NotEqual("", CallbookXml.ParseHamQth("<!DOCTYPE x [<!ENTITY a \"b\">]><HamQTH/>").Error);
    }

    [Fact]
    public void Qrz_search_reads_the_station()
    {
        var r = CallbookXml.ParseQrz(QrzSearch);
        Assert.Equal("2331uf894c4bd29f3923f3bacf02c532d7bd9", r.SessionKey);
        var i = r.Info!;
        Assert.Equal("AA7BQ", i.Call);
        Assert.Equal("Fred L Lloyd", i.Name);
        Assert.Equal("SCOTTSDALE", i.Qth);
        Assert.Equal("AZ", i.State);
        Assert.Equal("Maricopa", i.County);
        Assert.Equal("DM32af", i.Grid);
        Assert.Equal(3, i.CqZone);
        Assert.Equal("DIRECT", i.QslVia);
        Assert.True(i.Lotw);
        Assert.DoesNotContain("PINNACLE", i.ToString());
    }

    [Fact]
    public void Qrz_errors_and_the_no_subscription_message()
    {
        var r = CallbookXml.ParseQrz("""
            <QRZDatabase version="1.34" xmlns="http://xmldata.qrz.com"><Session>
            <Error>Not found: XX9XX</Error><Key>k</Key></Session></QRZDatabase>
            """);
        Assert.Equal("Not found: XX9XX", r.Error);
        var m = CallbookXml.ParseQrz("""
            <QRZDatabase version="1.34" xmlns="http://xmldata.qrz.com">
            <Callsign><call>G4ABC</call><fname>JOHN</fname><name>SMITH</name><country>England</country></Callsign>
            <Session><Key>k</Key><Message>A subscription is required to access the complete record.</Message></Session></QRZDatabase>
            """);
        Assert.Equal("John Smith", m.Info!.Name);
        Assert.Contains("subscription", m.Message);
    }

    [Theory]
    [InlineData(" mm5agm ", "MM5AGM")]
    [InlineData("ea8/g4abc", "EA8/G4ABC")]
    [InlineData("G4ABC/P", "G4ABC/P")]
    [InlineData("", null)]
    [InlineData("HELLO", null)]
    [InlineData("12345", null)]
    [InlineData("G4ABC/", null)]
    [InlineData("G4 ABC", null)]
    [InlineData("<script>", null)]
    public void Callsigns_are_checked(string input, string? expected) => Assert.Equal(expected, CallsignText.Normalise(input));

    [Fact]
    public void Settings_keep_the_password_when_it_is_left_blank_and_forget_it_with_no_callbook()
    {
        var store = new CallsignLookupSettingsStore(SettingsPath);
        Assert.False(store.Load().IsSetUp);
        store.Save("HamQTH", " mm5agm ", "secret");
        var again = new CallsignLookupSettingsStore(SettingsPath).Load();
        Assert.Equal(new CallsignLookupSettings("hamqth", "mm5agm", "secret"), again);

        Assert.Equal("secret", store.Save("hamqth", "mm5agm", "").Password);   // blank keeps it
        Assert.Equal("", store.Save("hamqth", "someone", "").Password);        // not for another user
        store.Save("hamqth", "mm5agm", "secret");
        Assert.Equal(CallsignLookupSettings.Empty, store.Save("none", "mm5agm", ""));
        Assert.DoesNotContain("secret", File.ReadAllText(SettingsPath));
    }

    private (CallsignLookupService Service, List<string> Asked) Service(Func<string, string> answer, string provider = "hamqth")
    {
        var store = new CallsignLookupSettingsStore(SettingsPath);
        store.Save(provider, "me", "pw");
        var asked = new List<string>();
        var now = T0;
        var svc = new CallsignLookupService((u, _) => { asked.Add(u.ToString()); return Task.FromResult(answer(u.ToString())); }, store, () => now);
        return (svc, asked);
    }

    [Fact]
    public async Task Logs_in_once_and_keeps_answers()
    {
        var (svc, asked) = Service(u => u.Contains("u=") ? HamQthLogin : HamQthSearch);
        var a = await svc.LookupAsync("ok2cqr");
        Assert.Equal("OK2CQR", a.Info!.Call);
        var b = await svc.LookupAsync("OK2CQR");
        Assert.Same(a, b);
        Assert.Equal(2, asked.Count);   // one login, one search
        Assert.Contains("prg=RadioWebControl", asked[1]);
    }

    [Fact]
    public async Task An_expired_session_logs_in_again_once()
    {
        var searches = 0;
        var (svc, asked) = Service(u => u.Contains("u=") ? HamQthLogin : searches++ == 0 ? HamQthExpired : HamQthSearch);
        var r = await svc.LookupAsync("OK2CQR");
        Assert.NotNull(r.Info);
        Assert.Equal(4, asked.Count);   // login, expired, login, search
    }

    [Fact]
    public async Task Not_found_bad_login_offline_and_not_set_up()
    {
        var (svc, _) = Service(u => u.Contains("u=") ? HamQthLogin : HamQthNotFound);
        Assert.Equal(LookupResult.NotFound, (await svc.LookupAsync("XX9XX")).Error);
        Assert.Equal(LookupResult.BadCall, (await svc.LookupAsync("hello")).Error);

        var (bad, _) = Service(_ => HamQthBadLogin);
        var r = await bad.LookupAsync("OK2CQR");
        Assert.Equal(LookupResult.LoginFailed, r.Error);
        Assert.Equal("Wrong user name or password", r.Message);

        var store = new CallsignLookupSettingsStore(SettingsPath);
        var off = new CallsignLookupService((_, _) => throw new HttpRequestException("no net"), store, () => T0);
        Assert.Equal(LookupResult.Offline, (await off.LookupAsync("OK2CQR")).Error);

        store.Save("none", "", "");
        Assert.Equal(LookupResult.NotSetUp, (await off.LookupAsync("OK2CQR")).Error);
    }

    [Fact]
    public async Task Qrz_uses_its_own_urls_and_escapes_the_login()
    {
        var store = new CallsignLookupSettingsStore(SettingsPath);
        var asked = new List<string>();
        var svc = new CallsignLookupService((u, _) => { asked.Add(u.AbsoluteUri); return Task.FromResult(QrzSearch); }, store, () => T0);
        var test = await svc.SaveAndTestAsync("qrz", "aa7bq", "p&w;d");
        Assert.Equal("", test.Error);
        Assert.StartsWith("https://xmldata.qrz.com/xml/current/?username=aa7bq;password=p%26w%3Bd;agent=RadioWebControl", asked[0]);
        var r = await svc.LookupAsync("AA7BQ");
        Assert.Equal("QRZ.com", r.Info!.Source);
        Assert.Contains("s=2331uf894c4bd29f3923f3bacf02c532d7bd9;callsign=AA7BQ", asked[1]);
    }
}
