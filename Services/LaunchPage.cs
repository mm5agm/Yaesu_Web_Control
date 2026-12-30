// LaunchPage.cs
namespace Yaesu_Web_Control.Services
{
    // A page named on the command line, so a desktop shortcut can open YWC
    // straight on it, e.g. Yaesu_Web_Control.exe rtty-contest (Bruce VK2RT,
    // Discussion #257). Only these names count; anything else is left to the
    // host's own command line. With none, the app opens /start, the view
    // last used (ApplicationSettings.LastView).
    public static class LaunchPage
    {
        private static readonly Dictionary<string, string> Pages = new(StringComparer.OrdinalIgnoreCase)
        {
            ["rtty-contest"] = "/rtty-contest",
            ["radio"]        = "/radio",
            ["radio-s"]      = "/radio-s",
            ["classic"]      = "/",
            ["experimental"] = "/flexui",
            ["settings"]     = "/Settings",
        };

        // The page's path, or null when none was named.
        public static string? Path { get; private set; }

        public static void ReadFrom(string[] args)
        {
            Path = null;
            foreach (var arg in args)
            {
                var name = arg.TrimStart('-', '/');
                if (Pages.TryGetValue(name, out var path)) { Path = path; return; }
            }
        }

        // What the app opens with no page named: the view last used.
        public const string StartPath = "/start";

        // The URL to open: the named page under rootUrl, or /start.
        public static string At(string rootUrl) =>
            Path == "/" ? rootUrl : rootUrl.TrimEnd('/') + (Path ?? StartPath);

        // The page a new installation opens on: the setup wizard.
        public const string FirstRunPath = "/setup";

        // Keeps only the scheme, host and port of the URL it is given, so
        // http://localhost:8080/start becomes http://localhost:8080/setup.
        public static string FirstRunAt(string url) =>
            (Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.GetLeftPart(UriPartial.Authority) : url.TrimEnd('/'))
            + FirstRunPath;

        /// <summary>
        /// The setup wizard on this host. Used when YWC can't open the radio's
        /// COM port at start-up, and by the tray's Setup wizard item.
        /// </summary>
        public static string SetupAt(string rootUrl) => FirstRunAt(rootUrl);
    }
}
