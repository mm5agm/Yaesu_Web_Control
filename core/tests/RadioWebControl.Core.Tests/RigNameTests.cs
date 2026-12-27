using System;
using System.IO;
using RadioWebControl.Core.Services;

namespace RadioWebControl.Core.Tests
{
    public class RigNameTests
    {
        [Theory]
        [InlineData("--rig-name=IC-7100")]
        [InlineData("--rig-name|IC-7100")]
        [InlineData("--rigname=IC-7100")]
        [InlineData("--RigName|IC-7100")]
        [InlineData("-r|IC-7100")]
        public void TheNameIsReadHoweverItIsWritten(string line)
            => Assert.Equal("IC-7100", RigName.Parse(line.Split('|')).Name);

        [Fact]
        public void NoNameIsTheOrdinaryProfile() => Assert.Null(RigName.Parse(new[] { "rtty-contest" }).Name);

        [Fact]
        public void OtherArgumentsAreLeftInOrder()
        {
            var (name, wait, left) = RigName.Parse(new[] { "a", "--rig-name", "radio", "--wait-for=42", "rtty-contest" });
            Assert.Equal("radio", name);
            Assert.Equal(42, wait);
            Assert.Equal(new[] { "a", "rtty-contest" }, left);
        }

        [Theory]
        [InlineData("FT-991A")]
        [InlineData("7300 shack_2.1")]
        public void GoodNames(string name) => Assert.Equal(name, RigName.Check(name));

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("..")]
        [InlineData("../other")]
        [InlineData("a\\b")]
        [InlineData("a/b")]
        [InlineData("C:")]
        [InlineData("a\"b")]
        [InlineData("a&calc")]
        [InlineData("%PATH%")]
        [InlineData("-x")]
        [InlineData("radio.")]
        [InlineData("É")]
        public void NamesThatCouldGoWrongAreRefused(string name)
            => Assert.Throws<ArgumentException>(() => RigName.Check(name));

        [Fact]
        public void LengthIsLimited()
        {
            Assert.Equal(40, RigName.Check(new string('a', 40)).Length);
            Assert.Throws<ArgumentException>(() => RigName.Check(new string('a', 41)));
        }

        [Fact]
        public void AMissingNameIsRefused() => Assert.Throws<ArgumentException>(() => RigName.Parse(new[] { "--rig-name" }));

        [Fact]
        public void RestartComesBackAsTheSameRadio()
        {
            Assert.Equal(" --wait-for=12", RigName.RestartArguments(null, 12));
            Assert.Equal(" --rig-name=\"IC-7300 shack\" --wait-for=12", RigName.RestartArguments("IC-7300 shack", 12));
        }

        [Fact]
        public void ANamedRadioHasItsOwnFolders()
        {
            var ordinary = DataFolders.ForApp("Icom Web Control", null);
            Assert.Equal(ordinary + " - IC-7100", DataFolders.ForApp("Icom Web Control", "IC-7100"));
            Assert.Equal("Icom Web Control - IC-7100 Recordings",
                Path.GetFileName(DataFolders.RecordingsFor("Icom Web Control", "IC-7100")));
        }

        [Fact]
        public void TheTitleHasTheName()
        {
            Assert.Equal("Icom Web Control", RigName.Title("Icom Web Control", null));
            Assert.Equal("Icom Web Control (IC-7100)", RigName.Title("Icom Web Control", "IC-7100"));
        }
    }
}
