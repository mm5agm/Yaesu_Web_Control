namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// SH filter-width code to bandwidth in Hz, per radio and per mode.
    ///
    /// The browser has had this table since the Filter Function Display was
    /// built (wwwroot/js/ui/if-width-tables.js). The CW decoder needs it too,
    /// and the decoder runs server-side, so the table has to exist here as
    /// well. YaesuIfWidthTests parses the JavaScript and asserts the two agree,
    /// which is what stops them drifting apart.
    ///
    /// The SH command takes one code per radio but means different bandwidths
    /// in different modes: code 8 is 1650 Hz in SSB and 400 Hz in CW. Anything
    /// converting a code has to know the mode, which is the whole reason this
    /// is a lookup and not arithmetic. (Icom is the other way round - the
    /// IC-7300 MkII's 1A 03 gives a code that maps to Hz by formula, so Icom
    /// Web Control stores Hz directly and needs none of this.)
    ///
    /// Data is from Table 3 of each radio's CAT manual, except where noted.
    /// </summary>
    public static class YaesuIfWidth
    {
        /// <summary>
        /// Which bandwidth column a mode reads from. Null means the radio does
        /// not offer an IF width in that mode at all - AM and FM - and callers
        /// must treat that as "no width", not as zero.
        /// </summary>
        public static string? ModeGroup(string? mode) => mode switch
        {
            null                             => "ssb",
            "LSB" or "USB"                   => "ssb",
            "DATA-L" or "DATA-U"             => "cw",    // the PSK column; measured 2026-09-24
            "CW-U" or "CW-L"                 => "cw",
            "RTTY-L" or "RTTY-U"             => "cw",
            "PSK"                            => "cw",
            "AM" or "AM-N"                   => null,
            "FM" or "FM-N" or "C4FM"         => null,
            "C4FM-DN" or "C4FM-VW"           => null,
            "DATA-FM" or "DATA-FM-N"         => null,
            _                                => "ssb",
        };

        // Code 0 is the radio's mode-dependent default and resolves to no known
        // width, so it is absent from every table here rather than present as a
        // sentinel. The JavaScript stores it as the string 'default' and the
        // drift test treats the two spellings as equivalent.

        private static readonly Dictionary<int, int> Dx101Ssb = new()
        {
            // Codes 1-21 per the 2308-L CAT manual; 22 and 23 verified on
            // Colin's FTdx101MP (issue #50) - current firmware extends the SSB
            // set to 3.5 and 4 kHz.
            [1] = 300, [2] = 400, [3] = 600, [4] = 850, [5] = 1100, [6] = 1200,
            [7] = 1500, [8] = 1650, [9] = 1800, [10] = 1950, [11] = 2100,
            [12] = 2200, [13] = 2300, [14] = 2400, [15] = 2500, [16] = 2600,
            [17] = 2700, [18] = 2800, [19] = 2900, [20] = 3000, [21] = 3200,
            [22] = 3500, [23] = 4000,
        };

        private static readonly Dictionary<int, int> Dx101Cw = new()
        {
            // Codes 1-18 per the manual; 19/20/21 verified on the MP (issue
            // #50). Same kHz values as SSB codes 21/22/23 but at different code
            // numbers, which is the mode-awareness this class exists for.
            [1] = 50, [2] = 100, [3] = 150, [4] = 200, [5] = 250, [6] = 300,
            [7] = 350, [8] = 400, [9] = 450, [10] = 500, [11] = 600, [12] = 800,
            [13] = 1200, [14] = 1400, [15] = 1700, [16] = 2000, [17] = 2400,
            [18] = 3000, [19] = 3200, [20] = 3500, [21] = 4000,
        };

        private static readonly Dictionary<int, int> Dx10Ssb = new()
        {
            [1] = 300, [2] = 400, [3] = 600, [4] = 850, [5] = 1100, [6] = 1200,
            [7] = 1500, [8] = 1650, [9] = 1800, [10] = 1950, [11] = 2100,
            [12] = 2250, [13] = 2400, [14] = 2450, [15] = 2500, [16] = 2600,
            [17] = 2700, [18] = 2800, [19] = 2900, [20] = 3000, [21] = 3200,
            [22] = 3500, [23] = 4000,
        };

        private static readonly Dictionary<int, int> Dx10Cw = new()
        {
            [1] = 50, [2] = 100, [3] = 150, [4] = 200, [5] = 250, [6] = 300,
            [7] = 350, [8] = 400, [9] = 450, [10] = 500, [11] = 600, [12] = 800,
            [13] = 1200, [14] = 1400, [15] = 1700, [16] = 2000, [17] = 2400,
            [18] = 3000, [19] = 3200, [20] = 3500, [21] = 4000,
        };

        // Table 5 of the FTDX3000 CAT manual. SSB codes 1-9 are its Narrow
        // column and 9-25 its Wide one; code 9 is the same width in both.
        private static readonly Dictionary<int, int> Dx3000Ssb = new()
        {
            [1] = 200, [2] = 400, [3] = 600, [4] = 850, [5] = 1100, [6] = 1350,
            [7] = 1500, [8] = 1650, [9] = 1800, [10] = 1950, [11] = 2100,
            [12] = 2200, [13] = 2300, [14] = 2400, [15] = 2500, [16] = 2600,
            [17] = 2700, [18] = 2800, [19] = 2900, [20] = 3000, [21] = 3200,
            [22] = 3400, [23] = 3600, [24] = 3800, [25] = 4000,
        };

        // Codes 1-10 are the Narrow column and 10-16 the Wide one (NarrowFor).
        private static readonly Dictionary<int, int> Dx3000Cw = new()
        {
            [1] = 50, [2] = 100, [3] = 150, [4] = 200, [5] = 250, [6] = 300,
            [7] = 350, [8] = 400, [9] = 450, [10] = 500, [11] = 800,
            [12] = 1200, [13] = 1400, [14] = 1700, [15] = 2000, [16] = 2400,
        };

        // The SH table in the FTDX5000 CAT manual (1907-D). It has no SSB code
        // 14, and codes 12 and 13 differ from the FTDX3000's. Its CW columns
        // are the FTDX3000's. SSB Narrow is 1-7 and Wide 7-25.
        private static readonly Dictionary<int, int> Dx5000Ssb = new()
        {
            [1] = 200, [2] = 400, [3] = 600, [4] = 850, [5] = 1100, [6] = 1350,
            [7] = 1500, [8] = 1650, [9] = 1800, [10] = 1950, [11] = 2100,
            [12] = 2250, [13] = 2400, [15] = 2500, [16] = 2600, [17] = 2700,
            [18] = 2800, [19] = 2900, [20] = 3000, [21] = 3200, [22] = 3400,
            [23] = 3600, [24] = 3800, [25] = 4000,
        };

        // FT-991A, from the SH table in its CAT manual. The manual gives
        // separate Narrow and Wide columns (the NA command switches between
        // them), but the codes barely overlap: Narrow SSB uses 1-9, Wide SSB
        // 9-21, and where a code is in both columns it means the same width
        // (9 = 1800 Hz in SSB, 10 = 500 Hz in CW). So one table per mode
        // covers both states and the width never depends on reading NA. Only
        // code 0 differs (1500/2400 Hz SSB, 500/2400 Hz CW, 300/500 Hz
        // RTTY-PSK), and code 0 is "do not know" here as on every model.
        // RTTY/PSK have their own column, identical to CW in codes 1-17.
        private static readonly Dictionary<int, int> Ft991aSsb = new()
        {
            [1] = 200, [2] = 400, [3] = 600, [4] = 850, [5] = 1100, [6] = 1350,
            [7] = 1500, [8] = 1650, [9] = 1800, [10] = 1950, [11] = 2100,
            [12] = 2200, [13] = 2300, [14] = 2400, [15] = 2500, [16] = 2600,
            [17] = 2700, [18] = 2800, [19] = 2900, [20] = 3000, [21] = 3200,
        };

        private static readonly Dictionary<int, int> Ft991aCw = new()
        {
            [1] = 50, [2] = 100, [3] = 150, [4] = 200, [5] = 250, [6] = 300,
            [7] = 350, [8] = 400, [9] = 450, [10] = 500, [11] = 800,
            [12] = 1200, [13] = 1400, [14] = 1700, [15] = 2000, [16] = 2400,
            [17] = 3000,
        };

        private static readonly Dictionary<string, (Dictionary<int, int> Ssb, Dictionary<int, int> Cw)> Tables =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["FTdx101MP"] = (Dx101Ssb, Dx101Cw),
                ["FTdx101D"]  = (Dx101Ssb, Dx101Cw),   // shares the MP tables
                ["FTdx10"]    = (Dx10Ssb,  Dx10Cw),
                ["FT-710"]    = (Dx10Ssb,  Dx10Cw),    // its Table 3 is the FTdx10's
                ["FTDX3000"]  = (Dx3000Ssb, Dx3000Cw),
                // Table 5 of its CAT manual is the FTDX3000's.
                ["FTDX1200"]  = (Dx3000Ssb, Dx3000Cw),
                ["FTDX5000MP"] = (Dx5000Ssb, Dx3000Cw),
                ["FTDX5000D"]  = (Dx5000Ssb, Dx3000Cw),
                ["FT-991A"]   = (Ft991aSsb, Ft991aCw),
                // Its SH table lists the FTdx10's widths.
                ["FTX-1"]     = (Dx10Ssb,  Dx10Cw),
            };

        // Where the Narrow column ends: the one code that is in both columns of
        // the model's SH table, at the same width in each.
        private static readonly Dictionary<string, (int Ssb, int Cw)> SharedCode =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["FTDX3000"]   = (9, 10),
                ["FTDX1200"]   = (9, 10),
                ["FTDX5000MP"] = (7, 10),
                ["FTDX5000D"]  = (7, 10),
                ["FT-991A"]    = (9, 10),
            };

        /// <summary>
        /// True when this model's CAT manual splits the widths into a Narrow and
        /// a Wide column, chosen by the NA command. An FTDX5000MP left in Wide
        /// went no narrower than 1500 Hz in SSB and 500 Hz in CW (#644).
        /// </summary>
        public static bool HasNarrowSwitch(string? model)
            => model is not null && SharedCode.ContainsKey(model);

        /// <summary>
        /// What NA has to be for the radio to take this code: true for Narrow,
        /// false for Wide, null for "leave it alone" - a code in both columns,
        /// the default code 0, a mode with no IF width, an unknown mode, or a
        /// model whose widths don't depend on NA.
        /// </summary>
        public static bool? NarrowFor(string? model, string? mode, int code)
        {
            if (model is null || string.IsNullOrEmpty(mode) || HzFor(model, mode, code) is null) return null;
            if (!SharedCode.TryGetValue(model, out var shared)) return null;

            int both = ModeGroup(mode) == "cw" ? shared.Cw : shared.Ssb;
            return code == both ? null : code < both;
        }

        /// <summary>Models this class knows, for tests and diagnostics.</summary>
        public static IReadOnlyCollection<string> KnownModels => Tables.Keys;

        /// <summary>
        /// Bandwidth in Hz for a model, mode and SH code, or null when there is
        /// no answer: an unknown model, a mode with no IF width, code 0 (the
        /// radio's own default, whose width it does not report), or a code the
        /// radio does not expose.
        ///
        /// Null means "do not know", and callers must not substitute a guess -
        /// the decoder's search window falls back to its default instead, which
        /// is a deliberate choice rather than a wrong number.
        /// </summary>
        public static int? HzFor(string? model, string? mode, int code)
        {
            string? group = ModeGroup(mode);
            if (group is null) return null;
            if (model is null || !Tables.TryGetValue(model, out var t)) return null;

            var table = group == "cw" ? t.Cw : t.Ssb;
            return table.TryGetValue(code, out int hz) ? hz : null;
        }

        /// <summary>
        /// The same lookup from the raw state string the CAT layer stores,
        /// which is an SH code such as "8" and may be empty or unparseable.
        /// </summary>
        public static int? HzForCode(string? model, string? mode, string? code)
            => int.TryParse(code, out int c) ? HzFor(model, mode, c) : null;

        /// <summary>
        /// The SH code closest to a wanted bandwidth, for Reader Mode - which
        /// asks for a narrow filter in Hz and has to turn that into whatever
        /// this radio actually offers.
        ///
        /// The answer is the nearest available width, and on a tie the wider
        /// one wins. That tie-break is the safe direction: a filter narrower
        /// than asked for can put the CW pitch outside the passband, and a
        /// signal the operator can hear disappears the moment they press the
        /// button meant to improve the copy. A filter slightly wider than
        /// asked for merely lets a little more noise in.
        ///
        /// Nearest, not "narrowest at or below", because the tables are not
        /// all the same shape: a request below a radio's narrowest width has
        /// nothing at or below it and would come back null, refusing to
        /// narrow a filter it could perfectly well have narrowed.
        ///
        /// Null still means "do not know": an unknown model, or a mode with no
        /// IF width at all. Callers must leave the filter alone rather than
        /// guess a code.
        /// </summary>
        public static int? CodeForHz(string? model, string? mode, int wantedHz)
        {
            string? group = ModeGroup(mode);
            if (group is null) return null;
            if (model is null || !Tables.TryGetValue(model, out var t)) return null;

            var table = group == "cw" ? t.Cw : t.Ssb;

            int? best = null;
            int bestDistance = int.MaxValue, bestHz = 0;
            foreach (var kv in table)
            {
                int distance = Math.Abs(kv.Value - wantedHz);
                if (distance > bestDistance) continue;
                if (distance == bestDistance && kv.Value <= bestHz) continue;
                best = kv.Key;
                bestDistance = distance;
                bestHz = kv.Value;
            }
            return best;
        }
    }
}
