using System.Globalization;
using RadioWebControl.Core.Services.Loggers.DxLab;

namespace RadioWebControl.Core.Tests.Loggers;

public class CommanderDdeTests
{
    private static readonly CultureInfo Uk = CultureInfo.GetCultureInfo("en-GB");
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    [Theory]
    [InlineData(14_025_000, "14025.000")]
    [InlineData(7_074_000, "7074.000")]
    [InlineData(1_840_500, "1840.500")]
    [InlineData(50_313_000, "50313.000")]
    [InlineData(0, "")]
    public void FormatKhz_IsBareKhzWithThreeDecimals(long hz, string expected) =>
        Assert.Equal(expected, CommanderDde.FormatKhz(hz, Uk));

    [Fact]
    public void FormatKhz_UsesThePcsDecimalMarkWithoutGrouping() =>
        Assert.Equal("14025,000", CommanderDde.FormatKhz(14_025_000, De));

    [Theory]
    [InlineData("14025.000", 14_025_000)]
    [InlineData("14025,5", 14_025_500)]
    [InlineData("14,025.50", 14_025_500)]
    [InlineData("14.025,50", 14_025_500)]
    [InlineData(" 7074 ", 7_074_000)]
    [InlineData("", 0)]
    [InlineData("abc", 0)]
    [InlineData("-5", 0)]
    public void ParseKhz_TakesEitherDecimalMark(string text, long hz) =>
        Assert.Equal(hz, CommanderDde.ParseKhz(text));

    [Theory]
    [InlineData("CW-U", "CW")]
    [InlineData("CW-L", "CW-R")]
    [InlineData("RTTY-L", "RTTY")]
    [InlineData("RTTY-U", "RTTY-R")]
    [InlineData("DATA-U", "DATA-U")]
    [InlineData("DATA-L", "DATA-L")]
    [InlineData("DATA-FM", "FM")]
    [InlineData("FM-N", "FM")]
    [InlineData("C4FM", "FM")]
    [InlineData("AM-N", "AM")]
    [InlineData("WFM", "WBFM")]
    [InlineData("PSK", "DATA-U")]
    [InlineData("usb", "USB")]
    [InlineData("LSB", "LSB")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void MapMode_GivesCommandersNames(string? app, string commander) =>
        Assert.Equal(commander, CommanderDde.MapMode(app));

    [Theory]
    [InlineData("CW", "CW-U")]
    [InlineData("CW-R", "CW-L")]
    [InlineData("RTTY", "RTTY-L")]
    [InlineData("RTTY-R", "RTTY-U")]
    [InlineData("DATA-U", "DATA-U")]
    [InlineData("DIGL", "DATA-L")]
    [InlineData("WBFM", "WFM")]
    [InlineData("USB", "USB")]
    [InlineData("SPEC", null)]
    public void AppMode_MapsBack(string commander, string? app) =>
        Assert.Equal(app, CommanderDde.AppMode(commander));

    [Theory]
    [InlineData("CW-U")]
    [InlineData("CW-L")]
    [InlineData("RTTY-L")]
    [InlineData("RTTY-U")]
    [InlineData("DATA-U")]
    [InlineData("DATA-L")]
    [InlineData("USB")]
    [InlineData("LSB")]
    [InlineData("AM")]
    public void Modes_RoundTrip(string app) =>
        Assert.Equal(app, CommanderDde.AppMode(CommanderDde.MapMode(app)));

    private static readonly CommanderSnapshot Rick = new(
        RxHz: 14_025_000, TxHz: 14_027_000, Split: true, Mode: "CW-U",
        RadioModel: "FTDX101MP", Transmitting: false,
        LastUpdateUtc: new DateTime(2026, 12, 11, 15, 4, 5, DateTimeKind.Utc));

    [Theory]
    [InlineData("FreqDisplay", "14025.000")]
    [InlineData("RcvFreq", "14025.000")]
    [InlineData("AltFreqDisplay", "14027.000")]
    [InlineData("XmitFreq", "14027.000")]
    [InlineData("Mode", "CW")]
    [InlineData("RadioMode", "CW")]
    [InlineData("RadioSplit", "1")]
    [InlineData("RadioModel", "FTDX101MP")]
    [InlineData("RadioName", "FTDX101MP")]
    [InlineData("RadioState", "RX")]
    [InlineData("RadioLastUpdate", "2026-12-11 15:04:05")]
    [InlineData("DDECommand", "")]
    public void ItemValue_KnownItems(string item, string expected)
    {
        Assert.Equal(expected, CommanderDde.ItemValue(item, Rick, out var known, Uk));
        Assert.True(known);
    }

    [Fact]
    public void ItemValue_NotSplit_TransmitsOnTheReceiveFrequency()
    {
        var s = Rick with { Split = false };
        Assert.Equal("14025.000", CommanderDde.ItemValue("XmitFreq", s, out _, Uk));
        Assert.Equal("0", CommanderDde.ItemValue("RadioSplit", s, out _, Uk));
    }

    [Fact]
    public void ItemValue_UnknownItemIsEmptyAndFlagged()
    {
        Assert.Equal("", CommanderDde.ItemValue("SomethingNew", Rick, out var known, Uk));
        Assert.False(known);
    }

    [Fact]
    public void ParseExecute_ReadsFields()
    {
        var e = CommanderDde.ParseExecute("000xcvrfreqmode<xcvrfreq:9>14025.00 <xcvrmode:2>CW<preservesplitanddual:1>Y\0")!;
        Assert.Equal(0, e.SenderId);
        Assert.Equal("xcvrfreqmode", e.Command);
        Assert.Equal("14025.00 ", e.Fields["xcvrfreq"]);
        Assert.Equal("CW", e.Fields["XCVRMODE"]);
        Assert.Equal("Y", e.Fields["preservesplitanddual"]);
    }

    [Fact]
    public void ParseExecute_FieldValuesMayHoldAngleBrackets()
    {
        var e = CommanderDde.ParseExecute("004newentry<entrycallsign:5>A<B>C<entrymode:2>CW")!;
        Assert.Equal("A<B>C", e.Fields["entrycallsign"]);
        Assert.Equal("CW", e.Fields["entrymode"]);
    }

    [Fact]
    public void ParseExecute_PlainArgument()
    {
        var e = CommanderDde.ParseExecute("000qsy14025.5")!;
        Assert.Equal("qsy", e.Command);
        Assert.Equal("14025.5", e.Rest);
    }

    [Theory]
    [InlineData("")]
    [InlineData("xx")]
    [InlineData("abcstart")]
    public void ParseExecute_NoIdIsNull(string text) => Assert.Null(CommanderDde.ParseExecute(text));

    [Fact]
    public void Classify_FreqModeIsATune()
    {
        var e = CommanderDde.ParseExecute("000xcvrfreqmode<xcvrfreq:8>14025.00<xcvrmode:2>CW")!;
        Assert.Equal(CommanderDde.RequestKind.Tune, CommanderDde.Classify(e, out var hz, out var mode));
        Assert.Equal(14_025_000, hz);
        Assert.Equal("CW-U", mode);
    }

    [Fact]
    public void Classify_QsyIsATune()
    {
        var e = CommanderDde.ParseExecute("000qsy7074")!;
        Assert.Equal(CommanderDde.RequestKind.Tune, CommanderDde.Classify(e, out var hz, out _));
        Assert.Equal(7_074_000, hz);
    }

    [Theory]
    [InlineData("000transmit")]
    [InlineData("006TRANSMIT")]
    [InlineData("000sendcw<cwtext:3>CQ ")]
    public void Classify_TransmitRequestsAreTransmit(string text) =>
        Assert.Equal(CommanderDde.RequestKind.Transmit, CommanderDde.Classify(CommanderDde.ParseExecute(text)!, out _, out _));

    [Theory]
    [InlineData("000receive")]
    [InlineData("000split<splitstate:1>Y")]
    [InlineData("000setfilter2")]
    public void Classify_OtherCommandsAreOther(string text) =>
        Assert.Equal(CommanderDde.RequestKind.Other, CommanderDde.Classify(CommanderDde.ParseExecute(text)!, out _, out _));

    [Fact]
    public void NewEntryCommand_IsWhatSpotCollectorSends() =>
        Assert.Equal("004newentry<entrycallsign:6>VP8PJ/<entryfreq:9>14025.000<entrymode:2>CW",
            CommanderDde.NewEntryCommand(" vp8pj/ ", 14_025_000, "CW-U", Uk));

    [Theory]
    [InlineData("USB", "SSB")]
    [InlineData("LSB", "SSB")]
    [InlineData("CW-U", "CW")]
    [InlineData("CW-L", "CW")]
    [InlineData("RTTY-L", "RTTY")]
    [InlineData("RTTY-U", "RTTY")]
    [InlineData("AM", "AM")]
    [InlineData("FM", "FM")]
    [InlineData("WFM", "FM")]
    [InlineData("DATA-U", null)]
    [InlineData("DATA-L", null)]
    [InlineData(null, null)]
    public void AdifMode_IsWhatDxKeeperLogs(string? app, string? adif) =>
        Assert.Equal(adif, CommanderDde.AdifMode(app));

    [Fact]
    public void NewEntryCommand_SendsSsbNotUsb() =>
        Assert.Equal("004newentry<entrycallsign:5>W2JAZ<entryfreq:9>14199.370<entrymode:3>SSB",
            CommanderDde.NewEntryCommand("W2JAZ", 14_199_370, "USB", Uk));

    [Fact]
    public void NewEntryCommand_LeavesOutDataModes() =>
        Assert.Equal("004newentry<entrycallsign:5>W2JAZ<entryfreq:9>14074.000",
            CommanderDde.NewEntryCommand("W2JAZ", 14_074_000, "DATA-U", Uk));

    [Fact]
    public void NewEntryCommand_LeavesOutWhatItDoesntHave() =>
        Assert.Equal("004newentry<entrycallsign:5>G4POP",
            CommanderDde.NewEntryCommand("G4POP", 0, null, Uk));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void NewEntryCommand_NoCallIsNull(string? call) =>
        Assert.Null(CommanderDde.NewEntryCommand(call, 14_025_000, "USB", Uk));

    [Fact]
    public void StartCommand_IsCommandersAnnouncement() =>
        Assert.Equal("000start", CommanderDde.StartCommand());
}
