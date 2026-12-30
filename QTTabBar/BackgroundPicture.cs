using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace QTTabBarLib {
    // the picture behind the files. the hook library reads its settings from config.ini, so they aren't in Config.
    public class BackgroundPicture {
        private const string DefaultFolder = "Image";
        private const string NoFolder = "none";

        public bool Enabled { get; set; }
        public string PictureFile { get; set; }
        public int Position { get; set; }  // 0-3: top left, top right, bottom left, bottom right, 4: center, 5: stretch, 6: fill
        public int Opacity { get; set; }   // in percent
        public bool Random { get; set; }
        public string Folder { get; set; }

        public BackgroundPicture() {
            PictureFile = "";
            Position = 3;
            Opacity = 100;
            Folder = "";
        }

        private static string DataFolder {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "QTTabBar"); }
        }

        internal static string ConfigFile {
            get { return Path.Combine(DataFolder, "config.ini"); }
        }

        internal bool Matches(BackgroundPicture other) {
            return Enabled == other.Enabled && Position == other.Position && Opacity == other.Opacity && Random == other.Random &&
                    string.Equals(PictureFile ?? "", other.PictureFile ?? "", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(Folder ?? "", other.Folder ?? "", StringComparison.OrdinalIgnoreCase);
        }

        internal static BackgroundPicture Load(string file) {
            BackgroundPicture picture = new BackgroundPicture();
            if(!File.Exists(file)) return picture;
            picture.Enabled = IsOn(Read(file, "enabled", "true"));
            picture.PictureFile = FullPath(Read(file, "imgPath", ""));
            picture.Position = ReadNumber(file, "posType", 3, 6);
            picture.Opacity = (int)Math.Round(ReadNumber(file, "imgAlpha", 255, 255) / 2.55);
            picture.Random = IsOn(Read(file, "random", "false"));
            string folder = Read(file, "randomFolder", Read(file, "folder", ""));
            picture.Folder = folder == DefaultFolder || folder == NoFolder ? "" : FullPath(folder);
            return picture;
        }

        // false: the user didn't allow it.
        internal bool Save(string file) {
            string folder = string.IsNullOrEmpty(Folder) ? DefaultFolder : Folder;
            Dictionary<string, string> values = new Dictionary<string, string> {
                { "enabled", Enabled ? "true" : "false" },
                { "imgPath", PictureFile ?? "" },
                { "posType", Position.ToString() },
                { "imgAlpha", ((int)Math.Round(Opacity * 2.55)).ToString() },
                { "random", Random ? "true" : "false" },
                { "randomFolder", folder }
            };
            // without random, the hook library shows the first picture by name out of the chosen one and the folder's.
            // no folder means it's always the chosen one. "custom" (a picture per folder) still needs the folder.
            bool custom = File.Exists(file) && IsOn(Read(file, "custom", "false"));
            if(Random || !custom) values["folder"] = Random || string.IsNullOrEmpty(PictureFile) ? folder : NoFolder;

            string text = SetValues(File.Exists(file) ? ReadText(File.ReadAllBytes(file)) : "", values);
            string temp = Path.GetTempFileName();
            try {
                // windows reads ini files with this encoding right. without it, paths lose the letters of other languages.
                File.WriteAllText(temp, text, Encoding.Unicode);
                try {
                    File.Copy(temp, file, true);
                    return true;
                }
                catch(UnauthorizedAccessException) {
                    return CopyAsAdmin(temp, file);
                }
            }
            finally {
                File.Delete(temp);
            }
        }

        private static bool CopyAsAdmin(string from, string to) {
            try {
                using(Process copy = Process.Start(new ProcessStartInfo {
                    FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                    Arguments = "/d /c copy /y \"" + from + "\" \"" + to + "\"",
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                })) {
                    copy.WaitForExit();
                    return copy.ExitCode == 0;
                }
            }
            catch(Win32Exception) {
                return false;
            }
        }

        // sets values of the [image] section and leaves everything else in the file as it is.
        internal static string SetValues(string text, Dictionary<string, string> values) {
            List<string> lines = text.Replace("\r\n", "\n").Split('\n').ToList();
            int start = lines.FindIndex(line => line.Trim().Equals("[image]", StringComparison.OrdinalIgnoreCase));
            if(start == -1) {
                if(lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
                start = lines.Count;
                lines.Add("[image]");
                lines.Add("");
            }
            foreach(KeyValuePair<string, string> value in values) {
                int end = lines.FindIndex(start + 1, line => line.TrimStart().StartsWith("["));
                if(end == -1) end = lines.Count;
                string newLine = value.Key + "=" + value.Value;
                int index = lines.FindIndex(start + 1, end - start - 1, line =>
                        line.Split('=')[0].Trim().Equals(value.Key, StringComparison.OrdinalIgnoreCase) && line.Contains("="));
                if(index == -1) lines.Insert(start + 1, newLine);
                else lines[index] = newLine;
            }
            return string.Join("\r\n", lines);
        }

        internal static string ReadText(byte[] bytes) {
            if(bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            try {
                return new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            }
            catch(DecoderFallbackException) {
                return Encoding.Default.GetString(bytes);
            }
        }

        private static bool IsOn(string value) {
            return value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
        }

        private static string FullPath(string path) {
            path = Environment.ExpandEnvironmentVariables(path.Trim('"'));
            return path.Length == 0 || Path.IsPathRooted(path) ? path : Path.Combine(DataFolder, path);
        }

        private static int ReadNumber(string file, string key, int fallback, int max) {
            int number;
            return int.TryParse(Read(file, key, ""), out number) ? Math.Min(Math.Max(number, 0), max) : fallback;
        }

        private static string Read(string file, string key, string fallback) {
            StringBuilder value = new StringBuilder(1024);
            GetPrivateProfileString("image", key, fallback, value, (uint)value.Capacity, file);
            return value.ToString().Trim();
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern uint GetPrivateProfileString(string section, string key,
                string defaultValue, StringBuilder value, uint size, string filePath);
    }
}
