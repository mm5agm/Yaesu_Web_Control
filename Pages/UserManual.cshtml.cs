using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Yaesu_Web_Control.Pages
{
    /// <summary>
    /// /UserManual opens the built-in manual at /docs/. The manual is built
    /// by MkDocs from manual/*.md into wwwroot/docs (see mkdocs.yml), so it
    /// works with no internet.
    ///
    /// Links into the old one-page manual (/UserManual#24-ft8-tiles, from
    /// pages, older release notes and bookmarks) still work: the build writes
    /// docs/old-anchors.json, which maps each old heading anchor to the page
    /// and heading it moved to, and the page's script follows it.
    /// </summary>
    public class UserManualModel : PageModel
    {
        public const string OnlineManual = "https://mm5agm.co.uk/Yaesu_Web_Control/";

        private readonly IWebHostEnvironment _env;

        public UserManualModel(IWebHostEnvironment env) => _env = env;

        /// <summary>True when wwwroot/docs holds a built manual.</summary>
        public bool Built { get; private set; }

        /// <summary>The old-anchor map as JSON, for the page's script.</summary>
        public string AnchorsJson { get; private set; } = "{}";

        public void OnGet()
        {
            var docs = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "docs");
            Built = System.IO.File.Exists(Path.Combine(docs, "index.html"));
            var map = Path.Combine(docs, "old-anchors.json");
            if (Built && System.IO.File.Exists(map))
            {
                try
                {
                    // Parse to check it, and re-serialise so nothing in the
                    // file can break out of the <script> block.
                    var anchors = JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(map));
                    if (anchors != null) AnchorsJson = JsonSerializer.Serialize(anchors);
                }
                catch (JsonException) { /* fall back to the manual's home page */ }
            }
        }

        /// <summary>
        /// GitHub's heading-anchor slug: lowercase, drop everything that isn't
        /// a letter, digit, hyphen or space, then each space becomes a hyphen
        /// (each one, not each run: "Scope — the" makes "scope--the", #158).
        /// The manual's MkDocs build uses the same rule (pymdownx.slugs), so
        /// anchors written for GitHub work in the built manual too.
        /// </summary>
        public static string GitHubSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (var ch in text)
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
                else if (ch == '-') sb.Append(ch);
                else if (ch == ' ') sb.Append('-');
            }
            return sb.ToString().Trim('-');
        }
    }
}
