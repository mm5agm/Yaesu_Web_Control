using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>
    /// The spots being shown. One station calling CQ is reported by dozens of
    /// skimmers, so a station near the same frequency is one entry that stays
    /// fresh, and is passed on to the browsers again only now and then.
    /// Kept apart from the cluster's spots so it can't push those out.
    /// </summary>
    public sealed class RbnSpotStore
    {
        public const int Capacity = 500;
        private const long SameHz = 500;
        private static readonly TimeSpan Resend = TimeSpan.FromSeconds(60);

        private sealed record Entry(DxSpot Spot, DateTime SentUtc);

        private readonly Dictionary<string, List<Entry>> _byCall = [];
        private readonly object _lock = new();
        private int _count;

        public int Count { get { lock (_lock) return _count; } }

        /// <summary>Adds a spot. Send: pass it on to the browsers. IsNew: the station wasn't already there.</summary>
        public (DxSpot Spot, bool Send, bool IsNew) Add(DxSpot spot)
        {
            lock (_lock)
            {
                if (!_byCall.TryGetValue(spot.Callsign, out var list)) _byCall[spot.Callsign] = list = [];
                int i = list.FindIndex(e => Math.Abs(e.Spot.FrequencyHz - spot.FrequencyHz) <= SameHz);
                if (i >= 0)
                {
                    // Skimmers differ by 100 Hz or so: keep the first frequency,
                    // which is also how the browsers know it is the same entry.
                    spot.FrequencyHz = list[i].Spot.FrequencyHz;
                    bool send = spot.ReceivedUtc - list[i].SentUtc >= Resend;
                    list[i] = new Entry(spot, send ? spot.ReceivedUtc : list[i].SentUtc);
                    return (spot, send, false);
                }
                list.Add(new Entry(spot, spot.ReceivedUtc));
                _count++;
                if (_count > Capacity) RemoveOldest();
                return (spot, true, true);
            }
        }

        public List<DxSpot> All()
        {
            lock (_lock) return _byCall.Values.SelectMany(l => l).Select(e => e.Spot).OrderByDescending(s => s.ReceivedUtc).ToList();
        }

        public void AgeOff(DateTime cutoffUtc) => RemoveWhere(s => s.ReceivedUtc < cutoffUtc);

        public void RemoveWhere(Predicate<DxSpot> gone)
        {
            lock (_lock)
            {
                foreach (var (call, list) in _byCall.ToList())
                {
                    _count -= list.RemoveAll(e => gone(e.Spot));
                    if (list.Count == 0) _byCall.Remove(call);
                }
            }
        }

        private void RemoveOldest()
        {
            var (call, oldest) = _byCall.SelectMany(kv => kv.Value.Select(e => (kv.Key, e))).MinBy(x => x.e.Spot.ReceivedUtc);
            _byCall[call].Remove(oldest);
            if (_byCall[call].Count == 0) _byCall.Remove(call);
            _count--;
        }
    }
}
