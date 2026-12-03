using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// The voice keyer TRANSMITS, so these check what it sends and, above all,
/// when it sends nothing. No radio here: a fake CAT client records commands.
/// PB itself still needs a bench check on a real radio.
/// </summary>
public class VoiceKeyerControllerTests
{
    [Theory]
    [InlineData(1, "PB01;")]
    [InlineData(5, "PB05;")]
    public async Task A_message_in_USB_sends_PB0n(int channel, string expected)
    {
        var (c, cat, _) = New(mode: "USB");
        var r = await c.Play(new VoiceKeyerController.PlayRequest(channel));
        Assert.IsType<OkObjectResult>(r);
        Assert.Equal([expected], cat.Sent);
    }

    [Theory]
    [InlineData("CW-U")]
    [InlineData("DATA-U")]
    [InlineData("RTTY-L")]
    [InlineData("C4FM")]
    [InlineData("")]
    public async Task Outside_a_phone_mode_nothing_is_sent(string mode)
    {
        var (c, cat, _) = New(mode: mode);
        var r = await c.Play(new VoiceKeyerController.PlayRequest(1));
        Assert.Equal(409, Assert.IsType<ObjectResult>(r).StatusCode);
        Assert.Empty(cat.Sent);
    }

    [Theory]
    [InlineData("FT-817")]
    [InlineData("FT-857")]
    [InlineData("FT-847")]
    public async Task Five_byte_CAT_radios_send_nothing_at_all(string model)
    {
        var (c, cat, _) = New(mode: "USB", model: model);
        Assert.Equal(409, Assert.IsType<ObjectResult>(await c.Play(new VoiceKeyerController.PlayRequest(1))).StatusCode);
        await c.Stop();
        Assert.Empty(cat.Sent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task A_channel_outside_1_to_5_is_refused(int channel)
    {
        var (c, cat, _) = New(mode: "USB");
        Assert.IsType<BadRequestObjectResult>(await c.Play(new VoiceKeyerController.PlayRequest(channel)));
        Assert.Empty(cat.Sent);
    }

    [Fact]
    public async Task Stop_sends_PB00_in_any_mode()
    {
        var (c, cat, _) = New(mode: "CW-U");
        Assert.IsType<OkObjectResult>(await c.Stop());
        Assert.Equal(["PB00;"], cat.Sent);
    }

    [Fact]
    public async Task Split_on_a_single_receiver_radio_checks_the_other_VFO()
    {
        // FTdx10 on VFO A in USB, split on: it transmits on B, which is in CW.
        var (c, cat, state) = New(mode: "USB");
        state.ModeB = "CW-U";
        state.SplitMode = 1;
        var r = await c.Play(new VoiceKeyerController.PlayRequest(1));
        Assert.Equal(409, Assert.IsType<ObjectResult>(r).StatusCode);
        Assert.Empty(cat.Sent);
    }

    [Fact]
    public void Status_never_sends()
    {
        var (c, cat, _) = New(mode: "LSB");
        Assert.IsType<OkObjectResult>(c.Status());
        Assert.Empty(cat.Sent);
    }

    private static (VoiceKeyerController, FakeCat, RadioStateService) New(string mode, string model = "FTdx10")
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        state.RadioModel = model;
        state.ModeA = mode;
        state.ModeB = mode;
        state.SplitMode = 0;
        var cat = (FakeCat)(object)DispatchProxy.Create<ICatClient, FakeCat>();
        return (new VoiceKeyerController((ICatClient)(object)cat, null!, state, NullLogger<VoiceKeyerController>.Instance), cat, state);
    }

    /// <summary>Always connected; records every command sent either way.</summary>
    public class FakeCat : DispatchProxy
    {
        public List<string> Sent { get; } = new();

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return true;
                case "SendCommandAsync":
                    Sent.Add((string)args![0]!);
                    return Task.FromResult("");
                case "SendWithoutReplyAsync":
                case "SendCommandAndDispatchAsync":
                    Sent.Add((string)args![0]!);
                    return Task.CompletedTask;
                default:
                    var ret = method.ReturnType;
                    if (ret == typeof(Task)) return Task.CompletedTask;
                    if (ret.IsGenericType && ret.GetGenericTypeDefinition() == typeof(Task<>))
                    {
                        var inner = ret.GetGenericArguments()[0];
                        var value = inner.IsValueType ? Activator.CreateInstance(inner) : null;
                        return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(inner)
                            .Invoke(null, new[] { value });
                    }
                    return ret.IsValueType ? Activator.CreateInstance(ret) : null;
            }
        }
    }
}
