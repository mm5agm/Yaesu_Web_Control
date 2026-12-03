using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // Callsign lookup: country, distance and beam heading offline; name, QTH,
    // grid and QSL details from HamQTH or QRZ.com. All the work is in
    // core/js/callsign; the callbook answers come from /api/callsign. Receive only.
    public class CallsignLookupModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
