using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // SSB voice keyer: buttons that play the voice messages recorded in the
    // radio (PB01;..PB05;). TRANSMITS, from a button press only. The work is
    // in core/js/voicekeyer and /api/voicekeyer (VoiceKeyerController).
    public class VoiceKeyerModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
