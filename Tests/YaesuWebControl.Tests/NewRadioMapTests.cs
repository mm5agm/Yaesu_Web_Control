using System.Runtime.CompilerServices;
using RadioWebControl.Core.Services.Profiles;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>What a new radio may copy from another one.</summary>
public class NewRadioMapTests
{
    private static readonly CopyMap Map = NewRadioMap.Map;
    private static IEnumerable<string> Copied => Map.Groups.SelectMany(g => g.Settings).Concat(Map.Always);
    private static string Source(params string[] path) =>
        File.ReadAllText(Path.Combine([Path.GetDirectoryName(Here())!, "..", "..", .. path]));
    private static string Here([CallerFilePath] string path = "") => path;

    [Fact]
    public void EverySettingIsInOneListOnly()
    {
        var all = typeof(ApplicationSettings).GetProperties().Where(p => p.CanWrite).Select(p => p.Name).Order().ToList();
        Assert.Equal(all, Copied.Concat(Map.Never).Order());
    }

    [Fact]
    public void NothingThatIsAboutSafetyOrThisRadioIsCopied()
    {
        string[] never = ["SwrStopEnabled", "TxAlertEnabled", "VoiceAdvancedModeEnabled", "TxToggleKey", "SerialPort", "RadioModel",
            "WebAddress", "HttpsEnabled", "AllowedHostNames", "NetworkHost", "NetworkTransmit", "FullNetwork", "ConnectionMode", "LastRadioState"];
        Assert.Empty(Copied.Intersect(never));
        Assert.DoesNotContain(Copied, s => s.Contains("AllowNetwork") || s.Contains("Device"));
    }

    [Fact]
    public void NoFileThatCouldHoldAPasswordIsCopied()
    {
        string[] known = ["flex-layouts.json", "rtty-contest-layouts.json", "labels.json", "Voice/", "Grammars/", "rotator.json", "memories.json", "memory-banks.json"];
        Assert.Empty(Map.Groups.SelectMany(g => g.Files).Except(known));
    }

    [Fact]
    public void WhatMayNotSuitTheNewRadioStartsUnticked()
        => Assert.Equal(["memories", "buttons"], Map.Groups.Where(g => !g.Ticked).Select(g => g.Id));

    [Fact]
    public void ThePageComesAfterTheOneCopyCheckAndBeforeTheSettingsAreRead()
    {
        var code = Source("Program.cs");
        int take = code.IndexOf("OneCopyStart.Take("), ask = code.IndexOf("if (!NewRadioPage.Ask(oneCopy)) return;"), folder = code.IndexOf("AppFolder.Dir");
        Assert.True(take > 0 && ask > take && folder > ask);
        Assert.Contains("ProfileCopy.IsFirstRun(_settingsFilePath)", Source("Services", "SettingsService.cs"));
        Assert.Contains("if (NewRadioPage.BrowserIsWaiting) return;", Source("Services", "BrowserLauncher.cs"));
    }
}
