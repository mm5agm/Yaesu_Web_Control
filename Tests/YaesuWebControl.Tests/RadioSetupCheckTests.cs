using System.Reflection;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.RadioSetup;

namespace YaesuWebControl.Tests;

/// <summary>
/// The Radio setup check: which settings each radio gets, what counts as wrong,
/// what "Set it for me" sends, and that everything is read back.
/// </summary>
public class RadioSetupCheckTests
{
    private static (FakeCat Cat, RadioStateService State, RadioSetupCheck Check) New(string model = "FTdx101MP", int activeVfo = 0)
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(RadioCapabilities.IsSingleReceiver(model), activeVfo);
        state.RadioModel = model;
        state.ModeA = state.ModeB = "DATA-U";
        var client = DispatchProxy.Create<ICatClient, FakeCat>();
        var cat = (FakeCat)(object)client;
        cat.ShortSh = model is "FT-991A" or "FTDX3000";
        return (cat, state, new RadioSetupCheck(client, state, model));
    }

    [Theory]
    [InlineData("FTdx101MP", "data-source,data-port,data-filter")]
    [InlineData("FTdx101D", "data-source,data-port,data-filter")]
    [InlineData("FTdx10", "data-source,data-port,data-filter")]
    [InlineData("FT-991A", "data-source,data-port,data-filter")]
    [InlineData("FT-710", "data-source,data-filter")]
    [InlineData("FTDX3000", "data-filter")]
    [InlineData("FTX-1", "data-filter")]
    [InlineData("FT-847", "")]
    public void EachRadioGetsItsOwnItems(string model, string ids) =>
        Assert.Equal(ids, string.Join(",", New(model).Check.Ids));

    [Fact]
    public void WhatIsLeftOutIsSaid()
    {
        Assert.Null(New().Check.LeftOut);
        Assert.Contains("FTDX3000", New("FTDX3000").Check.LeftOut);
    }

    [Theory]
    [InlineData("FTdx101MP", "010413", "0", "data-source", "fix")]     // MIC
    [InlineData("FTdx101MP", "010413", "1", "data-source", "ok")]      // REAR
    [InlineData("FTdx101MP", "010414", "0", "data-port", "fix")]       // DATA
    [InlineData("FTdx101MP", "010414", "1", "data-port", "ok")]        // USB
    [InlineData("FTdx10", "010415", "0", "data-source", "fix")]
    [InlineData("FTdx10", "010416", "1", "data-port", "ok")]
    [InlineData("FT-710", "010414", "0", "data-source", "fix")]        // MIC
    [InlineData("FT-710", "010414", "1", "data-source", "ok")]         // USB
    [InlineData("FT-710", "010414", "2", "data-source", "fix")]        // REAR: the RTTY/DATA socket
    [InlineData("FT-710", "010414", "3", "data-source", "ok")]         // AUTO: USB when keyed by CAT
    [InlineData("FT-991A", "070", "1", "data-source", "ok")]
    [InlineData("FT-991A", "072", "1", "data-port", "fix")]            // DATA
    [InlineData("FT-991A", "072", "2", "data-port", "ok")]             // USB
    public async Task TheSoundMenusNeedUsb(string model, string address, string raw, string id, string state)
    {
        var (cat, _, check) = New(model);
        cat.Menu[address] = raw;
        Assert.Equal(state, (await check.ReadAllAsync()).Single(i => i.Id == id).State);
        Assert.Empty(cat.Sets);
    }

    [Theory]
    [InlineData("FTdx101MP", "data-source", "010413", "0", "EX0104131;")]
    [InlineData("FTdx101D", "data-port", "010414", "0", "EX0104141;")]
    [InlineData("FTdx10", "data-source", "010415", "0", "EX0104151;")]
    [InlineData("FTdx10", "data-port", "010416", "0", "EX0104161;")]
    [InlineData("FT-710", "data-source", "010414", "0", "EX0104141;")]
    [InlineData("FT-991A", "data-source", "070", "0", "EX0701;")]
    [InlineData("FT-991A", "data-port", "072", "1", "EX0722;")]
    public async Task SettingSendsTheRadiosOwnValueAndReadsItBack(string model, string id, string address, string raw, string sent)
    {
        var (cat, _, check) = New(model);
        cat.Menu[address] = raw;
        var r = await check.SetAsync(id);
        Assert.Null(r.Error);
        Assert.Equal("ok", r.Item!.State);
        Assert.Equal(new[] { sent }, cat.Sets);
    }

    [Fact]
    public async Task ASettingTheRadioIgnoresOrRefusesIsNotReportedAsDone()
    {
        var (cat, _, check) = New();
        cat.Menu["010414"] = "0";
        cat.IgnoreSets = true;
        var r = await check.SetAsync("data-port");
        Assert.Equal("The radio still has DATA.", r.Error);
        Assert.Equal("fix", r.Item!.State);

        cat.Width = "08";
        cat.RefuseSets = true;
        Assert.Equal("The radio refused it.", (await check.SetAsync("data-filter")).Error);
    }

    [Theory]
    [InlineData("FTdx101MP", "DATA-U", "08", "fix")]        // 400 Hz
    [InlineData("FTdx101MP", "DATA-L", "16", "fix")]        // 2000 Hz
    [InlineData("FTdx101MP", "DATA-U", "17", "ok")]         // 2400 Hz
    [InlineData("FTdx101MP", "DATA-U", "18", "ok")]         // 3000 Hz
    [InlineData("FTdx101MP", "DATA-U", "00", "optional")]   // the radio's default
    [InlineData("FTdx101MP", "USB", "08", "manual")]
    [InlineData("FTdx101MP", "CW-U", "08", "manual")]
    [InlineData("FTDX3000", "DATA-U", "16", "ok")]          // 2400 Hz, its widest
    public async Task TheFilterIsOnlyJudgedInADataMode(string model, string mode, string code, string state)
    {
        var (cat, radio, check) = New(model);
        radio.ModeA = mode;
        cat.Width = code;
        Assert.Equal(state, (await check.ReadAllAsync()).Single(i => i.Id == "data-filter").State);
        Assert.Empty(cat.Sets);
    }

    [Theory]
    [InlineData("FTdx101MP", 0, "SH0021;", "4000 Hz")]
    [InlineData("FTdx101MP", 1, "SH1021;", "4000 Hz")]      // SUB in use
    [InlineData("FTdx10", 1, "SH0021;", "4000 Hz")]         // one receiver: always P1 = 0
    [InlineData("FT-991A", 0, "NA00;SH017;", "3000 Hz")]
    [InlineData("FTDX3000", 0, "NA00;SH016;", "2400 Hz")]   // as wide as it goes
    public async Task ANarrowFilterIsOpened(string model, int activeVfo, string sent, string now)
    {
        var (cat, _, check) = New(model, activeVfo);
        cat.Width = "08";
        var r = await check.SetAsync("data-filter");
        Assert.Null(r.Error);
        Assert.Equal(now, r.Item!.Now);
        Assert.Equal(new[] { sent }, cat.Sets);
        Assert.Equal(model.StartsWith("FTdx10") ? 2 : 1, cat.Dispatched.Count);   // the pages are told the new width, and the roofing filter
    }

    [Theory]
    [InlineData("FTdx101MP", '9', "4000 Hz", "fix", "4000 Hz behind a 600 Hz roofing filter", "RF01;SH0021;", '6')]   // found on the real radio
    [InlineData("FTdx101MP", '9', "3000 Hz", "fix", "4000 Hz behind a 600 Hz roofing filter", "RF02;SH0018;", '7')]
    [InlineData("FTdx101MP", '7', "4000 Hz", "ok", "4000 Hz behind a 3 kHz roofing filter", "RF01;SH0021;", '6')]
    [InlineData("FTdx101MP", '6', "3000 Hz", "ok", "4000 Hz", "SH0018;", '6')]                                  // never narrowed
    [InlineData("FTdx10", '9', "4000 Hz", "fix", "4000 Hz behind a 500 Hz roofing filter", "RF01;SH0021;", '6')]
    public async Task ARoofingFilterNarrowerThanTheWidthIsSaidAndOpened(string model, char roof, string choice, string state, string now, string sent, char after)
    {
        var (cat, _, check) = New(model);
        cat.Width = "21";
        cat.Roof = roof;
        var before = (await check.ReadAllAsync()).Single(i => i.Id == "data-filter");
        Assert.Equal((state, now), (before.State, before.Now));

        var r = await check.SetAsync("data-filter", choice: choice);
        Assert.Null(r.Error);
        Assert.Equal(("ok", choice), (r.Item!.State, r.Item.Now));
        Assert.Equal(sent, string.Concat(cat.Sets));
        Assert.Equal(after, cat.Roof);
    }

    [Fact]
    public async Task NothingIsSentWhenItShouldNotBe()
    {
        var (cat, state, check) = New();
        Assert.NotNull((await check.SetAsync("data-source")).Error);     // no answer to the read
        Assert.NotNull((await check.SetAsync("pc-keying")).Error);       // not one of ours

        cat.Menu["010413"] = "1";
        Assert.Null((await check.SetAsync("data-source")).Error);        // right already

        cat.Menu["010413"] = "0";
        state.IsTransmitting = true;
        Assert.Contains("transmitting", (await check.SetAsync("data-source")).Error);
        Assert.Empty(cat.Sets);
    }

    [Theory]
    [InlineData("FTdx101MP", 0, "MD0C;SH0021;")]
    [InlineData("FTdx101MP", 1, "MD1C;SH1021;")]        // SUB in use
    [InlineData("FTdx10", 1, "MD1C;SH0021;")]           // MD has a VFO B, SH doesn't
    [InlineData("FT-991A", 1, "MD0C;NA00;SH017;")]      // no MD1: MD0 is the VFO in use
    public async Task FromAnotherModeItOpensTheDataFilterAndStaysThere(string model, int activeVfo, string sent)
    {
        var (cat, state, check) = New(model, activeVfo);
        state.ModeA = state.ModeB = "USB";
        cat.UseMode('2');
        cat.Widths['2'] = "05";
        cat.Widths['C'] = "08";

        var before = (await check.ReadAllAsync()).Single(i => i.Id == "data-filter");
        var widest = model == "FT-991A" ? "3000 Hz" : "4000 Hz";
        Assert.Equal(("manual", widest), (before.State, before.Want));
        Assert.Contains("USB", before.Note);
        Assert.Empty(cat.Sets);                                    // checking never changes the mode

        var r = await check.SetAsync("data-filter");
        Assert.Null(r.Error);
        Assert.Equal(("ok", widest), (r.Item!.State, r.Item.Now));
        Assert.Contains("in DATA-U now. It was in USB", r.Item.Note);
        Assert.Equal(sent, string.Concat(cat.Sets));
        Assert.Equal("05", cat.Widths['2']);                       // USB's own filter is left alone
        Assert.Equal(model == "FT-991A" ? 2 : 3, cat.Dispatched.Count);   // the pages get the mode, width and roofing filter again
    }

    [Fact]
    public async Task FromAnotherModeAFilterThatHasTheWidthIsLeftAlone()
    {
        var (cat, state, check) = New();
        state.ModeA = "CW-U";
        cat.UseMode('3');
        cat.Widths['C'] = "17";
        var r = await check.SetAsync("data-filter", choice: "2400 Hz");
        Assert.Null(r.Error);
        Assert.Equal("2400 Hz", r.Item!.Now);
        Assert.Equal(new[] { "MD0C;" }, cat.Sets);
    }

    [Fact]
    public async Task FromAnotherModeTheModeComesBackWhenTheFilterIsRefused()
    {
        var (cat, state, check) = New();
        state.ModeA = "USB";
        cat.UseMode('2');
        cat.Widths['C'] = "08";
        cat.RefuseSets = true;                                     // the filter; the mode is taken
        var r = await check.SetAsync("data-filter");
        Assert.Equal("The radio refused it.", r.Error);
        Assert.Equal(("manual", "4000 Hz"), (r.Item!.State, r.Item.Want));
        Assert.Equal('2', cat.ModeNow);
    }

    [Theory]
    [InlineData("FTdx101MP", "4000 Hz,3500 Hz,3200 Hz,3000 Hz,2400 Hz")]
    [InlineData("FT-991A", "3000 Hz,2400 Hz")]
    [InlineData("FTDX3000", "2400 Hz")]
    public async Task TheWidthsOfferedAreTheRadiosOwn(string model, string widths)
    {
        var (cat, _, check) = New(model);
        cat.Width = "16";
        Assert.Equal(widths, string.Join(",", check.ChoicesFor("data-filter")));
        Assert.Equal(widths, string.Join(",", (await check.ReadAllAsync()).Single(i => i.Id == "data-filter").Choices!));
        Assert.Empty(check.ChoicesFor("data-source"));
    }

    [Fact]
    public async Task AWidthThatIsOkCanStillBeChanged()
    {
        var (cat, _, check) = New();
        cat.Width = "18";
        Assert.Equal("3200 Hz", (await check.SetAsync("data-filter", choice: "3200 Hz")).Item!.Now);
        Assert.Equal("4000 Hz", (await check.SetAsync("data-filter", choice: "4000 Hz")).Item!.Now);
        Assert.Equal(new[] { "SH0019;", "SH0021;" }, cat.Sets);

        cat.IgnoreSets = true;
        Assert.Equal("The radio still has 4000 Hz.", (await check.SetAsync("data-filter", choice: "3000 Hz")).Error);
        cat.Sets.Clear();
        Assert.NotNull((await check.SetAsync("data-filter", choice: "600 Hz")).Error);    // not on the list
        Assert.Empty(cat.Sets);
    }

    [Fact]
    public async Task AModeThatDoesNotComeBackIsSaid()
    {
        var (cat, state, check) = New();
        state.ModeA = "USB";
        cat.UseMode('2');
        cat.Widths['C'] = "08";
        cat.StuckInData = cat.IgnoreSets = true;
        var r = await check.SetAsync("data-filter");
        Assert.Equal("The radio still has 400 Hz. The radio didn't go back to USB: choose USB again.", r.Error);
        Assert.Equal("manual", r.Item!.State);
    }

    [Fact]
    public async Task WithNoAnswerToTheModeNothingIsSent()
    {
        var (cat, state, check) = New();
        state.ModeA = "USB";
        cat.NoMode = true;
        Assert.NotNull((await check.SetAsync("data-filter")).Error);
        Assert.Empty(cat.Sets);
    }

    /// <summary>A radio with a menu, a mode and a filter for each mode. Any other call fails the test.</summary>
    public class FakeCat : DispatchProxy
    {
        public bool ShortSh { get; set; }
        public List<string> Dispatched { get; } = new();
        public Dictionary<string, string> Menu { get; } = new();
        /// <summary>The receiver's mode as MD's code, and the width code each mode has.</summary>
        public char ModeNow { get; private set; } = 'C';
        public Dictionary<char, string> Widths { get; } = new();
        public string Width { get => Widths.GetValueOrDefault(ModeNow, "18"); set => Widths[ModeNow] = value; }
        public void UseMode(char code) => ModeNow = code;
        /// <summary>The roofing filter as RF answers it.</summary>
        public char Roof { get; set; } = '6';
        public bool StuckInData { get; set; }
        public bool NoMode { get; set; }
        public bool IgnoreSets { get; set; }
        public bool RefuseSets { get; set; }
        public List<string> Sets { get; } = new();

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case nameof(ICatClient.SendCommandAsync):
                    var command = ((string)args![0]!).TrimEnd(';');
                    // As the radio answers: SH0018;, or SH018; with no fixed 0.
                    if (command.StartsWith("SH")) return Task.FromResult($"{command}{(ShortSh ? "" : "0")}{Width};");
                    if (command is "RF0" or "RF1") return Task.FromResult($"{command}{Roof};");
                    if (command is "MD0" or "MD1") return Task.FromResult(NoMode ? "" : $"{command}{ModeNow};");
                    if (!command.StartsWith("EX")) break;
                    var body = command[2..];
                    if (Menu.TryGetValue(body, out var v)) return Task.FromResult($"EX{body}{v};");
                    if (Menu.Keys.FirstOrDefault(k => body.StartsWith(k)) is not { } address) return Task.FromResult("");
                    Sets.Add(command + ";");
                    if (!IgnoreSets) Menu[address] = body[address.Length..];
                    return Task.FromResult("");
                case nameof(ICatClient.SendSetAsync):
                    var set = (string)args![0]!;
                    if (set.StartsWith("MD"))
                    {
                        Sets.Add(set);
                        if (!StuckInData || set[3] == 'C') ModeNow = set[3];
                        return Task.CompletedTask;
                    }
                    if (RefuseSets) return Task.FromException(new CatRejectedException(set));
                    Sets.Add(set);
                    if (IgnoreSets) return Task.CompletedTask;
                    // The real FTdx101MP goes back to 3000 Hz when its roofing filter is changed.
                    if (set.StartsWith("RF")) { Roof = " 6789A"[set[3] - '0']; Width = "18"; }
                    else Width = set.TrimEnd(';')[^2..];
                    return Task.CompletedTask;
                case nameof(ICatClient.SendCommandAndDispatchAsync):
                    Dispatched.Add((string)args![0]!);
                    return Task.CompletedTask;
            }
            throw new InvalidOperationException($"The check must not call {method.Name} {args?[0]}.");
        }
    }
}
