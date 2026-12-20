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

        public sealed record Plan(IReadOnlyList<(AppMemory Memory, int Channel)> Writes, int NoRoom);

        /// <summary>
        /// Export (Replace). A memory with a channel goes to that channel;
        /// when two claim the same one, the first in the list wins and the
        /// other is treated as having none. Memories with no channel then
        /// fill the channels nobody claimed, lowest first, in list order.
        /// Channels no memory is written to are left as they are.
        /// </summary>
        public static Plan PlanReplace(IReadOnlyList<AppMemory> memories)
            => Assign(memories, Enumerable.Range(FirstChannel, LastChannel - FirstChannel + 1));

        /// <summary>
        /// Export (Add). Only <paramref name="emptyChannels"/> are written. A
        /// memory whose own channel is empty goes there; the rest fill the
        /// remaining empty channels, lowest first, in list order.
        /// </summary>
        public static Plan PlanAdd(IReadOnlyList<AppMemory> memories, IEnumerable<int> emptyChannels)
            => Assign(memories, emptyChannels);

        private static Plan Assign(IReadOnlyList<AppMemory> memories, IEnumerable<int> available)
        {
            var free = new SortedSet<int>(available.Where(c => c >= FirstChannel && c <= LastChannel));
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
                if (free.Count == 0) { noRoom++; continue; }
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
