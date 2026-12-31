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
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class TabColorsTests {
        [TestMethod]
        public void FadesGoTheirWay() {
            Assert.IsTrue(TabColors.PartAt(TabColors.StyleFadeUp, 5, 9, 10, 10) > TabColors.PartAt(TabColors.StyleFadeUp, 5, 0, 10, 10));
            Assert.IsTrue(TabColors.PartAt(TabColors.StyleFadeDown, 5, 0, 10, 10) > TabColors.PartAt(TabColors.StyleFadeDown, 5, 9, 10, 10));
            Assert.IsTrue(TabColors.PartAt(TabColors.StyleFadeLeft, 9, 5, 10, 10) > TabColors.PartAt(TabColors.StyleFadeLeft, 0, 5, 10, 10));
            Assert.IsTrue(TabColors.PartAt(TabColors.StyleFadeRight, 0, 5, 10, 10) > TabColors.PartAt(TabColors.StyleFadeRight, 9, 5, 10, 10));
            Assert.AreEqual(TabColors.PartAt(TabColors.StyleFull, 0, 0, 10, 10), TabColors.PartAt(TabColors.StyleFull, 9, 9, 10, 10));
        }

        [TestMethod]
        public void ActiveTabIsNeverWeaker() {
            Color color = Color.FromArgb(100, 10, 20, 30);
            Assert.AreEqual(100, TabColors.Strengthen(color, 0).A);
            Assert.AreEqual(255, TabColors.Strengthen(color, 100).A);
            Assert.IsTrue(TabColors.Strengthen(color, 50).A > 100);
            Assert.IsTrue(TabColors.Strengthen(color, 50).R - 10 <= 1);
        }

        [TestMethod]
        public void SavedColorKeepsItsOpacity() {
            Color color = Color.FromArgb(90, 1, 2, 3);
            Assert.AreEqual(color, TabColors.Read(TabColors.Write(color), TabColors.StyleFull));
        }

        [TestMethod]
        public void ClosedWindowGivesEveryColorOnce() {
            Color red = Color.FromArgb(175, 255, 0, 0), blue = Color.FromArgb(175, 0, 0, 255);
            string[] saved = SavedTabColors.Write(new[] {
                new KeyValuePair<string, Color>(@"C:\A", red),
                new KeyValuePair<string, Color>(@"C:\B", Color.Empty),
                new KeyValuePair<string, Color>(@"C:\A", blue)
            });
            Assert.AreEqual(2, saved.Length);
            List<KeyValuePair<string, Color>> colors = SavedTabColors.Read(saved);
            Assert.AreEqual(red, SavedTabColors.Take(colors, @"c:\a", Color.Empty));
            Assert.AreEqual(blue, SavedTabColors.Take(colors, @"C:\A", Color.Empty));
            Assert.AreEqual(Color.Empty, SavedTabColors.Take(colors, @"C:\A", Color.Empty));
        }
    }
}
