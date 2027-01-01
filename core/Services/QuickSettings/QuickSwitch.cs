namespace RadioWebControl.Core.Services.QuickSettings;

/// <summary>
/// One of the switches in the Quick settings list, which every GUI opens from
/// its top bar. It is the same setting as the one on the Settings page, not a
/// copy of it. Nothing that protects the radio, keys it or needs a restart
/// belongs here.
/// </summary>
/// <param name="Applies">Left out of the list when this says no, e.g. a radio that can't do it. Null: always there.</param>
/// <param name="Saved">Run after the setting is saved, for the ones something has to be told about.</param>
public sealed record QuickSwitch<T>(
    string Id, string Label, string Hint,
    Func<T, bool> Get, Action<T, bool> Set,
    Func<T, bool>? Applies = null, Action<bool>? Saved = null);

/// <summary>What the page is given.</summary>
public sealed record QuickSwitchState(string Id, string Label, string Hint, bool On);

public sealed class QuickSwitches<T>(params QuickSwitch<T>[] all)
{
    public IReadOnlyList<QuickSwitch<T>> All => all;

    public IReadOnlyList<QuickSwitchState> List(T settings) =>
        all.Where(s => s.Applies?.Invoke(settings) ?? true)
           .Select(s => new QuickSwitchState(s.Id, s.Label, s.Hint, s.Get(settings)))
           .ToList();

    /// <summary>
    /// Change one switch and save. False when the list has no such switch for
    /// these settings. A save that fails leaves the settings as they were.
    /// </summary>
    public async Task<bool> SetAsync(T settings, string? id, bool on, Func<T, Task> save)
    {
        var s = all.FirstOrDefault(x => x.Id == id && (x.Applies?.Invoke(settings) ?? true));
        if (s is null) return false;
        var was = s.Get(settings);
        s.Set(settings, on);
        try { await save(settings); }
        catch { s.Set(settings, was); throw; }
        s.Saved?.Invoke(on);
        return true;
    }
}
