using Microsoft.AspNetCore.Mvc.RazorPages;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Pages
{
    // SSB Tiles (#332): big one-click tiles for finding voice stations, for an
    // operator who uses a switch, a tablet or Windows Voice Access. Scan moves
    // the dial until Stop, Stop goes back a few seconds to where the station
    // was heard, Fine glides slowly to tune the voice in. Spots come from the
    // DX cluster. Nothing on the page transmits.
    public class SsbTilesModel : PageModel
    {
        private readonly ISettingsService _settings;

        public SsbTilesModel(ISettingsService settings) => _settings = settings;

        // Region1/Region2/Region3/Japan; the page uses Region 1 parts for all but Region2.
        public string BandPlan { get; private set; } = "Region1";

        public async Task OnGetAsync()
        {
            var settings = await _settings.GetSettingsAsync();
            BandPlan = settings.BandPlan switch { "UK" => "Region1", "USA" => "Region2", null or "" => "Region1", var v => v };
        }
    }
}
