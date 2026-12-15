namespace RadioWebControl.Core.Services.VoiceKeyer;

/// <summary>
/// The SSB voice keyer's commands: play one of the radio's own recorded voice
/// messages, or stop it. Playing a message TRANSMITS, so these are only built
/// here; the apps send them, and only from a button the operator presses.
///
/// Yaesu (FTdx101, FTdx10, FT-710, FT-991A, FTX-1, FTDX3000/5000/1200 with
/// DVS-6): PB0n; plays message n (1-5), PB00; stops. The five-byte CAT radios
/// (FT-817/818/847/857/897) have no PB command.
///
/// Icom (IC-7300/MkII, IC-705, IC-9700 and others): CI-V 28 00 0n plays Voice
/// TX memory Tn (1-8), 28 00 00 stops.
///
/// Recording (Yaesu only): LM0n; starts or stops recording message n from the
/// mic, LM00; stops. Recording does not transmit. The FT-710 lays LM out
/// differently (LM0n; selects, LM11;/LM10; record), so it isn't offered there.
/// Icom's CI-V has no command to record a voice TX memory.
/// </summary>
public static class VoiceKeyerCommands
{
    public const int YaesuChannels = 5;
    public const int IcomChannels = 8;

    /// <summary>"PB01;" .. "PB05;". Throws for a channel outside 1-5.</summary>
    public static string YaesuPlay(int channel)
    {
        Check(channel, YaesuChannels);
        return $"PB0{channel};";
    }

    /// <summary>Stops a Yaesu message.</summary>
    public const string YaesuStop = "PB00;";

    /// <summary>"LM01;" .. "LM05;": start (or stop) recording message n. Throws for a channel outside 1-5.</summary>
    public static string YaesuRecord(int channel)
    {
        Check(channel, YaesuChannels);
        return $"LM0{channel};";
    }

    /// <summary>Stops a Yaesu recording.</summary>
    public const string YaesuRecordStop = "LM00;";

    /// <summary>CI-V body 28 00 0n (no FE FE / address / FD framing). Throws for a channel outside 1-8.</summary>
    public static byte[] IcomPlay(int channel)
    {
        Check(channel, IcomChannels);
        return [0x28, 0x00, (byte)channel];
    }

    /// <summary>CI-V body 28 00 00: stops a voice TX memory.</summary>
    public static byte[] IcomStop() => [0x28, 0x00, 0x00];

    /// <summary>
    /// True for a phone mode the voice keyer may transmit in: LSB, USB, AM,
    /// FM and their narrow forms. False for data modes (DATA-U, USB-D, PKT),
    /// CW, RTTY, digital voice and WFM, and for an unknown mode.
    /// </summary>
    public static bool IsVoiceMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode)) return false;
        var m = mode.Trim().ToUpperInvariant();
        return m is "LSB" or "USB" or "AM" or "AM-N" or "FM" or "FM-N";
    }

    private static void Check(int channel, int count)
    {
        if (channel < 1 || channel > count)
            throw new ArgumentOutOfRangeException(nameof(channel), channel, $"Voice message channel must be 1 to {count}.");
    }
}
