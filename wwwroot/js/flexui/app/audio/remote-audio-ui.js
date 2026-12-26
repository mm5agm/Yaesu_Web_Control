// EXPERIMENTAL UI FORK — flex-only copy. Do not edit here expecting the
// Classic UI to change; Classic uses the originals under wwwroot/js/.
// Source: feature/experimental-ui @ a0467e5. See integration/experimental-ui.
// ?v=1 is a one-time cache-buster, not a number to bump — see gaugeFactory.js.
import { createAudioSession } from '/js/audio/audio-session.js?v=1';
import { supportsWebCodecsOpus } from '/js/audio/audio-protocol.js?v=1';
import { createGauge } from '/js/flexui/app/guages/gaugeFactory.js?v=1';
import { updateGaugeValue } from '/js/guages/update-engine.js?v=1';

const CHANNEL_NAME = 'ywc-remote-audio';
const POPOUT_STORAGE_KEY = 'ywc.remoteAudio.popout';
const MIC_STORAGE_KEY = 'ywc.remoteAudio.browserMic';
const CODEC_STORAGE_KEY = 'ywc.remoteAudio.codec';
const LISTEN_STORAGE_KEY = 'ywc.remoteAudio.listenOnly';
const POPOUT_WINDOW_NAME = 'ywc-remote-audio';
const POPOUT_FEATURES = 'width=780,height=380,resizable=yes,scrollbars=no';
const SPECTRUM_HZ = 15;
const HEARTBEAT_MS = 2000;
const HEARTBEAT_STALE_MS = 6000;
const INDEX_STATUS_DEBOUNCE_MS = 2500;
let _lastIndexStatusRequest = 0;

const TIP_CONNECT = 'Connect to transceiver audio';
const TIP_DISCONNECT = 'Disconnect transceiver audio';
const TIP_POPOUT =
  'Popout audio, useful to navigate YWC without interrupting the audio stream';
const TIP_POPOUT_REOPEN =
  'Re-open the audio pop-out window';

const TIP_MIC_ON = 'Mute microphone';
const TIP_MIC_OFF = 'Unmute microphone';
const TIP_MIC_UNUSED = 'Listen only: the microphone is not in use';
const TIP_RX_ON = 'Deafen — mute received audio';
const TIP_RX_OFF = 'Undeafen — hear received audio';
const TIP_TX_OFF = 'Toggle transmit (PTT)';
const TIP_TX_ON = 'Click to stop transmitting';
const TX_POLL_MS = 1500;

function isTogglePressed(el) {
  return el?.getAttribute('aria-pressed') === 'true';
}

function setMicMuteUi(btn, icon, tipWrap, muted) {
  if (!btn) return;
  btn.setAttribute('aria-pressed', muted ? 'true' : 'false');
  btn.classList.remove('btn-success', 'btn-warning', 'btn-outline-success', 'btn-outline-warning');
  btn.classList.add(muted ? 'btn-warning' : 'btn-success');
  if (icon) icon.className = `bi ${muted ? 'bi-mic-mute-fill' : 'bi-mic-fill'} remote-audio-btn-icon`;
  const tip = muted ? TIP_MIC_OFF : TIP_MIC_ON;
  btn.setAttribute('aria-label', tip);
  setTipText(tipWrap, tip);
}

function setRxMuteUi(btn, icon, tipWrap, muted) {
  if (!btn) return;
  btn.setAttribute('aria-pressed', muted ? 'true' : 'false');
  btn.classList.remove('btn-success', 'btn-warning', 'btn-outline-success', 'btn-outline-warning');
  btn.classList.add(muted ? 'btn-warning' : 'btn-success');
  if (icon) icon.className = `bi ${muted ? 'bi-volume-mute-fill' : 'bi-headphones'} remote-audio-btn-icon`;
  const tip = muted ? TIP_RX_OFF : TIP_RX_ON;
  btn.setAttribute('aria-label', tip);
  setTipText(tipWrap, tip);
}

function setTxButtonUi(btn, tipWrap, transmitting) {
  if (!btn) return;
  const on = !!transmitting;
  btn.setAttribute('aria-pressed', on ? 'true' : 'false');
  btn.classList.remove('btn-warning', 'btn-danger');
  btn.classList.add(on ? 'btn-danger' : 'btn-warning');
  btn.innerHTML = on
    ? '<i class="bi bi-broadcast" aria-hidden="true"></i> TX ON'
    : '<i class="bi bi-broadcast" aria-hidden="true"></i> TX';
  const tip = on ? TIP_TX_ON : TIP_TX_OFF;
  btn.setAttribute('aria-label', tip);
  setTipText(tipWrap, tip);
}

function setTipText(el, text) {
  if (!el) return;
  el.setAttribute('data-bs-title', text);
  el.setAttribute('aria-label', text);
  if (typeof bootstrap === 'undefined') return;
  const existing = bootstrap.Tooltip.getInstance(el);
  if (existing) existing.dispose();
  bootstrap.Tooltip.getOrCreateInstance(el, {
    delay: { show: 200, hide: 50 },
    trigger: 'hover focus',
    placement: 'top'
  });
}

function initRemoteAudioTooltips() {
  if (typeof bootstrap === 'undefined') return false;
  document.querySelectorAll('#remoteAudioBar .remote-audio-tip[data-bs-toggle="tooltip"]').forEach(el => {
    bootstrap.Tooltip.getOrCreateInstance(el, {
      delay: { show: 200, hide: 50 },
      trigger: 'hover focus',
      placement: 'top'
    });
  });
  return true;
}

function ensureRemoteAudioTooltips() {
  if (initRemoteAudioTooltips()) return;
  window.addEventListener('load', () => initRemoteAudioTooltips(), { once: true });
}

// The browser hears both receivers mixed to mono, so this goes to VFO A alone.
// On radios that send MAIN and SUB on separate channels the host's own spectra
// take over for both panels (filterSpectrumFeed in site.js).
function attachFilterScopeSpectrum(provider) {
  window.filterScopePanelA?.setSpectrumProvider?.(provider);
  window.filterScopePanelB?.setSpectrumProvider?.(null);
}

function clearFilterScopeSpectrum() {
  window.filterScopePanelA?.setSpectrumProvider?.(null);
  window.filterScopePanelB?.setSpectrumProvider?.(null);
}

function openChannel() {
  try {
    return typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel(CHANNEL_NAME) : null;
  } catch {
    return null;
  }
}

function setPopoutOwned(owned) {
  try {
    if (owned) localStorage.setItem(POPOUT_STORAGE_KEY, '1');
    else localStorage.removeItem(POPOUT_STORAGE_KEY);
  } catch { /* ignore */ }
}

function isPopoutOwned() {
  try {
    return localStorage.getItem(POPOUT_STORAGE_KEY) === '1';
  } catch {
    return false;
  }
}

function getSavedMicId() {
  try { return localStorage.getItem(MIC_STORAGE_KEY) || ''; }
  catch { return ''; }
}

function saveMicId(id) {
  try {
    if (id) localStorage.setItem(MIC_STORAGE_KEY, id);
    else localStorage.removeItem(MIC_STORAGE_KEY);
  } catch { /* ignore */ }
}

function getListenOnly() {
  try { return localStorage.getItem(LISTEN_STORAGE_KEY) === '1'; }
  catch { return false; }
}

function saveListenOnly(on) {
  try {
    if (on) localStorage.setItem(LISTEN_STORAGE_KEY, '1');
    else localStorage.removeItem(LISTEN_STORAGE_KEY);
  } catch { /* ignore */ }
}

// The browser's own words for a missing or refused microphone don't say what to do.
function startErrorText(e) {
  if (e?.name === 'NotAllowedError')
    return 'The browser refused the microphone. Allow it for this page, or tick Listen only, then connect again.';
  if (e?.name === 'NotFoundError' || e?.name === 'OverconstrainedError')
    return 'No microphone was found. Choose another one, or tick Listen only, then connect again.';
  return e?.message || String(e);
}

function getSavedCodec() {
  try {
    const v = localStorage.getItem(CODEC_STORAGE_KEY);
    if (v === 'pcm16' || v === 'opus') return v;
  } catch { /* ignore */ }
  return 'opus';
}

function saveCodec(codec) {
  try {
    localStorage.setItem(CODEC_STORAGE_KEY, codec === 'pcm16' ? 'pcm16' : 'opus');
  } catch { /* ignore */ }
}

function preferredCodecForSession() {
  const saved = getSavedCodec();
  if (saved === 'opus' && !supportsWebCodecsOpus()) return 'pcm16';
  return saved;
}

function openPopoutWindow(autostart) {
  const q = autostart ? '?autostart=1' : '';
  return window.open(`/RemoteAudio${q}`, POPOUT_WINDOW_NAME, POPOUT_FEATURES);
}

/**
 * Wire Start/Stop/mute/meters for a remote-audio bar.
 * @param {'index'|'popout'} role
 */
function bindRemoteAudioControls(role) {
  const startBtn = document.getElementById('remoteAudioStartBtn');
  const stopBtn = document.getElementById('remoteAudioStopBtn');
  const popoutBtn = document.getElementById('remoteAudioPopoutBtn');
  const popoutTip = document.getElementById('remoteAudioPopoutTip');
  const closeBtn = document.getElementById('remoteAudioCloseBtn');
  const micMute = document.getElementById('remoteAudioMicMute');
  const rxMute = document.getElementById('remoteAudioRxMute');
  const micMuteIcon = micMute?.querySelector('i');
  const rxMuteIcon = rxMute?.querySelector('i');
  const micMuteTip = document.getElementById('remoteAudioMicMuteTip');
  const rxMuteTip = document.getElementById('remoteAudioRxMuteTip');
  const txBtn = document.getElementById('remoteAudioTxBtn');
  const txTip = document.getElementById('remoteAudioTxTip');
  const txVfoBadge = document.getElementById('remoteAudioTxVfo');
  const statusEl = document.getElementById('remoteAudioStatus');
  const rxMeter = document.getElementById('remoteAudioRxMeter');
  const txMeter = document.getElementById('remoteAudioTxMeter');
  const rxMeterValue = document.getElementById('remoteAudioRxMeterValue');
  const txMeterValue = document.getElementById('remoteAudioTxMeterValue');
  const rxGauge = createGauge('audioLinear', 'remoteAudioRxMeter', {
    colorBarProgress: '#0dcaf0'
  });
  const txGauge = createGauge('audioLinear', 'remoteAudioTxMeter', {
    colorBarProgress: '#ffc107'
  });
  rxGauge?.render();
  txGauge?.render();
  const micSelect = document.getElementById('remoteAudioMicSelect');
  const listenBox = document.getElementById('remoteAudioListenOnly');
  const codecSelect = document.getElementById('remoteAudioCodecSelect');
  const codecHint = document.getElementById('remoteAudioCodecHint');
  const rxGainSlider = document.getElementById('remoteAudioRxGain');
  const txGainSlider = document.getElementById('remoteAudioTxGain');
  const rxGainVal = document.getElementById('remoteAudioRxGainVal');
  const txGainVal = document.getElementById('remoteAudioTxGainVal');
  const levelsBtn = document.getElementById('remoteAudioLevelsBtn');
  const levelsDialog = document.getElementById('remoteAudioLevelsDialog');

  const channel = openChannel();
  let session = null;
  let remoteOwned = role === 'index' && isPopoutOwned();
  let latestSpectrum = null;
  let spectrumTimer = null;
  let heartbeatTimer = null;
  let staleTimer = null;
  let txPollTimer = null;
  let lastHeartbeat = remoteOwned ? Date.now() : 0;
  let streamStatus = 'idle';
  let streamCodec = null;
  let gainSaveTimer = null;
  let applyingRemoteGain = false;
  let applyingRemoteCodec = false;
  let transmitting = false;
  let txVfo = 0; // 0 = A, 1 = B (effective TX VFO)
  let txBusy = false;

  function selectedMicId() {
    return (micSelect?.value || getSavedMicId() || '').trim();
  }

  function initCodecSelect() {
    if (!codecSelect) return;
    const opusOk = supportsWebCodecsOpus();
    const opusOpt = [...codecSelect.options].find(o => o.value === 'opus');
    if (opusOpt) {
      opusOpt.disabled = !opusOk;
      opusOpt.textContent = opusOk
        ? 'Opus (~32 kb/s) — recommended'
        : 'Opus — not supported in this browser';
    }
    const saved = getSavedCodec();
    codecSelect.value = (saved === 'opus' && !opusOk) ? 'pcm16' : saved;
    if (codecHint) {
      codecHint.textContent = opusOk
        ? 'Opus uses far less bandwidth than PCM16. Stop and reconnect remote audio for a codec change to apply.'
        : 'This browser cannot encode Opus (WebCodecs); PCM16 will be used.';
    }
  }

  function selectedCodec() {
    if (codecSelect?.value === 'pcm16') return 'pcm16';
    return preferredCodecForSession();
  }

  function applyTxState(next, { broadcast, txVfo: nextVfo } = {}) {
    transmitting = !!next;
    if (typeof nextVfo === 'number' && (nextVfo === 0 || nextVfo === 1))
      txVfo = nextVfo;
    setTxButtonUi(txBtn, txTip, transmitting);
    setTxVfoBadge(txVfoBadge, txVfo, transmitting);
    if (broadcast) post({ type: 'txState', transmitting, txVfo });
  }

  function setTxVfoBadge(el, vfo, on) {
    if (!el) return;
    const letter = vfo === 1 ? 'B' : 'A';
    el.textContent = `VFO ${letter}`;
    el.classList.remove('text-bg-secondary', 'text-bg-warning', 'text-bg-danger');
    el.classList.add(on ? 'text-bg-danger' : 'text-bg-secondary');
    el.title = on
      ? `Transmitting on VFO ${letter}`
      : `Transmit VFO is ${letter}`;
    el.setAttribute('aria-label', el.title);
  }

  async function fetchTxState() {
    try {
      const res = await fetch('/api/cat/tx');
      if (!res.ok) return;
      const data = await res.json();
      const nextOn = typeof data.transmitting === 'boolean' ? data.transmitting : transmitting;
      const nextVfo = (data.txVfo === 0 || data.txVfo === 1) ? data.txVfo : txVfo;
      if (nextOn !== transmitting || nextVfo !== txVfo)
        applyTxState(nextOn, { broadcast: role === 'popout', txVfo: nextVfo });
    } catch { /* ignore */ }
  }

  async function toggleRemoteTx() {
    if (txBusy) return;
    txBusy = true;
    if (txBtn) txBtn.disabled = true;
    try {
      const res = await fetch('/api/cat/tx', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ transmit: !transmitting })
      });
      if (!res.ok) throw new Error('TX toggle failed');
      const data = await res.json();
      applyTxState(!!data.transmitting, { broadcast: true });
    } catch (e) {
      console.warn('Remote audio TX toggle failed', e);
      setStatusText(e.message || 'TX toggle failed');
    } finally {
      txBusy = false;
      if (txBtn) txBtn.disabled = false;
    }
  }

  function isTxShortcutBlocked() {
    const active = document.activeElement;
    if (!active || active === document.body || active === document.documentElement)
      return false;
    if (active.isContentEditable) return true;
    const tag = active.tagName;
    if (tag === 'TEXTAREA' || tag === 'SELECT') return true;
    if (tag === 'INPUT') {
      const type = (active.getAttribute('type') || 'text').toLowerCase();
      // Gain sliders are inputs — do not treat them as text entry.
      if (['range', 'checkbox', 'radio', 'button', 'submit', 'reset', 'file', 'color', 'hidden'].includes(type))
        return false;
      return true;
    }
    return false;
  }

  function txShortcutMatches(e, configuredKey) {
    if (configuredKey == null || configuredKey === '') return false;
    const isSpaceShortcut = configuredKey === 'Space' || configuredKey === ' ';
    if (isSpaceShortcut)
      return e.key === ' ' || e.code === 'Space';
    if (configuredKey.length === 1 && e.key.length === 1)
      return e.key.toLowerCase() === configuredKey.toLowerCase();
    return e.key === configuredKey || e.code === configuredKey;
  }

  function clampGain(v) {
    const n = Number(v);
    if (!Number.isFinite(n)) return 1;
    return Math.min(4, Math.max(0.05, n));
  }

  function formatGain(v) {
    return clampGain(v).toFixed(2);
  }

  function readGainUi() {
    return {
      rx: clampGain(rxGainSlider?.value ?? 1),
      tx: clampGain(txGainSlider?.value ?? 1)
    };
  }

  function setGainUi(rx, tx, { silent } = {}) {
    applyingRemoteGain = true;
    try {
      if (typeof rx === 'number' && rxGainSlider) {
        rxGainSlider.value = String(clampGain(rx));
        if (rxGainVal) rxGainVal.textContent = formatGain(rx);
      }
      if (typeof tx === 'number' && txGainSlider) {
        txGainSlider.value = String(clampGain(tx));
        if (txGainVal) txGainVal.textContent = formatGain(tx);
      }
    } finally {
      applyingRemoteGain = false;
    }
    if (!silent) {
      // no-op — callers decide whether to persist/broadcast
    }
  }

  function applyGainLive(rx, tx) {
    if (role === 'index' && remoteOwned && streamStatus === 'streaming') {
      post({ type: 'setGain', rx, tx });
      return;
    }
    session?.setGain({ rx, tx });
  }

  function persistGain(rx, tx) {
    clearTimeout(gainSaveTimer);
    gainSaveTimer = setTimeout(async () => {
      try {
        await fetch('/api/audio/gain', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ rx, tx })
        });
      } catch (e) {
        console.warn('Failed to save audio gain', e);
      }
    }, 400);
  }

  function onGainInput() {
    if (applyingRemoteGain) return;
    const { rx, tx } = readGainUi();
    if (rxGainVal) rxGainVal.textContent = formatGain(rx);
    if (txGainVal) txGainVal.textContent = formatGain(tx);
    applyGainLive(rx, tx);
    persistGain(rx, tx);
    post({ type: 'gain', rx, tx });
  }

  async function refreshMicList() {
    if (!micSelect || !navigator.mediaDevices?.enumerateDevices) return;
    const saved = selectedMicId();
    let devices = [];
    try {
      devices = await navigator.mediaDevices.enumerateDevices();
    } catch {
      return;
    }
    const mics = devices.filter(d => d.kind === 'audioinput');
    micSelect.innerHTML = '';
    const def = document.createElement('option');
    def.value = '';
    def.textContent = 'Default microphone';
    micSelect.appendChild(def);
    for (const d of mics) {
      const opt = document.createElement('option');
      opt.value = d.deviceId;
      opt.textContent = d.label || `Microphone ${micSelect.options.length}`;
      micSelect.appendChild(opt);
    }
    if (saved && [...micSelect.options].some(o => o.value === saved))
      micSelect.value = saved;
    else
      micSelect.value = '';
  }

  function setStatusText(text) {
    if (statusEl) statusEl.textContent = text;
  }

  function setMeters(rx, tx) {
    const rxPercent = Math.min(100, Math.max(0, Math.round((Number(rx) || 0) * 100)));
    const txPercent = Math.min(100, Math.max(0, Math.round((Number(tx) || 0) * 100)));
    if (rxGauge) {
      updateGaugeValue(rxGauge, rxPercent, { min: 0, max: 100 });
      rxGauge.gauge.draw();
    } else if (rxMeter) {
      rxMeter.style.width = `${rxPercent}%`;
    }
    if (txGauge) {
      updateGaugeValue(txGauge, txPercent, { min: 0, max: 100 });
      txGauge.gauge.draw();
    } else if (txMeter) {
      txMeter.style.width = `${txPercent}%`;
    }
    if (rxMeterValue) rxMeterValue.textContent = `${rxPercent}%`;
    if (txMeterValue) txMeterValue.textContent = `${txPercent}%`;
  }

  function setPopoutHints(reopen) {
    setTipText(popoutTip, reopen ? TIP_POPOUT_REOPEN : TIP_POPOUT);
    if (popoutBtn) {
      popoutBtn.setAttribute('aria-label', reopen ? TIP_POPOUT_REOPEN : TIP_POPOUT);
    }
  }

  function updateLocalButtons() {
    const streaming = streamStatus === 'streaming';
    // Fixed while streaming, so the box says how this session was started.
    const listenOnly = !!listenBox?.checked;
    if (listenBox) listenBox.disabled = streaming;
    if (txGainSlider) txGainSlider.disabled = listenOnly;
    if (micMute) micMute.disabled = !streaming || listenOnly;
    if (rxMute) rxMute.disabled = !streaming;
    // Mic and codec are chosen at session start only — changing either mid-stream
    // would only update localStorage / preference, not the live capture or wire codec.
    if (micSelect) micSelect.disabled = streaming || listenOnly;
    if (codecSelect) codecSelect.disabled = streaming;
    if (!streaming) {
      setMicMuteUi(micMute, micMuteIcon, micMuteTip, false);
      setRxMuteUi(rxMute, rxMuteIcon, rxMuteTip, false);
    }
    if (listenOnly) {
      setMicMuteUi(micMute, micMuteIcon, micMuteTip, true);
      micMute?.setAttribute('aria-label', TIP_MIC_UNUSED);
      setTipText(micMuteTip, TIP_MIC_UNUSED);
    }
    if (role === 'popout') {
      if (startBtn) startBtn.disabled = streaming;
      if (stopBtn) stopBtn.disabled = !streaming;
      return;
    }
    if (remoteOwned && streaming) {
      if (startBtn) startBtn.disabled = true;
      if (stopBtn) stopBtn.disabled = false;
      setPopoutHints(true);
    } else {
      // Popout stopped (or never started): unlock Start on the main bar.
      if (startBtn) startBtn.disabled = streaming;
      if (stopBtn) stopBtn.disabled = !streaming;
      setPopoutHints(!!(remoteOwned || isPopoutOwned()));
    }
  }

  function post(msg) {
    try { channel?.postMessage(msg); } catch { /* ignore */ }
  }

  function requestPopoutStatusDebounced() {
    const now = Date.now();
    if (now - _lastIndexStatusRequest < INDEX_STATUS_DEBOUNCE_MS) return;
    _lastIndexStatusRequest = now;
    post({ type: 'requestStatus' });
  }

  function attachLocalSpectrum() {
    if (!session) return;
    attachFilterScopeSpectrum(() => session.getSpectrum());
  }

  function attachRemoteSpectrum() {
    attachFilterScopeSpectrum(() => latestSpectrum);
  }

  function stopSpectrumRelay() {
    if (spectrumTimer) {
      clearInterval(spectrumTimer);
      spectrumTimer = null;
    }
  }

  function startSpectrumRelay() {
    stopSpectrumRelay();
    spectrumTimer = setInterval(() => {
      if (!session || streamStatus !== 'streaming') return;
      const spec = session.getSpectrum();
      if (!spec || !spec.data) {
        post({ type: 'spectrum', data: null });
        return;
      }
      post({
        type: 'spectrum',
        data: Array.from(spec.data),
        sampleRate: spec.sampleRate,
        fftSize: spec.fftSize
      });
    }, Math.round(1000 / SPECTRUM_HZ));
  }

  function clearRemoteOwnershipUi() {
    remoteOwned = false;
    setPopoutOwned(false);
    latestSpectrum = null;
    clearFilterScopeSpectrum();
    setMeters(0, 0);
    streamStatus = 'idle';
    streamCodec = null;
    setStatusText('Idle');
    updateLocalButtons();
  }

  function ensureSession() {
    if (session) return session;
    session = createAudioSession({
      onStatus: (s, codec) => {
        streamStatus = s;
        streamCodec = codec || null;
        if (role === 'popout') {
          setStatusText(s === 'streaming'
            ? `Streaming (${codec})`
            : s.charAt(0).toUpperCase() + s.slice(1));
          post({ type: 'status', status: s, codec: codec || null });
          if (s === 'streaming') startSpectrumRelay();
          else {
            stopSpectrumRelay();
            post({ type: 'spectrum', data: null });
          }
        } else if (!remoteOwned) {
          setStatusText(s === 'streaming'
            ? `Streaming (${codec})`
            : s.charAt(0).toUpperCase() + s.slice(1));
          if (s === 'streaming') attachLocalSpectrum();
          else clearFilterScopeSpectrum();
        }
        updateLocalButtons();
      },
      onLevels: (rx, tx) => {
        setMeters(rx, tx);
        if (role === 'popout') post({ type: 'levels', rx, tx });
      },
      onError: (msg) => {
        setStatusText(msg);
        if (role === 'popout') post({ type: 'error', message: msg });
        else if (!remoteOwned) alert(msg);
      }
    });
    return session;
  }

  async function startLocal() {
    try {
      setStatusText('Connecting…');
      await ensureSession().start({
        listenOnly: !!listenBox?.checked,
        deviceId: selectedMicId(),
        preferredCodec: selectedCodec()
      });
      await refreshMicList(); // labels appear after permission grant
    } catch (e) {
      const msg = startErrorText(e);
      // The host is already streaming if only the microphone failed: end that,
      // or the next try is refused as busy.
      await session?.stop();
      setStatusText(msg);
      alert(msg);
      updateLocalButtons();
    }
  }

  async function stopLocal() {
    if (session) await session.stop();
    streamStatus = 'stopped';
    streamCodec = null;
    stopSpectrumRelay();
    if (role === 'popout') {
      // Unlock the Index bar — ownership only applies while streaming.
      post({ type: 'status', status: 'stopped' });
      post({ type: 'spectrum', data: null });
      setStatusText('Stopped');
    } else if (!remoteOwned) {
      clearFilterScopeSpectrum();
      setStatusText('Stopped');
    }
    updateLocalButtons();
  }

  function claimPopoutOwnership() {
    setPopoutOwned(true);
    post({ type: 'ownership', owned: true });
    post({ type: 'hello', role: 'popout' });
  }

  function releasePopoutOwnership() {
    setPopoutOwned(false);
    stopSpectrumRelay();
    if (heartbeatTimer) {
      clearInterval(heartbeatTimer);
      heartbeatTimer = null;
    }
    post({ type: 'ownership', owned: false });
    post({ type: 'popoutClosed' });
    post({ type: 'spectrum', data: null });
  }

  if (channel) {
    channel.onmessage = (ev) => {
      const msg = ev.data;
      if (!msg || typeof msg !== 'object') return;

      if (role === 'index') {
        if (msg.type === 'heartbeat') {
          lastHeartbeat = Date.now();
          const streaming = msg.status === 'streaming';
          if (streaming) {
            remoteOwned = true;
            setPopoutOwned(true);
            streamStatus = 'streaming';
            streamCodec = msg.codec || null;
            setStatusText(`In pop-out window (streaming${msg.codec ? ` · ${msg.codec}` : ''})`);
            attachRemoteSpectrum();
          } else if (remoteOwned) {
            // Popout still open but no longer streaming — free the main bar.
            clearRemoteOwnershipUi();
          }
          updateLocalButtons();
          return;
        }
        if (msg.type === 'hello' && msg.role === 'popout') {
          lastHeartbeat = Date.now();
          // Don't lock Start until the popout is actually streaming.
          setStatusText('In pop-out window');
          setPopoutHints(true);
          requestPopoutStatusDebounced();
          window.publishTxState?.();
          updateLocalButtons();
          return;
        }
        if (msg.type === 'ownership') {
          lastHeartbeat = Date.now();
          if (!msg.owned) {
            clearRemoteOwnershipUi();
            return;
          }
          setStatusText('In pop-out window');
          setPopoutHints(true);
          updateLocalButtons();
          return;
        }
        if (msg.type === 'popoutClosed') {
          clearRemoteOwnershipUi();
          return;
        }
        if (msg.type === 'status') {
          lastHeartbeat = Date.now();
          if (msg.status === 'streaming') {
            remoteOwned = true;
            setPopoutOwned(true);
            streamStatus = 'streaming';
            streamCodec = msg.codec || null;
            setStatusText(`In pop-out window (streaming${msg.codec ? ` · ${msg.codec}` : ''})`);
            attachRemoteSpectrum();
            updateLocalButtons();
            return;
          }
          // stopped / idle / disconnected from popout
          clearRemoteOwnershipUi();
          if (msg.status && msg.status !== 'idle')
            setStatusText(msg.status.charAt(0).toUpperCase() + msg.status.slice(1));
          return;
        }
        if (msg.type === 'levels') {
          setMeters(msg.rx || 0, msg.tx || 0);
          return;
        }
        if (msg.type === 'error') {
          setStatusText(msg.message || 'Audio error');
          return;
        }
        if (msg.type === 'muteState') {
          if (typeof msg.mic === 'boolean') setMicMuteUi(micMute, micMuteIcon, micMuteTip, msg.mic);
          if (typeof msg.rx === 'boolean') setRxMuteUi(rxMute, rxMuteIcon, rxMuteTip, msg.rx);
          return;
        }
        if (msg.type === 'gain') {
          setGainUi(msg.rx, msg.tx);
          return;
        }
        if (msg.type === 'spectrum') {
          if (!msg.data) {
            latestSpectrum = null;
            return;
          }
          latestSpectrum = {
            data: msg.data instanceof Uint8Array ? msg.data : new Uint8Array(msg.data),
            sampleRate: msg.sampleRate,
            fftSize: msg.fftSize
          };
          return;
        }
        if (msg.type === 'txState') {
          if (typeof msg.transmitting === 'boolean')
            window.applySharedTxState?.(msg.transmitting);
          return;
        }
        if (msg.type === 'requestTxState') {
          window.publishTxState?.();
          return;
        }
        return;
      }

      // popout role
      if (msg.type === 'txState') {
        if (typeof msg.transmitting === 'boolean' || typeof msg.txVfo === 'number')
          applyTxState(
            typeof msg.transmitting === 'boolean' ? msg.transmitting : transmitting,
            { txVfo: msg.txVfo }
          );
        return;
      }
      if (msg.type === 'setMute') {
        if (typeof msg.mic === 'boolean') {
          setMicMuteUi(micMute, micMuteIcon, micMuteTip, msg.mic);
          session?.setMicMuted(msg.mic);
        }
        if (typeof msg.rx === 'boolean') {
          setRxMuteUi(rxMute, rxMuteIcon, rxMuteTip, msg.rx);
          session?.setRxMuted(msg.rx);
        }
        return;
      }
      if (msg.type === 'setGain') {
        setGainUi(msg.rx, msg.tx);
        session?.setGain({ rx: msg.rx, tx: msg.tx });
        return;
      }
      if (msg.type === 'gain') {
        setGainUi(msg.rx, msg.tx);
        return;
      }
      if (msg.type === 'codecPref') {
        if (!codecSelect || streamStatus === 'streaming') return;
        applyingRemoteCodec = true;
        try {
          const next = msg.codec === 'pcm16' ? 'pcm16' : 'opus';
          if (next === 'opus' && !supportsWebCodecsOpus()) return;
          codecSelect.value = next;
          saveCodec(next);
        } finally {
          applyingRemoteCodec = false;
        }
        return;
      }
      if (msg.type === 'stop') {
        stopLocal();
        return;
      }
      if (msg.type === 'requestStatus') {
        post({ type: 'status', status: streamStatus, codec: streamCodec });
        post({
          type: 'muteState',
          mic: isTogglePressed(micMute),
          rx: isTogglePressed(rxMute)
        });
        const g = readGainUi();
        post({ type: 'gain', rx: g.rx, tx: g.tx });
        post({ type: 'codecPref', codec: selectedCodec() });
        post({ type: 'txState', transmitting, txVfo });
        post({ type: 'requestTxState' });
      }
    };
  }

  startBtn?.addEventListener('click', async () => {
    if (role === 'index' && remoteOwned && streamStatus === 'streaming') return;
    await startLocal();
  });

  stopBtn?.addEventListener('click', async () => {
    if (role === 'index' && remoteOwned && streamStatus === 'streaming') {
      post({ type: 'stop' });
      return;
    }
    await stopLocal();
  });

  micMute?.addEventListener('click', () => {
    const next = !isTogglePressed(micMute);
    setMicMuteUi(micMute, micMuteIcon, micMuteTip, next);
    if (role === 'index' && remoteOwned && streamStatus === 'streaming') {
      post({ type: 'setMute', mic: next });
      return;
    }
    session?.setMicMuted(next);
  });

  rxMute?.addEventListener('click', () => {
    const next = !isTogglePressed(rxMute);
    setRxMuteUi(rxMute, rxMuteIcon, rxMuteTip, next);
    if (role === 'index' && remoteOwned && streamStatus === 'streaming') {
      post({ type: 'setMute', rx: next });
      return;
    }
    session?.setRxMuted(next);
  });

  txBtn?.addEventListener('click', () => { toggleRemoteTx(); });

  micSelect?.addEventListener('change', () => {
    saveMicId(micSelect.value || '');
  });

  listenBox?.addEventListener('change', () => {
    saveListenOnly(listenBox.checked);
    updateLocalButtons();
  });
  // Home and the pop-out share the choice. Only other windows get this event.
  window.addEventListener('storage', (e) => {
    if (e.key !== LISTEN_STORAGE_KEY || !listenBox) return;
    listenBox.checked = getListenOnly();
    updateLocalButtons();
  });

  codecSelect?.addEventListener('change', () => {
    if (applyingRemoteCodec) return;
    const next = codecSelect.value === 'pcm16' ? 'pcm16' : 'opus';
    if (next === 'opus' && !supportsWebCodecsOpus()) {
      codecSelect.value = 'pcm16';
      return;
    }
    saveCodec(next);
    post({ type: 'codecPref', codec: next });
  });

  rxGainSlider?.addEventListener('input', onGainInput);
  txGainSlider?.addEventListener('input', onGainInput);

  levelsBtn?.addEventListener('click', () => {
    if (!levelsDialog) return;
    if (typeof levelsDialog.show === 'function') levelsDialog.show();
    else levelsDialog.setAttribute('open', '');
  });

  popoutBtn?.addEventListener('click', async () => {
    const wasStreaming = !!session?.running;
    if (wasStreaming) {
      // Close the Index WebSocket only — the host keeps PortAudio open for
      // a few seconds so the pop-out can reconnect without WASAPI teardown.
      await stopLocal();
    }
    const win = openPopoutWindow(!!wasStreaming);
    if (!win) {
      setStatusText('Pop-out blocked — allow pop-ups for this site');
      return;
    }
    lastHeartbeat = Date.now();
    setStatusText(wasStreaming ? 'Handing off to pop-out…' : 'In pop-out window');
    setPopoutHints(true);
    // Lock only once the popout reports streaming (or after autostart handoff).
    if (wasStreaming) {
      remoteOwned = true;
      setPopoutOwned(true);
      streamStatus = 'streaming';
      attachRemoteSpectrum();
    }
    updateLocalButtons();
  });

  closeBtn?.addEventListener('click', async () => {
    await stopLocal();
    releasePopoutOwnership();
    window.close();
  });

  if (role === 'popout') {
    claimPopoutOwnership();
    heartbeatTimer = setInterval(() => post({
      type: 'heartbeat',
      status: streamStatus,
      codec: streamCodec
    }), HEARTBEAT_MS);
    fetchTxState();
    txPollTimer = setInterval(fetchTxState, TX_POLL_MS);
    post({ type: 'requestTxState' });

    // Same TX toggle shortcut as Home (Settings → TX toggle key).
    // Capture phase so we beat focused buttons (Space would otherwise
    // activate the button and can double-toggle TX).
    document.addEventListener('keydown', (e) => {
      const configuredKey = window.ywcTxToggleKey;
      if (configuredKey == null || configuredKey === '' || e.ctrlKey || e.metaKey || e.altKey || e.repeat)
        return;
      if (isTxShortcutBlocked()) return;
      if (!txShortcutMatches(e, configuredKey)) return;

      e.preventDefault();
      e.stopPropagation();
      // Blur focused buttons so Space doesn't also synthesize a click.
      const active = document.activeElement;
      if (active && typeof active.blur === 'function' && active.tagName === 'BUTTON')
        active.blur();
      toggleRemoteTx();
    }, true);

    window.addEventListener('beforeunload', () => {
      try { session?.stop(); } catch { /* ignore */ }
      if (txPollTimer) clearInterval(txPollTimer);
      releasePopoutOwnership();
    });

    const params = new URLSearchParams(location.search);
    if (params.get('autostart') === '1') {
      // Start in the same turn as page script when possible (inherits
      // transient activation from the Index click that opened us).
      startLocal();
    }
  } else {
    if (remoteOwned) {
      setStatusText('In pop-out window');
      setPopoutHints(true);
      requestPopoutStatusDebounced();
      window.publishTxState?.();
    }
    staleTimer = setInterval(() => {
      if (!remoteOwned) return;
      if (Date.now() - lastHeartbeat > HEARTBEAT_STALE_MS) {
        clearRemoteOwnershipUi();
      }
    }, HEARTBEAT_MS);
  }

  if (stopBtn) stopBtn.disabled = true;
  setMicMuteUi(micMute, micMuteIcon, micMuteTip, false);
  setRxMuteUi(rxMute, rxMuteIcon, rxMuteTip, false);
  setTxButtonUi(txBtn, txTip, false);
  setTxVfoBadge(txVfoBadge, 0, false);
  initCodecSelect();
  if (listenBox) listenBox.checked = getListenOnly();
  updateLocalButtons();
  ensureRemoteAudioTooltips();
  refreshMicList();
  try {
    navigator.mediaDevices?.addEventListener?.('devicechange', () => refreshMicList());
  } catch { /* ignore */ }
}

/**
 * Index-page Remote Audio controls. Shown only when Settings has audio enabled.
 */
export async function initRemoteAudioUi() {
  const bar = document.getElementById('remoteAudioBar');
  if (!bar) return;
  // Idempotent: the Flex UI calls this at workspace ready and again if the
  // Remote Audio panel is first mounted later (Panels menu / layout switch).
  // bindRemoteAudioControls attaches listeners, so it must only run once.
  if (bar.dataset.ywcBound === '1') return;
  bar.dataset.ywcBound = '1';

  let enabled = false;
  let rxGain = 1;
  let txGain = 1;
  try {
    const res = await fetch('/api/audio/status');
    const data = await res.json();
    enabled = !!data.enabled;
    if (typeof data.rxGain === 'number') rxGain = data.rxGain;
    if (typeof data.txGain === 'number') txGain = data.txGain;
  } catch {
    enabled = false;
  }

  if (!enabled) {
    bar.style.display = 'none';
    return;
  }

  bar.style.display = '';
  bindRemoteAudioControls('index');
  const rx = document.getElementById('remoteAudioRxGain');
  const tx = document.getElementById('remoteAudioTxGain');
  const rxV = document.getElementById('remoteAudioRxGainVal');
  const txV = document.getElementById('remoteAudioTxGainVal');
  if (rx) rx.value = String(rxGain);
  if (tx) tx.value = String(txGain);
  if (rxV) rxV.textContent = Number(rxGain).toFixed(2);
  if (txV) txV.textContent = Number(txGain).toFixed(2);
}

/**
 * Pop-out window entry point (/RemoteAudio).
 */
export async function initRemoteAudioPopout() {
  const bar = document.getElementById('remoteAudioBar');
  if (!bar) return;

  let enabled = false;
  let rxGain = 1;
  let txGain = 1;
  try {
    const res = await fetch('/api/audio/status');
    const data = await res.json();
    enabled = !!data.enabled;
    if (typeof data.rxGain === 'number') rxGain = data.rxGain;
    if (typeof data.txGain === 'number') txGain = data.txGain;
  } catch {
    enabled = false;
  }

  if (!enabled) {
    const statusEl = document.getElementById('remoteAudioStatus');
    if (statusEl) statusEl.textContent = 'Remote audio is disabled in Settings';
    const startBtn = document.getElementById('remoteAudioStartBtn');
    if (startBtn) startBtn.disabled = true;
    return;
  }

  bindRemoteAudioControls('popout');
  const rx = document.getElementById('remoteAudioRxGain');
  const tx = document.getElementById('remoteAudioTxGain');
  const rxV = document.getElementById('remoteAudioRxGainVal');
  const txV = document.getElementById('remoteAudioTxGainVal');
  if (rx) rx.value = String(rxGain);
  if (tx) tx.value = String(txGain);
  if (rxV) rxV.textContent = Number(rxGain).toFixed(2);
  if (txV) txV.textContent = Number(txGain).toFixed(2);
}
