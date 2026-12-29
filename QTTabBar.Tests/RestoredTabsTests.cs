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

using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class RestoredTabsTests {
        private static string Choose(string saved, string locked, string open, string start, bool merge) {
            return string.Join(" ", RestoredTabs.Choose(saved.Split(' '), locked.Split(' '), open.Split(' '), start, merge)
                    .Select(entry => entry.Path + (entry.Locked ? "!" : "") + (entry.IsStart ? "*" : "")));
        }

        [TestMethod]
        public void MergingKeepsOneOfEach() {
            Assert.AreEqual("a! b*", Choose("a b a b", "a", "", "b", true));
            Assert.AreEqual("b", Choose("a b a", "a", "a", "a", true));
        }

        [TestMethod]
        public void WithoutMergingDuplicatesComeBack() {
            Assert.AreEqual("a b a", Choose("a b a", "", "", "x", false));
        }

        [TestMethod]
        public void OnlyAsManyAreLockedAsBefore() {
            Assert.AreEqual("a! b a", Choose("a b a", "a", "", "x", false));
            Assert.AreEqual("a! a!", Choose("a a", "a a", "", "x", false));
        }

        [TestMethod]
        public void AnOpenTabTakesThePlaceOfOne() {
            Assert.AreEqual("a* a b", Choose("a a b", "", "", "a", false));
            Assert.AreEqual("a b", Choose("a a b", "a", "a", "a", false));
        }
    }
}
