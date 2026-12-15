using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    // First-run setup wizard: radio, port, baud rate, Test Connection, band
    // plan. A new installation opens here (LaunchPage.FirstRunPath). The work
    // is in core/js/setup and /api/setup-wizard (SetupWizardController).
    public class SetupModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
