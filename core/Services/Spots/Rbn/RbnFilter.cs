using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>Which Reverse Beacon Network spots the operator wants, given the two lists as they stand.</summary>
    public sealed class RbnFilter
    {
        private readonly RbnSettings _s;
        private readonly HashSet<string> _near;
        private readonly IReadOnlySet<string> _wwa;

        public RbnFilter(RbnSettings settings, IReadOnlyDictionary<string, string> skimmers, IReadOnlySet<string> wwa)
        {
            _s = settings;
            _wwa = wwa;
            _near = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (settings.NearMiles > 0 && GridSquare.ToLatLon(settings.Grid) is { } home)
                foreach (var (call, grid) in skimmers)
                    if (GridSquare.ToLatLon(grid) is { } at && GridSquare.Miles(home, at) <= settings.NearMiles) _near.Add(call);
        }

        /// <summary>How many skimmers are within NearMiles.</summary>
        public int NearCount => _near.Count;

        public bool Passes(DxSpot spot)
        {
            if (_s.NearMiles > 0 && !_near.Contains(spot.Spotter)) return false;
            if (_s.WwaOnly && !IsWwa(spot.Callsign)) return false;
            if (!string.IsNullOrEmpty(_s.Continent))
            {
                var call = _s.ContinentOfSkimmer ? SkimmerCall(spot.Spotter) : spot.Callsign;
                if (CountryLookup.Find(call)?.Continent != _s.Continent) return false;
            }
            return true;
        }

        // Most of the award's stations have WWA in the callsign, so those count
        // even when the list can't be read; the rest are only known from it.
        private bool IsWwa(string call) =>
            call.Split('/').Any(p => p.EndsWith("WWA", StringComparison.Ordinal) || _wwa.Contains(p)) || _wwa.Contains(call);

        // KM3T-2 is KM3T's second skimmer.
        internal static string SkimmerCall(string spotter)
        {
            int dash = spotter.IndexOf('-');
            return dash > 0 ? spotter[..dash] : spotter;
        }
    }
}
