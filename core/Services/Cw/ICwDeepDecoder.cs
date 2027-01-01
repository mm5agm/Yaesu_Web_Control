namespace RadioWebControl.Core.Services.Cw
{
    /// <summary>
    /// The CW Reader's second decoder, DEEP, as the apps' reader services see
    /// it. Declared here, and built in core/deepcw, because the real one needs
    /// a package and the core has none: a build without it has no DEEP key.
    ///
    /// It gives text only. Speed, tone, zero-in and the displays always come
    /// from the ordinary decoder, which runs whichever text is being read.
    /// </summary>
    public interface ICwDeepDecoder
    {
        /// <summary>Start beside the ordinary decoder, on the same audio.</summary>
        void Start(ICwAudioSource source, double pitchHz, string transcriptDirectory, string transcriptHeader);

        /// <summary>The operator moved the pitch or the filter.</summary>
        void Reconfigure(double pitchHz, string transcriptHeader);

        /// <summary>Stop, keeping the text. Waits for its thread, so call it outside any lock.</summary>
        void Stop();

        void Clear();

        /// <summary>A page asked for text; <paramref name="deep"/> if it is showing DEEP.</summary>
        void NotePoll(bool deep);

        /// <summary>Text since the cursor, or from the last so many seconds if that is given.</summary>
        string Read(long since, double? recentSeconds, out long cursor, out bool truncated);

        CwDeepStatus Status { get; }
    }

    /// <param name="Problem">Why DEEP cannot be used, in words for the page, or null.</param>
    /// <param name="KeepingUp">False when it has lately had to skip audio.</param>
    /// <param name="OnlyWhenChosen">This computer is too slow to run it in the background.</param>
    public sealed record CwDeepStatus(string? Problem, bool KeepingUp, bool OnlyWhenChosen);
}
