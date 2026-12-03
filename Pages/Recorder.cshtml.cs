using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // QSO recorder: the radio's received audio to .wav files on this computer.
    // All the work is in core/js/recorder and /api/recorder. Receive only.
    public class RecorderModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
