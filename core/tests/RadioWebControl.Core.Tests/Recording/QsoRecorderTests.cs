using System.Buffers.Binary;
using RadioWebControl.Core.Services.Recording;

namespace RadioWebControl.Core.Tests.Recording;

public sealed class QsoRecorderTests : IDisposable
{
    private const int Rate = 8000;
    private static readonly DateTime T0 = new(2026, 12, 3, 14, 32, 5, DateTimeKind.Utc);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-rec-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (DirectoryNotFoundException) { }
    }

    [Fact]
    public void A_wav_file_has_a_correct_header_and_clipped_samples()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "t.wav");
        using (var w = new WavFileWriter(path, Rate))
        {
            w.Write(new[] { 0f, 0.5f, -0.5f, 2f, -2f });
            Assert.Equal(5, w.Samples);
        }
        var b = File.ReadAllBytes(path);
        Assert.Equal(44 + 10, b.Length);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(b, 0, 4));
        Assert.Equal(36u + 10, BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(4)));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(b, 8, 4));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(20)));    // PCM
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(22)));    // mono
        Assert.Equal((uint)Rate, BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(24)));
        Assert.Equal(16, BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(34)));
        Assert.Equal(10u, BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(40)));
        short S(int i) => BinaryPrimitives.ReadInt16LittleEndian(b.AsSpan(44 + i * 2));
        Assert.Equal(0, S(0));
        Assert.Equal(16384, S(1));
        Assert.Equal(-16384, S(2));
        Assert.Equal(short.MaxValue, S(3));
        Assert.Equal(short.MinValue, S(4));
    }

    [Fact]
    public void The_header_is_put_right_while_recording_so_a_crash_leaves_a_playable_file()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "crash.wav");
        var w = new WavFileWriter(path, Rate);
        w.Write(new float[Rate * 6]);   // past the 5 s patch point
        using (var read = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            var h = new byte[44];
            read.ReadExactly(h);
            Assert.Equal((uint)(Rate * 6 * 2), BinaryPrimitives.ReadUInt32LittleEndian(h.AsSpan(40)));
        }
        w.Dispose();
    }

    [Theory]
    [InlineData(14_074_000, "USB", "G4ABC", "2026-12-03_143205Z_14.074MHz_USB_G4ABC.wav")]
    [InlineData(7_155_500, "LSB", null, "2026-12-03_143205Z_7.1555MHz_LSB.wav")]
    [InlineData(0, "", "", "2026-12-03_143205Z.wav")]
    [InlineData(144_300_000, "FM", "ea8/g4abc", "2026-12-03_143205Z_144.300MHz_FM_EA8-G4ABC.wav")]
    [InlineData(3_700_000, "DATA-U", "../../x", "2026-12-03_143205Z_3.700MHz_DATA-U_X.wav")]
    public void Names_say_when_where_and_what(long hz, string? mode, string? call, string expected)
    {
        var name = RecordingLibrary.NameFor(T0, hz, mode, call);
        Assert.Equal(expected, name);
        Assert.True(RecordingLibrary.IsSafeName(name));
    }

    [Theory]
    [InlineData("2026-12-03_143205Z.wav", true)]
    [InlineData("../secret.wav", false)]
    [InlineData("..\\secret.wav", false)]
    [InlineData("a..b.wav", false)]
    [InlineData("C:\\x.wav", false)]
    [InlineData("x.exe", false)]
    [InlineData(".hidden.wav", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_plain_wav_names_are_safe(string? name, bool safe) => Assert.Equal(safe, RecordingLibrary.IsSafeName(name));

    [Fact]
    public void Records_lists_and_deletes()
    {
        var lib = new RecordingLibrary(_dir, Rate);
        var rec = new QsoRecorder(lib, Rate, utcNow: () => T0);
        Assert.False(rec.Status().Recording);
        var name = rec.Start(14_074_000, "USB");
        Assert.Equal(name, rec.Start(1, "x"));   // already running: same file
        rec.Push(Enumerable.Repeat(0.5f, Rate).ToArray());
        var s = rec.Status();
        Assert.True(s.Recording);
        Assert.Equal(1.0, s.Seconds);
        Assert.Equal(-6.0, s.LevelDb, 0);
        Assert.Equal(QsoRecorder.SilentDb, rec.Status().LevelDb);   // the peak is reset by each read

        var file = rec.Stop()!;
        Assert.Equal(name, file.Name);
        Assert.Equal(1.0, file.Seconds);
        Assert.Null(rec.Stop());
        rec.Push(new float[100]);   // ignored when stopped

        var second = rec.Start(14_074_000, "USB");
        rec.Stop();
        Assert.EndsWith("_take2.wav", second);   // same second, new file
        Assert.Equal(2, lib.List().Count);
        Assert.True(lib.Delete(name));
        Assert.False(lib.Delete(name));
        Assert.False(lib.Delete("../" + second));
        Assert.Single(lib.List());
    }

    [Fact]
    public async Task Stops_by_itself_at_the_longest_length()
    {
        var lib = new RecordingLibrary(_dir, Rate);
        var rec = new QsoRecorder(lib, Rate, maxLength: TimeSpan.FromSeconds(1), utcNow: () => T0);
        var stopped = new TaskCompletionSource<string>();
        rec.StoppedByItself += r => stopped.TrySetResult(r);
        rec.Start(0, null);
        rec.Push(new float[Rate * 3]);
        Assert.Equal("max-length", await stopped.Task.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.False(rec.IsRecording);
        Assert.Equal(1.0, lib.List().Single().Seconds);
    }

    [Fact]
    public void Old_recordings_are_deleted_to_keep_the_folder_small_but_never_the_one_being_written()
    {
        var lib = new RecordingLibrary(_dir, Rate);
        Directory.CreateDirectory(_dir);
        for (var i = 0; i < 4; i++)
        {
            var p = Path.Combine(_dir, $"old{i}.wav");
            File.WriteAllBytes(p, new byte[1044]);
            File.SetCreationTimeUtc(p, T0.AddDays(-10 + i));
        }
        var gone = lib.Prune(2100, except: Path.Combine(_dir, "old0.wav"));
        Assert.Equal(new[] { "old1.wav", "old2.wav" }, gone);
        Assert.Equal(new[] { "old3.wav", "old0.wav" }, lib.List().Select(f => f.Name));
    }

    [Fact]
    public void Paths_never_leave_the_folder()
    {
        var lib = new RecordingLibrary(_dir, Rate);
        Assert.Null(lib.PathFor("../x.wav"));
        Assert.Null(lib.PathFor("sub/x.wav"));
        Assert.Equal(Path.Combine(Path.GetFullPath(_dir), "x.wav"), lib.PathFor("x.wav"));
    }
}
