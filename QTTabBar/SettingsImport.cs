//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;

namespace QTTabBarLib {
    // the settings in an exported file. history, open tabs and the like in it are left out.
    internal static class SettingsImport {
        private const string Skin = @"Config\Skin";
        private static readonly string[] Parts = { "Config", "Groups", "UserApps", "Commands", "TabColors" };

        // the keys below the root with their values. empty if the file has no settings.
        internal static Dictionary<string, Dictionary<string, RegFileValue>> Read(string text, string root) {
            Dictionary<string, Dictionary<string, RegFileValue>> keys = RegFileReader.ReadKeys(text, root);
            foreach(string key in keys.Keys.Where(key => !Parts.Contains(key.Split('\\')[0], StringComparer.OrdinalIgnoreCase)).ToList()) {
                keys.Remove(key);
            }
            return keys.Keys.Any(key => key.StartsWith(@"Config\", StringComparison.OrdinalIgnoreCase))
                    ? keys : new Dictionary<string, Dictionary<string, RegFileValue>>();
        }

        internal static void Write(Dictionary<string, Dictionary<string, RegFileValue>> keys, string root) {
            root = root.TrimEnd('\\') + @"\";
            // a file with only a skin replaces nothing else. what is empty isn't in an exported file at all.
            bool onlySkin = keys.Keys.All(key => key.Equals(Skin, StringComparison.OrdinalIgnoreCase));
            foreach(string part in onlySkin ? new[] { Skin } : Parts) {
                Registry.CurrentUser.DeleteSubKeyTree(root + part, false);
            }
            foreach(KeyValuePair<string, Dictionary<string, RegFileValue>> pair in keys) {
                using(RegistryKey key = Registry.CurrentUser.CreateSubKey(root + pair.Key)) {
                    foreach(KeyValuePair<string, RegFileValue> value in pair.Value) {
                        key.SetValue(value.Key, value.Value.Value, value.Value.Kind);
                    }
                }
            }
        }
    }
}
