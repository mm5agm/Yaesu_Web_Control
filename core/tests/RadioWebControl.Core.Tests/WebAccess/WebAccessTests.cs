using RadioWebControl.Core.Services.WebAccess;

namespace RadioWebControl.Core.Tests.WebAccess;

public sealed class WebAccessTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-webaccess-" + Guid.NewGuid().ToString("N"));
    private string StorePath => Path.Combine(_dir, WebAccessStore.FileName);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (DirectoryNotFoundException) { }
    }

    private WebAccessGate NewGate() => new(new WebAccessStore(StorePath), "test_access");

    private static WebAccessRequest Remote(string path = "/api/cat/frequency", string? cookie = null, string? apiKey = null,
        bool page = false, string? internalKey = null) =>
        new(path, FromThisPc: false, cookie, apiKey, internalKey, page);

    [Fact]
    public void Hash_verifies_the_right_password_only()
    {
        var h = WebPasswordHasher.Hash("correct horse", iterations: 1000);
        Assert.StartsWith("pbkdf2-sha256$1000$", h);
        Assert.True(WebPasswordHasher.Verify("correct horse", h));
        Assert.False(WebPasswordHasher.Verify("correct horsE", h));
        Assert.False(WebPasswordHasher.Verify("", h));
        Assert.False(WebPasswordHasher.Verify("x", "garbage"));
        Assert.False(WebPasswordHasher.Verify("x", null));
        Assert.NotEqual(h, WebPasswordHasher.Hash("correct horse", iterations: 1000)); // salted
    }

    [Fact]
    public void No_password_means_everything_is_allowed()
    {
        var gate = NewGate();
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote(), T0));
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote("/", page: true), T0));
        Assert.False(File.Exists(StorePath));   // upgrading writes nothing
    }

    [Fact]
    public void With_a_password_remote_requests_need_signing_in()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        Assert.Equal(WebAccessDecision.SignIn, gate.Check(Remote("/", page: true), T0));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(), T0));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote("/radioHub"), T0));
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote("/login", page: true), T0));
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote("/api/access/login"), T0));
    }

    [Fact]
    public void This_pc_is_let_in_unless_the_operator_says_otherwise()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        var local = new WebAccessRequest("/api/cat/frequency", FromThisPc: true, null, null, null, false);
        Assert.Equal(WebAccessDecision.Allow, gate.Check(local, T0));
        gate.Store.SetThisPcNeedsPassword(true);
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(local, T0));
    }

    [Fact]
    public void Sign_in_gives_a_cookie_that_works_until_it_expires()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        var r = gate.SignIn("10.0.0.5", "hunter22", remember: true, T0);
        Assert.Equal(SignInOutcome.Ok, r.Outcome);
        Assert.Equal(WebAccessGate.RememberLifetime, r.CookieLifetime);
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote(cookie: r.Cookie), T0.AddDays(29)));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(cookie: r.Cookie), T0.AddDays(31)));

        var s = gate.SignIn("10.0.0.5", "hunter22", remember: false, T0);
        Assert.Null(s.CookieLifetime);
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(cookie: s.Cookie), T0.AddHours(13)));
    }

    [Fact]
    public void A_tampered_cookie_is_refused()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        var cookie = gate.SignIn("a", "hunter22", true, T0).Cookie!;
        var parts = cookie.Split('.');
        var forged = $"v1.{long.Parse(parts[1]) + 999999}.{parts[2]}";
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(cookie: forged), T0));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(cookie: "v1.99999999999.x"), T0));
    }

    [Fact]
    public void Changing_the_password_signs_everyone_out()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        var cookie = gate.SignIn("a", "hunter22", true, T0).Cookie;
        gate.Store.SetPassword("new-one-99");
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(cookie: cookie), T0));
    }

    [Fact]
    public void Wrong_passwords_are_throttled_per_address()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        for (int i = 0; i < LoginThrottle.FreeTries; i++)
            Assert.Equal(SignInOutcome.WrongPassword, gate.SignIn("10.0.0.9", "nope", false, T0).Outcome);
        var blocked = gate.SignIn("10.0.0.9", "hunter22", false, T0.AddSeconds(5));
        Assert.Equal(SignInOutcome.TooManyTries, blocked.Outcome);
        Assert.True(blocked.RetryAfter > TimeSpan.Zero);
        Assert.Equal(SignInOutcome.Ok, gate.SignIn("10.0.0.10", "hunter22", false, T0.AddSeconds(5)).Outcome);
        Assert.Equal(SignInOutcome.Ok, gate.SignIn("10.0.0.9", "hunter22", false, T0.AddSeconds(31)).Outcome);
    }

    [Fact]
    public void Api_key_lets_scripts_in_and_is_shown_once()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        var key = gate.Store.CreateApiKey();
        Assert.Equal(48, key.Length);
        Assert.Equal(key[^4..], gate.Store.State().ApiKeyHint);
        Assert.DoesNotContain(key, File.ReadAllText(StorePath));
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote(apiKey: key), T0));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(apiKey: key + "x"), T0));
        gate.Store.ClearApiKey();
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(apiKey: key), T0));
    }

    [Fact]
    public void The_apps_own_internal_key_is_let_in()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        gate.Store.SetThisPcNeedsPassword(true);
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote(internalKey: gate.InternalKey), T0));
        Assert.Equal(WebAccessDecision.Unauthorized, gate.Check(Remote(internalKey: "guess"), T0));
        Assert.NotEqual(gate.InternalKey, NewGate().InternalKey);
    }

    [Fact]
    public void The_password_is_never_in_the_file_and_clearing_turns_it_off()
    {
        var gate = NewGate();
        gate.Store.SetPassword("hunter22");
        gate.Store.CreateApiKey();
        Assert.DoesNotContain("hunter22", File.ReadAllText(StorePath));

        // A second store reading the same file (an app restart) sees the same state.
        var again = new WebAccessGate(new WebAccessStore(StorePath), "test_access");
        Assert.True(again.Store.IsEnabled);
        Assert.True(again.Store.VerifyPassword("hunter22"));

        gate.Store.ClearPassword();
        Assert.False(gate.Store.IsEnabled);
        Assert.False(gate.Store.State().ApiKeySet);
        Assert.Equal(WebAccessDecision.Allow, gate.Check(Remote(), T0));
    }

    [Theory]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("/radio", "/radio")]
    [InlineData("/radio?x=1", "/radio?x=1")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("/login?return=/x", "/")]
    public void Return_path_stays_on_this_site(string? input, string expected) =>
        Assert.Equal(expected, WebAccessGate.SafeReturnPath(input));

    [Fact]
    public void Login_page_escapes_what_it_shows()
    {
        var html = LoginPage.Render("<App>", "/x\"><script>", LoginPage.Message.WrongPassword);
        Assert.Contains("&lt;App&gt;", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("isn't right", html);
    }
}
