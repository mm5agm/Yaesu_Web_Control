using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace Yaesu_Web_Control.Services;

/// <summary>
/// The list scan's view of a Yaesu radio. It scans on the receiver a memory
/// recall would use (the active one), and tunes with the same MD then FA/FB
/// the recall sends, but nothing else: no antenna, filter or clarifier
/// changes on every step. Click the memory it stops on for those.
/// </summary>
public sealed class YaesuListScanRadio : IListScanRadio
{
    private readonly ICatClient _cat;
    private readonly RadioStateService _state;

    public YaesuListScanRadio(ICatClient cat, RadioStateService state)
    {
        _cat = cat;
        _state = state;
    }

    private bool OnB => RadioCapabilities.VfoIsB(_state.IsSingleReceiver, _state.ActiveVfo, "A");

    public bool IsConnected => _cat.IsConnected;
    public bool IsTransmitting => _state.IsTransmitting;
    public long FrequencyHz => OnB ? _state.FrequencyB : _state.FrequencyA;
    public int SMeterRaw => (OnB ? _state.SMeterB : _state.SMeterA) ?? 0;

    public async Task TuneAsync(AppMemory memory, CancellationToken ct)
    {
        bool b = OnB;
        string? current = b ? _state.ModeB : _state.ModeA;
        if (!string.Equals(current, memory.Mode, StringComparison.OrdinalIgnoreCase)
            && Controllers.MemoryController.ModeCode(memory.Mode) is char code)
        {
            // Mode before frequency, as the recall does, so a CW pitch offset
            // is applied before the VFO is tuned.
            await _cat.SendCommandAsync($"MD{(b ? '1' : '0')}{code};", "MemScan", ct);
            if (b) _state.ModeB = memory.Mode; else _state.ModeA = memory.Mode;
            await Task.Delay(50, ct);
        }
        await _cat.SendCommandAsync($"{(b ? "FB" : "FA")}{memory.FrequencyHz:D9};", "MemScan", ct);
        if (b) _state.FrequencyB = memory.FrequencyHz; else _state.FrequencyA = memory.FrequencyHz;
    }
}
