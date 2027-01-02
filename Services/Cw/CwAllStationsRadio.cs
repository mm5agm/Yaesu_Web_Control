using RadioWebControl.Core.Services.Cw;

namespace Yaesu_Web_Control.Services.Cw
{
    /// <summary>
    /// This app's side of <see cref="CwAllStations"/>: the dial over CAT, and
    /// the filter through Reader Mode, so that Stop puts the operator's back.
    /// </summary>
    public sealed class CwAllStationsRadio(
        CwReaderService reader,
        CwReaderModeService readerMode,
        ICatClient cat,
        RadioStateService state,
        ISettingsService settings,
        ILogger<CwAllStationsRadio> logger) : ICwAllStationsRadio
    {
        /// <summary>For a station whose speed is not known yet: ordinary hand speed.</summary>
        private const int UsualWpm = 20;

        public string? NotReady => !cat.IsConnected ? "The radio is not connected."
            // A one-receiver radio is heard on whichever VFO is in use, and
            // everything here works on A.
            : state.IsSingleReceiver && state.ActiveVfo == 1 ? "All stations works on VFO A. Change to VFO A first."
            : null;

        public string? Mode => state.ModeA;
        public bool LowerSideband => CwReaderService.IsLowerSideband(state.ModeA);
        public bool Transmitting => state.IsTransmitting;
        public bool ReaderRunning => reader.IsRunning;
        public double PitchHz => reader.PitchHz;
        public long DialHz => state.FrequencyA;

        public string? Warning => state.SplitMode != 0
            || (state.TxVfo == 1 && (!state.IsSingleReceiver || RadioCapabilities.SplitViaFtOnly(state.RadioModel)))
            ? "Transmit is on VFO B, not on this station." : null;

        public Task StartReaderAsync(CancellationToken ct) => reader.StartAsync(ct);

        public Task<long> ReadDialAsync(CancellationToken ct) => cat.QueryFrequencyAAsync("CwAllStations", ct);

        public async Task SetDialAsync(long hz, CancellationToken ct)
        {
            await cat.SetFrequencyAAsync(hz);
            state.FrequencyA = hz;
            logger.LogInformation("CW station list: VFO A to {Hz}", hz);
        }

        public Task OpenFilterAsync(int widthHz, CancellationToken ct) => readerMode.OpenForAllStationsAsync(widthHz, ct);

        public async Task<int?> NarrowFilterAsync(int? wpm, CancellationToken ct)
        {
            int floor = (await settings.GetSettingsAsync()).CwReaderFilterHz;
            return (await readerMode.ApplyForAutoAsync(CwAutoTune.WidthForSpeedHz(wpm ?? UsualWpm, floor), ct)).IfWidthHz;
        }

        public Task RestoreFilterAsync(CancellationToken ct) => readerMode.RestoreAsync(ct);
    }
}
