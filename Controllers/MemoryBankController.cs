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
