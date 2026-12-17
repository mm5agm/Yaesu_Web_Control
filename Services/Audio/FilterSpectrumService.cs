using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using RadioWebControl.Core.Services.Spectrum;
using Yaesu_Web_Control.Hubs;

namespace Yaesu_Web_Control.Services.Audio
{
    /// <summary>
    /// Feeds the Filter Function Display with what the receiver is actually
    /// passing: the radio's RX audio, analysed on the host and pushed to every
    /// browser that asked for it.
    ///
    /// The panel used to fill its passband with random numbers when no Remote
    /// Audio session was running (#161). The honest picture is the one the
    /// radio's own filter display draws -- the spectrum of the audio after the
    /// filter -- and the host already has that audio: the bridge can open the
    /// radio's USB capture endpoint without streaming anything to a browser
    /// (<see cref="RadioAudioBridgeService.AcquireCaptureAsync"/>, which is how
    /// the CW reader listens). So this takes a capture hold while at least one
    /// page is subscribed, runs the audio through
    /// <see cref="AudioSpectrumAnalyser"/>, and sends the bins to the
    /// "filterSpectrum" SignalR group at a modest rate.
    ///
    /// The frame is shaped like the browser's own AnalyserNode output so the
    /// panel draws it with the code it already had for Remote Audio.
    ///
    /// On a radio that sends MAIN on the left channel and SUB on the right
    /// (<see cref="RadioCapabilities.HasSplitUsbAudio"/>) each side gets its own
    /// spectrum: "bins" is VFO A's and "binsB" is VFO B's. Anywhere else there
    /// is one spectrum, of both channels mixed, and no "binsB".
    ///
    /// Nothing is opened until a page subscribes, and the hold is released
    /// when the last one goes, so a host with no RX device configured -- or
    /// the setting switched off -- costs nothing and the panel stays empty.
    /// </summary>
    public sealed class FilterSpectrumService : IDisposable
    {
        public const string GroupName = "filterSpectrum";

        // 2048 @ 48 kHz: 23.4 Hz per bin, a frame every 43 ms. Every other
        // frame is sent, so ~12 fps: enough that noise looks alive and a
        // signal appears the moment it does, cheap enough to run on every
        // open tab all day. 256 bins reach 6 kHz, past any audio passband.
        private const int FftSize   = 2048;
        private const int MaxHz     = 6000;
        private const int SendEvery = 2;

        private readonly RadioAudioBridgeService _bridge;
        private readonly IHubContext<RadioHub> _hub;
        private readonly ISettingsService _settings;
        private readonly ILogger<FilterSpectrumService> _logger;

        private readonly object _gate = new();
        private readonly HashSet<string> _subscribers = new(StringComparer.Ordinal);
        private readonly AudioSpectrumAnalyser _analyser =
            new(AudioConstants.SampleRate, FftSize, MaxHz);

        private readonly AudioSpectrumAnalyser _analyserB =
            new(AudioConstants.SampleRate, FftSize, MaxHz);

        private volatile bool _splitRadio;
        private bool _holdingCapture;
        private bool _listening;
        private int  _frameCounter;
        private readonly SendGate _sendGate = new();
        private string? _lastError;
        private CancellationTokenSource? _releaseCts;

        // Burst-refreshing Index drops the hub connection and opens a new one
        // within a few hundred milliseconds. Releasing the capture on each
        // last-subscriber gap churns PortAudio on the radio's USB codec, which
        // native-crashes the host (no managed exception). Hold across that gap.
        private static readonly TimeSpan ReleaseDebounce = TimeSpan.FromSeconds(2);

        public FilterSpectrumService(
            RadioAudioBridgeService bridge,
            IHubContext<RadioHub> hub,
            ISettingsService settings,
            ILogger<FilterSpectrumService> logger)
        {
            _bridge   = bridge;
            _hub      = hub;
            _settings = settings;
            _logger   = logger;
        }

        /// <summary>
        /// A page wants frames. Returns null when frames will follow, or a
        /// human-readable reason they will not (setting off, no RX device
        /// configured, device not found). The reason is the same string the
        /// Remote Audio bar would show, so the fix is the same too.
        /// </summary>
        public async Task<string?> SubscribeAsync(string connectionId)
        {
            var settings = await _settings.GetSettingsAsync();
            if (!settings.FilterScopeAudioEnabled)
                return "Filter display audio is switched off in Settings > Remote Audio.";

            _splitRadio = RadioCapabilities.HasSplitUsbAudio(settings.RadioModel);

            bool first;
            lock (_gate)
            {
                CancelReleaseLocked();
                first = _subscribers.Count == 0 && !_holdingCapture;
                _subscribers.Add(connectionId);
            }

            if (!first)
                return _lastError;

            var error = await _bridge.AcquireCaptureAsync();
            lock (_gate)
            {
                _lastError = error;
                if (error != null)
                {
                    // The bridge undoes its own hold count on failure. Drop
                    // the subscriber too, so the next page to arrive is a
                    // "first" again and retries after the operator has fixed
                    // the setting -- there is nothing to retry for otherwise.
                    _subscribers.Remove(connectionId);
                    _logger.LogInformation("Filter display audio not started: {Error}", error);
                    return error;
                }

                _holdingCapture = true;
                if (!_listening)
                {
                    _analyser.Reset();
                    _analyserB.Reset();
                    _frameCounter = 0;
                    _bridge.RxFrameCaptured += OnFrame;
                    _bridge.RxChannelsCaptured += OnChannels;
                    _listening = true;
                }
            }

            _logger.LogInformation("Filter display audio started (RX-only capture, {Bins} bins to {MaxHz} Hz)",
                _analyser.BinCount, MaxHz);
            return null;
        }

        /// <summary>A page has gone. Releases the capture when it was the last.</summary>
        public void Unsubscribe(string connectionId)
        {
            lock (_gate)
            {
                if (!_subscribers.Remove(connectionId))
                    return;
                if (_subscribers.Count > 0)
                    return;
                if (!_holdingCapture && !_listening)
                    return;
                ScheduleReleaseLocked();
            }
        }

        private void ScheduleReleaseLocked()
        {
            CancelReleaseLocked();
            var cts = new CancellationTokenSource();
            _releaseCts = cts;
            _ = ReleaseAfterDebounceAsync(cts.Token);
        }

        private void CancelReleaseLocked()
        {
            if (_releaseCts is null)
                return;
            try { _releaseCts.Cancel(); } catch { /* ignore */ }
            _releaseCts.Dispose();
            _releaseCts = null;
        }

        private async Task ReleaseAfterDebounceAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(ReleaseDebounce, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            lock (_gate)
            {
                if (token.IsCancellationRequested || _subscribers.Count > 0)
                    return;
                if (_listening)
                {
                    _bridge.RxFrameCaptured -= OnFrame;
                    _bridge.RxChannelsCaptured -= OnChannels;
                    _listening = false;
                }
                if (!_holdingCapture)
                    return;
                _holdingCapture = false;
                // Release under the lock so a Subscribe that arrives in this
                // gap sees !_holdingCapture and takes a fresh Acquire, rather
                // than racing our ReleaseCapture against its Increment.
                _bridge.ReleaseCapture();
                CancelReleaseLocked();
            }

            _logger.LogInformation("Filter display audio stopped (last page left)");
        }

        // PortAudio callback thread. The analyser copies into its own buffer
        // and a 2048-point FFT is tens of microseconds; the send is handed
        // off, never awaited here.
        private void OnFrame(ReadOnlyMemory<float> frame)
        {
            if (Split || !_analyser.Push(frame.Span))
                return;
            SendBins(null);
        }

        private bool Split => _splitRadio && _bridge.RxIsStereo;

        private void OnChannels(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
        {
            if (!Split)
                return;
            bool ready = _analyser.Push(left);
            _analyserB.Push(right);
            if (ready)
                SendBins(_analyserB);
        }

        private void SendBins(AudioSpectrumAnalyser? vfoB)
        {
            if (++_frameCounter % SendEvery != 0)
                return;

            // Drop a frame rather than queue behind a slow client: the next
            // one is 86 ms away and carries the same smoothing history.
            if (!_sendGate.TryBegin(out long token, out bool stuck))
                return;
            if (stuck)
                _logger.LogWarning("Filter spectrum: a frame send has not finished after {Ms} ms; sending again", SendGate.StuckMs);

            var bins = _analyser.Bins.ToArray();
            var binsB = vfoB?.Bins.ToArray();
            var payload = new
            {
                property = "FilterSpectrum",
                value = new
                {
                    bins,
                    binsB,
                    binHz      = _analyser.BinHz,
                    sampleRate = _analyser.SampleRate,
                    fftSize    = _analyser.FftSize,
                },
            };

            Task send;
            try
            {
                send = _hub.Clients.Group(GroupName).SendAsync("RadioStateUpdate", payload);
            }
            catch (Exception ex)
            {
                _sendGate.End(token);
                _logger.LogWarning(ex, "Filter spectrum send threw");
                return;
            }
            _ = send.ContinueWith(t =>
            {
                _sendGate.End(token);
                if (t.IsFaulted)
                    _logger.LogWarning(t.Exception, "Filter spectrum send failed");
            }, TaskScheduler.Default);
        }

        public void Dispose()
        {
            lock (_gate)
            {
                CancelReleaseLocked();
                if (_listening)
                {
                    _bridge.RxFrameCaptured -= OnFrame;
                    _bridge.RxChannelsCaptured -= OnChannels;
                    _listening = false;
                }
                _subscribers.Clear();
            }
            if (_holdingCapture)
            {
                _holdingCapture = false;
                _bridge.ReleaseCapture();
            }
        }
    }
}
