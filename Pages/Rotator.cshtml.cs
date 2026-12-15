using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // Rotator: heading display, Turn and Stop for a GS-232 controller on a
    // COM port. All the work is in core/js/rotator; /api/rotator talks to the
    // controller. The rotator turns only when a Turn button is pressed.
    public class RotatorModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
