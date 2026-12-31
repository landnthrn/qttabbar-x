//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace QTTabBarLib {
    internal static class RegFileReader {
        // the texts and numbers of one key in an exported file. nothing is written to the registry.
        internal static Dictionary<string, object> Read(string text, string keyName) {
            Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            string wanted = @"[HKEY_CURRENT_USER\" + keyName.TrimEnd('\\') + "]";
            bool inKey = false;
            foreach(string line in text.Split('\n').Select(line => line.Trim())) {
                if(line.StartsWith("[")) {
                    inKey = string.Equals(line, wanted, StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if(!inKey) continue;
                Match number = Regex.Match(line, "^\"(\\w+)\"=dword:([0-9a-fA-F]{1,8})$");
                if(number.Success) {
                    values[number.Groups[1].Value] = (int)uint.Parse(number.Groups[2].Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                    continue;
                }
                // older versions didn't mark quotes inside of a text, so the last one of the line is the end.
                Match entry = Regex.Match(line, "^\"(\\w+)\"=\"(.*)\"$");
                if(entry.Success) values[entry.Groups[1].Value] = Regex.Replace(entry.Groups[2].Value, @"\\(.)", "$1");
            }
            return values;
        }
    }
}
