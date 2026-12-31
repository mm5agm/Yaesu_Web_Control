using Microsoft.AspNetCore.Mvc;
using RadioWebControl.Core.Services;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Rtty;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// The operator's CAT buttons (Bruce VK2RT, 2026-12-22, who had them in
    /// Flrig): up to 34, each a name and CAT commands in the RTTY setup's
    /// format, and optional second commands (Flrig's Shift+click), checked in
    /// the same way. A button can be in any number of named banks, which only
    /// choose what a window shows (D#759). A button only sends its commands. Anything that could transmit
    /// or write a memory is refused when the buttons are saved, and again when
    /// one is pressed (<see cref="RttySetupCat.Refused"/>).
    /// </summary>
    [ApiController]
    [Route("api/cat-buttons")]
    public class CatButtonsController : ControllerBase
    {
        public const int MaxButtons = 34;
        public const int MaxName = 24;
        public const int MaxCommands = 2000;
        public const int MaxBanks = 20;
        public const int MaxBankName = 24;

        private readonly ISettingsService _settings;
        private readonly RadioStateService _state;
        private readonly ILogger<CatButtonsController> _logger;

        public CatButtonsController(ISettingsService settings, RadioStateService state, ILogger<CatButtonsController> logger)
        {
            _settings = settings;
            _state = state;
            _logger = logger;
        }

        /// <summary>The band VFO A is on, as "20m", or null off the bands.</summary>
        private string? Band() => _state.FrequencyA > 0 ? AdifRecordWriter.BandFor(_state.FrequencyA / 1e6) : null;

        /// <summary>
        /// The buttons, numbered from 1, the band the radio is on, and for each
        /// button whether it has a line for that band (shown first or lit) and
        /// whether it has anything to send there.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var settings = await _settings.GetSettingsAsync();
            string? band = Band();
            var list = settings.CatButtons ?? new();
            return Ok(new
            {
                band,
                max = MaxButtons,
                banks = BankNames(list),
                buttons = list.Select((b, i) => new
                {
                    n = i + 1,
                    name = b.Name,
                    commands = b.Commands,
                    second = b.Second,
                    banks = b.Banks ?? new(),
                    hasSecond = !string.IsNullOrWhiteSpace(b.Second),
                    forBand = band is not null && HasBandLine(b.Commands, band),
                    sendable = RttySetupCat.For(b.Commands, band).Commands.Count > 0,
                }),
            });
        }

        /// <summary>Whether <paramref name="text"/> has a line for <paramref name="band"/> only.</summary>
        public static bool HasBandLine(string? text, string band) =>
            RttySetupCat.For(text, band).Commands.Count > RttySetupCat.For(text, null).Commands.Count;

        /// <summary>Every bank a button is in, once each, in alphabetical order.</summary>
        public static List<string> BankNames(IEnumerable<CatButton> buttons) =>
            buttons.SelectMany(b => b.Banks ?? new())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

        /// <summary>
        /// Bank names trimmed, blanks and repeats dropped, and one spelling for
        /// each bank: "ssb" on one button and "SSB" on another are one bank.
        /// </summary>
        private static List<string> TidyBanks(IEnumerable<string?>? banks, Dictionary<string, string> spelling)
        {
            var kept = new List<string>();
            foreach (var raw in banks ?? [])
            {
                string name = (raw ?? "").Trim();
                if (name.Length == 0) continue;
                if (!spelling.TryGetValue(name, out var known)) spelling[name] = known = name;
                if (!kept.Contains(known)) kept.Add(known);
            }
            return kept;
        }

        /// <summary>
        /// What is wrong with a set of buttons, each naming its button; empty
        /// when they can be saved. Blank rows are dropped before this.
        /// </summary>
        public static List<string> Problems(IReadOnlyList<CatButton> buttons)
        {
            var errors = new List<string>();
            if (buttons.Count > MaxButtons) errors.Add($"There can be at most {MaxButtons} CAT buttons.");
            var banks = BankNames(buttons);
            if (banks.Count > MaxBanks) errors.Add($"There can be at most {MaxBanks} banks.");
            foreach (var bank in banks)
            {
                if (bank.Length > MaxBankName) errors.Add($"Bank {bank}: the name can be at most {MaxBankName} characters.");
                if (bank.Equals("All", StringComparison.OrdinalIgnoreCase)) errors.Add("A bank can't be called All: that is the choice that shows every button.");
            }
            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i];
                string who = b.Name.Length > 0 ? $"Button {i + 1} ({b.Name})" : $"Button {i + 1}";
                if (b.Name.Length == 0) errors.Add($"{who} needs a name.");
                else if (b.Name.Length > MaxName) errors.Add($"{who}: the name can be at most {MaxName} characters.");
                if (b.Commands.Length > MaxCommands || b.Second.Length > MaxCommands) { errors.Add($"{who}: at most {MaxCommands} characters of commands."); continue; }
                var (commands, problems) = RttySetupCat.For(b.Commands, null);
                if (problems.Count > 0) errors.Add($"{who}: {string.Join(". ", problems)}.");
                else if (b.Commands.Trim().Length == 0) errors.Add($"{who} has no commands.");
                var second = RttySetupCat.For(b.Second, null).Problems;
                if (second.Count > 0) errors.Add($"{who}, second commands: {string.Join(". ", second)}.");
            }
            return errors;
        }

        private static string Tidy(string? commands) => (commands ?? "").Replace("\r\n", "\n").Trim();

        /// <summary>
        /// Save the buttons, in order. Rows with neither a name nor commands are
        /// dropped. Refused whole, with each problem named, if any button has a
        /// command that could transmit or write a memory, or no name.
        /// </summary>
        [HttpPut]
        public async Task<IActionResult> Save([FromBody] List<CatButton>? body)
        {
            var spelling = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var buttons = (body ?? new())
                .Select(b => new CatButton { Name = (b?.Name ?? "").Trim(), Commands = Tidy(b?.Commands), Second = Tidy(b?.Second), Banks = TidyBanks(b?.Banks, spelling) })
                .Where(b => b.Name.Length > 0 || b.Commands.Length > 0 || b.Second.Length > 0)
                .ToList();
            var errors = Problems(buttons);
            if (errors.Count > 0) return BadRequest(new { error = "The CAT buttons were not saved.", errors });

            var settings = await _settings.GetSettingsAsync();
            settings.CatButtons = buttons;
            await _settings.SaveSettingsAsync(settings);
            _logger.LogInformation("CAT buttons saved: {Count}", buttons.Count);
            return await Get();
        }

        /// <summary>
        /// Press button <paramref name="n"/> (from 1): its lines for every band,
        /// then those for the band VFO A is on, sent without waiting for answers,
        /// then what they may have changed read back for the screen. Refused
        /// whole if a command is refused, while transmitting, or with CAT down.
        /// With <paramref name="second"/>, its second commands instead, under
        /// the same rules.
        /// </summary>
        [HttpPost("{n:int}/send")]
        public async Task<IActionResult> Send(int n, [FromServices] ICatClient cat, [FromQuery] bool second = false)
        {
            var settings = await _settings.GetSettingsAsync();
            var list = settings.CatButtons ?? new();
            if (n < 1 || n > list.Count) return NotFound(new { error = $"There is no CAT button {n}." });
            var button = list[n - 1];
            string name = second ? $"{button.Name} (second)" : button.Name;
            if (second && string.IsNullOrWhiteSpace(button.Second))
                return BadRequest(new { error = $"{button.Name} has no second commands." });
            string? band = Band();
            var (commands, problems) = RttySetupCat.For(second ? button.Second : button.Commands, band);
            if (problems.Count > 0)
                return BadRequest(new { error = $"{name} was not sent. " + string.Join(". ", problems) + "." });
            if (commands.Count == 0)
                return BadRequest(new { error = $"{name} has nothing to send" + (band is null ? "" : $" on {band}") + "." });
            if (!cat.IsConnected) return StatusCode(503, new { error = "The radio is not connected." });
            if (_state.IsTransmitting) return Conflict(new { error = "Not while transmitting." });

            try
            {
                foreach (var c in commands)
                    await cat.SendWithoutReplyAsync(c + ";", "CatButton", HttpContext.RequestAborted);
                _logger.LogInformation("CAT button {N} ({Name}) sent for {Band}: {Count} commands",
                    n, name, band ?? "no band", commands.Count);
                await CatReadBack.ReadAsync(cat, _state, _logger, "CatButton", HttpContext.RequestAborted);
                return Ok(new { sent = commands.Count, band });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send CAT button {N}", n);
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
