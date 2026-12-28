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
