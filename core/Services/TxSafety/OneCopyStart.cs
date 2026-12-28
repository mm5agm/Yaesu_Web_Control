using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>What the user is asked when another copy is running.</summary>
    public sealed record OneCopyQuestion(string Heading, string Text, string KeepButton, string CloseButton)
    {
        public static OneCopyQuestion For(CopyInfo? running, CopyInfo me)
        {
            var other = running?.Title ?? "Another copy of Yaesu Web Control or Icom Web Control";
            bool same = running is not null && running.SameProfile(me);
            return new OneCopyQuestion(
                "DANGER: YOU COULD DESTROY YOUR RADIO",
                $"{other} is already running.\n\n" +
                "With two copies running, two transmitters could be on at the same time. Power from one radio " +
                "can get into another through their aerials and destroy it.\n\n" +
                "Only one copy may run. Which one do you want?",
                same || running is null ? "Keep the one that is running" : $"Keep {running.Title}",
                same ? "Close it and start it again" : running is null ? $"Start {me.Title} instead" : $"Close it and start {me.Title}");
        }
    }

    /// <summary>How each system shows things to the user.</summary>
    public interface IOneCopyPrompt
    {
        /// <summary>True to close the running copy. False if the user says no, or can't be asked.</summary>
        bool AskToClose(OneCopyQuestion question);

        /// <summary>Shows a message, and comes back when it has been read.</summary>
        void Tell(string heading, string text);

        /// <summary>Opens the pages of the copy being kept.</summary>
        void Open(CopyInfo running);
    }

    /// <summary>The check every start goes through before it touches a radio.</summary>
    public static class OneCopyStart
    {
        /// <summary>Longer than either app allows itself to shut down (10 seconds).</summary>
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

        /// <summary>The right to run, or null when this copy must exit.</summary>
        public static OneCopy? Take(string app, bool simulated, IOneCopyPrompt prompt)
        {
            var locks = OneCopy.LocksFor(simulated);
            var files = new OneCopyFiles(DataFolders.Shared, simulated);
            var me = CopyInfo.ThisProcess(app);
            if (RigName.WaitForProcess is int old) WaitFor(old);
            return Take(() => TakeSoon(() => OneCopy.TryTake(locks, files, me)), files.Running,
                (running, same) => files.Close(running, same, Patience), me, prompt);
        }

        internal static T? Take<T>(Func<T?> tryTake, Func<CopyInfo?> findRunning, Func<CopyInfo, bool, CloseResult> close,
            CopyInfo me, IOneCopyPrompt prompt) where T : class
        {
            while (true)
            {
                if (tryTake() is { } taken) return taken;

                var running = findRunning();
                if (!prompt.AskToClose(OneCopyQuestion.For(running, me)))
                {
                    // Read again: a page may have been opened or closed while the question was up.
                    running = findRunning() ?? running;
                    if (running is not null && ShouldOpen(running, me)) prompt.Open(running);
                    return null;
                }

                if (running is null)
                {
                    prompt.Tell("Close the running copy first",
                        "The running copy is an older version, or belongs to someone else signed in to this computer, so it can't be closed from here.\n\n" +
                        "Make sure its radio isn't transmitting. Then choose Exit on its icon by the clock (in the menu bar on a Mac).\n\n" +
                        $"When it has gone, press OK to start {me.Title}.");
                    continue;
                }

                switch (close(running, running.SameProfile(me)))
                {
                    case CloseResult.Ended:
                        prompt.Tell("Check the radio",
                            $"{running.Title} didn't close when asked, so it was ended.\n\n" +
                            "Its radio may still be transmitting. Look at the radio, and switch it off if it is, before you press OK.");
                        break;
                    case CloseResult.StillRunning:
                        prompt.Tell("Still running",
                            $"{running.Title} could not be closed.\n\n" +
                            $"End {running.ProcessName} (process {running.ProcessId}) in Task Manager (Ctrl+Shift+Esc), and check that its radio isn't transmitting. Then press OK.");
                        break;
                }
            }
        }

        /// <summary>
        /// Starting the same app again asks for its page. Starting the other app
        /// doesn't, so the kept one gets a page only if it has none on this PC.
        /// </summary>
        private static bool ShouldOpen(CopyInfo running, CopyInfo me) => running.App == me.App || !running.PageOpen;

        /// <summary>The system can take a moment to free the locks of a copy that has just gone.</summary>
        private static OneCopy? TakeSoon(Func<OneCopy?> tryTake)
        {
            for (int i = 0; ; i++)
            {
                if (tryTake() is { } taken) return taken;
                if (i == 4) return null;
                Thread.Sleep(200);
            }
        }

        private static void WaitFor(int processId)
        {
            try
            {
                using var process = Process.GetProcessById(processId);
                process.WaitForExit(Patience);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { /* gone */ }
        }
    }

    /// <summary>
    /// macOS and Linux: a Mac gets a dialog and a terminal gets the question in
    /// red. With neither (a service, a container) the new copy doesn't start.
    /// </summary>
    public sealed class OneCopyConsolePrompt : IOneCopyPrompt
    {
        public bool AskToClose(OneCopyQuestion q)
        {
            Red(q.Heading + "\n\n" + q.Text);
            if (!Console.IsInputRedirected)
            {
                Console.Error.Write($"  1  {q.KeepButton}\n  2  {q.CloseButton}\n1 or 2: ");
                return Console.ReadLine()?.Trim() == "2";
            }
            return OperatingSystem.IsMacOS() && MacDialog(q.Heading, q.Text, q.KeepButton, q.CloseButton) == q.CloseButton;
        }

        public void Tell(string heading, string text)
        {
            Red(heading + "\n\n" + text);
            if (!Console.IsInputRedirected)
            {
                Console.Error.Write("Press Enter for OK: ");
                Console.ReadLine();
            }
            else if (OperatingSystem.IsMacOS()) MacDialog(heading, text, "OK");
        }

        public void Open(CopyInfo running)
        {
            if (running.Url.Length == 0) return;
            Console.Error.WriteLine($"{running.Title} is at {running.Url}");
            if (OperatingSystem.IsMacOS()) Run("open", running.Url);
        }

        private static void Red(string text) =>
            Console.Error.WriteLine(Console.IsErrorRedirected ? text : $"\u001b[1;97;41m{text}\u001b[0m");

        /// <summary>The button pressed. The text goes in as arguments, so nothing in it is read as script.</summary>
        private static string MacDialog(string heading, string text, params string[] buttons)
        {
            const string script =
                "on run a\n" +
                "return button returned of (display dialog (item 2 of a) with title (item 1 of a) " +
                "buttons (items 3 thru -1 of a) default button 1 with icon stop)\n" +
                "end run";
            return Run("osascript", new[] { "-e", script, heading, heading + "\n\n" + text }.Concat(buttons).ToArray());
        }

        private static string Run(string program, params string[] args)
        {
            try
            {
                var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, UseShellExecute = false };
                foreach (var a in args) start.ArgumentList.Add(a);
                using var process = Process.Start(start);
                var said = process?.StandardOutput.ReadToEnd() ?? "";
                process?.WaitForExit();
                return said.Trim();
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { return ""; }
        }
    }
}
