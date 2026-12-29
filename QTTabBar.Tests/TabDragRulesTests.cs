using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class TabDragRulesTests {
        private static readonly Rectangle Tab = new Rectangle(100, 10, 80, 30);

        [DataTestMethod]
        [DataRow(96, 12, 60)]
        [DataRow(120, 15, 75)]
        [DataRow(144, 18, 90)]
        [DataRow(0, 12, 60)]
        public void DistancesFollowTheScreenScale(int dpi, int copy, int dragOut) {
            Assert.AreEqual(copy, TabDragRules.Scale(TabDragRules.CopyDistance, dpi));
            Assert.AreEqual(dragOut, TabDragRules.Scale(TabDragRules.DragOutDistance, dpi));
        }

        // two rows: 0 1 2 above 3 4.
        [DataTestMethod]
        [DataRow(10, 15, 0, 0)]
        [DataRow(60, 15, 1, 100)]
        [DataRow(130, 15, 1, 100)]
        [DataRow(500, 15, 3, 300)]
        [DataRow(10, -20, 0, 0)]
        [DataRow(10, 45, 3, 0)]
        [DataRow(500, 90, 5, 200)]
        public void DroppedTabLandsBetweenTabsOfTheNearestRow(int x, int y, int index, int lineAt) {
            Rectangle[] tabs = new Rectangle[5];
            for(int i = 0; i < tabs.Length; i++) tabs[i] = new Rectangle(i % 3 * 100, i / 3 * 30, 100, 30);
            Rectangle line;
            Assert.AreEqual(index, TabDragRules.FindLanding(tabs, new Point(x, y), 2, out line));
            Assert.AreEqual(new Rectangle(System.Math.Max(0, lineAt - 1), y < 30 ? 0 : 30, 2, 30), line);
        }

        [TestMethod]
        public void DroppedTabIsTheFirstWithoutOthers() {
            Rectangle line;
            Assert.AreEqual(0, TabDragRules.FindLanding(new Rectangle[0], new Point(5, 5), 2, out line));
            Assert.IsTrue(line.IsEmpty);
        }

        [TestMethod]
        public void PointInsideIsNeverPast() {
            Assert.IsFalse(TabDragRules.IsPast(Tab, new Point(140, 20), TabDragRules.DragOutDistance, 96));
        }

        [DataTestMethod]
        [DataRow(140, 98, false)]
        [DataRow(140, 99, true)]
        [DataRow(140, -49, false)]
        [DataRow(140, -50, true)]
        [DataRow(41, 20, false)]
        [DataRow(40, 20, true)]
        [DataRow(238, 20, false)]
        [DataRow(239, 20, true)]
        public void DragOutStartsAt60Pixels(int x, int y, bool past) {
            Assert.AreEqual(past, TabDragRules.IsPast(Tab, new Point(x, y), TabDragRules.DragOutDistance, 96));
        }

        [TestMethod]
        public void CopyStartsAt12PixelsFromThePressedPoint() {
            Rectangle pressed = new Rectangle(140, 20, 1, 1);
            Assert.IsFalse(TabDragRules.IsPast(pressed, new Point(151, 20), TabDragRules.CopyDistance, 96));
            Assert.IsTrue(TabDragRules.IsPast(pressed, new Point(152, 20), TabDragRules.CopyDistance, 96));
        }
    }
}
