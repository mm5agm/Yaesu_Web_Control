using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Pages
{
    /// <summary>
    /// The Pocket page at /pocket: a tuning dial and a few levels for a phone
    /// or tablet on the home network. The page is drawn by the shared
    /// core/js/pocket modules and fed by wwwroot/js/ui/pocket-yaesu.js. It has
    /// no transmit control.
    /// </summary>
    public class PocketModel : IndexModel
    {
        // Not a view to start up in: opening this on a phone must not change
        // the page the PC opens next time.
        protected override string? ViewKey => null;

        public PocketModel(RadioStateService radioStateService, ISettingsService settingsService)
            : base(radioStateService, settingsService)
        {
        }
    }
}
