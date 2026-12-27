using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services;
using RadioWebControl.Core.Services.Profiles;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// "Radios on this PC" in Settings (core js/settings/radios-panel.js): lists
    /// the radio profiles and makes a desktop shortcut for one. Only for a
    /// browser on this PC, because the shortcut goes on this PC's desktop. It
    /// never starts a second copy.
    /// </summary>
    [ApiController]
    [Route("api/radios")]
    public class RadiosController(ILogger<RadiosController> logger) : ControllerBase
    {
        public sealed record NameBody(string? Name);

        [HttpGet]
        public IActionResult List()
        {
            if (!ExternalAppCommandLines.FromThisPc(HttpContext)) return Elsewhere();
            return Ok(new
            {
                app = AppFolder.AppName,
                shortcuts = OperatingSystem.IsWindows(),
                radios = RadioProfiles.List(AppFolder.AppName).Select(p => new
                {
                    name = p.Rig,
                    title = p.Title,
                    current = string.Equals(p.Rig, RigName.Current, StringComparison.OrdinalIgnoreCase),
                }),
            });
        }

        [HttpPost("shortcut")]
        public IActionResult Shortcut([FromBody] NameBody body)
        {
            if (!ExternalAppCommandLines.FromThisPc(HttpContext)) return Elsewhere();
            if (!RadioProfiles.IsName(body.Name, out var name))
                return BadRequest(new { error = $"Use up to {RigName.MaxLength} letters, digits, spaces, hyphens, underscores and full stops. Start with a letter or digit, and don't end with a full stop." });

            var program = Environment.ProcessPath ?? "";
            if (Path.GetFileNameWithoutExtension(program) != "Yaesu_Web_Control")
                return Conflict(new { error = $"This copy wasn't started from its own program file, so a shortcut can't be made. Start it with --rig-name=\"{name}\" instead." });

            var command = RadioShortcut.Command(program, name);
            if (!OperatingSystem.IsWindows()) return Ok(new { name, command });
            try
            {
                var shortcut = RadioShortcut.Make(AppFolder.AppName, name, program);
                logger.LogInformation("Made the desktop shortcut {Shortcut}", shortcut);
                return Ok(new { name, shortcut });
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not make the desktop shortcut for {Name}", name);
                return Ok(new { name, command, problem = "The desktop shortcut could not be made." });
            }
        }

        private ObjectResult Elsewhere() =>
            StatusCode(StatusCodes.Status403Forbidden, new { error = "Radios can only be added from a browser on the PC the program runs on." });
    }
}
