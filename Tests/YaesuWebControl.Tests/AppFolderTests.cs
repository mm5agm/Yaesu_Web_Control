using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public class AppFolderTests
{
    [Fact]
    public void TheFolderIsWhereUsersFilesAlreadyAre()
        => Assert.Equal(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MM5AGM", "Yaesu Web Control"),
            AppFolder.Dir);

    /// <summary>
    /// A file that works the folder out for itself would mix up two radios' files
    /// once a copy can be started for a second radio.
    /// </summary>
    [Fact]
    public void NoFileBuildsTheFolderByHand()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", ".."));
        var checkedFiles = 0;
        var byHand = new List<string>();
        foreach (var top in new[] { "Controllers", "Models", "Pages", "Services", "Workers" }
                     .Select(d => Path.Combine(root, d)).Where(Directory.Exists)
                     .SelectMany(d => Directory.EnumerateFiles(d, "*.cs*", SearchOption.AllDirectories))
                     .Concat(Directory.EnumerateFiles(root, "*.cs")))
        {
            checkedFiles++;
            if (BuildsItByHand(File.ReadAllText(top))) byHand.Add(Path.GetRelativePath(root, top));
        }

        Assert.True(checkedFiles > 50, $"Only {checkedFiles} files looked at in {root}.");
        Assert.True(byHand.Count == 0, "Use AppFolder.Dir instead of building the folder in: " + string.Join(", ", byHand));
    }

    [Theory]
    [InlineData("Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)", true)]
    [InlineData("Environment.SpecialFolder.MyMusic", true)]
    [InlineData("Path.Combine(root, \"MM5AGM\", \"x\")", true)]
    [InlineData("Environment.GetEnvironmentVariable(\"APPDATA\")", true)]
    [InlineData("Environment.SpecialFolder.ProgramFiles", false)]
    [InlineData("Path.Combine(AppFolder.Dir, \"labels.json\")", false)]
    public void TheCheckKnowsTheDifference(string code, bool byHand)
        => Assert.Equal(byHand, BuildsItByHand(code));

    private static bool BuildsItByHand(string code)
        => Regex.IsMatch(code, @"SpecialFolder\.(ApplicationData|LocalApplicationData|CommonApplicationData|MyMusic)\b|""MM5AGM""|""APPDATA""");

    private static string Here([CallerFilePath] string path = "") => path;
}
