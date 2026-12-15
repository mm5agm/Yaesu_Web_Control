namespace Yaesu_Web_Control.Services.VoiceKeyer
{
    /// <summary>
    /// The sound half of the PC voice keyer: record from a PC microphone, and
    /// play a recording to the radio's USB sound device. It never keys the
    /// radio; <see cref="PcVoiceKeyerService"/> does that.
    /// </summary>
    public interface IPcVoiceAudio
    {
        /// <summary>Null when it works here; otherwise why not (for example, not on a Mac yet).</summary>
        string? Unavailable { get; }

        IReadOnlyList<string> InputDevices();
        IReadOnlyList<string> OutputDevices();

        /// <summary>Starts recording to <paramref name="path"/>. Null on success, otherwise the reason.</summary>
        string? StartRecording(string? inputDevice, string path);

        /// <summary>Peak level of the last fraction of a second, 0 to 1, while recording.</summary>
        double RecordLevel { get; }

        bool Recording { get; }

        /// <summary>
        /// Stops recording, sets the loudest peak to -3 dBFS so every message
        /// plays at the same level, and gives its length and the peak before
        /// that. Null if nothing was recorded.
        /// </summary>
        RecordedSound? StopRecording();

        /// <summary>Reads a .wav, converts it to the keyer's format at <paramref name="path"/> and levels it. Null with a reason if it can't.</summary>
        (RecordedSound? Sound, string? Error) Import(Stream wav, string path, double maxSeconds);

        /// <summary>
        /// Plays <paramref name="path"/> to <paramref name="outputDevice"/>.
        /// <paramref name="ended"/> runs once when it finishes, is stopped or
        /// fails. Null on success, otherwise the reason (and ended doesn't run).
        /// </summary>
        string? Play(string path, string outputDevice, Action ended);

        void StopPlaying();
    }

    public sealed record RecordedSound(double Seconds, double PeakDb);

    /// <summary>Where there's no sound code yet (the Mac build).</summary>
    public sealed class UnavailablePcVoiceAudio : IPcVoiceAudio
    {
        public string? Unavailable => "The PC voice keyer works on Windows only for now.";
        public IReadOnlyList<string> InputDevices() => Array.Empty<string>();
        public IReadOnlyList<string> OutputDevices() => Array.Empty<string>();
        public string? StartRecording(string? inputDevice, string path) => Unavailable;
        public double RecordLevel => 0;
        public bool Recording => false;
        public RecordedSound? StopRecording() => null;
        public (RecordedSound? Sound, string? Error) Import(Stream wav, string path, double maxSeconds) => (null, Unavailable);
        public string? Play(string path, string outputDevice, Action ended) => Unavailable;
        public void StopPlaying() { }
    }
}
