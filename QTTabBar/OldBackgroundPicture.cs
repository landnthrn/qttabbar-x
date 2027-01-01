using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace QTTabBarLib {
    // older versions had the picture behind the files in a config.ini, outside of all other settings.
    internal static class OldBackgroundPicture {
        private static string DataFolder {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "QTTabBar"); }
        }

        internal static string ConfigFile {
            get { return Path.Combine(DataFolder, "config.ini"); }
        }

        // false: there is no such file.
        internal static bool Read(string file, Config._Skin skin) {
            if(!File.Exists(file)) return false;
            skin.BackgroundPictureFile = FullPath(Read(file, "imgPath", ""));
            skin.BackgroundPicturePosition = ReadNumber(file, "posType", 3, 6);
            skin.BackgroundPictureOpacity = Math.Max((int)Math.Round(ReadNumber(file, "imgAlpha", 255, 255) / 2.55), 1);
            skin.CycleBackgroundPictures = IsOn(Read(file, "random", "false"));
            string folder = FullPath(Read(file, "randomFolder", Read(file, "folder", "Image")));
            skin.BackgroundPictureFolder = Directory.Exists(folder) ? folder : "";
            if(!File.Exists(skin.BackgroundPictureFile)) {
                // it showed the first one of the folder then.
                skin.BackgroundPictureFile = PicturesIn(skin.BackgroundPictureFolder).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).FirstOrDefault() ?? "";
            }
            skin.UseBackgroundPicture = IsOn(Read(file, "enabled", "true")) && skin.BackgroundPictureFile.Length > 0;
            return true;
        }

        internal static string[] PicturesIn(string folder) {
            if(string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return new string[0];
            string[] types = { ".png", ".bmp", ".jpg", ".jpeg" };
            return Directory.GetFiles(folder).Where(path => types.Contains(Path.GetExtension(path).ToLowerInvariant())).ToArray();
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
