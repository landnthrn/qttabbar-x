using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace QTTabBarLib {
    // runs a command written like in windows run, inside a folder.
    internal static class OpenHere {
        internal const string DefaultCmd = "cmd.exe";
        internal const string DefaultPowerShell = "powershell.exe -NoLogo";

        internal static void Run(string command, string fallback, string folder) {
            if(string.IsNullOrWhiteSpace(command)) command = fallback;
            string program, arguments;
            Split(Environment.ExpandEnvironmentVariables(command.Trim()), File.Exists, out program, out arguments);
            string path = Find(program);
            // never let windows look for it itself: it would also look in the folder that is being opened.
            if(path == null) throw new FileNotFoundException(program);

            ProcessStartInfo info = new ProcessStartInfo(path, arguments) { WorkingDirectory = folder, UseShellExecute = true };
            using(Process.Start(info)) { }
        }

        // "C:\Program Files\x.exe" args, x.exe args, or an unquoted path with spaces.
        internal static void Split(string command, Func<string, bool> exists, out string program, out string arguments) {
            if(command.StartsWith("\"")) {
                int end = command.IndexOf('"', 1);
                if(end < 0) end = command.Length;
                program = command.Substring(1, end - 1);
                arguments = end + 1 < command.Length ? command.Substring(end + 1).Trim() : "";
                return;
            }
            int space = command.IndexOf(' ');
            if(command.Length > 2 && command[1] == ':') {
                for(int i = space; i >= 0; i = command.IndexOf(' ', i + 1)) {
                    if(!exists(command.Substring(0, i))) continue;
                    space = i;
                    break;
                }
                if(exists(command)) space = -1;
            }
            program = space < 0 ? command : command.Substring(0, space);
            arguments = space < 0 ? "" : command.Substring(space + 1).Trim();
        }

        private static string Find(string program) {
            string[] names = Path.HasExtension(program)
                    ? new[] { program }
                    : new[] { program + ".exe", program + ".com", program + ".bat", program + ".cmd" };
            if(Path.IsPathRooted(program)) return names.FirstOrDefault(File.Exists);
            if(program.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;

            foreach(string name in names) {
                foreach(RegistryKey root in new[] { Registry.CurrentUser, Registry.LocalMachine }) {
                    using(RegistryKey key = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + name)) {
                        string path = key == null ? null : key.GetValue("") as string;
                        if(path != null && File.Exists(path = path.Trim('"'))) return path;
                    }
                }
            }
            IEnumerable<string> folders = new[] { Environment.SystemDirectory, Environment.GetFolderPath(Environment.SpecialFolder.Windows) }
                    .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(f => f.Trim(' ', '"')))
                    .Where(f => f.Length > 2 && f[1] == ':' && f.IndexOfAny(Path.GetInvalidPathChars()) < 0);
            return folders.SelectMany(f => names, Path.Combine).FirstOrDefault(File.Exists);
        }
    }
}
