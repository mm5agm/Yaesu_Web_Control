using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // Voice Setup (docs/design/voice-setup-tiles.md): a grid of word tiles.
    // The user taps a tile, says the word three times, and the tile shows
    // whether the Windows speech engine heard it. Everything is done in the
    // browser against /api/voice/setup/*; nothing is ever sent to the radio.
    public class VoiceSetupModel : PageModel
    {
        public void OnGet() { }
    }
}
