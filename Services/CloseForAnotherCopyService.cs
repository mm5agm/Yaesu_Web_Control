using Microsoft.AspNetCore.SignalR;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Hubs;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Closes this copy when the user has started another and chosen that one in
    /// the red window (<see cref="OneCopy"/>). The transmitter is turned off
    /// first, while the link to the radio is still up.
    /// </summary>
    public sealed class CloseForAnotherCopyService(OneCopy oneCopy, OneRadioTransmitService transmit,
        IHubContext<RadioHub> hub, IHostApplicationLifetime lifetime, ILogger<CloseForAnotherCopyService> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    oneCopy.SetPageOpen(RadioHub.PageOpenHere);
                    var (asked, sameRadio) = oneCopy.CloseAsked();
                    if (!asked) continue;

                    logger.LogWarning("[OneCopy] Closing: the user chose to run another copy");
                    // The same radio is coming straight back, so it isn't switched off.
                    if (sameRadio) AppLifecycle.RestartRequested = true;

                    try { await transmit.StopTransmitAsync(stoppingToken).WaitAsync(TimeSpan.FromSeconds(3), stoppingToken); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError(ex, "[OneCopy] Transmit off failed; closing anyway"); }

                    try
                    {
                        await hub.Clients.All.SendAsync("RadioStateUpdate", new { property = "ServerShutdown", value = true, closePage = true }, stoppingToken)
                            .WaitAsync(TimeSpan.FromMilliseconds(300), stoppingToken);
                        await Task.Delay(250, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "[OneCopy] Couldn't tell the open pages"); }

                    // Not awaited: stopping the host waits for this service to finish.
                    _ = Task.Run(lifetime.StopApplication, CancellationToken.None);
                    return;
                }
            }
            catch (OperationCanceledException) { }
        }
    }
}
