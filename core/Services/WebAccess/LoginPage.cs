using System.Net;

namespace RadioWebControl.Core.Services.WebAccess;

/// <summary>
/// The sign-in page, as one self-contained HTML document: no scripts, no
/// stylesheet or picture to fetch (they'd need signing in too), and a plain
/// form, so it works in every browser and with a screen reader.
/// </summary>
public static class LoginPage
{
    public enum Message { None, WrongPassword, TooManyTries, SignedOut }

    public static string Render(string appName, string? returnPath, Message message, int retryAfterSeconds = 0)
    {
        var app = WebUtility.HtmlEncode(appName);
        var ret = WebUtility.HtmlEncode(WebAccessGate.SafeReturnPath(returnPath));
        var note = message switch
        {
            Message.WrongPassword => "<p class=\"msg err\" role=\"alert\">That password isn't right. Try again.</p>",
            Message.TooManyTries => $"<p class=\"msg err\" role=\"alert\">Too many wrong passwords. Wait {Math.Max(1, retryAfterSeconds)} seconds, then try again.</p>",
            Message.SignedOut => "<p class=\"msg\" role=\"status\">You're signed out.</p>",
            _ => "",
        };
        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="robots" content="noindex">
            <title>Sign in - {{app}}</title>
            <style>
              body { margin:0; min-height:100vh; display:flex; align-items:center; justify-content:center;
                     background:#14161a; color:#e6e6e6; font:16px/1.4 system-ui, -apple-system, "Segoe UI", sans-serif; }
              main { width:min(22rem, 92vw); background:#1f2329; border:1px solid #333a44; border-radius:8px; padding:1.5rem; }
              h1 { font-size:1.25rem; margin:0 0 1rem; }
              label { display:block; margin:.75rem 0 .25rem; }
              input[type=password] { width:100%; box-sizing:border-box; padding:.6rem; font-size:1rem;
                     background:#111317; color:#fff; border:1px solid #4a5260; border-radius:4px; }
              .remember { display:flex; gap:.5rem; align-items:center; margin:.75rem 0 0; }
              button { margin-top:1rem; width:100%; padding:.7rem; font-size:1rem; border:0; border-radius:4px;
                       background:#2f7de1; color:#fff; cursor:pointer; }
              button:focus-visible, input:focus-visible { outline:3px solid #ffbf47; outline-offset:2px; }
              .msg { margin:0 0 .5rem; } .err { color:#ff8a80; }
              .hint { margin-top:1rem; font-size:.85rem; color:#a8b0bc; }
            </style>
            </head>
            <body>
            <main>
            <h1>{{app}}</h1>
            {{note}}
            <form method="post" action="{{WebAccessGate.SignInPostPath}}">
            <input type="hidden" name="return" value="{{ret}}">
            <label for="password">Password</label>
            <input id="password" name="password" type="password" autocomplete="current-password" required autofocus>
            <div class="remember"><input id="remember" name="remember" type="checkbox" value="1" checked>
            <label for="remember" style="margin:0">Keep me signed in on this device for 30 days</label></div>
            <button type="submit">Sign in</button>
            </form>
            <p class="hint">The password is set under Settings, Network, on the PC that runs {{app}}.</p>
            </main>
            </body>
            </html>
            """;
    }
}
