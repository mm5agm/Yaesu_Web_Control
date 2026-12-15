using Yaesu_Web_Control.Services.Voice;

namespace YaesuWebControl.Tests;

/// <summary>The audio kept from just before a Voice Setup try starts.</summary>
public class AudioTailTests
{
    private static Queue<byte[]> Chunks(params int[] sizes) => new(sizes.Select(n => new byte[n]));

    [Fact]
    public void Ms_to_bytes_at_48k_16_bit_mono() =>
        Assert.Equal(14_400, AudioTail.BytesFor(150));

    [Fact]
    public void Keeps_whole_newest_chunks()
    {
        var q = Chunks(100, 100, 100);
        Assert.Equal(200, AudioTail.KeepLast(q, 200, out var partial, out _));
        Assert.Null(partial);
        Assert.Equal(2, q.Count);
    }

    [Fact]
    public void Cuts_a_chunk_part_way()
    {
        var q = Chunks(100, 100, 100);
        Assert.Equal(150, AudioTail.KeepLast(q, 150, out var partial, out var pos));
        Assert.NotNull(partial);
        Assert.Equal(50, pos);          // read the second half of the cut chunk
        Assert.Single(q);               // then the newest chunk
    }

    [Fact]
    public void Less_than_asked_keeps_it_all()
    {
        var q = Chunks(40, 40);
        Assert.Equal(80, AudioTail.KeepLast(q, 150, out var partial, out _));
        Assert.Null(partial);
        Assert.Equal(2, q.Count);
    }
}
