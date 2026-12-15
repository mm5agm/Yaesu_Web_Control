using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services.Rotator;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// The Rotator page's API: the radio's CAT port can't be chosen, a port not
/// on the PC is refused, and with no port nothing turns. No port is opened.
/// </summary>
public sealed class RotatorControllerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ywc-rotator-" + Guid.NewGuid().ToString("N"));
    private int _opens;
    private readonly RotatorService _rotator;
    private readonly RotatorController _controller;

    public RotatorControllerTests()
    {
        _rotator = new RotatorService(new RotatorSettingsStore(Path.Combine(_dir, "rotator.json")),
            (_, _) => { _opens++; throw new InvalidOperationException("no ports in tests"); });
        _controller = new RotatorController(_rotator, new FakeSettings(new ApplicationSettings { SerialPort = "COM3" }));
    }

    public void Dispose()
    {
        _rotator.Dispose();
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static string? Error(IActionResult r) =>
        (r as BadRequestObjectResult)?.Value?.GetType().GetProperty("error")?.GetValue(((BadRequestObjectResult)r).Value) as string;

    [Theory]
    [InlineData("COM3")]
    [InlineData("com3")]
    public void The_radios_CAT_port_is_refused(string port)
    {
        var r = _controller.Setup(new RotatorController.SetupBody(port, 9600));
        Assert.Contains("CAT port", Error(r));
        Assert.Equal("", _rotator.Settings.Port);
    }

    [Fact]
    public void A_port_not_on_this_PC_is_refused()
    {
        var r = _controller.Setup(new RotatorController.SetupBody("COM199", 9600));
        Assert.Contains("not on this PC", Error(r));
    }

    [Fact]
    public void With_no_port_turn_and_stop_are_refused_and_nothing_opens()
    {
        Assert.IsType<OkObjectResult>(_controller.Setup(new RotatorController.SetupBody("", 9600)));
        Assert.NotNull(Error(_controller.Turn(new RotatorController.TurnBody(90))));
        Assert.NotNull(Error(_controller.Stop()));
        _rotator.PollOnce();
        Assert.Equal(0, _opens);
    }

    [Fact]
    public void Setup_saves_turn_on_call_and_a_save_without_it_keeps_it()
    {
        Assert.IsType<OkObjectResult>(_controller.Setup(new RotatorController.SetupBody("", 9600, true)));
        Assert.True(_rotator.Status.TurnOnCall);
        Assert.IsType<OkObjectResult>(_controller.Setup(new RotatorController.SetupBody("", 4800)));
        Assert.True(_rotator.Status.TurnOnCall);
        Assert.IsType<OkObjectResult>(_controller.Setup(new RotatorController.SetupBody("", 4800, false)));
        Assert.False(_rotator.Status.TurnOnCall);
        _rotator.PollOnce();
        Assert.Equal(0, _opens);
    }

    [Fact]
    public void A_wild_bearing_is_refused() =>
        Assert.Contains("0 to 359", Error(_controller.Turn(new RotatorController.TurnBody(5000))));

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
