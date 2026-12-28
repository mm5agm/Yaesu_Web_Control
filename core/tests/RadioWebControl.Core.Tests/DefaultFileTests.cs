using RadioWebControl.Core.Services;

namespace RadioWebControl.Core.Tests;

public sealed class DefaultFileTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("rwc-default-file-").FullName;
    private string Source => Path.Combine(_dir, "default.json");
    private string TargetIn(string folder) => Path.Combine(_dir, folder, "labels.json");

    public DefaultFileTests() => File.WriteAllText(Source, new string('x', 50_000));
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Ensure_LeavesAFileThatIsThere()
    {
        var target = TargetIn("own");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, "mine");

        DefaultFile.Ensure(Source, target);

        Assert.Equal("mine", File.ReadAllText(target));
    }

    [Fact]
    public void Ensure_ManyAtOnce_AllFindTheWholeFile()
    {
        for (var round = 0; round < 20; round++)
        {
            var target = TargetIn($"round{round}");
            using var gate = new Barrier(8);
            var lengths = new long[8];
            var errors = new Exception?[8];
            var threads = Enumerable.Range(0, 8).Select(i => new Thread(() =>
            {
                gate.SignalAndWait();
                try { DefaultFile.Ensure(Source, target); lengths[i] = File.ReadAllText(target).Length; }
                catch (Exception ex) { errors[i] = ex; }
            })).ToList();
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());

            Assert.All(errors, Assert.Null);
            Assert.All(lengths, n => Assert.Equal(50_000, n));
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(target)!));
        }
    }
}
