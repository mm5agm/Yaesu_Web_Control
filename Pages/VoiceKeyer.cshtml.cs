using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // Voice Keyer: one page, two places the messages can live, chosen at the
    // top. "This computer": .wav files played over USB audio while YWC keys
    // the radio (core/js/pcvoicekeyer, /api/pc-voice-keyer). "The radio": its
    // voice message memories, played with PB01;-PB05; (core/js/voicekeyer,
    // /api/voicekeyer). Both TRANSMIT, from a button press only.
    public class VoiceKeyerModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
