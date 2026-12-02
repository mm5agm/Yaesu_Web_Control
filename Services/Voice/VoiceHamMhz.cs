namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// The whole MHz a spoken frequency may start with: those in or at the
    /// edge of an amateur band. The speech engine mixes up "-teen" and "-ty"
    /// words (Colin's Voice Setup, 2026-12-02: fifteen heard as thirteen,
    /// thirty as forty or ten, seventy as seventeen). Leaving the in-between
    /// MHz out of the grammar means those words can't land on a wrong
    /// frequency: "tune to thirteen point..." simply isn't a command.
    /// The pack keeps its words; only the grammar and Voice Setup skip them.
    /// </summary>
    public static class VoiceHamMhz
    {
        private static readonly HashSet<int> Allowed = Build();

        private static HashSet<int> Build()
        {
            var s = new HashSet<int>
            {
                1, 2,               // 160 m
                3, 4,               // 80 m
                5,                  // 60 m
                7,                  // 40 m
                10,                 // 30 m
                14,                 // 20 m
                18,                 // 17 m
                21,                 // 15 m
                24,                 // 12 m
                28, 29,             // 10 m
                50, 51, 52, 53, 54, // 6 m
                70,                 // 4 m
            };
            for (int m = 144; m <= 148; m++) s.Add(m);   // 2 m
            for (int m = 430; m <= 450; m++) s.Add(m);   // 70 cm
            return s;
        }

        public static bool IsAllowed(int mhz) => Allowed.Contains(mhz);

        public static bool IsAllowed(string? key) => int.TryParse(key, out var mhz) && IsAllowed(mhz);
    }
}
