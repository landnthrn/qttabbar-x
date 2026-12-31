//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace QTTabBarLib {
    internal struct RegFileValue {
        internal RegistryValueKind Kind;
        internal object Value;
    }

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

        // all keys below the root with their values. what can't be read is left out.
        internal static Dictionary<string, Dictionary<string, RegFileValue>> ReadKeys(string text, string root) {
            Dictionary<string, Dictionary<string, RegFileValue>> keys = new Dictionary<string, Dictionary<string, RegFileValue>>(StringComparer.OrdinalIgnoreCase);
            string start = @"[HKEY_CURRENT_USER\" + root.TrimEnd('\\') + @"\";
            Dictionary<string, RegFileValue> values = null;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for(int i = 0; i < lines.Length; i++) {
                string line = lines[i];
                if(line.StartsWith("[")) {
                    line = line.TrimEnd();
                    values = null;
                    if(!line.StartsWith(start, StringComparison.OrdinalIgnoreCase) || !line.EndsWith("]")) continue;
                    string key = line.Substring(start.Length, line.Length - start.Length - 1);
                    if(!keys.TryGetValue(key, out values)) keys[key] = values = new Dictionary<string, RegFileValue>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }
                Match entry = Regex.Match(line, "^(?:@|\"((?:[^\"\\\\]|\\\\.)*)\")=(.*)$");
                if(!entry.Success) continue;
                string data = entry.Groups[2].Value;
                if(data.StartsWith("\"")) {
                    // a text can have several lines.
                    while(i + 1 < lines.Length && !IsWholeText(data)) data += "\r\n" + lines[++i];
                }
                else {
                    while(i + 1 < lines.Length && data.TrimEnd().EndsWith("\\")) data = data.TrimEnd().TrimEnd('\\') + lines[++i].Trim();
                }
                RegFileValue value;
                if(values != null && TryRead(data.TrimEnd(), out value)) values[Unescape(entry.Groups[1].Value)] = value;
            }
            return keys;
        }

        private static bool IsWholeText(string data) {
            data = data.TrimEnd();
            return data.Length > 1 && data.EndsWith("\"") && (data.Length - 1 - data.Substring(0, data.Length - 1).TrimEnd('\\').Length) % 2 == 0;
        }

        private static string Unescape(string text) {
            return Regex.Replace(text, @"\\(.)", "$1");
        }

        private static bool TryRead(string data, out RegFileValue value) {
            value = new RegFileValue();
            if(data.StartsWith("\"")) {
                if(!IsWholeText(data)) return false;
                value.Kind = RegistryValueKind.String;
                value.Value = Unescape(data.Substring(1, data.Length - 2));
                return true;
            }
            Match number = Regex.Match(data, "^dword:([0-9a-fA-F]{1,8})$");
            if(number.Success) {
                value.Kind = RegistryValueKind.DWord;
                value.Value = (int)uint.Parse(number.Groups[1].Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                return true;
            }
            Match hex = Regex.Match(data, @"^hex(?:\(([0-9a-fA-F]+)\))?:((?:[0-9a-fA-F]{2}(?:,[0-9a-fA-F]{2})*)?)$");
            if(!hex.Success) return false;
            byte[] bytes = hex.Groups[2].Length == 0 ? new byte[0] : hex.Groups[2].Value.Split(',').Select(part => Convert.ToByte(part, 16)).ToArray();
            string text = Encoding.Unicode.GetString(bytes);
            switch(hex.Groups[1].Value.ToLowerInvariant()) {
                case "":
                    value.Kind = RegistryValueKind.Binary;
                    value.Value = bytes;
                    return true;
                case "2":
                    value.Kind = RegistryValueKind.ExpandString;
                    value.Value = text.TrimEnd('\0');
                    return true;
                case "7":
                    value.Kind = RegistryValueKind.MultiString;
                    value.Value = ReadTexts(text);
                    return true;
                case "b":
                    if(bytes.Length != 8) return false;
                    value.Kind = RegistryValueKind.QWord;
                    value.Value = BitConverter.ToInt64(bytes, 0);
                    return true;
            }
            return false;
        }

        // each text ends with a zero, and the whole list with another one.
        private static string[] ReadTexts(string list) {
            if(list.EndsWith("\0")) list = list.Substring(0, list.Length - 1);
            if(list.EndsWith("\0")) list = list.Substring(0, list.Length - 1);
            return list.Length == 0 ? new string[0] : list.Split('\0');
        }
    }
}
