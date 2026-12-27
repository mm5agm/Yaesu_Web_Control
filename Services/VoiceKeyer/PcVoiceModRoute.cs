using Yaesu_Web_Control.Services.RadioMenu;

namespace Yaesu_Web_Control.Services.VoiceKeyer
{
    /// <summary>
    /// Which menu items make the radio transmit the sound YWC plays to its USB
    /// sound device, in the mode it's in, and the values they need.
    ///
    /// A Yaesu takes its transmit audio from the mic or from the rear/USB
    /// input, never both: SSB MOD SOURCE REAR turns the mic off. So the PC
    /// voice keyer sets these just before it keys the radio and puts them back
    /// as they were straight after it unkeys, and the mic works as before.
    ///
    /// - FTdx101MP/D, FTDX10: [mode] MOD SOURCE to REAR, and that mode's REAR
    ///   SELECT to USB (DATA is the rear DATA socket).
    /// - FT-710: MOD SOURCE to USB.
    /// - FT-991A: [mode] MIC SELECT to REAR.
    /// Other radios: YWC has no menu table for them, so it can't check, and the
    /// operator's own setup is trusted (the page says what to set).
    /// </summary>
    public static class PcVoiceModRoute
    {
        /// <summary>One menu item and the value it needs while a message plays.</summary>
        public sealed record Step(RadioMenuItem Item, int Want, string WantText);

        /// <summary>The menu group the mode's transmit audio settings are in: SSB, AM or FM.</summary>
        public static string? ModeGroup(string? mode)
        {
            var m = (mode ?? "").Trim().ToUpperInvariant();
            if (m is "LSB" or "USB") return "SSB";
            if (m is "AM" or "AM-N") return "AM";
            if (m is "FM" or "FM-N") return "FM";
            return null;
        }

        /// <summary>
        /// The items to set, in order. Null when YWC has no menu table for this
        /// radio or mode (nothing is changed; the operator's setup is trusted).
        /// </summary>
        public static IReadOnlyList<Step>? For(string? radioModel, string? mode)
        {
            var table = RadioMenuCat.TableFor(radioModel);
            var group = ModeGroup(mode);
            if (table is null || group is null) return null;

            var source = table.FirstOrDefault(i => i.Group == $"MODE {group}" && i.Function.EndsWith("MOD SOURCE", StringComparison.Ordinal))
                      ?? table.FirstOrDefault(i => i.Function == $"{group} MIC SELECT");
            if (source is null) return null;

            var steps = new List<Step>();
            if ((Wanted(source, "USB") ?? Wanted(source, "REAR")) is not { } s) return null;
            steps.Add(s);

            var rear = table.FirstOrDefault(i => i.Group == $"MODE {group}" && i.Function == "REAR SELECT");
            if (rear is not null)
            {
                if (Wanted(rear, "USB") is not { } r) return null;
                steps.Add(r);
            }
            return steps;
        }

        /// <summary>The item with the value it calls <paramref name="label"/>, or null if it has no such choice.</summary>
        public static Step? Wanted(RadioMenuItem item, string label)
        {
            if (item.Values is null) return null;
            foreach (var v in item.Values)
                if (item.Decode(v.ToString()) == label) return new Step(item, v, label);
            return null;
        }

        /// <summary>The raw value to send for <paramref name="want"/>, in the width of the radio's current answer.</summary>
        public static string? RawFor(RadioMenuItem item, int want, string currentRaw)
        {
            var choices = RadioMenuLoad.Choices(item, currentRaw);
            return choices?.FirstOrDefault(c => int.TryParse(c, out var v) && v == want);
        }
    }
}
