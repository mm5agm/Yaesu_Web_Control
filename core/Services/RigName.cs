using System;
using System.Collections.Generic;
using System.Linq;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// The radio profile named on the command line, as in WSJT-X:
    /// <c>Icom_Web_Control.exe --rig-name=IC-7100</c>. A named profile keeps its
    /// own settings, memories, logs and recordings (<see cref="DataFolders"/>).
    /// With no name everything is where it has always been.
    /// </summary>
    public static class RigName
    {
        public const int MaxLength = 40;
        private const string WaitFor = "--wait-for";
        private static readonly string[] Options = { "--rig-name", "--rigname", "-r" };

        /// <summary>The profile's name, or null for the ordinary one.</summary>
        public static string? Current { get; private set; }

        /// <summary>After Restart: the process that must be gone before this one starts.</summary>
        public static int? WaitForProcess { get; private set; }

        /// <summary>
        /// Must run before anything asks for the data folder. Returns the arguments
        /// that are left, so a radio called "radio" isn't taken for the page of
        /// that name.
        /// </summary>
        /// <exception cref="ArgumentException">The name can't be used; the message is for the user.</exception>
        public static string[] ReadFrom(string[] args)
        {
            var (name, wait, rest) = Parse(args);
            Current = name;
            WaitForProcess = wait;
            return rest;
        }

        internal static (string? Name, int? Wait, string[] Left) Parse(string[] args)
        {
            string? name = null;
            int? wait = null;
            var rest = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                int equals = args[i].IndexOf('=');
                var option = equals < 0 ? args[i] : args[i][..equals];
                bool isName = Options.Contains(option, StringComparer.OrdinalIgnoreCase);
                if (!isName && !option.Equals(WaitFor, StringComparison.OrdinalIgnoreCase)) { rest.Add(args[i]); continue; }

                var value = equals >= 0 ? args[i][(equals + 1)..] : i + 1 < args.Length ? args[++i] : "";
                if (isName) name = Check(value);
                else if (int.TryParse(value, out int pid)) wait = pid;
            }
            return (name, wait, rest.ToArray());
        }

        /// <summary>The name goes into a folder and a command line, so only plain characters are taken.</summary>
        internal static string Check(string value)
        {
            var name = value.Trim();
            bool good = name.Length is > 0 and <= MaxLength
                && char.IsAsciiLetterOrDigit(name[0])
                && name.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_' or '.')
                && !name.EndsWith('.');
            if (!good)
                throw new ArgumentException(
                    $"The radio name \"{value}\" can't be used.\n\n" +
                    $"Use up to {MaxLength} letters, digits, spaces, hyphens, underscores and full stops. " +
                    "It must start with a letter or digit and not end with a full stop. Put quotes round a name with a space in it, for example:\n\n" +
                    "--rig-name=\"IC-7300 shack\"");
            return name;
        }

        /// <summary>"Icom Web Control", or "Icom Web Control (IC-7100)" for a named profile.</summary>
        public static string Title(string appName) => Title(appName, Current);

        internal static string Title(string appName, string? rig) => rig is null ? appName : $"{appName} ({rig})";

        /// <summary>
        /// What Restart puts after the program's name: the same profile, and wait
        /// for this process to go. Starts with a space.
        /// </summary>
        public static string RestartArguments(int thisProcess) => RestartArguments(Current, thisProcess);

        internal static string RestartArguments(string? rig, int thisProcess) =>
            (rig is null ? "" : $" --rig-name=\"{rig}\"") + $" {WaitFor}={thisProcess}";
    }
}
