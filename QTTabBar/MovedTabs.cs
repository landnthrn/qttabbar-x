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
using System.Linq;

namespace QTTabBarLib {
    // the tabs that go to a new window that is about to open, with their locks. the first one is the folder
    // the window opens with. windows can be separate processes, so they are handed over as plain texts.
    internal static class MovedTabs {
        internal static string[] Write(IEnumerable<KeyValuePair<string, bool>> tabs) {
            return tabs.Select(tab => (tab.Value ? "1" : "0") + tab.Key).ToArray();
        }

        // none if they were meant for another window.
        internal static List<KeyValuePair<string, bool>> Read(string[] saved, string openedWith) {
            List<KeyValuePair<string, bool>> tabs = (saved ?? new string[0]).Where(text => text.Length > 1)
                    .Select(text => new KeyValuePair<string, bool>(text.Substring(1), text[0] == '1')).ToList();
            if(tabs.Count > 0 && !Same(tabs[0].Key, openedWith)) tabs.Clear();
            return tabs;
        }

        private static bool Same(string a, string b) {
            return string.Equals(a.TrimEnd('\\'), (b ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
    }
}
