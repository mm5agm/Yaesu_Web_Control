using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace Yaesu_Web_Control.Controllers
{
    [ApiController]
    [Route("api/memorybank")]
    public class MemoryBankController : ControllerBase
    {
        private readonly MemoryBankService _bankService;
        private readonly MemoryService _memoryService;

        public MemoryBankController(MemoryBankService bankService, MemoryService memoryService)
        {
            _bankService = bankService;
            _memoryService = memoryService;
        }

        [HttpGet]
        public IActionResult GetBankNames() => Ok(_bankService.GetBankNames());

        // The bank the working list came from, or null: the Radio panel marks it.
        [HttpGet("loaded")]
        public IActionResult GetLoadedBank() => Ok(new { name = _bankService.LoadedBank });

        public class SaveBankRequest { public string Name { get; set; } = ""; }

        [HttpPost("save")]
        public async Task<IActionResult> SaveBank([FromBody] SaveBankRequest request)
        {
            var name = request.Name?.Trim() ?? "";
            if (string.IsNullOrEmpty(name))
                return BadRequest(new { error = "Bank name is required" });
            await _bankService.SaveBankAsync(name);
            return Ok(new { name });
        }

        public class PickRequest
        {
            public string Name { get; set; } = "";
            public bool Create { get; set; }
            public bool Overwrite { get; set; }
            public List<int>? Add { get; set; }      // ids in the memory list
            public List<int>? Remove { get; set; }   // ids in the bank
            public string? NewName { get; set; }     // rename an existing bank
            public bool ByFrequency { get; set; }    // put the bank in frequency order
        }

        // Make or change a bank from a tick-list. The memory list is only read.
        [HttpPost("pick")]
        public async Task<IActionResult> Pick([FromBody] PickRequest request)
        {
            var name = request.Name?.Trim() ?? "";
            if (name.Length == 0) return BadRequest(new { error = "Type a name for the bank." });
            var newName = request.NewName?.Trim();
            // The other calls carry the name in the address, where these don't survive.
            // An old bank that has one can still be renamed.
            if ((request.Create ? name : newName ?? "").IndexOfAny(new[] { '/', '\\' }) >= 0)
                return BadRequest(new { error = "A bank name can't have a slash in it." });
            if (request.Create)
            {
                name = _bankService.GetBankNames()
                    .FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) ?? name;
            }
            var result = await _bankService.PickAsync(name, request.Add ?? new(), request.Remove ?? new(),
                request.Create, request.Overwrite, newName, request.ByFrequency);
            if (!request.Create && !string.IsNullOrEmpty(newName) && result == MemoryBankService.PickResult.Saved) name = newName;
            return result switch
            {
                MemoryBankService.PickResult.Saved => Ok(new { name, count = _bankService.GetBank(name)?.Count ?? 0 }),
                MemoryBankService.PickResult.AlreadyExists => Conflict(new { exists = true, error = $"There is already a bank called {name}." }),
                MemoryBankService.PickResult.NameTaken => Conflict(new { error = $"There is already a bank called {newName}. Type another name." }),
                MemoryBankService.PickResult.NoSuchBank => NotFound(new { error = $"There is no bank called {name}." }),
                _ => Conflict(new { error = "One of those memories is no longer in your list. Cancel, then open this again." }),
            };
        }

        [HttpPost("{name}/load")]
        public async Task<IActionResult> LoadBank(string name)
        {
            if (!await _bankService.LoadBankAsync(name))
                return NotFound();
            return Ok();
        }

        // A bank's entries, without loading it: the Memories page shows them,
        // so a scan bank can be checked and trimmed (Bruce VK2RT).
        [HttpGet("{name}/entries")]
        public IActionResult GetEntries(string name) =>
            _bankService.GetBank(name) is { } entries ? Ok(entries) : NotFound();

        // Copy one memory from the working list into a bank, without loading it.
        [HttpPost("{name}/add/{memoryId:int}")]
        public async Task<IActionResult> AddMemory(string name, int memoryId)
        {
            var mem = _memoryService.GetById(memoryId);
            if (mem == null) return NotFound(new { error = "That memory is no longer in the list." });
            if (!await _bankService.AddToBankAsync(name, mem))
                return NotFound(new { error = $"There is no bank called {name}" });
            return Ok(new { bank = name, inWorkingList = _bankService.LoadedBank == name });
        }

        // Take one entry out of a bank (its id in the bank), without loading it.
        [HttpDelete("{name}/entries/{id:int}")]
        public async Task<IActionResult> RemoveEntry(string name, int id) =>
            await _bankService.RemoveFromBankAsync(name, id) ? Ok() : NotFound();

        [HttpDelete("{name}")]
        public async Task<IActionResult> DeleteBank(string name)
        {
            if (!await _bankService.DeleteBankAsync(name))
                return NotFound();
            return Ok();
        }
    }
}
