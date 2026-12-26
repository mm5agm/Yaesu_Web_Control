using System.Text.Json;
using Yaesu_Web_Control.Services.Audio;

namespace YaesuWebControl.Tests;

// Remote Audio's Listen only: no browser microphone, and the radio's TX sound
// device is left alone.
public class ListenOnlyAudioTests
{
    [Theory]
    [InlineData("{\"cmd\":\"hello\",\"listenOnly\":true}", true)]
    [InlineData("{\"cmd\":\"hello\",\"listenOnly\":false}", false)]
    [InlineData("{\"cmd\":\"hello\",\"listenOnly\":\"true\"}", false)]
    [InlineData("{\"cmd\":\"hello\"}", false)]
    public void OnlyAPlainTrueMeansListenOnly(string hello, bool expected)
    {
        using var doc = JsonDocument.Parse(hello);
        Assert.Equal(expected, RadioAudioBridgeService.IsListenOnly(doc.RootElement));
    }

    [Fact]
    public void ListeningUsesWhateverIsOpenOnTheRightReceiveDevice()
    {
        Assert.True(RadioAudioBridgeService.CanReuse("rx", null, true, "rx", "tx", listenOnly: true));
        Assert.True(RadioAudioBridgeService.CanReuse("rx", "tx", false, "rx", "tx", listenOnly: true));
        Assert.False(RadioAudioBridgeService.CanReuse("other", null, true, "rx", "tx", listenOnly: true));
    }

    [Fact]
    public void AMicrophoneNeverReusesAReceiveOnlyOpen()
    {
        Assert.True(RadioAudioBridgeService.CanReuse("rx", "tx", false, "rx", "tx", listenOnly: false));
        Assert.False(RadioAudioBridgeService.CanReuse("rx", null, true, "rx", "tx", listenOnly: false));
        // No TX device chosen: the null that marks an RX-only open must not match it.
        Assert.False(RadioAudioBridgeService.CanReuse("rx", null, true, "rx", null, listenOnly: false));
    }
}
