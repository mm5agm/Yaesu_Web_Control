using RadioWebControl.Core.Models;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Decides which radio memory channel each app memory is written to by
    /// Export to Radio. Pure, so the rules are unit-tested without a radio.
    ///
    /// Until YWC #678 the export ignored channel numbers: Replace wrote the
    /// list from channel 1 in list order, so an import followed by an export
    /// packed the memories together. On the FT-991A that moved them between
    /// its memory groups, which are fixed channel ranges (01-19, 20-39 ...).
    /// </summary>
    public static class MemoryChannelPlanner
    {
        public const int FirstChannel = 1;
        public const int LastChannel = 99;

        /// <summary>
        /// The nine PMS pairs, P-1L to P-9U, are channels 100-117 in YWC on
        /// every radio that has them. The FT-991A, FTDX5000, FTDX3000 and
        /// FTDX1200 number them so in MR, MW, MT and MC (100 P-1L, 101 P-1U
        /// ... 117 P-9U, the MC page of each CAT manual); the FTdx101, FTdx10
        /// and FT-710 take "P1L" to "P9U" in the channel field instead
        /// (<see cref="CatChannel"/>). The FTX-1's PMS is not reached.
        /// </summary>
        public const int FirstPmsChannel = 100;
        public const int LastPmsChannel = 117;

        private static bool NumbersPms(string? radioModel) =>
            radioModel is "FT-991A" or "FTDX5000MP" or "FTDX5000D" or "FTDX3000" or "FTDX1200";

        private static bool NamesPms(string? radioModel) =>
            radioModel is "FTdx101MP" or "FTdx101D" or "FTdx10" or "FT-710";

        /// <summary>The last channel Import and Export use on this radio.</summary>
        public static int LastChannelFor(string? radioModel)
            => NumbersPms(radioModel) || NamesPms(radioModel) ? LastPmsChannel : LastChannel;

        /// <summary>The channel field of MR, MW and MT: "005", "100" or "P1L".</summary>
        public static string CatChannel(int channel, string? radioModel)
            => channel >= FirstPmsChannel && NamesPms(radioModel)
                ? $"P{(channel - FirstPmsChannel) / 2 + 1}{((channel - FirstPmsChannel) % 2 == 0 ? 'L' : 'U')}"
                : channel.ToString("D3");

        /// <summary>The radio's name for a channel: "05", or "P-1L" for 100.</summary>
        public static string ChannelName(int channel)
            => channel < FirstPmsChannel
                ? channel.ToString("D2")
                : $"P-{(channel - FirstPmsChannel) / 2 + 1}{((channel - FirstPmsChannel) % 2 == 0 ? 'L' : 'U')}";

        public sealed record Plan(IReadOnlyList<(AppMemory Memory, int Channel)> Writes, int NoRoom);

        /// <summary>
        /// Export (Replace). A memory with a channel goes to that channel;
        /// when two claim the same one, the first in the list wins and the
        /// other is treated as having none. Memories with no channel then
        /// fill the channels nobody claimed, lowest first, in list order.
        /// Channels no memory is written to are left as they are. A PMS
        /// channel (100-117) is only written by a memory that names
        /// it: a band edge is not somewhere to put a spare memory.
        /// </summary>
        public static Plan PlanReplace(IReadOnlyList<AppMemory> memories, int lastChannel = LastChannel)
            => Assign(memories, Enumerable.Range(FirstChannel, lastChannel - FirstChannel + 1), lastChannel);

        /// <summary>
        /// Export (Add). Only <paramref name="emptyChannels"/> are written. A
        /// memory whose own channel is empty goes there; the rest fill the
        /// remaining empty channels, lowest first, in list order.
        /// </summary>
        public static Plan PlanAdd(IReadOnlyList<AppMemory> memories, IEnumerable<int> emptyChannels,
            int lastChannel = LastChannel)
            => Assign(memories, emptyChannels, lastChannel);

        /// <summary>
        /// Export (Add) leaves out a memory the radio already holds: one whose
        /// frequency and mode code match a channel in use. Without this an
        /// Import followed by Export (Add) copied every channel a second time.
        /// Mode is compared as the code Export would write, so names that
        /// share a code (C4FM and PSK on the FT-991A) match as the radio sees them.
        /// </summary>
        public static (List<AppMemory> ToWrite, int Skipped) SkipAlreadyOnRadio(
            IReadOnlyList<AppMemory> memories, IReadOnlyCollection<(long FrequencyHz, char ModeCode)> onRadio,
            Func<AppMemory, char> modeCode)
        {
            var have = new HashSet<(long, char)>(onRadio.Select(o => (o.FrequencyHz, char.ToUpperInvariant(o.ModeCode))));
            var toWrite = memories.Where(m => !have.Contains((m.FrequencyHz, char.ToUpperInvariant(modeCode(m))))).ToList();
            return (toWrite, memories.Count - toWrite.Count);
        }

        private static Plan Assign(IReadOnlyList<AppMemory> memories, IEnumerable<int> available, int lastChannel)
        {
            var free = new SortedSet<int>(available.Where(c => c >= FirstChannel && c <= lastChannel));
            var assigned = new int?[memories.Count];

            // Pass 1: memories that name a channel get it, if it is still free.
            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i].Channel is int ch && free.Remove(ch))
                    assigned[i] = ch;
            }

            // Pass 2: everything else fills the lowest free channel.
            int noRoom = 0;
            for (int i = 0; i < memories.Count; i++)
            {
                if (assigned[i] != null) continue;
                if (free.Count == 0 || free.Min > LastChannel) { noRoom++; continue; }
                int ch = free.Min;
                free.Remove(ch);
                assigned[i] = ch;
            }

            var writes = new List<(AppMemory, int)>();
            for (int i = 0; i < memories.Count; i++)
                if (assigned[i] is int ch) writes.Add((memories[i], ch));
            writes.Sort((a, b) => a.Item2.CompareTo(b.Item2));
            return new Plan(writes, noRoom);
        }
    }
}
