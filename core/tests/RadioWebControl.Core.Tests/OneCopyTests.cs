using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RadioWebControl.Core.Services.TxSafety;

namespace RadioWebControl.Core.Tests
{
    /// <summary>Only one copy of YWC or IWC runs at a time, whichever radio each is for.</summary>
    public sealed class OneCopyTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "OneCopyTests", Guid.NewGuid().ToString("N"));
        private readonly string _lock = "MM5AGM_Test_" + Guid.NewGuid().ToString("N");
        private readonly OneCopyFiles _files;

        public OneCopyTests() => _files = new OneCopyFiles(_folder, simulated: false);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); } catch (IOException) { }
        }

        private static CopyInfo Copy(string app, string? rig = null, int pid = 1) => new(app, rig, pid, "x", DateTime.UtcNow, "");

        [Fact]
        public void ASecondCopyIsRefusedUntilTheFirstGoes()
        {
            var me = CopyInfo.ThisProcess("Yaesu Web Control");
            var first = OneCopy.TryTake(new[] { _lock }, _files, me);
            Assert.NotNull(first);
            Assert.Null(OneCopy.TryTake(new[] { _lock }, _files, me));
            first!.Dispose();
            using var next = OneCopy.TryTake(new[] { _lock }, _files, me);
            Assert.NotNull(next);
        }

        [Fact]
        public void AnyOneOfTheLocksIsEnoughToRefuse_andNoneIsKept()
        {
            var me = CopyInfo.ThisProcess("Yaesu Web Control");
            using var old = OneCopy.TryTake(new[] { _lock + "old" }, _files, me);
            Assert.Null(OneCopy.TryTake(new[] { _lock, _lock + "old" }, _files, me));
            using var free = OneCopy.TryTake(new[] { _lock }, _files, me);
            Assert.NotNull(free);
        }

        [Fact]
        public void BothAppsAndTheirOlderVersionsShareTheLocks()
        {
            var locks = OneCopy.LocksFor(simulated: false);
            Assert.Contains(@"Global\Yaesu_Web_Control_SingleInstance", locks);
            Assert.Contains(@"Global\Icom_Web_Control_SingleInstance", locks);
            Assert.Empty(locks.Intersect(OneCopy.LocksFor(simulated: true)));
        }

        [Fact]
        public void TheRunningCopySaysWhatItIsAndWhereItsPagesAre()
        {
            var me = CopyInfo.ThisProcess("Icom Web Control") with { Rig = "IC-7100" };
            var copy = OneCopy.TryTake(new[] { _lock }, _files, me)!;
            copy.SetUrl("http://localhost:8080");
            var seen = _files.Running();
            Assert.Equal("Icom Web Control (IC-7100)", seen?.Title);
            Assert.Equal("http://localhost:8080", seen?.Url);
            copy.Dispose();
            Assert.Null(_files.Running());
        }

        [Fact]
        public void AnotherProgramWithTheSameNumberIsNotTakenForACopyThatDied()
        {
            var me = CopyInfo.ThisProcess("Icom Web Control");
            using var copy = OneCopy.TryTake(new[] { _lock }, _files, me with { StartedUtc = me.StartedUtc.AddHours(-1) });
            Assert.Null(_files.Running());
        }

        [Fact]
        public void ADamagedDetailsFileIsNobody()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, "Running copy.json"), "{ half");
            Assert.Null(_files.Running());
        }

        [Fact]
        public void ACopyThatDoesNotAnswerIsAskedAndThenEnded()
        {
            // A harmless program of our own that takes no notice of the request.
            var start = OperatingSystem.IsWindows()
                ? new ProcessStartInfo("ping", "-n 60 127.0.0.1") : new ProcessStartInfo("sleep", "60");
            start.UseShellExecute = false; start.CreateNoWindow = true; start.RedirectStandardOutput = true;
            using var process = Process.Start(start)!;
            try
            {
                var info = new CopyInfo("Icom Web Control", null, process.Id, process.ProcessName, process.StartTime.ToUniversalTime(), "");
                Assert.Equal(CloseResult.Ended, _files.Close(info, false, TimeSpan.FromMilliseconds(300)));
                Assert.True(process.HasExited);
                Assert.Equal(CloseResult.Closed, _files.Close(info, false, TimeSpan.FromMilliseconds(300)));
            }
            finally { if (!process.HasExited) process.Kill(); }
        }

        [Theory]
        [InlineData("same radio", true)]
        [InlineData("", false)]
        public void ARequestToCloseIsReadOnce(string text, bool same)
        {
            using var copy = OneCopy.TryTake(new[] { _lock }, _files, CopyInfo.ThisProcess("Icom Web Control"))!;
            Assert.Equal((false, false), copy.CloseAsked());
            File.WriteAllText(Path.Combine(_folder, $"Close {Environment.ProcessId}.request"), text);
            Assert.Equal((true, same), copy.CloseAsked());
            Assert.Equal((false, false), copy.CloseAsked());
        }

        [Fact]
        public void AnOldRequestDoesNotCloseANewCopyWithTheSameNumber()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, $"Close {Environment.ProcessId}.request"), "");
            using var copy = OneCopy.TryTake(new[] { _lock }, _files, CopyInfo.ThisProcess("Icom Web Control"))!;
            Assert.False(copy.CloseAsked().Asked);
        }

        // ── Asking the user ─────────────────────────────────────────────────

        private sealed class Prompt(params bool[] answers) : IOneCopyPrompt
        {
            private readonly Queue<bool> _answers = new(answers);
            public readonly List<string> Said = new();
            public CopyInfo? Opened;
            public OneCopyQuestion? Question;
            public bool AskToClose(OneCopyQuestion q) { Question = q; return _answers.Dequeue(); }
            public void Tell(string heading, string text) => Said.Add(heading);
            public void Open(CopyInfo running) => Opened = running;
        }

        private static readonly CopyInfo Yaesu = Copy("Yaesu Web Control");
        private static readonly CopyInfo Icom = Copy("Icom Web Control", "IC-7100");

        [Fact]
        public void WithNothingRunningNothingIsAsked()
        {
            var prompt = new Prompt();
            Assert.Equal("mine", OneCopyStart.Take(() => "mine", () => null, (_, _) => CloseResult.Closed, Icom, prompt));
            Assert.Null(prompt.Question);
        }

        [Fact]
        public void KeepingTheRunningOneClosesNothingAndOpensIt()
        {
            var prompt = new Prompt(false);
            var closed = false;
            Assert.Null(OneCopyStart.Take<string>(() => null, () => Yaesu, (_, _) => { closed = true; return CloseResult.Closed; }, Icom, prompt));
            Assert.False(closed);
            Assert.Same(Yaesu, prompt.Opened);
        }

        [Theory]
        [InlineData("Icom Web Control", true, false)]    // the other app: its page is already there
        [InlineData("Icom Web Control", false, true)]
        [InlineData("Yaesu Web Control", true, true)]    // the same app: its page was asked for
        public void KeepingOneOpensASecondPageOnlyWhenAskedFor(string starting, bool pageOpen, bool opens)
        {
            var prompt = new Prompt(false);
            OneCopyStart.Take<string>(() => null, () => Yaesu with { PageOpen = pageOpen }, (_, _) => CloseResult.Closed, Copy(starting), prompt);
            Assert.Equal(opens, prompt.Opened is not null);
        }

        [Fact]
        public void TheRunningCopySaysWhetherAPageIsOpen()
        {
            using var copy = OneCopy.TryTake(new[] { _lock }, _files, CopyInfo.ThisProcess("Yaesu Web Control"))!;
            Assert.False(_files.Running()!.PageOpen);
            copy.SetPageOpen(true);
            copy.SetUrl("http://localhost:8080");
            Assert.True(_files.Running()!.PageOpen);
            copy.SetPageOpen(false);
            Assert.False(_files.Running()!.PageOpen);
            Assert.Equal("http://localhost:8080", _files.Running()!.Url);
        }

        [Fact]
        public void TheNewOneStartsOnlyAfterTheOtherHasGone()
        {
            var running = true;
            bool? sameRadio = null;
            var prompt = new Prompt(true);
            var got = OneCopyStart.Take(() => running ? null : "mine", () => Yaesu,
                (_, same) => { sameRadio = same; running = false; return CloseResult.Closed; }, Icom, prompt);
            Assert.Equal("mine", got);
            Assert.False(sameRadio);
            Assert.Empty(prompt.Said);
        }

        [Fact]
        public void TheSameRadioAgainIsSaidToBeTheSame()
        {
            var running = true;
            bool? sameRadio = null;
            OneCopyStart.Take(() => running ? null : "mine", () => Icom with { Rig = "ic-7100" },
                (_, same) => { sameRadio = same; running = false; return CloseResult.Closed; }, Icom, new Prompt(true));
            Assert.True(sameRadio);
        }

        [Fact]
        public void EndingOneByForceSaysToCheckTheRadio()
        {
            var running = true;
            var prompt = new Prompt(true);
            OneCopyStart.Take(() => running ? null : "mine", () => Yaesu,
                (_, _) => { running = false; return CloseResult.Ended; }, Icom, prompt);
            Assert.Equal("Check the radio", Assert.Single(prompt.Said));
        }

        [Fact]
        public void OneThatWillNotGoIsAskedAboutAgain_andTheNewOneNeverStarts()
        {
            var prompt = new Prompt(true, false);
            Assert.Null(OneCopyStart.Take<string>(() => null, () => Yaesu, (_, _) => CloseResult.StillRunning, Icom, prompt));
            Assert.Equal("Still running", Assert.Single(prompt.Said));
        }

        [Fact]
        public void AnOlderVersionIsNeverClosedFromHere()
        {
            var running = true;
            var closed = false;
            var prompt = new Prompt(true, true);
            int looks = 0;
            var got = OneCopyStart.Take(() => { if (++looks == 3) running = false; return running ? null : "mine"; }, () => null,
                (_, _) => { closed = true; return CloseResult.Closed; }, Icom, prompt);
            Assert.Equal("mine", got);
            Assert.False(closed);
            Assert.Equal(2, prompt.Said.Count);
        }

        [Fact]
        public void TheQuestionNamesTheDangerAndBothCopies()
        {
            var q = OneCopyQuestion.For(Yaesu, Icom);
            Assert.Contains("DESTROY YOUR RADIO", q.Heading);
            Assert.Contains("Yaesu Web Control is already running", q.Text);
            Assert.Equal("Keep Yaesu Web Control", q.KeepButton);
            Assert.Equal("Close it and start Icom Web Control (IC-7100)", q.CloseButton);
        }
    }
}
