//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.
//    Copyright (C) 2007-2021  Quizo, Paul Accisano
//
//    QTTabBar is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    QTTabBar is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with QTTabBar.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.IO;
using System.Linq;

namespace QTTabBarLib {
    // what the button bar has on a new install and after a reset: groups, recently closed | properties,
    // copy tool | cut, copy, paste, delete, undo | move to, copy to | clone this, new window, topmost, reload
    internal static class DefaultButtonBar {
        private static readonly string[] FileTools = {
            "PropertiesButton", "CutButton", "CopyButton", "PasteButton",
            "DeleteButton", "UndoButton", "MoveToButton", "CopyToButton"
        };

        internal static string FileToolsPath {
            get { return Environment.GetEnvironmentVariable("ProgramData") + @"\QTTabBar\QTFileTools.dll"; }
        }

        // the plugins some of the buttons come from. none if their file isn't there, or on Windows 11, which has no
        // place for the button bar.
        internal static string[] PluginIds {
            get { return !QTUtility.IsWin11 && File.Exists(FileToolsPath) ? GetPluginIds(PluginAssembly.MakeName("FileTools", "1.0.0.0", FileToolsPath)) : new string[0]; }
        }

        internal static string[] GetPluginIds(string assemblyName) {
            return FileTools.Select(type => assemblyName + "+QuizoPlugins." + type).ToArray();
        }

        // buttons of plugins have the number of the plugin in the upper half, counted from 1.
        internal static int[] GetButtons(bool withPlugins) {
            Func<int, int> plugin = number => number << 16;
            return withPlugins
                    ? new int[] { 3, 4, 0, plugin(1), 9, 0, plugin(2), plugin(3), plugin(4), plugin(5), plugin(6), 0,
                            plugin(7), plugin(8), 0, 7, 6, 10, 17 }
                    : new int[] { 3, 4, 0, 9, 0, 7, 6, 10, 17 };
        }
    }
}
