using System.Runtime.CompilerServices;

namespace YaesuWebControl.Tests;

/// <summary>The one-copy check only protects a radio if it comes first and Restart keeps the profile.</summary>
public class OneCopyWiringTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", ".."));
    private static string Here([CallerFilePath] string path = "") => path;

    [Fact]
    public void TheProfileThenTheCheckComeBeforeAnythingElse()
    {
        var code = File.ReadAllText(Path.Combine(Root, "Program.cs"));
        int name = code.IndexOf("RigName.ReadFrom(args)"), take = code.IndexOf("OneCopyStart.Take("),
            folder = code.IndexOf("AppFolder.Dir"), builder = code.IndexOf("WebApplication.CreateBuilder(");
        Assert.True(name > 0 && take > name, "The profile must be read before the check.");
        Assert.True(folder > take, "The data folder must not be used before the check.");
        Assert.True(builder > take, "The app must not be built before the check.");
        Assert.Contains("if (oneCopy is null) return;", code);
        Assert.Contains("AddHostedService<CloseForAnotherCopyService>()", code);
    }

    [Fact]
    public void RestartKeepsTheProfileAndWaitsForThisCopy()
        => Assert.Contains("RigName.RestartArguments(Environment.ProcessId)",
            File.ReadAllText(Path.Combine(Root, "Pages", "Settings.cshtml.cs")));
}
