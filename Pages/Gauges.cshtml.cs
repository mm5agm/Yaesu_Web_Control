using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Pages
{
    /// <summary>
    /// The Gauges page at /gauges: the radio's meters, large, for a tablet or a
    /// second monitor. The page is drawn by the shared
    /// core/js/gauges-page modules and fed by wwwroot/js/ui/gauges-yaesu.js. It sends
    /// nothing to the radio.
    /// </summary>
    public class GaugesModel : IndexModel
    {
        // Not a view to start up in: opening this on a phone must not change
        // the page the PC opens next time.
        protected override string? ViewKey => null;

        public GaugesModel(RadioStateService radioStateService, ISettingsService settingsService)
            : base(radioStateService, settingsService)
        {
        }
    }
}
