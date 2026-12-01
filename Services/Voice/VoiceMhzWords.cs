namespace Yaesu_Web_Control.Services.Voice
{
    /// <summary>
    /// The whole-MHz words of the shipped English voice pack, kept apart from
    /// <c>VoicePhraseStore</c> because it needs no Windows speech code, so the
    /// tests (plain net10.0) can reach it.
    /// </summary>
    public static class VoiceMhzWords
    {
        private static readonly string[] DigitWords =
            ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine"];

        private static readonly string[] TeenWords =
            ["ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen",
             "sixteen", "seventeen", "eighteen", "nineteen"];

        private static readonly string[] TensWords =
            ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

        /// <summary>
        /// HF and 6 m as before, each two-figure one also digit by digit ("one
        /// four" for 14). 2 m (144 to 148) and 70 cm (430 to 450) said four ways:
        /// "one four four", "one forty four", "one hundred forty four" and "one
        /// hundred and forty four". Which of them the radio can tune is the
        /// radio's business, as for every other frequency.
        /// </summary>
        public static Dictionary<string, List<string>> Defaults()
        {
            var m = new Dictionary<string, List<string>>
            {
                ["1"]  = ["one"],   ["2"]  = ["two"],   ["3"]  = ["three"],
                ["4"]  = ["four"],  ["5"]  = ["five"],  ["6"]  = ["six"],
                ["7"]  = ["seven"], ["8"]  = ["eight"], ["9"]  = ["nine"],
                ["10"] = ["ten"],   ["11"] = ["eleven"],["12"] = ["twelve"],
                ["13"] = ["thirteen"], ["14"] = ["fourteen"], ["15"] = ["fifteen"],
                ["16"] = ["sixteen"],  ["17"] = ["seventeen"],["18"] = ["eighteen"],
                ["19"] = ["nineteen"], ["20"] = ["twenty"],
                ["21"] = ["twenty one"],  ["24"] = ["twenty four"],
                ["28"] = ["twenty eight"],["29"] = ["twenty nine"],
                ["30"] = ["thirty"],
                ["50"] = ["fifty"],  ["51"] = ["fifty one"], ["52"] = ["fifty two"],
                ["70"] = ["seventy"],["71"] = ["seventy one"],
            };
            foreach (var (key, words) in m)
                if (key.Length == 2)
                    words.Add(Digits(key));

            for (int n = 144; n <= 148; n++) m[n.ToString()] = HundredsWords(n);
            for (int n = 430; n <= 450; n++) m[n.ToString()] = HundredsWords(n);
            return m;
        }

        /// <summary>
        /// The v10 pack upgrade. Adds every shipped phrase the pack is missing,
        /// and never removes or changes one, so the user's own words stay. Only
        /// an English pack is changed, recognised by "fourteen" for 14 MHz:
        /// English words in a translated pack would be wrong.
        /// </summary>
        public static void AddToEnglishPack(Dictionary<string, List<string>> mhz)
        {
            if (!mhz.TryGetValue("14", out var fourteen) || fourteen == null ||
                !fourteen.Any(w => string.Equals(w?.Trim(), "fourteen", StringComparison.OrdinalIgnoreCase)))
                return;

            foreach (var (key, words) in Defaults())
            {
                if (!mhz.TryGetValue(key, out var have) || have == null)
                    mhz[key] = have = new List<string>();
                foreach (var w in words)
                    if (!have.Contains(w, StringComparer.OrdinalIgnoreCase))
                        have.Add(w);
            }
        }

        private static string Digits(string number) =>
            string.Join(" ", number.Select(c => DigitWords[c - '0']));

        private static string UnderHundred(int n) =>
            n < 10 ? DigitWords[n]
            : n < 20 ? TeenWords[n - 10]
            : n % 10 == 0 ? TensWords[n / 10]
            : $"{TensWords[n / 10]} {DigitWords[n % 10]}";

        // 144 to 148 and 430 to 450 only: never a round hundred, so every form is plain.
        private static List<string> HundredsWords(int n)
        {
            string h = DigitWords[n / 100];
            string tail = UnderHundred(n % 100);
            return [Digits(n.ToString()), $"{h} {tail}", $"{h} hundred {tail}", $"{h} hundred and {tail}"];
        }
    }
}
