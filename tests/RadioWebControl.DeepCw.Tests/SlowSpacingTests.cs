using RadioWebControl.DeepCw;
using Xunit;

namespace RadioWebControl.DeepCw.Tests
{
    public class SlowSpacingTests
    {
        private const string Sent = "CQ CQ DE AA9ZZZ AA9ZZZ PSE K";

        private static readonly Dictionary<char, string> Code = new()
        {
            ['A'] = ".-", ['C'] = "-.-.", ['D'] = "-..", ['E'] = ".", ['K'] = "-.-", ['P'] = ".--.",
            ['Q'] = "--.-", ['S'] = "...", ['Z'] = "--..", ['9'] = "----.",
        };

        /// <summary>
        /// The text as the model gives it: a time at the end of each letter, and a space
        /// wherever <paramref name="spaced"/> says it heard one.
        /// </summary>
        private static List<DeepCwCharacter> Heard(string text, double wpm, Func<int, bool, bool> spaced,
                                                   double letterDits = 3, Func<int, double>? gapTimes = null)
        {
            double dit = 1.2 / wpm, at = 5;
            bool word = false;
            var heard = new List<DeepCwCharacter>();
            foreach (char c in text)
            {
                if (c == ' ') { word = true; continue; }
                int n = heard.Count;
                if (n > 0) at += dit * letterDits * (word ? 7.0 / 3 : 1) * (gapTimes?.Invoke(n) ?? 1);
                at += dit * (Code[c].Sum(e => e == '.' ? 1 : 3) + Code[c].Length - 1);
                heard.Add(new DeepCwCharacter(c, n > 0 && spaced(n, word), at, at, 1));
                word = false;
            }
            return heard;
        }

        private static string Shown(IEnumerable<DeepCwCharacter> characters)
            => string.Concat(characters.Select(c => c.SpaceBefore ? " " + c.Character : c.Character.ToString()));

        /// <summary>Everything after the letters it needs before it can judge.</summary>
        private static string Settled(string text) => text[text.IndexOf("AA9ZZZ PSE", StringComparison.Ordinal)..];

        [Theory]
        [InlineData(5)]
        [InlineData(8)]
        [InlineData(12)]
        public void Spaces_inside_words_go_and_those_between_words_stay(double wpm)
        {
            var heard = Heard(Sent + " " + Sent, wpm, (_, _) => true);
            new SlowSpacing().Fix(heard);
            Assert.EndsWith(" " + Settled(Sent) + " " + Sent, Shown(heard));
        }

        [Fact]
        public void Letters_sent_faster_than_their_spacing_are_mended_too()
        {
            var heard = Heard(Sent + " " + Sent, 15, (_, _) => true, letterDits: 7);
            new SlowSpacing().Fix(heard);
            Assert.EndsWith(" " + Settled(Sent) + " " + Sent, Shown(heard));
        }

        [Fact]
        public void It_works_when_the_letters_come_one_at_a_time()
        {
            var heard = Heard(Sent + " " + Sent, 8, (_, _) => true);
            var spacing = new SlowSpacing();
            var shown = "";
            foreach (var c in heard)
            {
                var one = new List<DeepCwCharacter> { c };
                spacing.Fix(one);
                shown += Shown(one);
            }
            Assert.EndsWith(" " + Settled(Sent) + " " + Sent, shown);
        }

        [Fact]
        public void Correct_slow_copy_is_unchanged()
        {
            var heard = Heard(Sent + " " + Sent, 8, (_, word) => word);
            new SlowSpacing().Fix(heard);
            Assert.Equal(Sent + " " + Sent, Shown(heard));
        }

        [Fact]
        public void Fast_sending_is_left_alone()
        {
            var heard = Heard(Sent, 25, (n, word) => word || n % 3 == 0);
            string before = Shown(heard);
            new SlowSpacing().Fix(heard);
            Assert.Equal(before, Shown(heard));
        }

        [Fact]
        public void Sending_with_no_steady_spacing_is_left_alone()
        {
            var random = new Random(1);
            var heard = Heard(Sent, 8, (_, _) => true, gapTimes: _ => 0.3 + 4 * random.NextDouble());
            string before = Shown(heard);
            new SlowSpacing().Fix(heard);
            Assert.Equal(before, Shown(heard));
        }

        [Fact]
        public void It_never_adds_a_space()
        {
            var heard = Heard(Sent, 8, (_, _) => false);
            string before = Shown(heard);
            new SlowSpacing().Fix(heard);
            Assert.Equal(before, Shown(heard));
        }
    }
}
