using System.Text.Json;
using System.Text.RegularExpressions;
using RadioWebControl.Core.Services.VoiceKeyer;
using Yaesu_Web_Control.Services.Audio;
using Yaesu_Web_Control.Services.RadioMenu;

namespace Yaesu_Web_Control.Services.VoiceKeyer
{
    /// <summary>
    /// The PC voice keyer: voice messages kept as .wav files on this PC,
    /// recorded from a microphone, played by keying the radio over CAT (TX1;)
    /// and sending the sound to the radio's USB sound device.
    ///
    /// Playing TRANSMITS, so the rules are strict:
    /// - only from the operator's press, never on its own;
    /// - only in LSB, USB, AM or FM, with the radio connected and receiving;
    /// - only to a chosen USB sound device, never the Windows default, so the
    ///   radio is never keyed while the sound goes to the PC's speakers;
    /// - the mode's MOD SOURCE (and REAR SELECT) are set to the USB input just
    ///   before keying and put back straight after unkeying
    ///   (<see cref="PcVoiceModRoute"/>); if one can't be read or set, the
    ///   radio isn't keyed;
    /// - unkeyed (TX0;) when the sound ends, on Stop, if the sound fails, after
    ///   the message's length plus <see cref="WatchdogMarginSeconds"/> whatever
    ///   happens, and when YWC closes.
    /// Recording never keys the radio.
    /// </summary>
    public sealed class PcVoiceKeyerService : IHostedService
    {
        public const double MaxSeconds = 60;
        public const double WatchdogMarginSeconds = 3;
        public const int KeyToAudioMs = 150;
        public const int UnkeyToRestoreMs = 200;
        private const string ClientId = "PcVoiceKeyer";
        private const int ReadTimeoutMs = 300;
        private const int ReadAttempts = 3;

        private readonly ICatClient _cat;
        private readonly RadioStateService _state;
        private readonly ISettingsService _settings;
        private readonly PcVoiceMessageStore _store;
        private readonly IPcVoiceAudio _audio;
        private readonly Func<RadioAudioDevices.Found> _radioDevices;
        private readonly ILogger<PcVoiceKeyerService> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private string? _playingId;
        private int _generation;
        private bool _keyed;
        private string? _recordingId;
        private string? _recordingPath;
        private DateTime _recordStarted;
        private CancellationTokenSource? _recordLimit;

        public PcVoiceKeyerService(ICatClient cat, RadioStateService state, ISettingsService settings,
            PcVoiceMessageStore store, IPcVoiceAudio audio, ILogger<PcVoiceKeyerService> logger)
            : this(cat, state, settings, store, audio, logger, RadioAudioDevices.Find) { }

        public PcVoiceKeyerService(ICatClient cat, RadioStateService state, ISettingsService settings,
            PcVoiceMessageStore store, IPcVoiceAudio audio, ILogger<PcVoiceKeyerService> logger,
            Func<RadioAudioDevices.Found> radioDevices)
        {
            _cat = cat;
            _state = state;
            _settings = settings;
            _store = store;
            _audio = audio;
            _logger = logger;
            _radioDevices = radioDevices;
        }

        public PcVoiceMessageStore Store => _store;
        public IPcVoiceAudio Audio => _audio;
        public string? PlayingId => _playingId;
        public bool Recording => _recordingId is not null;
        public double RecordSecondsSoFar => Recording ? (DateTime.UtcNow - _recordStarted).TotalSeconds : 0;

        /// <summary>The transmit VFO, its mode, and why a message can't play now (null if it can).</summary>
        public (string Vfo, string Mode, string? Refusal) Check()
        {
            // Same rule as EffectiveTxVfo in CatController: a single-receiver
            // radio in split transmits on the other VFO.
            int tx = _state.IsSingleReceiver
                ? (_state.SplitMode > 0 ? 1 - _state.ActiveVfo : _state.ActiveVfo)
                : _state.TxVfo;
            var vfo = tx == 1 ? "B" : "A";
            var mode = (tx == 1 ? _state.ModeB : _state.ModeA) ?? "";

            if (_audio.Unavailable is { } why) return (vfo, mode, why);
            if (RadioCapabilities.UsesFiveByteCat(_state.RadioModel))
                return (vfo, mode, $"YWC can't key the {_state.RadioModel} over CAT.");
            if (!_cat.IsConnected) return (vfo, mode, "The radio isn't connected.");
            if (string.IsNullOrEmpty(mode)) return (vfo, mode, "The radio's mode isn't known yet.");
            if (!VoiceKeyerCommands.IsVoiceMode(mode))
                return (vfo, mode, $"VFO {vfo} is in {mode}. Voice messages play only in LSB, USB, AM or FM.");
            return (vfo, mode, _cat.TransmitRefusal);
        }

        // ── Sound devices ──────────────────────────────────────────────────

        // "USB Audio CODEC" on an Icom, "USB AUDIO  CODEC" (two spaces) on a Yaesu.
        private static readonly Regex Codec = new(@"USB\s+AUDIO\s+CODEC", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>True for a radio's own USB sound device: as an input it's the receiver, not a microphone.</summary>
        public static bool IsRadioCodec(string? name) => !string.IsNullOrEmpty(name) && Codec.IsMatch(name);

        /// <summary>Microphones on this PC, without any radio's USB sound device (that would record the band, not a voice).</summary>
        public IReadOnlyList<string> Microphones()
        {
            var radio = _radioDevices();
            return _audio.InputDevices().Where(d => !IsRadioCodec(d) && !radio.IsRadio(d, input: true)).ToList();
        }

        /// <summary>The microphone to record from: the saved one if it's present, else the first one that isn't a radio.</summary>
        public async Task<string?> MicrophoneAsync()
        {
            var mics = Microphones();
            var saved = (await _settings.GetSettingsAsync()).PcVoiceKeyerInputDeviceName?.Trim();
            if (!string.IsNullOrEmpty(saved))
                return mics.FirstOrDefault(d => string.Equals(d, saved, StringComparison.OrdinalIgnoreCase));
            return mics.FirstOrDefault();
        }

        /// <summary>
        /// The sound device messages play to: the saved one if it's present;
        /// else the one Windows says is inside the Yaesu; else Remote Audio's
        /// radio TX device; else the first USB Audio CODEC. Never the Windows default.
        /// </summary>
        public async Task<string?> OutputDeviceAsync()
        {
            var devices = _audio.OutputDevices();
            var s = await _settings.GetSettingsAsync();
            var saved = s.PcVoiceKeyerOutputDeviceName?.Trim();
            if (!string.IsNullOrEmpty(saved))
                return devices.FirstOrDefault(d => string.Equals(d, saved, StringComparison.OrdinalIgnoreCase));

            var radio = _radioDevices();
            if (devices.FirstOrDefault(d => radio.IsRadio(d, input: false)) is { } inside) return inside;

            AudioDeviceKey.Parse(s.AudioRadioTxDevice, out _, out var tx);
            if (tx.Length > 0 && devices.FirstOrDefault(d => SameDevice(d, tx)) is { } remote) return remote;

            // Never a device found by name alone: another radio's sound card
            // plugged in beside it can have the same kind of name (IWC played
            // a message into an FTdx101MP's "USB AUDIO  CODEC" on 2026-12-05).
            return null;
        }

        // WinMM cuts names at 31 characters, so a cut name matches the start of the full one.
        private static bool SameDevice(string winmm, string full) =>
            string.Equals(winmm, full, StringComparison.OrdinalIgnoreCase)
            || (winmm.Length >= 24 && full.StartsWith(winmm, StringComparison.OrdinalIgnoreCase));

        // ── MOD source: set for the message, put back after ────────────────

        /// <summary>An item YWC changed for a message, and the value to put back.</summary>
        public sealed record Changed(string Address, string Function, string Raw);

        /// <summary>
        /// Where the values to put back are kept until they are put back, so a
        /// crash mid-message doesn't lose them: the next STOP or play restores them.
        /// </summary>
        public string RestorePath => Path.Combine(_store.Folder, "mod-restore.json");

        private List<Changed> LoadRestore()
        {
            try
            {
                return File.Exists(RestorePath)
                    ? JsonSerializer.Deserialize<List<Changed>>(File.ReadAllText(RestorePath)) ?? new()
                    : new();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "PC voice keyer: couldn't read {Path}", RestorePath);
                return new();
            }
        }

        private void SaveRestore(List<Changed> items)
        {
            if (items.Count == 0) { try { File.Delete(RestorePath); } catch { } return; }
            Directory.CreateDirectory(_store.Folder);
            var tmp = RestorePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(items));
            File.Move(tmp, RestorePath, overwrite: true);
        }

        /// <summary>True when YWC changed a menu item for a message and hasn't put it back yet.</summary>
        public bool RestorePending => File.Exists(RestorePath);

        private async Task<string?> ReadMenuAsync(string address, CancellationToken ct)
        {
            var command = RadioMenuCat.ReadCommand(address);
            for (int i = 0; i < ReadAttempts; i++)
            {
                var value = RadioMenuCat.ParseAnswer(address, await _cat.SendCommandAsync(command, ClientId, ct, ReadTimeoutMs));
                if (value is not null) return value;
            }
            return null;
        }

        /// <summary>
        /// Sets the items the mode needs for the USB input, saving each old value
        /// first. Null when done (or nothing to do); otherwise why not, with
        /// anything already changed put back.
        /// </summary>
        private async Task<string?> RouteToUsbAsync(string mode, CancellationToken ct)
        {
            var steps = PcVoiceModRoute.For(_state.RadioModel, mode);
            if (steps is null) return null;

            var restore = LoadRestore();
            foreach (var step in steps)
            {
                var item = step.Item;
                var current = await ReadMenuAsync(item.Address, ct);
                if (current is null)
                {
                    await RestoreLockedAsync();
                    return $"Couldn't read {item.Function} from the radio, so YWC can't tell where it takes audio from.";
                }
                var raw = PcVoiceModRoute.RawFor(item, step.Want, current);
                if (raw is null)
                {
                    await RestoreLockedAsync();
                    return $"The radio's answer for {item.Function} wasn't one YWC knows, so nothing was changed.";
                }
                if (RadioMenuLoad.ReadBackMatches(item, raw, current)) continue;

                // A value left from a message that never finished is the one to put back, not today's.
                if (!restore.Any(r => r.Address == item.Address))
                {
                    restore.Add(new Changed(item.Address, item.Function, current));
                    SaveRestore(restore);
                }
                _logger.LogInformation("PC voice keyer: {Function} {From} -> {To} (EX{Address}) for the message",
                    item.Function, item.Decode(current), step.WantText, item.Address);
                await _cat.SendWithoutReplyAsync(RadioMenuCat.SetCommand(item.Address, raw), ClientId, ct);
                var after = await ReadMenuAsync(item.Address, ct);
                if (!RadioMenuLoad.ReadBackMatches(item, raw, after))
                {
                    await RestoreLockedAsync();
                    return $"The radio didn't take {item.Function} {step.WantText}, so it wasn't keyed.";
                }
            }
            return null;
        }

        /// <summary>Puts back every item YWC changed for a message. Only while receiving.</summary>
        private async Task RestoreLockedAsync()
        {
            var restore = LoadRestore();
            if (restore.Count == 0) return;
            if (!_cat.IsConnected) return; // kept for the next STOP or play
            var left = new List<Changed>();
            foreach (var r in restore)
            {
                try
                {
                    _logger.LogInformation("PC voice keyer: {Function} back to {Raw} (EX{Address})", r.Function, r.Raw, r.Address);
                    await _cat.SendWithoutReplyAsync(RadioMenuCat.SetCommand(r.Address, r.Raw), ClientId, CancellationToken.None);
                    var after = await ReadMenuAsync(r.Address, CancellationToken.None);
                    if (after is null || !int.TryParse(after, out var a) || !int.TryParse(r.Raw, out var w) || a != w)
                    {
                        _logger.LogWarning("PC voice keyer: {Function} not put back (radio answered {After})", r.Function, after ?? "nothing");
                        left.Add(r);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "PC voice keyer: couldn't put {Function} back", r.Function);
                    left.Add(r);
                }
            }
            SaveRestore(left);
        }

        // ── Play and stop ──────────────────────────────────────────────────

        public async Task<(bool Ok, int Status, string? Error)> PlayAsync(string? id, CancellationToken ct)
        {
            var message = _store.Find(id);
            if (message is null) return (false, 404, "No such message.");

            await _gate.WaitAsync(ct);
            try
            {
                if (Recording) return (false, 409, "Stop recording first.");
                if (_playingId is not null) return (false, 409, "A message is already playing. Press STOP first.");
                var (vfo, mode, refusal) = Check();
                if (refusal is not null) return Refuse(message, refusal);
                if (_state.IsTransmitting) return Refuse(message, "The radio is already transmitting.");
                var device = await OutputDeviceAsync();
                if (device is null) return Refuse(message, "Choose the radio's USB sound device under Sound devices first.");
                if (await RouteToUsbAsync(mode, ct) is { } mod) return Refuse(message, mod);

                int gen = ++_generation;
                _playingId = message.Id;
                _logger.LogInformation("PC voice message \"{Name}\" ({Seconds} s): key TX1;, play to {Device} (VFO {Vfo}, {Mode})",
                    message.Name, message.Seconds, device, vfo, mode);
                _keyed = true;
                _state.PcVoiceKeyerSending = true;   // the meter poller borrows POW + SWR, not COMP
                await _cat.SendWithoutReplyAsync("TX1;", ClientId, ct);
                // Another radio connected since the check above: TX1 wasn't sent.
                if (_cat.TransmitRefusal is { } late)
                {
                    await UnkeyLockedAsync("not keyed");
                    return Refuse(message, late);
                }
                await Task.Delay(KeyToAudioMs, ct);

                var error = _audio.Play(_store.PathFor(message.Id), device, () => _ = UnkeyAsync(gen, "message ended"));
                if (error is not null)
                {
                    await UnkeyLockedAsync("sound failed: " + error);
                    return (false, 500, error);
                }

                // Unkey after the message's length plus a margin, whatever else happens.
                var limit = TimeSpan.FromSeconds(Math.Min(message.Seconds, MaxSeconds) + WatchdogMarginSeconds);
                _ = Task.Delay(limit).ContinueWith(_ => UnkeyAsync(gen, "watchdog"), TaskScheduler.Default);
                return (true, 200, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PC voice message failed");
                await UnkeyLockedAsync("error");
                return (false, 500, "Couldn't play the message.");
            }
            finally { _gate.Release(); }
        }

        private (bool, int, string?) Refuse(PcVoiceMessageStore.Message m, string why)
        {
            _logger.LogInformation("PC voice message \"{Name}\" refused: {Reason}", m.Name, why);
            return (false, 409, why);
        }

        /// <summary>Stops a message and unkeys, or stops a recording. Always allowed. Also puts back a MOD source left changed.</summary>
        public async Task StopAsync()
        {
            if (Recording) { await StopRecordingAsync(null); return; }
            await _gate.WaitAsync();
            try { await UnkeyLockedAsync("stop"); }
            finally { _gate.Release(); }
        }

        private async Task UnkeyAsync(int gen, string why)
        {
            await _gate.WaitAsync();
            try { if (gen == _generation) await UnkeyLockedAsync(why); }
            finally { _gate.Release(); }
        }

        private async Task UnkeyLockedAsync(string why)
        {
            _generation++;
            _playingId = null;
            _state.PcVoiceKeyerSending = false;
            try { _audio.StopPlaying(); } catch (Exception ex) { _logger.LogDebug(ex, "PC voice stop playing"); }
            if (_keyed)
            {
                _keyed = false;
                _logger.LogInformation("PC voice message: unkey TX0; ({Why})", why);
                try
                {
                    await _cat.SendWithoutReplyAsync("TX0;", ClientId, CancellationToken.None);
                    await Task.Delay(UnkeyToRestoreMs);
                }
                catch (Exception ex) { _logger.LogError(ex, "PC voice message: unkey failed"); return; }
            }
            await RestoreLockedAsync();
        }

        // ── Recording and files ────────────────────────────────────────────

        public async Task<(bool Ok, int Status, string? Error)> StartRecordingAsync()
        {
            await _gate.WaitAsync();
            try
            {
                if (_audio.Unavailable is { } why) return (false, 409, why);
                if (_playingId is not null) return (false, 409, "A message is playing. Press STOP first.");
                if (Recording) return (false, 409, "Already recording.");
                if (_store.IsFull) return (false, 409, $"There are already {PcVoiceMessageStore.MaxMessages} messages. Delete one first.");
                var input = await MicrophoneAsync();
                if (input is null)
                    return (false, 409, "No microphone found on this PC. The radio's USB Audio CODEC is its receiver, so it isn't offered. Plug in a microphone, or record in the browser.");
                var (id, path) = _store.NewFile();
                var error = _audio.StartRecording(input, path);
                if (error is not null) return (false, 500, error);
                _recordingId = id;
                _recordingPath = path;
                _recordStarted = DateTime.UtcNow;
                _recordLimit = new CancellationTokenSource();
                var token = _recordLimit.Token;
                _ = Task.Delay(TimeSpan.FromSeconds(MaxSeconds), token)
                    .ContinueWith(t => { if (!t.IsCanceled) _ = StopRecordingAsync(null); }, TaskScheduler.Default);
                _logger.LogInformation("PC voice record start (doesn't transmit)");
                return (true, 200, null);
            }
            finally { _gate.Release(); }
        }

        /// <summary>Stops recording and keeps it, unless it was too short to be speech.</summary>
        public async Task<PcVoiceMessageStore.Message?> StopRecordingAsync(string? name)
        {
            await _gate.WaitAsync();
            try
            {
                if (_recordingId is not { } id) return null;
                _recordLimit?.Cancel();
                _recordingId = null;
                var sound = _audio.StopRecording();
                if (sound is null || sound.Seconds < 0.3)
                {
                    try { if (_recordingPath is not null) File.Delete(_recordingPath); } catch { }
                    _logger.LogInformation("PC voice record stop: nothing kept");
                    return null;
                }
                var m = _store.Add(id, name, sound.Seconds, sound.PeakDb);
                _logger.LogInformation("PC voice record stop: \"{Name}\" {Seconds} s, peak {Peak} dBFS", m.Name, m.Seconds, m.PeakDb);
                return m;
            }
            finally { _gate.Release(); }
        }

        public (PcVoiceMessageStore.Message? Message, string? Error) Import(Stream wav, string? name)
        {
            if (_audio.Unavailable is { } why) return (null, why);
            if (_store.IsFull) return (null, $"There are already {PcVoiceMessageStore.MaxMessages} messages. Delete one first.");
            var (id, path) = _store.NewFile();
            var (sound, error) = _audio.Import(wav, path, MaxSeconds);
            if (sound is null)
            {
                try { File.Delete(path); } catch { }
                return (null, error ?? "Couldn't read that file.");
            }
            return (_store.Add(id, name, sound.Seconds, sound.PeakDb), null);
        }

        /// <summary>A playing message can't be deleted.</summary>
        public bool Delete(string id) => id != _playingId && _store.Delete(id);

        Task IHostedService.StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>YWC is closing: never leave the radio keyed, and put the MOD source back.</summary>
        async Task IHostedService.StopAsync(CancellationToken cancellationToken)
        {
            // The host gives every service 2 s and then cancels the token. A
            // cancelled token must never skip the unkey (and used to throw
            // "A task was canceled", shown as a Startup Error), so wait on the
            // gate with our own short timeout and unkey regardless.
            if (Recording)
            {
                try { await StopRecordingAsync(null); }
                catch (Exception ex) { _logger.LogWarning(ex, "PC voice keyer: stopping the recording on close failed"); }
            }
            bool held = await _gate.WaitAsync(TimeSpan.FromSeconds(1));
            try { await UnkeyLockedAsync("YWC closing"); }
            catch (Exception ex) { _logger.LogWarning(ex, "PC voice keyer: unkey on close failed"); }
            finally { if (held) _gate.Release(); }
        }
    }
}
