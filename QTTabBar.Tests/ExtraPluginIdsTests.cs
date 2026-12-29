using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class ExtraPluginIdsTests {
        private const string Assembly = "StartTabRight1.0.0.0(NEW)";
        private const string Multiple = "+StartTabRight.MultipleTabsPlugin";
        private const string Other = "QTQuick1.0.0.1(F6157506)+QuizoPlugins.QTQuick";

        [TestMethod]
        public void ItIsSwitchedOnTheFirstTime() {
            CollectionAssert.AreEqual(new[] { Other, Assembly + Multiple },
                    ExtraPluginIds.Enable(new[] { Other }, Assembly));
            Assert.AreEqual(1, ExtraPluginIds.Enable(null, Assembly).Length);
        }

        [TestMethod]
        public void AnEarlierChoiceIsKeptUnderTheNewId() {
            CollectionAssert.AreEqual(new[] { Assembly + Multiple, Other },
                    ExtraPluginIds.Enable(new[] { "StartTabRight1.0.0.0(A9F4313D)" + Multiple, Other }, Assembly));
        }

        [TestMethod]
        public void OtherPluginsAreNotTouched() {
            Assert.AreEqual(Other, ExtraPluginIds.Move(Other, Assembly));
        }
    }
}
