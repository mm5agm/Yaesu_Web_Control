// Reads wire-protocol messages from an SDR worker process.
//
// Mirror of Workers/Yaesu_Sdr_Worker/WireProtocol.cs (FrameWriter side).
// All multi-byte integers are big-endian; floats are IEEE 754 single-precision
// in network byte order.

using System.Buffers;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace Yaesu_Web_Control.Services.Sdr;

public enum WorkerMessageType : byte
{
    SpectrumFrame   = 0x01,
    StatusUpdate    = 0x02,
    ErrorReport     = 0x03,
    DeviceInfo      = 0x09,   // what the device is doing, as JSON (see ISdrDevice.DescribeState)
    ApplyResult     = 0x0B,   // whether the device took a setting
    SpectrumFrame16 = 0x0C,   // compact int16 LE tenths-of-dB spectrum frame
}

/// <summary>Tagged-union of all possible worker → main messages.</summary>
public abstract record WorkerMessage;
public sealed record SpectrumFrameMsg(ulong Sequence, long CentreHz, long SpanHz, float[] Bins) : WorkerMessage;
public sealed record SpectrumFrame16Msg(ulong Sequence, long CentreHz, long SpanHz, int BinCount, byte[] PackedBins, int ByteLength, bool Pooled = false) : WorkerMessage
{
    public void ReturnToPool()
    {
        if (Pooled) ArrayPool<byte>.Shared.Return(PackedBins);
    }
}
public sealed record StatusUpdateMsg(string Status) : WorkerMessage;
public sealed record ErrorReportMsg(string Error) : WorkerMessage;
public sealed record DeviceInfoMsg(string Json) : WorkerMessage;
public sealed record ApplyResultMsg(string Kind, string? Error) : WorkerMessage;

public sealed class FrameReader
{
    private readonly NetworkStream _stream;
    // Header is 4-byte length + 1-byte type.
    private readonly byte[] _header = new byte[5];
    private readonly byte[] _subHeader = new byte[28];
    private byte[] _payloadBuf = Array.Empty<byte>();

    public FrameReader(NetworkStream stream) => _stream = stream;

    /// <summary>
    /// Read the next message. Returns null on clean EOF (worker exited).
    /// Throws if framing is corrupted or cancellation fires.
    /// </summary>
    public async Task<WorkerMessage?> ReadAsync(CancellationToken ct)
    {
        // Header: length (4) + type (1)
        if (!await ReadExactlyAsync(_header, 5, ct).ConfigureAwait(false))
            return null;

        uint payloadLen = BinaryPrimitives.ReadUInt32BigEndian(_header.AsSpan(0, 4));
        var  type       = (WorkerMessageType)_header[4];

        if (payloadLen > 16 * 1024 * 1024)
            throw new InvalidDataException(
                $"Frame payload claims {payloadLen} bytes — likely corrupted wire protocol");

        if (type == WorkerMessageType.SpectrumFrame16)
            return await ReadSpectrumFrame16Async((int)payloadLen, ct).ConfigureAwait(false);

        int len = (int)payloadLen;
        if (_payloadBuf.Length < len) _payloadBuf = new byte[len];
        if (!await ReadExactlyAsync(_payloadBuf, len, ct).ConfigureAwait(false))
            throw new InvalidDataException("Truncated payload — connection lost mid-frame");

        return type switch
        {
            WorkerMessageType.SpectrumFrame => ParseSpectrumFrame(_payloadBuf.AsSpan(0, len)),
            WorkerMessageType.StatusUpdate  => new StatusUpdateMsg(Encoding.UTF8.GetString(_payloadBuf, 0, len)),
            WorkerMessageType.ErrorReport   => new ErrorReportMsg (Encoding.UTF8.GetString(_payloadBuf, 0, len)),
            WorkerMessageType.DeviceInfo    => new DeviceInfoMsg  (Encoding.UTF8.GetString(_payloadBuf, 0, len)),
            WorkerMessageType.ApplyResult   => ParseApplyResult   (Encoding.UTF8.GetString(_payloadBuf, 0, len)),
            _ => throw new InvalidDataException($"Unknown worker message type 0x{(byte)type:X2}"),
        };
    }

    internal static ApplyResultMsg ParseApplyResult(string s)
    {
        int bar = s.IndexOf('|');
        return new ApplyResultMsg(s[..bar], bar == s.Length - 1 ? null : s[(bar + 1)..]);
    }

    private async Task<SpectrumFrame16Msg> ReadSpectrumFrame16Async(int payloadLen, CancellationToken ct)
    {
        if (payloadLen < 28)
            throw new InvalidDataException("SpectrumFrame16 header truncated");
        if (!await ReadExactlyAsync(_subHeader, 28, ct).ConfigureAwait(false))
            throw new InvalidDataException("Truncated SpectrumFrame16 header");

        ulong sequence = BinaryPrimitives.ReadUInt64BigEndian(_subHeader.AsSpan(0, 8));
        long  centreHz = BinaryPrimitives.ReadInt64BigEndian (_subHeader.AsSpan(8, 8));
        long  spanHz   = BinaryPrimitives.ReadInt64BigEndian (_subHeader.AsSpan(16, 8));
        int   binCount = BinaryPrimitives.ReadInt32BigEndian (_subHeader.AsSpan(24, 4));
        int   byteLen  = binCount * 2;
        if (binCount < 0 || payloadLen != 28 + byteLen)
            throw new InvalidDataException(
                $"SpectrumFrame16: expected {28 + byteLen} bytes for {binCount} bins, got {payloadLen}");

        byte[] packed = ArrayPool<byte>.Shared.Rent(byteLen);
        try
        {
            if (byteLen > 0 && !await ReadExactlyAsync(packed, byteLen, ct).ConfigureAwait(false))
                throw new InvalidDataException("Truncated SpectrumFrame16 bins");
        }
        catch
        {
            ArrayPool<byte>.Shared.Return(packed);
            throw;
        }
        return new SpectrumFrame16Msg(sequence, centreHz, spanHz, binCount, packed, byteLen, Pooled: true);
    }

    private static SpectrumFrameMsg ParseSpectrumFrame(ReadOnlySpan<byte> payload)
    {
        // Layout: sequence(8) centreHz(8) spanHz(8) binCount(4) bins(binCount*4)
        if (payload.Length < 8 + 8 + 8 + 4)
            throw new InvalidDataException("Spectrum frame header truncated");
        int o = 0;
        ulong sequence = BinaryPrimitives.ReadUInt64BigEndian(payload.Slice(o, 8)); o += 8;
        long  centreHz = BinaryPrimitives.ReadInt64BigEndian (payload.Slice(o, 8)); o += 8;
        long  spanHz   = BinaryPrimitives.ReadInt64BigEndian (payload.Slice(o, 8)); o += 8;
        int   binCount = BinaryPrimitives.ReadInt32BigEndian (payload.Slice(o, 4)); o += 4;
        int expected   = o + binCount * 4;
        if (payload.Length != expected)
            throw new InvalidDataException(
                $"Spectrum frame: expected {expected} bytes for {binCount} bins, got {payload.Length}");
        var bins = new float[binCount];
        for (int i = 0; i < binCount; i++)
        {
            bins[i] = BinaryPrimitives.ReadSingleBigEndian(payload.Slice(o, 4));
            o += 4;
        }
        return new SpectrumFrameMsg(sequence, centreHz, spanHz, bins);
    }

    private async ValueTask<bool> ReadExactlyAsync(byte[] buffer, int count, CancellationToken ct)
    {
        int read = 0;
        while (read < count)
        {
            int n = await _stream.ReadAsync(buffer.AsMemory(read, count - read), ct).ConfigureAwait(false);
            if (n == 0) return false;  // EOF — clean close
            read += n;
        }
        return true;
    }
}
