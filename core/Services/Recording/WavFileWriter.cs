using System.Buffers.Binary;

namespace RadioWebControl.Core.Services.Recording;

/// <summary>
/// Writes mono 16-bit PCM to a .wav file. The header's sizes are put right
/// every few seconds as well as at the end, so a recording cut short by a
/// crash or a power cut still plays up to the last few seconds.
/// </summary>
public sealed class WavFileWriter : IDisposable
{
    public const int HeaderBytes = 44;
    private static readonly TimeSpan PatchEvery = TimeSpan.FromSeconds(5);

    private readonly FileStream _file;
    private readonly byte[] _buffer = new byte[8192];
    private long _dataBytes;
    private long _bytesAtLastPatch;
    private bool _disposed;

    public int SampleRate { get; }
    public long Samples => _dataBytes / 2;
    public TimeSpan Duration => TimeSpan.FromSeconds((double)Samples / SampleRate);

    public WavFileWriter(string path, int sampleRate)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        SampleRate = sampleRate;
        _file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read);
        var header = new byte[HeaderBytes];
        FillHeader(header, sampleRate, 0);
        _file.Write(header);
    }

    /// <summary>The 44-byte RIFF header for mono 16-bit PCM with dataBytes of samples.</summary>
    public static void FillHeader(Span<byte> h, int sampleRate, long dataBytes)
    {
        var data = (uint)Math.Min(dataBytes, uint.MaxValue - 36);
        "RIFF"u8.CopyTo(h);
        BinaryPrimitives.WriteUInt32LittleEndian(h[4..], 36 + data);
        "WAVE"u8.CopyTo(h[8..]);
        "fmt "u8.CopyTo(h[12..]);
        BinaryPrimitives.WriteUInt32LittleEndian(h[16..], 16);          // fmt chunk size
        BinaryPrimitives.WriteUInt16LittleEndian(h[20..], 1);           // PCM
        BinaryPrimitives.WriteUInt16LittleEndian(h[22..], 1);           // mono
        BinaryPrimitives.WriteUInt32LittleEndian(h[24..], (uint)sampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(h[28..], (uint)sampleRate * 2);
        BinaryPrimitives.WriteUInt16LittleEndian(h[32..], 2);           // block align
        BinaryPrimitives.WriteUInt16LittleEndian(h[34..], 16);          // bits
        "data"u8.CopyTo(h[36..]);
        BinaryPrimitives.WriteUInt32LittleEndian(h[40..], data);
    }

    /// <summary>Appends samples (-1 to +1; anything louder is clipped).</summary>
    public void Write(ReadOnlySpan<float> samples)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (samples.Length > 0)
        {
            var n = Math.Min(samples.Length, _buffer.Length / 2);
            for (var i = 0; i < n; i++)
            {
                var v = samples[i];
                var s = v >= 1f ? short.MaxValue : v <= -1f ? short.MinValue : (short)MathF.Round(v * 32767f);
                BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(i * 2), s);
            }
            _file.Write(_buffer, 0, n * 2);
            _dataBytes += n * 2;
            samples = samples[n..];
        }
        if (_dataBytes - _bytesAtLastPatch >= (long)(PatchEvery.TotalSeconds * SampleRate * 2))
            PatchHeader();
    }

    private void PatchHeader()
    {
        Span<byte> h = stackalloc byte[HeaderBytes];
        FillHeader(h, SampleRate, _dataBytes);
        var at = _file.Position;
        _file.Position = 0;
        _file.Write(h);
        _file.Position = at;
        _file.Flush(flushToDisk: false);
        _bytesAtLastPatch = _dataBytes;
    }

    public void Dispose()
    {
        if (_disposed) return;
        try { PatchHeader(); }
        finally
        {
            _disposed = true;
            _file.Dispose();
        }
    }

    /// <summary>The length of a file this class wrote, from its size (no need to trust the header).</summary>
    public static TimeSpan DurationOf(long fileBytes, int sampleRate) =>
        fileBytes <= HeaderBytes || sampleRate <= 0 ? TimeSpan.Zero : TimeSpan.FromSeconds((fileBytes - HeaderBytes) / 2.0 / sampleRate);
}
