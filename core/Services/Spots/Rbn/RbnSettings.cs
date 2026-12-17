namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>The operator's choices for Reverse Beacon Network spots, kept in the app's own settings.</summary>
    public class RbnSettings
    {
        public static readonly string[] Continents = ["EU", "NA", "SA", "AF", "AS", "OC"];
        public const int MaxNearMiles = 6000;

        /// <summary>Spots in the DX Spots list and on the spectrum.</summary>
        public bool Enabled { get; set; }

        /// <summary>Who hears the operator, on the Spot Map. The filters below play no part in it.</summary>
        public bool HeardMe { get; set; }

        /// <summary>The same spots as Enabled, filters and all, as dots on the Spot Map.</summary>
        public bool OnMap { get; set; }

        /// <summary>Filtered spots are wanted, for the list or the map.</summary>
        internal bool WantsSpots => Enabled || OnMap;

        /// <summary>Any use needs the connection.</summary>
        internal bool Connects => WantsSpots || HeardMe;

        /// <summary>EU, NA, SA, AF, AS or OC; empty for all.</summary>
        public string? Continent { get; set; } = "";

        /// <summary>True: Continent is where the station was heard. False: where the station is.</summary>
        public bool ContinentOfSkimmer { get; set; }

        /// <summary>Only stations in the World Wide Award.</summary>
        public bool WwaOnly { get; set; }

        /// <summary>Only stations heard by a skimmer this close to Grid, in miles. 0 for off.</summary>
        public int NearMiles { get; set; }

        /// <summary>The operator's own locator, for NearMiles. Never sent anywhere.</summary>
        public string? Grid { get; set; } = "";

        /// <summary>A copy with anything unusable put right, as it is saved.</summary>
        public RbnSettings Cleaned()
        {
            var cont = (Continent ?? "").Trim().ToUpperInvariant();
            var grid = (Grid ?? "").Trim().ToUpperInvariant();
            return new RbnSettings
            {
                Enabled = Enabled,
                HeardMe = HeardMe,
                OnMap = OnMap,
                Continent = Continents.Contains(cont) ? cont : "",
                ContinentOfSkimmer = ContinentOfSkimmer,
                WwaOnly = WwaOnly,
                NearMiles = Math.Clamp(NearMiles, 0, MaxNearMiles),
                Grid = GridSquare.ToLatLon(grid) is null ? "" : grid[..(grid.Length >= 6 ? 6 : 4)],
            };
        }
    }
}
