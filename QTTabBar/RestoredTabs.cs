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

using System.Collections.Generic;
using System.Linq;

namespace QTTabBarLib {
    // decides which of the saved tabs are opened again, and which of them are locked.
    internal static class RestoredTabs {
        internal sealed class Entry {
            public string Path;
            public bool Locked;
            // the folder explorer was opened with. it has a tab already.
            public bool IsStart;
        }

        // locks are saved as a list of paths. without merging, a path has as many locks as it's in that list.
        internal static List<Entry> Choose(IEnumerable<string> saved, IEnumerable<string> locked,
                IEnumerable<string> open, string start, bool merge) {
            List<Entry> result = new List<Entry>();
            List<string> locks = locked.ToList();
            List<string> known = open.ToList();
            bool startLeft = !known.Contains(start);
            foreach(string path in saved.Where(path => path.Length > 0)) {
                if(merge) {
                    if(known.Contains(path)) continue;
                    known.Add(path);
                    result.Add(new Entry { Path = path, Locked = locks.Contains(path), IsStart = path == start });
                    continue;
                }
                bool wasLocked = locks.Remove(path);
                if(known.Remove(path)) continue;
                bool isStart = startLeft && path == start;
                if(isStart) startLeft = false;
                result.Add(new Entry { Path = path, Locked = wasLocked, IsStart = isStart });
            }
            return result;
        }
    }
}
