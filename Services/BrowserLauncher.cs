// BrowserLauncher.cs
using System.Diagnostics;

namespace Yaesu_Web_Control.Services
{
    public class BrowserLauncher
    {
        private bool _opened = false;
        private readonly object _lock = new();
        private readonly ISettingsService _settings;

        public BrowserLauncher(ISettingsService settings)
        {
            _settings = settings;
        }

        public void OpenOnce(string url)
        {
            // Headless / Docker hosts have no local browser to open.
            if (HostRuntime.IsContainer) return;
            if (NewRadioPage.BrowserIsWaiting) return;

            lock (_lock)
            {
                if (_opened) return;
                _opened = true;
            }
            // Small delay ensures Kestrel is fully accepting connections before the
            // browser navigates — avoids a blank tab on first launch after install.
            Task.Run(async () =>
            {
                try
                {
                    var settings = await _settings.GetSettingsAsync();
                    // A page named on the command line is opened anyway:
                    // the shortcut asked for it.
                    if (!settings.OpenBrowserOnStartup && LaunchPage.Path is null) return;
                }
                catch
                {
                    // Settings read failed — keep the historical default (open).
                }

                // A new installation opens on the setup wizard, so the first thing the
                // person sees is where to choose the radio and its port. A page named
                // on the command line still wins.
                if (_settings.IsFirstRun && LaunchPage.Path is null)
                    url = LaunchPage.FirstRunAt(url);

                await Task.Delay(600);
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch { }
            });
        }
    }
}
