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
using System.Collections;
using System.Collections.Generic;

namespace QTTabBarLib {
    internal static class RowMoves {
        // moves rows to one place, in the order they are given. they can come from several lists,
        // also from the one they go to. the index is the place before anything has moved.
        public static void Move(IList rows, Func<object, IList> listOf, IList target, int index) {
            foreach(object row in rows) {
                IList list = listOf(row);
                int at = list.IndexOf(row);
                if(ReferenceEquals(list, target) && at < index) index--;
                list.RemoveAt(at);
            }
            foreach(object row in rows) target.Insert(index++, row);
        }

        // leaves out rows whose folder is already in the list. rows that are in the list themselves stay,
        // they only change their place.
        public static List<T> WithoutKnown<T>(IEnumerable<T> rows, IEnumerable<T> there, Func<T, string> pathOf) where T : class {
            List<T> result = new List<T>();
            HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<T> own = new HashSet<T>();
            foreach(T row in there) {
                own.Add(row);
                known.Add(Clean(pathOf(row)));
            }
            foreach(T row in rows) {
                if(own.Contains(row) || known.Add(Clean(pathOf(row)))) result.Add(row);
            }
            return result;
        }

        private static string Clean(string path) {
            return (path ?? "").TrimEnd('\\');
        }
    }
}
