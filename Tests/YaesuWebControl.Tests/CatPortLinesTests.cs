using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// VK2RT's FTdx101D went into transmit with YWC running and stopped when YWC
// closed. YWC used to open the CAT port with DTR and RTS up, and a radio whose
// PC KEYING uses either line transmits while it is up. The port now opens with
// both low; RTS alone goes up only when the radio won't answer without it.
public sealed class CatPortLinesTests
{
    [Fact]
    public void CatPort_NeverRaisesDtr_AndOpensWithRtsLow()
    {
        var src = File.ReadAllText(Locate("Services/CatTransport.cs"));
        Assert.DoesNotContain("DtrEnable = true", src);
        Assert.DoesNotContain("RtsEnable = true,", src);
        Assert.DoesNotContain("RtsEnable = true\n", src.Replace("\r", ""));
    }

    [Fact]
    public void RaiseRtsForCat_DoesNothing_OnALinkWithoutRts()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(
            NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance),
            dispatcher,
            state);
        mux.AttachTransport(new StubRadio(state.RadioModel, "TEST", 38400));

        Assert.False(mux.RaiseRtsForCat());
    }

    private static string Locate(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj")))
            dir = dir.Parent;
        return Path.Combine(dir!.FullName, relative);
    }
}
