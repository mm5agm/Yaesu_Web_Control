using RadioWebControl.Core.Services.VoiceKeyer;

namespace RadioWebControl.Core.Tests.VoiceKeyer;

public sealed class VoiceKeyerCommandsTests
{
    [Theory]
    [InlineData(1, "PB01;")]
    [InlineData(3, "PB03;")]
    [InlineData(5, "PB05;")]
    public void Yaesu_play_is_PB0_and_the_channel(int channel, string expected) =>
        Assert.Equal(expected, VoiceKeyerCommands.YaesuPlay(channel));

    [Fact]
    public void Yaesu_stop_is_PB00() => Assert.Equal("PB00;", VoiceKeyerCommands.YaesuStop);

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Yaesu_refuses_a_channel_outside_1_to_5(int channel) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => VoiceKeyerCommands.YaesuPlay(channel));

    [Theory]
    [InlineData(1, "LM01;")]
    [InlineData(5, "LM05;")]
    public void Yaesu_record_is_LM0_and_the_channel(int channel, string expected) =>
        Assert.Equal(expected, VoiceKeyerCommands.YaesuRecord(channel));

    [Fact]
    public void Yaesu_record_stop_is_LM00() => Assert.Equal("LM00;", VoiceKeyerCommands.YaesuRecordStop);

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Yaesu_record_refuses_a_channel_outside_1_to_5(int channel) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => VoiceKeyerCommands.YaesuRecord(channel));

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    public void Icom_play_is_28_00_and_the_channel(int channel) =>
        Assert.Equal(new byte[] { 0x28, 0x00, (byte)channel }, VoiceKeyerCommands.IcomPlay(channel));

    [Fact]
    public void Icom_stop_is_28_00_00() =>
        Assert.Equal(new byte[] { 0x28, 0x00, 0x00 }, VoiceKeyerCommands.IcomStop());

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Icom_refuses_a_channel_outside_1_to_8(int channel) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => VoiceKeyerCommands.IcomPlay(channel));

    [Fact]
    public void Icom_stop_is_a_new_array_each_time()
    {
        var a = VoiceKeyerCommands.IcomStop();
        a[2] = 5;
        Assert.Equal(0x00, VoiceKeyerCommands.IcomStop()[2]);
    }

    [Theory]
    [InlineData("USB")]
    [InlineData("lsb")]
    [InlineData("AM")]
    [InlineData("AM-N")]
    [InlineData("FM")]
    [InlineData(" FM-N ")]
    public void Phone_modes_allow_the_voice_keyer(string mode) =>
        Assert.True(VoiceKeyerCommands.IsVoiceMode(mode));

    [Theory]
    [InlineData("DATA-U")]
    [InlineData("USB-D")]
    [InlineData("LSB-D")]
    [InlineData("FM-D")]
    [InlineData("DATA-FM")]
    [InlineData("CW-U")]
    [InlineData("CW")]
    [InlineData("RTTY-L")]
    [InlineData("PSK")]
    [InlineData("C4FM")]
    [InlineData("DV")]
    [InlineData("WFM")]
    [InlineData("")]
    [InlineData(null)]
    public void Other_modes_do_not(string? mode) =>
        Assert.False(VoiceKeyerCommands.IsVoiceMode(mode));
}
