using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace YaesuWebControl.Tests;

// The manual is a set of MkDocs pages (manual/) served offline at /docs.
// App pages still link to the old single-page anchors (/UserManual#24-ft8-tiles,
// manual('91-wsjt-x') in Setup), and /UserManual sends each one to its new page
// through manual/old-anchors.json. A link the map doesn't know lands on the
// manual's home page instead of the section, so every one must be in the map,
// and every page the map names must exist.
public class UserManualLinksTests
{
    private static readonly Regex AppLink = new(@"UserManual#([a-z0-9-]+)|manual\('([a-z0-9-]+)'\)");

    [Fact]
    public void Every_manual_link_in_the_app_reaches_its_page()
    {
        var map = Anchors();
        var root = RepoRoot();
        var missing = new List<string>();
        foreach (var dir in new[] { "Pages", Path.Combine("wwwroot", "js") })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, dir), "*.*", SearchOption.AllDirectories)
                         .Where(f => f.EndsWith(".cshtml") || f.EndsWith(".js")))
            {
                foreach (Match m in AppLink.Matches(File.ReadAllText(file)))
                {
                    var anchor = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                    if (!map.ContainsKey(anchor)) missing.Add($"{Path.GetRelativePath(root, file)}: {anchor}");
                }
            }
        }
        Assert.Empty(missing);
    }

    [Fact]
    public void Every_mapped_page_exists()
    {
        var manual = Path.Combine(RepoRoot(), "manual");
        var missing = Anchors().Values
            .Select(v => v.Split('#')[0])
            .Distinct()
            .Where(page => !File.Exists(Path.Combine(manual, Path.ChangeExtension(page, ".md"))))
            .ToList();
        Assert.Empty(missing);
    }

    private static Dictionary<string, string> Anchors() =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(RepoRoot(), "manual", "old-anchors.json")))!;

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
