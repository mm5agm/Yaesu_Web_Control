using System;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;

namespace RadioWebControl.Core.Services.Profiles
{
    /// <summary>A desktop shortcut that starts the app with one radio's profile.</summary>
    public static class RadioShortcut
    {
        /// <summary>What the user types where there are no shortcuts to make.</summary>
        public static string Command(string program, string rig) => $"\"{program}\" {Arguments(rig)}";

        internal static string Arguments(string rig) => $"--rig-name=\"{RigName.Check(rig)}\"";

        /// <summary>Makes it, or makes it again, on this user's desktop. The name of the shortcut.</summary>
        [SupportedOSPlatform("windows")]
        public static string Make(string app, string rig, string program)
            => Make(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), app, rig, program);

        [SupportedOSPlatform("windows")]
        internal static string Make(string folder, string app, string rig, string program)
        {
            var name = RigName.Title(app, RigName.Check(rig));
            // Windows has no .NET way to write a .lnk; this is the one scripts use.
            var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host is turned off on this PC.");
            var shell = Activator.CreateInstance(type)!;
            var link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { Path.Combine(folder, name + ".lnk") })!;
            void Set(string property, string value) => link.GetType().InvokeMember(property, BindingFlags.SetProperty, null, link, new object[] { value });
            Set("TargetPath", program);
            Set("Arguments", Arguments(rig));
            Set("WorkingDirectory", Path.GetDirectoryName(program) ?? "");
            Set("Description", name);
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            return name;
        }
    }
}
