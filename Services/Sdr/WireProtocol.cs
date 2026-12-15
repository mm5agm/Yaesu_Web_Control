// Wire protocol between YWC main and an SDR worker.
//
// All multi-byte integers are big-endian. Floats are IEEE 754 single-precision
// in network byte order.
//
//   Framing
//   ───────
//   Every message starts with:
//     [4 bytes]  payloadLength (uint32, BE) — number of bytes in the payload
//                                              that follows, NOT including
//                                              the type byte
//     [1 byte]   messageType  (see MessageType enum)
//     [payloadLength bytes]  payload (varies by type)
//
//   Total bytes on wire = 4 + 1 + payloadLength.
//
//   The 4-byte length lets the reader pre-allocate, and lets us add new
//   message types without breaking the framing.
//
//   Messages: worker → main
//   ───────────────────────
//   SpectrumFrame (type 0x01)
//     [8 bytes]   sequence    (uint64) — frame counter, monotonically increasing
//     [8 bytes]   centreHz    (int64)  — centre frequency in Hz
//     [8 bytes]   spanHz      (int64)  — full visible span in Hz (the achieved IQ rate)
//     [4 bytes]   binCount    (int32)  — number of float bins that follow
//     [binCount × 4 bytes]  bins (float32 each, BE) — dBFS values
//
//   StatusUpdate (type 0x02)
//     [UTF-8 string]  status text  — e.g. "connecting", "streaming", "nodll"
//
//   ErrorReport (type 0x03)
//     [UTF-8 string]  error message — human-readable diagnostic
//
//   DeviceInfo (type 0x09)
//     [UTF-8 JSON]  what the device is doing (ISdrDevice.DescribeState)
//
//   Messages: main → worker
//   ───────────────────────
//   DspSettings (type 0x04)
//     [4 bytes]  gainLinear  (float32, BE) — pre-dB gain G (§4.1)
//     [4 bytes]  dbFloor     (float32, BE) — display clamp lower bound
//     [4 bytes]  dbCeiling   (float32, BE) — display clamp upper bound
//
//   ViewWindow (type 0x05)
//     [8 bytes]  centreHz    (int64, BE) — middle of the wanted picture
//     [8 bytes]  spanHz      (int64, BE) — its width
//     The worker crops its FFT to this window and streams only those bins,
//     so a span change inside the hardware's fixed rate is a message rather
//     than a respawn (see SpectrumZoom in core). A window the hardware
//     cannot cover is slid or clamped, and the frames say what was done.
//
//   GainSettings (type 0x06)
//     [int32] mode (GainMode)   [int32] grDb 20..59   [int32] lnaState 0..9      (all BE)
//
//   FftSettings (type 0x07)
//     [int32] window (SpectrumWindowKind)   [int32] averageMs 0..5000             (BE)
//
//   SpurSettings (type 0x08)
//     [uint16 BE] sdrProfileCount   sdrProfileCount x ([uint16 BE] utf8Len, utf8 profileId)
//     [uint16 BE] lineCount         lineCount x ([int64] Hz at SDR input, [byte] SpurKind)
//
//   CorrectionSettings (type 0x0A)
//     [byte] dcEnable   [byte] iqEnable   [byte] dcCal 0..3
//
//   Sample-rate / FFT-size changes still go via worker respawn; only the
//   live spectrum-rendering knobs and the view window travel through this
//   control channel so slider drag and zoom are smooth.

using System.Buffers.Binary;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Yaesu_Web_Control.Services.Sdr;

public enum MessageType : byte
{
    SpectrumFrame = 0x01,
    StatusUpdate  = 0x02,
    ErrorReport   = 0x03,
    DspSettings   = 0x04,
    ViewWindow    = 0x05,
    GainSettings  = 0x06,
    FftSettings   = 0x07,
    SpurSettings  = 0x08,
    DeviceInfo    = 0x09,   // worker -> main: what the device is doing, JSON
    CorrectionSettings = 0x0A,   // main -> worker: DC offset / IQ imbalance correction
    ApplyResult   = 0x0B,   // worker -> main: "gain|" or "correction|" followed by the refusal, if any
    SpectrumFrame16 = 0x0C, // worker -> main: compact int16 LE tenths-of-dB spectrum frame
}

public readonly record struct FftSettingsPayload(int Window, int AverageMs)
{
    public const int MaxAverageMs = 5000;

    /// <summary>Hann, 100 ms.</summary>
    public static readonly FftSettingsPayload Default = new(0, 100);

    public bool IsValid => Window is >= 0 and <= 2 && AverageMs is >= 0 and <= MaxAverageMs;
}

/// <summary>Guard: fixed gain raised on ADC overload. Fixed: never moves. Agc: API AGC.</summary>
public enum GainMode { Guard = 0, Fixed = 1, Agc = 2 }

public readonly record struct GainSettingsPayload(GainMode Mode, int GrDb, int LnaState)
{
    public const int MinGrDb = 20, MaxGrDb = 59;   // sdrplay_api_NORMAL_MIN_GR .. 59
    public const int MaxLnaState = 9;              // RSP1A/1B; other models have fewer, the API then refuses

    /// <summary>Guard mode, 40 dB gain reduction, LNA state 0.</summary>
    public static readonly GainSettingsPayload Default = new(GainMode.Guard, 40, 0);

    public bool IsValid =>
        Enum.IsDefined(Mode) && GrDb is >= MinGrDb and <= MaxGrDb && LnaState is >= 0 and <= MaxLnaState;
}

/// <summary>SDRplay API DC / IQ correction. The API does not document what dcCal 0-2 do.</summary>
public readonly record struct CorrectionSettingsPayload(bool DcEnable, bool IqEnable, int DcCal)
{
    public const int MaxDcCal = 3;

    /// <summary>The API's own defaults.</summary>
    public static readonly CorrectionSettingsPayload Default = new(true, true, 3);

    public bool IsValid => DcCal is >= 0 and <= MaxDcCal;
}

/// <summary>
/// Payload of a DspSettings message. Used by both ends of the protocol —
/// FrameWriter on main writes it, ControlReader on the worker reads it.
/// </summary>
public readonly record struct DspSettingsPayload(float GainLinear, float DbFloor, float DbCeiling);

public sealed record SpurSettingsPayload(string[] SdrProfileIds, SpurModel.RfLine[] Lines);

/// <summary>Payload of a ViewWindow message: the slice of the stream to send.</summary>
public readonly record struct ViewWindowPayload(long CentreHz, long SpanHz);

/// <summary>
/// Frame writer for the worker side. Encapsulates the length-prefix framing
/// and big-endian field layout so worker code can just call high-level
/// methods like <see cref="WriteSpectrumAsync"/>.
/// </summary>
public sealed class FrameWriter
{
    /// <summary>
    /// Quantises a dB bin to signed int16 tenths of a dB with safe handling of
    /// non-finite values (NaN / -Inf map to short.MinValue, +Inf to short.MaxValue).
    /// </summary>
    public static short QuantizeDbToTenths(float db)
    {
        if (float.IsNaN(db) || float.IsNegativeInfinity(db)) return short.MinValue;
        if (float.IsPositiveInfinity(db)) return short.MaxValue;
        float scaled = MathF.Round(db * 10f);
        if (scaled <= short.MinValue) return short.MinValue;
        if (scaled >= short.MaxValue) return short.MaxValue;
        return (short)scaled;
    }

    private readonly NetworkStream _stream;
    // Reusable buffer for spectrum frames (resized only when bin count grows;
    // accessed exclusively under _gate so zero per-frame LOH allocations occur).
    private byte[] _spectrumBuf = Array.Empty<byte>();

    // Several senders share the stream; serialise writes to keep the framing.
    private readonly SemaphoreSlim _gate = new(1, 1);

    public FrameWriter(NetworkStream stream) => _stream = stream;

    private async Task SendAsync(byte[] buf, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try { await _stream.WriteAsync(buf.AsMemory(), ct).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    public async Task WriteSpectrumAsync(
        ulong sequence, long centreHz, long spanHz, float[] bins, CancellationToken ct)
    {
        // Payload layout: 8 + 8 + 8 + 4 + binCount*4
        int payloadLen = 8 + 8 + 8 + 4 + bins.Length * 4;
        int totalLen = 5 + payloadLen;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_spectrumBuf.Length < totalLen) _spectrumBuf = new byte[totalLen];
            var buf = _spectrumBuf;
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), (uint)payloadLen);
            buf[4] = (byte)MessageType.SpectrumFrame;
            int o = 5;
            BinaryPrimitives.WriteUInt64BigEndian(buf.AsSpan(o, 8), sequence); o += 8;
            BinaryPrimitives.WriteInt64BigEndian (buf.AsSpan(o, 8), centreHz); o += 8;
            BinaryPrimitives.WriteInt64BigEndian (buf.AsSpan(o, 8), spanHz);   o += 8;
            BinaryPrimitives.WriteInt32BigEndian (buf.AsSpan(o, 4), bins.Length); o += 4;
            for (int i = 0; i < bins.Length; i++)
            {
                BinaryPrimitives.WriteSingleBigEndian(buf.AsSpan(o, 4), bins[i]);
                o += 4;
            }
            await _stream.WriteAsync(buf.AsMemory(0, totalLen), ct).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    /// <summary>
    /// Compact spectrum frame: int16 LE tenths of a dB (half the IPC size of float32,
    /// matching SignalR/WebSocket wire precision and avoiding per-frame LOH allocations).
    /// </summary>
    public async Task WriteSpectrum16Async(
        ulong sequence, long centreHz, long spanHz, ReadOnlyMemory<short> binsTenthsDb, CancellationToken ct)
    {
        int binCount = binsTenthsDb.Length;
        int payloadLen = 8 + 8 + 8 + 4 + binCount * 2;
        int totalLen = 5 + payloadLen;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_spectrumBuf.Length < totalLen) _spectrumBuf = new byte[totalLen];
            var buf = _spectrumBuf;
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), (uint)payloadLen);
            buf[4] = (byte)MessageType.SpectrumFrame16;
            int o = 5;
            BinaryPrimitives.WriteUInt64BigEndian(buf.AsSpan(o, 8), sequence); o += 8;
            BinaryPrimitives.WriteInt64BigEndian (buf.AsSpan(o, 8), centreHz); o += 8;
            BinaryPrimitives.WriteInt64BigEndian (buf.AsSpan(o, 8), spanHz);   o += 8;
            BinaryPrimitives.WriteInt32BigEndian (buf.AsSpan(o, 4), binCount); o += 4;
            var src = binsTenthsDb.Span;
            if (BitConverter.IsLittleEndian)
            {
                MemoryMarshal.AsBytes(src).CopyTo(buf.AsSpan(o, binCount * 2));
            }
            else
            {
                for (int i = 0; i < binCount; i++)
                {
                    BinaryPrimitives.WriteInt16LittleEndian(buf.AsSpan(o, 2), src[i]);
                    o += 2;
                }
            }
            await _stream.WriteAsync(buf.AsMemory(0, totalLen), ct).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public Task WriteStatusAsync(string status, CancellationToken ct) =>
        WriteStringMessageAsync(MessageType.StatusUpdate, status, ct);

    public Task WriteErrorAsync(string error, CancellationToken ct) =>
        WriteStringMessageAsync(MessageType.ErrorReport, error, ct);

    /// <summary>Main → worker: live DSP knob update. Three floats, 12-byte payload.</summary>
    public async Task WriteDspSettingsAsync(DspSettingsPayload settings, CancellationToken ct)
    {
        const int payloadLen = 12;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), payloadLen);
        buf[4] = (byte)MessageType.DspSettings;
        BinaryPrimitives.WriteSingleBigEndian(buf.AsSpan(5,  4), settings.GainLinear);
        BinaryPrimitives.WriteSingleBigEndian(buf.AsSpan(9,  4), settings.DbFloor);
        BinaryPrimitives.WriteSingleBigEndian(buf.AsSpan(13, 4), settings.DbCeiling);
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    /// <summary>Main → worker: crop the spectrum to this window. Two int64s, 16-byte payload.</summary>
    public async Task WriteViewWindowAsync(ViewWindowPayload view, CancellationToken ct)
    {
        const int payloadLen = 16;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), payloadLen);
        buf[4] = (byte)MessageType.ViewWindow;
        BinaryPrimitives.WriteInt64BigEndian(buf.AsSpan(5,  8), view.CentreHz);
        BinaryPrimitives.WriteInt64BigEndian(buf.AsSpan(13, 8), view.SpanHz);
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    public async Task WriteGainSettingsAsync(GainSettingsPayload gain, CancellationToken ct)
    {
        const int payloadLen = 12;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), payloadLen);
        buf[4] = (byte)MessageType.GainSettings;
        BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(5,  4), (int)gain.Mode);
        BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(9,  4), gain.GrDb);
        BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(13, 4), gain.LnaState);
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    public async Task WriteCorrectionSettingsAsync(CorrectionSettingsPayload c, CancellationToken ct)
    {
        const int payloadLen = 3;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), payloadLen);
        buf[4] = (byte)MessageType.CorrectionSettings;
        buf[5] = c.DcEnable ? (byte)1 : (byte)0;
        buf[6] = c.IqEnable ? (byte)1 : (byte)0;
        buf[7] = (byte)c.DcCal;
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    public async Task WriteFftSettingsAsync(FftSettingsPayload fft, CancellationToken ct)
    {
        const int payloadLen = 8;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), payloadLen);
        buf[4] = (byte)MessageType.FftSettings;
        BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(5, 4), fft.Window);
        BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(9, 4), fft.AverageMs);
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    public async Task WriteSpurSettingsAsync(SpurSettingsPayload s, CancellationToken ct)
    {
        var ids = s.SdrProfileIds ?? Array.Empty<string>();
        var idBytes = new byte[ids.Length][];
        int idsPayloadLen = 2;
        for (int i = 0; i < ids.Length; i++)
        {
            idBytes[i] = Encoding.UTF8.GetBytes(ids[i] ?? string.Empty);
            idsPayloadLen += 2 + idBytes[i].Length;
        }
        int payloadLen = idsPayloadLen + 2 + s.Lines.Length * 9;
        var buf = new byte[5 + payloadLen];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), (uint)payloadLen);
        buf[4] = (byte)MessageType.SpurSettings;
        int o = 5;
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), (ushort)ids.Length); o += 2;
        for (int i = 0; i < idBytes.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), (ushort)idBytes[i].Length); o += 2;
            idBytes[i].CopyTo(buf, o); o += idBytes[i].Length;
        }
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(o, 2), (ushort)s.Lines.Length); o += 2;
        foreach (var l in s.Lines)
        {
            BinaryPrimitives.WriteInt64BigEndian(buf.AsSpan(o, 8), l.Hz); o += 8;
            buf[o++] = (byte)l.Kind;
        }
        await SendAsync(buf, ct).ConfigureAwait(false);
    }

    private Task WriteStringMessageAsync(MessageType type, string text, CancellationToken ct)
    {
        byte[] payload = Encoding.UTF8.GetBytes(text);
        var buf = new byte[5 + payload.Length];
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0, 4), (uint)payload.Length);
        buf[4] = (byte)type;
        payload.CopyTo(buf, 5);
        return SendAsync(buf, ct);
    }

    public Task WriteDeviceInfoAsync(string json, CancellationToken ct) =>
        WriteStringMessageAsync(MessageType.DeviceInfo, json, ct);

    public Task WriteApplyResultAsync(string kind, string? error, CancellationToken ct) =>
        WriteStringMessageAsync(MessageType.ApplyResult, kind + "|" + error, ct);
}

/// <summary>
/// Worker-side reader for main → worker control messages. Keeps reading
/// frames on a background task; raises <see cref="DspSettingsReceived"/>
/// each time a DspSettings message arrives. Unknown message types are
/// skipped (their length prefix lets us advance past them safely so we
/// stay forwards-compatible with future control messages).
/// </summary>
public sealed class ControlReader
{
    private readonly NetworkStream _stream;
    private readonly byte[]        _hdr = new byte[5];

    public ControlReader(NetworkStream stream) => _stream = stream;

    public event Action<DspSettingsPayload>? DspSettingsReceived;
    public event Action<ViewWindowPayload>?  ViewWindowReceived;
    public event Action<GainSettingsPayload>? GainSettingsReceived;
    public event Action<FftSettingsPayload>?  FftSettingsReceived;
    public event Action<CorrectionSettingsPayload>? CorrectionSettingsReceived;
    public event Action<SpurSettingsPayload>? SpurSettingsReceived;

    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (!await ReadExactAsync(_hdr, ct).ConfigureAwait(false)) return;
            int payloadLen = (int)BinaryPrimitives.ReadUInt32BigEndian(_hdr.AsSpan(0, 4));
            var type = (MessageType)_hdr[4];

            var payload = new byte[payloadLen];
            if (payloadLen > 0 && !await ReadExactAsync(payload, ct).ConfigureAwait(false)) return;

            if (type == MessageType.DspSettings && payloadLen == 12)
            {
                var s = new DspSettingsPayload(
                    GainLinear: BinaryPrimitives.ReadSingleBigEndian(payload.AsSpan(0, 4)),
                    DbFloor:    BinaryPrimitives.ReadSingleBigEndian(payload.AsSpan(4, 4)),
                    DbCeiling:  BinaryPrimitives.ReadSingleBigEndian(payload.AsSpan(8, 4)));
                DspSettingsReceived?.Invoke(s);
            }
            else if (type == MessageType.ViewWindow && payloadLen == 16)
            {
                var v = new ViewWindowPayload(
                    CentreHz: BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(0, 8)),
                    SpanHz:   BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(8, 8)));
                ViewWindowReceived?.Invoke(v);
            }
            else if (type == MessageType.GainSettings && payloadLen == 12)
            {
                var g = new GainSettingsPayload(
                    Mode:     (GainMode)BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(0, 4)),
                    GrDb:     BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(4, 4)),
                    LnaState: BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(8, 4)));
                // Drop values the receiver would refuse.
                if (g.IsValid) GainSettingsReceived?.Invoke(g);
            }
            else if (type == MessageType.CorrectionSettings && payloadLen == 3)
            {
                var c = new CorrectionSettingsPayload(payload[0] != 0, payload[1] != 0, payload[2]);
                if (c.IsValid) CorrectionSettingsReceived?.Invoke(c);
            }
            else if (type == MessageType.FftSettings && payloadLen == 8)
            {
                var f = new FftSettingsPayload(
                    Window:    BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(0, 4)),
                    AverageMs: BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(4, 4)));
                if (f.IsValid) FftSettingsReceived?.Invoke(f);
            }
            else if (type == MessageType.SpurSettings && payloadLen >= 4)
            {
                int o = 0;
                int idCount = BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(o, 2)); o += 2;
                var ids = new string[idCount];
                bool ok = true;
                for (int i = 0; i < idCount; i++)
                {
                    if (o + 2 > payloadLen) { ok = false; break; }
                    int len = BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(o, 2)); o += 2;
                    if (o + len > payloadLen) { ok = false; break; }
                    ids[i] = Encoding.UTF8.GetString(payload, o, len); o += len;
                }
                if (ok && o + 2 <= payloadLen)
                {
                    int n = BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(o, 2)); o += 2;
                    if (o + n * 9 == payloadLen)
                    {
                        var lines = new SpurModel.RfLine[n];
                        for (int i = 0; i < n; i++)
                        {
                            lines[i] = new SpurModel.RfLine(
                                BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(o, 8)),
                                (RadioWebControl.Core.Services.Spectrum.SpurKind)payload[o + 8]);
                            o += 9;
                        }
                        SpurSettingsReceived?.Invoke(new SpurSettingsPayload(ids, lines));
                    }
                }
            }
            // Unknown types are silently dropped — the length prefix means we
            // already consumed the right number of payload bytes.
        }
    }

    private async Task<bool> ReadExactAsync(byte[] buf, CancellationToken ct)
    {
        int got = 0;
        while (got < buf.Length)
        {
            int n = await _stream.ReadAsync(buf.AsMemory(got), ct).ConfigureAwait(false);
            if (n == 0) return false;   // peer closed
            got += n;
        }
        return true;
    }
}
