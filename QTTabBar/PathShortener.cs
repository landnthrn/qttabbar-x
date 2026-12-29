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

namespace QTTabBarLib {
    // shortens a path by leaving out folders in the middle: C:\Users\...\Pictures
    internal static class PathShortener {
        private const string Dots = "...";

        public static string Shorten(string path, Func<string, bool> fits) {
            if(string.IsNullOrEmpty(path) || fits(path)) return path ?? "";

            // the \\ in front of a network path belongs to its first part.
            int skip = path.StartsWith(@"\\") ? 2 : 0;
            string[] parts = path.Substring(skip).TrimEnd('\\').Split('\\');
            parts[0] = path.Substring(0, skip) + parts[0];

            for(int kept = parts.Length - 1; kept > 1; kept--) {
                int front = (kept + 1) / 2;
                int back = kept - front;
                string shorter = string.Join("\\", parts, 0, front) + "\\" + Dots + "\\" +
                        string.Join("\\", parts, parts.Length - back, back);
                if(fits(shorter)) return shorter;
            }

            string last = parts[parts.Length - 1];
            if(parts.Length > 1 && fits(Dots + "\\" + last)) return Dots + "\\" + last;
            for(int length = last.Length - 1; length > 0; length--) {
                string cut = last.Substring(0, length).TrimEnd() + Dots;
                if(fits(cut)) return cut;
            }
            return Dots;
        }
    }
}
