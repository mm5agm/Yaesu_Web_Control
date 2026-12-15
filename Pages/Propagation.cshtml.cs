using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // Propagation: solar flux, K and A index, X-ray and N0NBH's band
    // conditions, for a second monitor. All the work is in core/js/propagation;
    // the figures come from GET /api/propagation. Receive only.
    public class PropagationModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
