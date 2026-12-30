using System.ComponentModel;

namespace Yaesu_Web_Control.Services;

/// <summary>
/// The "Sound follows the selected VFO" setting. VS only moves the dial and
/// controls to the other band: both receivers go on sounding. With the setting
/// on, a change of side, made in YWC or on the radio itself, also mutes the
/// receiver that was left and switches on the one now selected (FR). Volume,
/// squelch and the transmit side are not touched, and nothing is sent on
/// connecting: only a change does it.
/// </summary>
public sealed class SoundFollowsVfoService : IHostedService
{
    private readonly RadioStateService _radio;
    private readonly ICatClient _cat;
    private readonly ISettingsService _settings;
    private readonly ILogger<SoundFollowsVfoService> _logger;
    private readonly SemaphoreSlim _one = new(1, 1);

    /// <summary>The last change's work, for tests.</summary>
    internal Task Last { get; private set; } = Task.CompletedTask;

    public SoundFollowsVfoService(RadioStateService radio, ICatClient cat, ISettingsService settings, ILogger<SoundFollowsVfoService> logger)
    {
        _radio = radio;
        _cat = cat;
        _settings = settings;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _radio.PropertyChanged += OnChanged;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _radio.PropertyChanged -= OnChanged;
        return Task.CompletedTask;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RadioStateService.ActiveVfo)) return;
        // Changes during connect are YWC reading the radio, not changes.
        if (!_radio.IsInitialized || !_cat.IsConnected) return;
        if (!RadioCapabilities.CanMuteReceivers(_radio.RadioModel)) return;
        if (!_settings.GetCachedSettings().SoundFollowsVfo) return;
        Last = Task.Run(FollowAsync);
    }

    private async Task FollowAsync()
    {
        await _one.WaitAsync();
        try
        {
            // The side now, not the one that started this: it may have moved again.
            var b = _radio.ActiveVfo == 1;
            await _cat.SendSetAsync(CatCommands.ReceiversOn(!b, b), "SoundFollowsVfo", CancellationToken.None);
            _radio.ReceiverOnA = !b;
            _radio.ReceiverOnB = b;
            _logger.LogInformation("Sound follows the VFO: {On} on, {Muted} muted", b ? "SUB" : "MAIN", b ? "MAIN" : "SUB");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sound follows the VFO: the radio did not take the change");
        }
        finally { _one.Release(); }
    }
}
