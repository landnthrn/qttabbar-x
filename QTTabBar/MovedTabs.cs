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
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace QTTabBarLib {
    internal struct MovedTab {
        public string Path;
        public bool Locked;
        public Color Color;     // empty when colors are remembered for the folder
    }

    // the tabs that go to a new window that is about to open. the first one is the folder the window opens with.
    // windows can be separate processes, so they are handed over as plain texts.
    internal static class MovedTabs {
        internal static string[] Write(IEnumerable<MovedTab> tabs) {
            return tabs.Select(tab => (tab.Locked ? "1" : "0") + tab.Color.ToArgb().ToString("X8") + tab.Path).ToArray();
        }

        // none if they were meant for another window.
        internal static List<MovedTab> Read(string[] saved, string openedWith) {
            List<MovedTab> tabs = (saved ?? new string[0]).Where(text => text.Length > 9).Select(text => {
                int color;
                int.TryParse(text.Substring(1, 8), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out color);
                return new MovedTab { Path = text.Substring(9), Locked = text[0] == '1', Color = color == 0 ? Color.Empty : Color.FromArgb(color) };
            }).ToList();
            if(tabs.Count > 0 && !Same(tabs[0].Path, openedWith)) tabs.Clear();
            return tabs;
        }

        private static bool Same(string a, string b) {
            return string.Equals(a.TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
    }
}
