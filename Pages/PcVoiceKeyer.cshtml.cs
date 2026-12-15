using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // The old /pc-voice-keyer address. The PC voice keyer (messages kept as
    // .wav files on this computer) is now the "This computer" side of the one
    // Voice Keyer page; the work is in core/js/pcvoicekeyer and /api/pc-voice-keyer.
    public class PcVoiceKeyerModel : PageModel
    {
        public IActionResult OnGet() => Redirect("/voice-keyer?source=pc");
    }
}
