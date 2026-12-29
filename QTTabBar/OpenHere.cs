using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace QTTabBarLib {
    // runs a command written like in windows run, inside a folder.
    internal static class OpenHere {
        internal const string DefaultCmd = "cmd.exe";
        internal const string DefaultPowerShell = "powershell.exe -NoLogo";
        private const int ERROR_CANCELLED = 1223;

        internal static void Run(string command, string fallback, string folder, bool admin) {
            if(string.IsNullOrWhiteSpace(command)) command = fallback;
            string program, arguments;
            Split(Environment.ExpandEnvironmentVariables(command.Trim()), File.Exists, out program, out arguments);
            string path = Find(program);
            // never let windows look for it itself: it would also look in the folder that is being opened.
            if(path == null) throw new FileNotFoundException(program);

            ProcessStartInfo info = admin
                    ? new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                            ElevatedArguments(path, arguments, folder)) {
                        Verb = "runas",
                        WindowStyle = ProcessWindowStyle.Hidden
                    }
                    : new ProcessStartInfo(path, arguments) { WorkingDirectory = folder };
            info.UseShellExecute = true;
            try {
                using(Process.Start(info)) { }
            }
            catch(Win32Exception ex) {
                // "No" in windows' permission question.
                if(ex.NativeErrorCode != ERROR_CANCELLED) throw;
            }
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

        // windows starts admin programs in its own folder, so an elevated cmd goes to the folder first
        // and then starts the program. pushd also works for network folders.
        internal static string ElevatedArguments(string program, string arguments, string folder) {
            return "/d /s /c \"pushd " + QuoteForCmd(folder) + " && start \"\" " + QuoteForCmd(program) +
                    (arguments.Length > 0 ? " " + EscapeForCmd(arguments) : "") + "\"";
        }

        // everything is safe inside of quotes, except for %. a ^ only works outside of them.
        private static string QuoteForCmd(string text) {
            return "\"" + text.Replace("%", "\"^%\"") + "\"";
        }

        // keeps characters like & and > from being read by cmd instead of the program.
        private static string EscapeForCmd(string text) {
            StringBuilder result = new StringBuilder();
            bool quoted = false;
            foreach(char c in text) {
                if(c == '"') quoted = !quoted;
                if(!quoted && "&|<>^()%".IndexOf(c) >= 0) result.Append('^');
                result.Append(c);
            }
            return result.ToString();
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
