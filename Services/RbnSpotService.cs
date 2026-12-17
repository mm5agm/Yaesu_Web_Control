using Microsoft.AspNetCore.SignalR;
using Yaesu_Web_Control.Hubs;
using RadioWebControl.Core.Services.Spots.Rbn;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Runs the core's Reverse Beacon Network feed (<see cref="RbnFeed"/>) and
    /// passes its spots to the browsers as DxSpot, like the cluster's. They are
    /// not relayed to N1MM Logger+, which takes the RBN for itself.
    /// </summary>
    public class RbnSpotService : BackgroundService
    {
        public RbnFeed Feed { get; }

        public RbnSpotService(ISettingsService settings, IHubContext<RadioHub> hub, ILogger<RbnSpotService> logger)
        {
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("RadioWebControl/1.0");
            Task Send(string property, object value) =>
                hub.Clients.All.SendAsync("RadioStateUpdate", new { property, value });

            Feed = new RbnFeed(async () =>
            {
                var s = await settings.GetSettingsAsync();
                var watched = s.DxClusterWatchedCallsigns ?? "";
                return new RbnContext(s.Rbn ?? new(), s.DxClusterLoginCallsign ?? "", s.DxSpotAgeMinutes,
                    call => DxClusterService.MatchesWatchList(call, watched));
            }, http, line => logger.LogInformation("{Line}", line))
            {
                SpotReady = async (spot, isNew) =>
                {
                    await Send("DxSpot", spot);
                    // Once for a station, not for every receiver that hears it.
                    if (isNew && spot.IsWatched) await Send("DxAlert", spot);
                },
                ListChanged = () => Send("DxSpotsChanged", true),
            };
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken) => Feed.RunAsync(stoppingToken);
    }
}
