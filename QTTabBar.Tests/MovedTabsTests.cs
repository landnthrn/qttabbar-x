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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class MovedTabsTests {
        private static readonly KeyValuePair<string, bool>[] Tabs = {
            new KeyValuePair<string, bool>(@"C:\A", true),
            new KeyValuePair<string, bool>(@"C:\B", false),
            new KeyValuePair<string, bool>(@"C:\A", false)
        };

        [TestMethod]
        public void OrderLocksAndDuplicatesAreKept() {
            CollectionAssert.AreEqual(Tabs, MovedTabs.Read(MovedTabs.Write(Tabs), @"c:\a\"));
        }

        [TestMethod]
        public void AnotherWindowGetsNothing() {
            Assert.AreEqual(0, MovedTabs.Read(MovedTabs.Write(Tabs), @"C:\B").Count);
            Assert.AreEqual(0, MovedTabs.Read(null, @"C:\A").Count);
        }
    }
}
