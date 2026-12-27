using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FTX-1 profile, from its CAT manual (docs/manuals/FTX-1_CAT.txt). Only the
// S-meter labels come from a real FTX-1's log. The tests that matter most are the
// ones that hold commands back: VM; alone writes a memory channel on this
// radio, ST1; has been reported to move the transmitter, and some menu reads
// to lock the radio up.
public sealed class Ftx1CatTests
{
    private static Ftx1Cat WithAmplifier(string pc)
    {
        var cat = new Ftx1Cat();
        cat.FromRadio(pc);
        return cat;
    }

    // ---- What must never reach the radio ----

    [Theory]
    [InlineData("VM;", "VM000;")]
    public void HarmfulCommands_BecomeSafeOnes(string fromApp, string toRadio)
        => Assert.Equal(new Ftx1Exchange(toRadio, ""), new Ftx1Cat().FromApp(fromApp));

    [Theory]
    [InlineData("VM1;")]
    [InlineData("ST1;")]
    [InlineData("ST0;")]         // the side in use isn't known yet
    [InlineData("FT1;")]
    [InlineData("FT3;")]
    [InlineData("VS2;")]
    [InlineData("AM;")]
    [InlineData("MW001014074000+000000200000;")]
    [InlineData("MT001014074000+000000200000TAG         ;")]
    [InlineData("MR0010;")]
    [InlineData("MC001;")]
    [InlineData("EX010101;")]
    [InlineData("EX030101;")]
    [InlineData("EX0101;")]
    [InlineData("EX;")]
    [InlineData("SS04;")]
    [InlineData("RF0;")]
    [InlineData("AN0;")]
    [InlineData("RM9;")]
    [InlineData("QI;")]
    [InlineData("QR;")]
    [InlineData("LM01;")]
    [InlineData("ZZ;")]
    [InlineData("AC004;")]
    public void AnythingNotListed_IsRefusedAndNotSent(string command)
        => Assert.Equal(Ftx1Exchange.Refused, new Ftx1Cat().FromApp(command));

    [Fact]
    public void NoTwoLetterCommand_EverSendsABareVmOrStOrMemoryWrite()
    {
        var bodies = new[] { "", "0", "1", "2", "3", "00", "01", "11", "000", "001", "002", "0001", "014074000" };
        for (var a = 'A'; a <= 'Z'; a++)
        for (var b = 'A'; b <= 'Z'; b++)
        foreach (var body in bodies)
        {
            var sent = WithAmplifier("PC2050;").FromApp($"{a}{b}{body};").ToRadio;
            Assert.NotEqual("VM;", sent);
            Assert.False(sent.StartsWith("ST") || sent.StartsWith("AM") || sent.StartsWith("MW"), sent);
            Assert.False(sent.StartsWith("EX"), sent);
        }
    }

    // ---- MAIN and SUB: reported to start transmitting by itself in VS1 with
    //      FT0, and whatever the order in single receive ----

    private static Ftx1Cat On(char vs, char ft, Func<long>? clock = null)
    {
        var cat = new Ftx1Cat(clock);
        cat.FromRadio($"VS{vs};FT{ft};");
        return cat;
    }

    [Theory]
    [InlineData('0', '0', "VS1;", "FT1;VS1;VS;FT;")]
    [InlineData('1', '1', "VS0;", "VS0;FT0;VS;FT;")]
    [InlineData('0', '1', "VS1;", "FT1;VS1;VS;FT;")]
    [InlineData('0', '1', "ST0;", "VS0;FT0;VS;FT;")]   // split set on the radio, switched off here
    [InlineData('1', '0', "ST0;", "FT1;VS1;VS;FT;")]
    [InlineData('1', '0', "FT3;", "FT1;VS1;VS;FT;")]
    public void InDualReceive_TheTransmitterMovesWithTheSide_InTheSafeOrder(char vs, char ft, string asked, string sent)
    {
        var cat = On(vs, ft);
        Assert.Equal(new Ftx1Exchange("FR;", ""), cat.FromApp(asked));
        Assert.Equal(new Ftx1Exchange(sent, ""), cat.FromRadio("FR00;"));
    }

    [Fact]
    public void InSingleReceive_TheSideIsNotChanged_AndTheAppIsPutRight()
    {
        var cat = On('0', '0');
        cat.FromApp("VS1;");
        Assert.Equal(new Ftx1Exchange("", "?;VS0;FT0;"), cat.FromRadio("FR01;"));
        Assert.Equal(Ftx1Exchange.Nothing, cat.FromRadio("FR00;"));     // and not later either
    }

    [Fact]
    public void ALateAnswer_ChangesNothing()
    {
        long now = 0;
        var cat = On('0', '0', () => now);
        cat.FromApp("VS1;");
        now = 1001;
        Assert.Equal(Ftx1Exchange.Nothing, cat.FromRadio("FR00;"));
    }

    [Fact]
    public void SplitIsNeverSwitchedOn_AndTheSideAlreadyInUseSendsNothing()
    {
        Assert.Equal(Ftx1Exchange.Refused, On('0', '0').FromApp("ST1;"));
        Assert.Equal(Ftx1Exchange.Refused, On('0', '0').FromApp("FT1;"));
        Assert.Equal(Ftx1Exchange.Refused, On('1', '1').FromApp("FT0;"));
        Assert.Equal(Ftx1Exchange.Nothing, On('0', '0').FromApp("VS0;"));
        Assert.Equal(Ftx1Exchange.Nothing, On('1', '1').FromApp("ST0;"));
    }

    [Fact]
    public void SplitSetOnTheRadio_IsShown()
    {
        var cat = On('0', '0');
        Assert.Equal("FT1;ST1;", cat.FromRadio("FT1;").ToApp);
        Assert.Equal("ST1;", cat.FromApp("ST;").ToApp);
        Assert.Equal("VS1;ST0;", cat.FromRadio("VS1;").ToApp);
    }

    [Theory]
    [InlineData(500, false, "TX0;")]     // nobody asked: the radio keyed itself
    [InlineData(500, true, "")]
    [InlineData(1501, false, "")]
    public void TransmittingUnaskedAfterAChangeOfSide_IsStopped(int after, bool asked, string sent)
    {
        long now = 0;
        var cat = On('0', '0', () => now);
        cat.FromApp("VS1;");
        cat.FromRadio("FR00;");
        now = after;
        if (asked) cat.FromApp("TX1;");
        Assert.Equal(new Ftx1Exchange(sent, "TX1;"), cat.FromRadio("TX1;"));
    }

    [Fact]
    public async Task ThroughTheTransport_NoChangeOfSideInSingleReceive()
    {
        var radio = new StubRadio("FTX-1");
        using var link = new Ftx1CatTransport(radio);
        link.Open();
        var bytes = Encoding.ASCII.GetBytes("FR01;");
        radio.Write(bytes, 0, bytes.Length);
        await Send(link, "VS;FT;");
        Assert.StartsWith("?;", await Ask(link, "VS1;"));
        Assert.Equal("VS0", radio.Peek("VS"));
        Assert.Empty(radio.Faults);
    }

    // ---- S-meters: a real FTX-1 labels both answers SM0 ----

    [Fact]
    public void SMeterAnswers_AreLabelledByTheQuestion()
    {
        var cat = new Ftx1Cat(() => 0);
        Assert.Equal("SM0;", cat.FromApp("SM0;").ToRadio);
        Assert.Equal("SM1;", cat.FromApp("SM1;").ToRadio);
        Assert.Equal("SM0000;SM1106;", cat.FromRadio("SM0000;SM0106;").ToApp);
        cat.FromApp("SM1;");
        Assert.Equal("SM1109;", cat.FromRadio("SM1109;").ToApp);    // should the firmware ever be put right
    }

    [Fact]
    public void ALostSMeterAnswer_DoesNotMoveLaterOnesToTheOtherMeter()
    {
        long now = 0;
        var cat = new Ftx1Cat(() => now);
        cat.FromApp("SM0;");                                        // never answered
        now = 150;
        cat.FromApp("SM1;");
        now = 160;
        Assert.Equal("SM1106;", cat.FromRadio("SM0106;").ToApp);
        cat.FromApp("SM0;");
        Assert.Equal("SM0020;", cat.FromRadio("SM0020;").ToApp);
        Assert.Equal("", cat.FromRadio("SM0020;").ToApp);           // nobody asked
    }

    [Fact]
    public async Task ThroughTheTransport_EachSMeterHasItsOwnLabel()
    {
        using var link = new Ftx1CatTransport(new StubRadio("FTX-1"));
        link.Open();
        Assert.Matches("^SM1[0-9]{3};$", await AskMeter("SM1;"));
        Assert.Matches("^SM0[0-9]{3};$", await AskMeter("SM0;"));

        // A late answer is dropped on purpose, so a machine that pauses at the
        // wrong moment loses one, as a GitHub run did on 2026-12-27. YWC asks
        // again at its next poll; so does this. A wrong label still fails.
        async Task<string> AskMeter(string question)
        {
            var answer = "";
            for (var tries = 0; answer == "" && tries < 3; tries++)
                answer = await Ask(link, question);
            return answer;
        }
    }

    // ---- Power ----

    [Theory]
    [InlineData("PC2050;", "PC100;", "PC2100;", "")]
    [InlineData("PC2050;", "PC200;", "PC2100;", "PC100;")]
    [InlineData("PC1010;", "PC050;", "PC1010;", "PC010;")]
    [InlineData("PC1010;", "PC005;", "PC1005;", "")]
    public void Power_IsSentForTheAmplifierFitted(string answer, string set, string sent, string echoed)
        => Assert.Equal(new Ftx1Exchange(sent, echoed), WithAmplifier(answer).FromApp(set));

    [Fact]
    public void Power_IsNotSetUntilTheAmplifierIsKnown()
        => Assert.Equal(new Ftx1Exchange("PC;", "?;"), new Ftx1Cat().FromApp("PC050;"));

    [Fact]
    public void PowerAnswer_LosesTheAmplifierDigit()
    {
        var cat = new Ftx1Cat();
        Assert.Null(cat.FieldHeadOnly);
        Assert.Equal("PC050;", cat.FromRadio("PC2050;").ToApp);
        Assert.False(cat.FieldHeadOnly);
        Assert.Equal("PC010;", cat.FromRadio("PC1010;").ToApp);
        Assert.True(cat.FieldHeadOnly);
    }

    // ---- Noise blanker and noise reduction: one level, 0 = off ----

    [Fact]
    public void NoiseBlanker_OnUsesTheLastLevel_AndOffIsZero()
    {
        var cat = new Ftx1Cat();
        Assert.Equal("NB01;NL0007;", cat.FromRadio("NL0007;").ToApp);
        Assert.Equal("NL0000;", cat.FromApp("NB00;").ToRadio);
        Assert.Equal("NB00;NL0007;", cat.FromRadio("NL0000;").ToApp);
        Assert.Equal("NL0007;", cat.FromApp("NB01;").ToRadio);
    }

    [Fact]
    public void ALevelSetWhileOff_IsKeptAndDoesNotSwitchItOn()
    {
        var cat = new Ftx1Cat();
        cat.FromRadio("RL100;");
        Assert.Equal(new Ftx1Exchange("", "RL108;"), cat.FromApp("RL108;"));
        Assert.Equal("RL108;", cat.FromApp("NR11;").ToRadio);
    }

    // ---- Preamp follows the receiver's band ----

    [Fact]
    public void Preamp_IsChosenByBandNotReceiver()
    {
        var cat = new Ftx1Cat();
        Assert.Equal("PA02;", cat.FromApp("PA02;").ToRadio);
        Assert.Equal(new Ftx1Exchange("PA1;", "FB144174000;"), cat.FromRadio("FB144174000;"));
        Assert.Equal("PA1;", cat.FromApp("PA1;").ToRadio);
        Assert.Equal(new Ftx1Exchange("PA11;", "PA11;"), cat.FromApp("PA12;"));   // one amplifier there
        Assert.Equal("PA11;", cat.FromRadio("PA11;").ToApp);
        Assert.Equal("", cat.FromRadio("PA21;").ToApp);                            // nobody is on UHF
        cat.FromRadio("FB007074000;");
        Assert.Equal("PA01;PA11;", cat.FromRadio("PA01;").ToApp);                  // both on HF share it
    }

    [Theory]
    [InlineData(14_074_000, '0')]
    [InlineData(50_313_000, '0')]
    [InlineData(144_174_000, '1')]
    [InlineData(432_174_000, '2')]
    public void BandGroups(long hz, char group) => Assert.Equal(group, Ftx1Cat.BandGroup(hz));

    // ---- The smaller differences ----

    [Theory]
    [InlineData("RA01;", "RA01;", "")]
    [InlineData("RA03;", "RA01;", "RA01;")]     // 18 dB asked, 6 dB is all there is
    [InlineData("PR00;", "PR01;", "")]
    [InlineData("PR01;", "PR02;", "")]
    [InlineData("AC002;", "AC003;", "")]
    [InlineData("VS1;", "FR;", "")]             // asks before it changes anything
    [InlineData("RS;", "OS0;", "")]
    [InlineData("RS1;", "OS01;", "")]
    [InlineData("MC;", "MC0;", "")]
    [InlineData("MR001;", "MR00001;", "")]
    [InlineData("MT001;", "MT00001;", "")]
    [InlineData("RI3;", "RI0;", "")]
    [InlineData("KY0;", "KY00;", "")]
    [InlineData("KY1;", "KY11;", "")]
    [InlineData("KY6;", "KY01;", "")]
    [InlineData("KY9;", "KY04;", "")]
    [InlineData("KYA;", "KY05;", "")]
    [InlineData("EX020115;", "EX020115;", "")]
    [InlineData("EX020203;", "EX020203;", "")]      // CW WEIGHT read
    [InlineData("EX02020335;", "EX02020335;", "")]  // CW WEIGHT 3.5
    [InlineData("FA014074000;", "FA014074000;", "")]
    public void Commands(string fromApp, string toRadio, string toApp)
        => Assert.Equal(new Ftx1Exchange(toRadio, toApp), new Ftx1Cat().FromApp(fromApp));

    [Theory]
    [InlineData("PR02;", "PR01;")]
    [InlineData("PR01;", "PR00;")]
    [InlineData("PR11;", "")]                   // the microphone equalizer
    [InlineData("OS01;", "RS1;")]
    [InlineData("MC000012;", "MC012;")]
    [InlineData("IF00001014074000+000000C01000;", "IF001014074000+000000C01000;")]
    [InlineData("MD1H;", "MD1H;")]
    [InlineData("ST1;", "")]
    public void Answers(string fromRadio, string toApp)
        => Assert.Equal(toApp, new Ftx1Cat().FromRadio(fromRadio).ToApp);

    [Fact]
    public void AnAnswerInPieces_IsPutBackTogether()
    {
        var cat = new Ftx1Cat();
        Assert.Equal("", cat.FromRadio("PC2").ToApp);
        Assert.Equal("PC050;FA014074000;", cat.FromRadio("050;FA014074000;").ToApp);
    }

    [Fact]
    public void AMemoryName_IsWhereTheImportLooksForIt()
    {
        var mt = new Ftx1Cat().FromRadio("MT00001FT8 20M     ;").ToApp;
        Assert.True(mt.Length >= 40);
        Assert.Equal("FT8 20M", mt.Substring(28, Math.Min(12, mt.Length - 29)).TrimEnd());
        var mr = new Ftx1Cat().FromRadio("MR00001014074000+000000C00000;").ToApp;
        Assert.Equal("014074000", mr.Substring(5, 9));
        Assert.Equal('C', mr[21]);
    }

    // ---- Against the simulated FTX-1 ----

    // Sends commands that are answered. Waits for the answer (up to 2 s, as a slow
    // CI machine can take longer than 250 ms), then until 150 ms pass with nothing new.
    private static async Task<string> Ask(Ftx1CatTransport link, string commands)
    {
        var replies = new ConcurrentQueue<string>();
        void OnData(string text) => replies.Enqueue(text);
        link.DataReceived += OnData;
        var bytes = Encoding.ASCII.GetBytes(commands);
        link.Write(bytes, 0, bytes.Length);
        var waited = Stopwatch.StartNew();
        while (replies.IsEmpty && waited.ElapsedMilliseconds < 2000)
            await Task.Delay(10);
        var count = -1;
        while (count != replies.Count)
        {
            count = replies.Count;
            await Task.Delay(150);
        }
        link.DataReceived -= OnData;
        return string.Concat(replies);
    }

    // Sends commands whose answer, if any, the test doesn't need, and gives the
    // transport time to pass them on.
    private static async Task Send(Ftx1CatTransport link, string commands)
    {
        var bytes = Encoding.ASCII.GetBytes(commands);
        link.Write(bytes, 0, bytes.Length);
        await Task.Delay(250);
    }

    [Fact]
    public async Task ThroughTheTransport_TheAppSeesItsOwnDialect_AndNothingHarmfulArrives()
    {
        var radio = new StubRadio("FTX-1");
        using var link = new Ftx1CatTransport(radio);
        link.Open();

        Assert.Equal("ID0840;", await Ask(link, "ID;"));
        Assert.Equal("PC050;", await Ask(link, "PC;"));
        await Send(link, "PC100;");
        Assert.Equal("PC2100", radio.Peek("PC"));
        await Send(link, "NB01;");
        Assert.Equal("NL0005", radio.Peek("NL0"));
        Assert.Contains("NB01;", await Ask(link, "NB0;"));
        await Send(link, "FT;VS;");
        Assert.Equal("?;", await Ask(link, "ST1;"));
        Assert.Equal("FT0", radio.Peek("FT"));
        await Send(link, "VS1;");
        Assert.Equal("FT1", radio.Peek("FT"));
        Assert.Equal("VS1", radio.Peek("VS"));
        Assert.Equal("ST0;", await Ask(link, "ST;"));
        await Send(link, "VS0;");
        Assert.Equal("FT0", radio.Peek("FT"));
        Assert.Equal("VS0", radio.Peek("VS"));
        Assert.Equal("?;", await Ask(link, "EX030101;"));
        await Send(link, "VM;MW001014074000+000000200000;QI;AM;");
        Assert.Empty(radio.Faults);
    }

    [Fact]
    public async Task TheSimulatedFtx1_NoticesHarmfulCommands()
    {
        using var radio = new StubRadio("FTX-1");
        radio.Open();
        var bytes = Encoding.ASCII.GetBytes("VM;ST1;EX030101;VS1;");
        radio.Write(bytes, 0, bytes.Length);
        await Task.Delay(50);
        Assert.Equal(new[] { "VM", "ST1", "EX030101", "VS1 with FT0" }, radio.Faults);
    }

    // ---- The model's gates ----

    [Fact]
    public void Capabilities()
    {
        const string m = "FTX-1";
        Assert.True(RadioCapabilities.IsFtx1(m));
        Assert.False(RadioCapabilities.IsFtx1("FTdx10"));
        Assert.True(RadioCapabilities.IsDualReceiver(m));
        Assert.True(RadioCapabilities.HasTwoMetresAndSeventyCm(m));
        Assert.True(RadioCapabilities.SplitViaFtOnly(m));
        Assert.False(RadioCapabilities.CanSetSplit(m));
        Assert.True(RadioCapabilities.CanSetSplit("FTdx101MP"));
        Assert.True(RadioCapabilities.CanSelectRxVfo(m));
        Assert.False(RadioCapabilities.HasAntennaSelector(m));
        Assert.False(RadioCapabilities.HasRoofingFilterCat(m));
        Assert.False(RadioCapabilities.HasPaTemperatureMeter(m));
        Assert.False(RadioCapabilities.PollsTemperature(m));
        Assert.False(RadioCapabilities.HasCatVoiceRecording(m));
        Assert.False(RadioCapabilities.SupportsQmb(m));
        Assert.Equal(100, RadioCapabilities.MaxPowerWattsAt(m, 14_074_000));
        Assert.Equal(50, RadioCapabilities.MaxPowerWattsAt(m, 144_174_000));
        Assert.True(RadioCapabilities.IsTunableFrequency(m, 432_174_000));
        Assert.Empty(SetupWizardRoofing());
        static List<string> SetupWizardRoofing() => RoofingFilters.For(m, []).ToList();
    }

    [Theory]
    [InlineData('E', "PSK")]
    [InlineData('H', "C4FM-DN")]
    [InlineData('I', "C4FM-VW")]
    public void Modes(char code, string mode)
    {
        Assert.Equal(mode, CatCommands.ModeFromCode(code, "FTX-1"));
        Assert.Equal($"MD0{code};", CatCommands.FormatMode(mode));
        Assert.Contains(mode, RadioCapabilities.DigitalModes("FTX-1"));
    }

    [Fact]
    public void TheC4fmCodes_MeanNothingOnOtherModels()
    {
        Assert.Null(CatCommands.ModeFromCode('H', "FTdx101MP"));
        Assert.Null(CatCommands.ModeFromCode('I', "FT-991A"));
        Assert.Equal(new[] { "C4FM" }, RadioCapabilities.DigitalModes("FT-991A"));
        Assert.Equal(new[] { "PSK" }, RadioCapabilities.DigitalModes("FTdx10"));
    }
}
