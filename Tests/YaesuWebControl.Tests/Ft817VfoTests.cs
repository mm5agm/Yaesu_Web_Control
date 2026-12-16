using System.Collections.Concurrent;
using System.Text;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FT-817, FT-818, FT-857 and FT-897 keep the VFO they're on (A or B) in their EEPROM, and
// Ft847CatTransport reads it there (BB 0055, or 0068 on
// the FT-857 and FT-897, bit 0), swaps with 81, and
// answers VS / FA / FB / MD0 / MD1 like the FTdx10. These run against
// Ft847Simulator, so they prove the translation; Felix DF3FX's FT-817 proves
// the radio.
// Timing-sensitive (an emulated radio answering over a fake serial port):
// skipped in CI, where the shared runners stall long enough to fail it
// now and then. Run locally with the full suite.
[Trait("Category", "SerialTiming")]
public class Ft817VfoTests
{
    private static (Ft847CatTransport Link, Ft847Simulator Radio) Open(string model = "FT-817", int pollMs = 5000)
    {
        var radio = new Ft847Simulator(model: model)
        {
            FrequencyHz = 14_074_000, Mode = 0x01,          // VFO A: 20 m USB
            OtherFrequencyHz = 7_074_000, OtherMode = 0x00, // VFO B: 40 m LSB
        };
        var link = new Ft847CatTransport(radio, replyTimeoutMs: 200, pollMs: pollMs, model: model);
        link.Open();
        return (link, radio);
    }

    private static async Task<List<string>> SendAsync(Ft847CatTransport link, string commands, int expected)
    {
        var replies = new ConcurrentQueue<string>();
        void OnData(string text) => replies.Enqueue(text);
        link.DataReceived += OnData;
        try
        {
            if (commands.Length > 0)
            {
                var bytes = Encoding.ASCII.GetBytes(commands);
                link.Write(bytes, 0, bytes.Length);
            }
            for (int i = 0; i < 300 && replies.Count < expected; i++)
                await Task.Delay(10);
            await Task.Delay(80);
            return replies.ToList();
        }
        finally
        {
            link.DataReceived -= OnData;
        }
    }

    private static List<byte[]> Snapshot(Ft847Simulator radio)
    {
        while (true)
        {
            try { return radio.Received.ToList(); }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }
        }
    }

    private static int Count(Ft847Simulator radio, byte opcode) => Snapshot(radio).Count(b => b[4] == opcode);

    [Theory]
    [InlineData("FT-817", 0x55)]
    [InlineData("FT-818", 0x55)]
    [InlineData("FT-857", 0x68)]
    [InlineData("FT-897", 0x68)]
    public async Task Vs_ReadsTheVfoFromTheEeprom(string model, byte address)
    {
        var (link, radio) = Open(model);
        Assert.Equal(new[] { "VS0;" }, await SendAsync(link, "VS;", 1));

        radio.OnVfoB = true;   // the operator pressed A/B on the radio
        await Task.Delay(150); // past the 100 ms cache
        Assert.Equal(new[] { "VS1;" }, await SendAsync(link, "VS;", 1));

        var bb = Snapshot(radio).First(b => b[4] == Ft847Cat.ReadEeprom);
        Assert.Equal(new byte[] { 0x00, address, 0, 0, 0xBB }, bb);
        link.Dispose();
    }

    [Fact]
    public void VfoFromEeprom_UsesBitZeroOfTheFirstByteOnly()
    {
        Assert.Equal(0, Ft847Cat.VfoFromEeprom(new byte[] { 0xA4, 0xFF }));
        Assert.Equal(1, Ft847Cat.VfoFromEeprom(new byte[] { 0xA5, 0x00 }));
    }

    [Fact]
    public async Task OnVfoA_FaIsLive_AndFbIsUnknownUntilSeen()
    {
        var (link, radio) = Open();
        Assert.Equal(new[] { "FA014074000;" }, await SendAsync(link, "FA;", 1));
        Assert.Empty(await SendAsync(link, "FB;", 1));
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    [Fact]
    public async Task Vs1_SwapsOnce_ThenFbIsLive_AndFaIsRemembered()
    {
        var (link, radio) = Open();
        await SendAsync(link, "FA;MD0;", 2);

        await SendAsync(link, "VS1;", 0);
        Assert.True(radio.OnVfoB);
        Assert.Equal(1, Count(radio, Ft847Cat.ToggleVfo));

        Assert.Equal(new[] { "FB007074000;" }, await SendAsync(link, "FB;", 1));
        Assert.Equal(new[] { "MD11;" }, await SendAsync(link, "MD1;", 1));
        Assert.Equal(new[] { "FA014074000;" }, await SendAsync(link, "FA;", 1));
        Assert.Equal(new[] { "MD02;" }, await SendAsync(link, "MD0;", 1));
        Assert.Equal(new[] { "VS1;" }, await SendAsync(link, "VS;", 1));

        // Back to A: one more swap.
        await SendAsync(link, "VS0;", 0);
        Assert.False(radio.OnVfoB);
        Assert.Equal(2, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    [Fact]
    public async Task Vs_ToTheVfoAlreadyOn_SendsNoSwap()
    {
        var (link, radio) = Open();
        await SendAsync(link, "VS0;", 0);
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    [Fact]
    public async Task Vs_NeverSwapsWhileTransmitting()
    {
        var (link, radio) = Open();
        radio.Transmitting = true;
        await SendAsync(link, "VS1;", 0);
        Assert.False(radio.OnVfoB);
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    // Discussion #379: on VFO B, the Home band keys sent FA and nothing
    // happened. A set for the other VFO now swaps to it, sets it and swaps
    // back, as Hamlib does, so the radio stays on the VFO it was on.
    [Fact]
    public async Task ASet_ForTheOtherVfo_SwapsSetsAndSwapsBack()
    {
        var (link, radio) = Open();
        await SendAsync(link, "VS1;", 0);               // on B: 7.074 LSB, A is 14.074 USB
        Assert.True(radio.OnVfoB);
        var swapsBefore = Count(radio, Ft847Cat.ToggleVfo);

        await SendAsync(link, "FA021074000;MD03;", 0);  // A: 21.074 CW
        for (int i = 0; i < 200 && !(radio.OnVfoB && radio.OtherFrequencyHz == 21_074_000 && radio.OtherMode == 0x02); i++)
            await Task.Delay(10);

        Assert.True(radio.OnVfoB);
        Assert.Equal(7_074_000, radio.FrequencyHz);     // B untouched
        Assert.Equal(21_074_000, radio.OtherFrequencyHz);
        Assert.Equal(0x02, radio.OtherMode);
        Assert.Equal(0, (Count(radio, Ft847Cat.ToggleVfo) - swapsBefore) % 2);
        Assert.Equal(new[] { "FA021074000;", "MD03;" }, await SendAsync(link, "FA;MD0;", 2));

        await SendAsync(link, "FB010136000;", 0);       // the VFO it's on: no swap
        var swaps = Count(radio, Ft847Cat.ToggleVfo);
        for (int i = 0; i < 200 && radio.FrequencyHz != 10_136_000; i++)
            await Task.Delay(10);
        Assert.Equal(10_136_000, radio.FrequencyHz);
        Assert.Equal(swaps, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    // D#379 (Felix, pre32): his FT-817 showed the old VFO in its EEPROM 60 ms
    // after a swap. YWC gave up on the set and left the radio on the other
    // VFO. It now waits for the EEPROM to catch up, sets, and swaps back.
    [Fact]
    public async Task ASet_ForTheOtherVfo_WaitsForASlowEeprom_AndSwapsBack()
    {
        var (link, radio) = Open();
        radio.EepromVfoLagMs = 200;
        await SendAsync(link, "VS;", 1);                // on A: 14.074 USB, B is 7.074 LSB

        await SendAsync(link, "MD14;", 0);              // B: FM
        for (int i = 0; i < 300 && !(!radio.OnVfoB && radio.OtherMode == 0x08 && Count(radio, Ft847Cat.ToggleVfo) == 2); i++)
            await Task.Delay(10);

        Assert.False(radio.OnVfoB);                     // back on A
        Assert.Equal(0x01, radio.Mode);                 // A untouched
        Assert.Equal(0x08, radio.OtherMode);            // B is FM
        Assert.Equal(2, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    [Fact]
    public async Task ASet_ForTheOtherVfo_IsNotSentWhileTransmitting()
    {
        var (link, radio) = Open();
        await SendAsync(link, "VS;", 1);
        radio.Transmitting = true;
        await SendAsync(link, "FB021074000;MD13;", 0);
        await Task.Delay(200);
        Assert.False(radio.OnVfoB);
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));
        Assert.Equal(0, Count(radio, Ft847Cat.SetMainFrequency));
        Assert.Equal(0, Count(radio, Ft847Cat.SetMainMode));
        link.Dispose();
    }

    [Fact]
    public async Task Poll_ReportsAVfoChangeMadeOnTheRadio()
    {
        var (link, radio) = Open(pollMs: 50);
        var first = await SendAsync(link, "AI1;", 2);
        Assert.Contains("VS0;", first);

        // Each change is reported once, so listen without a break: stopping and
        // starting between polls can miss it.
        var heard = new ConcurrentQueue<string>();
        link.DataReceived += heard.Enqueue;

        // The operator presses A/B on the radio. A real radio swaps at once;
        // flipping the VFO bit first means a poll caught mid-change can only
        // see B with A's old frequency, which the next poll corrects, never
        // A with B's frequency.
        radio.OnVfoB = true;
        (radio.FrequencyHz, radio.OtherFrequencyHz) = (radio.OtherFrequencyHz, radio.FrequencyHz);
        (radio.Mode, radio.OtherMode) = (radio.OtherMode, radio.Mode);

        for (int i = 0; i < 300 && !(heard.Contains("VS1;") && heard.Contains("FB007074000;") && heard.Contains("MD11;")); i++)
            await Task.Delay(10);
        var seen = heard.ToList();
        Assert.Contains("VS1;", seen);
        Assert.Contains("FB007074000;", seen);
        Assert.Contains("MD11;", seen);
        Assert.DoesNotContain(seen, s => s.StartsWith("FA"));
        link.Dispose();
    }

    // YWC's start-up ping-pong (VS1; ... VS0;) fills VFO B's slot, and the
    // next poll reports it although the radio is back on A.
    [Fact]
    public async Task Poll_ReportsTheOtherVfo_AfterAPingPong()
    {
        var (link, radio) = Open(pollMs: 50);
        // A swap takes about 60 ms plus the reads, so wait for each one.
        await SendAsync(link, "VS1;", 0);
        for (int i = 0; i < 200 && !radio.OnVfoB; i++) await Task.Delay(10);
        await SendAsync(link, "VS0;", 0);
        for (int i = 0; i < 200 && radio.OnVfoB; i++) await Task.Delay(10);
        Assert.False(radio.OnVfoB);

        var seen = await SendAsync(link, "AI1;", 4);
        for (int i = 0; i < 10 && !seen.Contains("FB007074000;"); i++)
            seen.AddRange(await SendAsync(link, "", 0));
        Assert.Contains("VS0;", seen);
        Assert.Contains("FA014074000;", seen);
        Assert.Contains("FB007074000;", seen);
        Assert.Contains("MD11;", seen);
        link.Dispose();
    }

    [Fact]
    public async Task ARadioThatWontReadItsEeprom_FallsBackToOneVfo()
    {
        var (link, radio) = Open();
        radio.AnswersEeprom = false;
        for (int i = 0; i < 4; i++)
        {
            await SendAsync(link, "FA;", 1);
            await Task.Delay(120);
        }
        Assert.Equal(new[] { "VS0;" }, await SendAsync(link, "VS;", 1));

        await SendAsync(link, "VS1;", 0);
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));

        await SendAsync(link, "FA021074000;", 0);
        Assert.Equal(21_074_000, radio.FrequencyHz);
        link.Dispose();
    }

    [Theory]
    [InlineData("FT-857")]
    [InlineData("FT-897")]
    public async Task Ft857And897_SwapOnce_AndSetTheOtherVfo(string model)
    {
        var (link, radio) = Open(model);
        await SendAsync(link, "VS1;", 0);
        Assert.Equal(new[] { "VS1;" }, await SendAsync(link, "VS;", 1));
        Assert.True(radio.OnVfoB);
        Assert.Equal(1, Count(radio, Ft847Cat.ToggleVfo));

        await SendAsync(link, "FA021074000;", 0);   // set the VFO it isn't on
        for (int i = 0; i < 200 && !(radio.OnVfoB && radio.OtherFrequencyHz == 21_074_000); i++)
            await Task.Delay(10);
        Assert.True(radio.OnVfoB);
        Assert.Equal(21_074_000, radio.OtherFrequencyHz);
        Assert.Equal(7_074_000, radio.FrequencyHz);
        link.Dispose();
    }

    // Hamlib doesn't trust the VFO read on every FT-857 and FT-897. If the
    // EEPROM doesn't follow the first swap, YWC swaps back, so the radio stays
    // on the VFO the operator had, and shows one VFO.
    [Theory]
    [InlineData("FT-857")]
    [InlineData("FT-897")]
    public async Task AnEepromThatNeverShowsTheSwap_SwapsBack_AndFallsBackToOneVfo(string model)
    {
        var (link, radio) = Open(model);
        radio.EepromVfoStuck = true;
        await SendAsync(link, "VS1;", 0);
        for (int i = 0; i < 300 && Count(radio, Ft847Cat.ToggleVfo) < 2; i++)
            await Task.Delay(10);
        Assert.Equal(new[] { "VS0;" }, await SendAsync(link, "VS;", 1));
        Assert.False(radio.OnVfoB);
        Assert.Equal(2, Count(radio, Ft847Cat.ToggleVfo));

        await SendAsync(link, "VS1;FB003700000;FA021074000;", 0);
        for (int i = 0; i < 200 && radio.FrequencyHz != 21_074_000; i++)
            await Task.Delay(10);
        Assert.Equal(21_074_000, radio.FrequencyHz);
        Assert.Equal(7_074_000, radio.OtherFrequencyHz);
        Assert.Equal(2, Count(radio, Ft847Cat.ToggleVfo));   // never again
        link.Dispose();
    }

    [Theory]
    [InlineData("FT-847")]
    public async Task OtherRadios_NeverReadTheEeprom_OrSwap(string model)
    {
        var (link, radio) = Open(model);
        await SendAsync(link, "FA;FB;VS;VS1;MD0;MD1;", 3);
        Assert.Equal(0, Count(radio, Ft847Cat.ReadEeprom));
        Assert.Equal(0, Count(radio, Ft847Cat.ToggleVfo));
        link.Dispose();
    }

    [Theory]
    [InlineData("FT-817")]
    [InlineData("FT-818")]
    [InlineData("FT-857")]
    [InlineData("FT-897")]
    public async Task EepromWrite_IsNeverSent(string model)
    {
        var (link, radio) = Open(model, pollMs: 50);
        await SendAsync(link, "AI1;VS;VS1;FA;FB;MD0;MD1;FB014074000;MD02;VS0;FA007000000;", 4);
        await Task.Delay(300);
        Assert.False(radio.EepromWritten);
        Assert.DoesNotContain(Snapshot(radio), b => b[4] == Ft847Cat.WriteEeprom);
        link.Dispose();
    }
}
