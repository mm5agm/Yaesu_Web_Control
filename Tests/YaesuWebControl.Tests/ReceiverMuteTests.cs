using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// The FTdx101's receivers on and muted (FR), and "Sound follows the selected
/// VFO". What YWC sends, from the CAT manual; no real radio has been asked.
/// FR must never reach another model: on the FTX-1 it can key the radio.
/// </summary>
public class ReceiverMuteTests
{
    [Theory]
    [InlineData("FTdx101MP", "a", false, true, true, "FR10;")]
    [InlineData("FTdx101MP", "b", false, true, true, "FR01;")]
    [InlineData("FTdx101D", "a", true, false, true, "FR00;")]
    [InlineData("FTdx101D", "b", true, false, false, "FR10;")]   // MAIN stays muted
    public async Task TheKeySendsBothReceivers(string model, string rx, bool on, bool a, bool b, string sent)
    {
        var (state, client, cat) = New(model);
        state.ReceiverOnA = a;
        state.ReceiverOnB = b;
        Assert.IsType<OkResult>(await Controller(client, state).SetReceiverOn(rx, new() { On = on }));
        Assert.Equal(new[] { sent }, cat.Sent);
        Assert.Equal(rx == "a" ? on : a, state.ReceiverOnA);
        Assert.Equal(rx == "b" ? on : b, state.ReceiverOnB);
    }

    [Theory]
    [InlineData("FTX-1", "a", 409)]
    [InlineData("FTDX5000", "a", 409)]
    [InlineData("FTDX3000", "a", 409)]
    [InlineData("FTdx10", "a", 409)]
    [InlineData("FTdx101MP", "x", 400)]
    public async Task OtherwiseNothingIsSent(string model, string rx, int status)
    {
        var (state, client, cat) = New(model);
        var result = await Controller(client, state).SetReceiverOn(rx, new() { On = false });
        Assert.Equal(status, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Empty(cat.Sent);
    }

    [Fact]
    public async Task ARefusalLeavesTheStateAlone()
    {
        var (state, client, cat) = New("FTdx101MP");
        cat.Refuse = true;
        Assert.Equal(502, Assert.IsAssignableFrom<ObjectResult>(await Controller(client, state).SetReceiverOn("a", new() { On = false })).StatusCode);
        Assert.True(state.ReceiverOnA);
    }

    [Theory]
    [InlineData("FTdx101MP", "FR01;", true, false)]
    [InlineData("FTdx101MP", "FR10;", false, true)]
    [InlineData("FTdx101D", "FR11", false, false)]
    [InlineData("FTX-1", "FR01;", true, true)]
    [InlineData("FTDX3000", "FR4;", true, true)]
    public void TheRadiosAnswerIsShown(string model, string message, bool a, bool b)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = model;
        dispatcher.DispatchMessage(message);
        Assert.Equal(a, state.ReceiverOnA);
        Assert.Equal(b, state.ReceiverOnB);
    }

    [Theory]
    [InlineData("FTdx101MP", true, true, new[] { "FR10;", "FR01;" })]
    [InlineData("FTdx101D", true, true, new[] { "FR10;", "FR01;" })]
    [InlineData("FTdx101MP", false, true, new string[0])]
    [InlineData("FTdx101MP", true, false, new string[0])]   // still connecting
    [InlineData("FTX-1", true, true, new string[0])]
    [InlineData("FTDX5000", true, true, new string[0])]
    public async Task SoundFollowsTheVfo(string model, bool setting, bool ready, string[] sent)
    {
        var (state, client, cat) = New(model);
        if (ready) state.CompleteInitialization();
        var follow = new SoundFollowsVfoService(state, client,
            new FakeSettings(new ApplicationSettings { RadioModel = model, SoundFollowsVfo = setting }),
            NullLogger<SoundFollowsVfoService>.Instance);
        await follow.StartAsync(CancellationToken.None);
        state.ActiveVfo = 1;
        await follow.Last;
        if (sent.Length > 0) Assert.Equal((false, true), (state.ReceiverOnA, state.ReceiverOnB));
        state.ActiveVfo = 0;
        await follow.Last;
        Assert.Equal(sent, cat.Sent);
        if (sent.Length > 0) Assert.Equal((true, false), (state.ReceiverOnA, state.ReceiverOnB));

        await follow.StopAsync(CancellationToken.None);
        state.ActiveVfo = 1;
        await follow.Last;
        Assert.Equal(sent, cat.Sent);
    }

    [Fact]
    public void TheSettingIsOffByDefault() => Assert.False(new ApplicationSettings().SoundFollowsVfo);

    private static (RadioStateService, ICatClient, FakeRadio) New(string model)
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = model;
        var client = DispatchProxy.Create<ICatClient, FakeRadio>();
        return (state, client, (FakeRadio)(object)client);
    }

    private static CatController Controller(ICatClient client, RadioStateService state) =>
        new(client, null!, NullLogger<CatController>.Instance, state, null!, null!, null!, null!);

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public ApplicationSettings GetCachedSettings() => s;
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    public class FakeRadio : DispatchProxy
    {
        public List<string> Sent { get; } = new();
        public bool Refuse { get; set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return true;
                case nameof(ICatClient.SendSetAsync):
                    if (Refuse) return Task.FromException(new CatRejectedException((string)args![0]!));
                    Sent.Add((string)args![0]!);
                    return Task.CompletedTask;
                default:
                    throw new NotSupportedException(method.Name);
            }
        }
    }
}
