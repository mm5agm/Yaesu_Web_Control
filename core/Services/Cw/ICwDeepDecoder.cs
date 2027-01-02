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

        /// <summary>True while every station in the passband is being read, not one.</summary>
        bool AllStations { get; }

        /// <summary>
        /// Read every station in the passband, each on a line of its own, in
        /// place of the one at the pitch; or go back to the one. Does nothing
        /// when the decoder is not running. May wait for its thread, so call it
        /// outside any lock.
        /// </summary>
        /// <remarks>
        /// On a computer fast enough, the stations are also listened for before
        /// the list is opened, for as long as a page is showing DEEP, so that it
        /// does not open empty. What can be heard then is only what the filter
        /// lets through.
        /// </remarks>
        /// <param name="earlier">
        /// On the way to one station: what it has sent so far, to begin the text
        /// with. The list is then held as it is until it is opened again.
        /// </param>
        void SetAllStations(bool on, string? earlier = null);

        /// <summary>The radio has moved: begin the list again. Also while only listening for it.</summary>
        void RestartStations();

        /// <summary>The stations that have sent something readable, lowest tone first.</summary>
        CwStationList Stations { get; }
    }

    /// <param name="Id">Stays with a station for as long as it is on the list.</param>
    /// <param name="ToneHz">Where it is in the receiver's audio.</param>
    /// <param name="Wpm">Its speed, or null until enough has been read to tell.</param>
    /// <param name="Text">The last part of what it has sent.</param>
    /// <param name="SnrDb">How strong it is, when last heard sending.</param>
    /// <param name="Quiet">Not heard for some time: it may be listening.</param>
    /// <param name="Sending">A letter has been read from it in the last few seconds.</param>
    public sealed record CwStation(int Id, double ToneHz, double SnrDb, int? Wpm, string Text, bool Quiet, bool Sending = false);

    /// <param name="Limited">This computer cannot follow all the stations there are, so the weakest are left out.</param>
    public sealed record CwStationList(IReadOnlyList<CwStation> Stations, bool Limited)
    {
        public static readonly CwStationList Empty = new(Array.Empty<CwStation>(), false);
    }

    /// <param name="Problem">Why DEEP cannot be used, in words for the page, or null.</param>
    /// <param name="KeepingUp">False when it has lately had to skip audio.</param>
    /// <param name="OnlyWhenChosen">This computer is too slow to run it in the background.</param>
    public sealed record CwDeepStatus(string? Problem, bool KeepingUp, bool OnlyWhenChosen);
}
