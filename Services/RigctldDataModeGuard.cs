using System.Collections.Concurrent;

namespace Yaesu_Web_Control.Services;

/// <summary>
/// Keeps a rigctld client (WSJT-X, JTDX, WS) from putting the radio back in
/// a data mode after the operator has tuned away to work CW or SSB.
///
/// WSJT-X follows the radio's frequency, then re-sends set_mode PKTUSB, so
/// tuning to a CW spot with WSJT-X open turned the radio to DATA-U. The
/// only cure was closing WSJT-X or setting its Mode to None (Rick W2JAZ,
/// 2026-12-08).
///
/// Each client has a home: the frequency where its own set_freq last moved
/// the radio (or its first set_freq). A data-mode set_mode is ignored while
/// the radio is more than <see cref="AwayHz"/> from that home. Other modes
/// always go through, so a logger's spot click (set_freq, then set_mode CW)
/// still works, and a client that changes band itself gets a new home.
/// </summary>
public sealed class RigctldDataModeGuard
{
    /// <summary>A set_freq this close to the radio is "following", not moving.</summary>
    public const long FollowHz = 50;

    /// <summary>How far from home the radio must be for data modes to be ignored.</summary>
    public const long AwayHz = 5_000;

    private readonly ConcurrentDictionary<string, long> _home = new();

    /// <summary>A client's set_freq, called before the radio is moved.</summary>
    public void NoteSetFrequency(string clientId, long requestedHz, long radioHz)
    {
        if (!_home.ContainsKey(clientId) || Math.Abs(requestedHz - radioHz) > FollowHz)
            _home[clientId] = requestedHz;
    }

    /// <summary>True when this set_mode should not be sent to the radio.</summary>
    public bool ShouldIgnoreMode(string clientId, string hamlibMode, long radioHz)
    {
        if (!hamlibMode.StartsWith("PKT", StringComparison.OrdinalIgnoreCase)) return false;
        if (radioHz <= 0 || !_home.TryGetValue(clientId, out var home)) return false;
        return Math.Abs(radioHz - home) > AwayHz;
    }

    public long? HomeOf(string clientId) => _home.TryGetValue(clientId, out var h) ? h : null;

    public void Forget(string clientId) => _home.TryRemove(clientId, out _);
}
