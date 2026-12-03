using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // PC voice keyer: voice messages kept as .wav files on this computer and
    // played to the radio's USB sound device while YWC keys it. All the work
    // is in core/js/pcvoicekeyer and /api/pc-voice-keyer.
    public class PcVoiceKeyerModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
