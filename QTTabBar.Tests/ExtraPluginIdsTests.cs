using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class ExtraPluginIdsTests {
        private const string Assembly = "TabManager1.0.0.0(NEW)";
        private const string Own = Assembly + "+TabManager.TabManagerPlugin";
        private const string Old = "StartTabRight1.0.0.0(A9F4313D)+StartTabRight.MultipleTabsPlugin";
        private const string Gone = "StartTabRight1.0.0.0(A9F4313D)+StartTabRight.StartTabRightPlugin";
        private const string Other = "QTQuick1.0.0.1(F6157506)+QuizoPlugins.QTQuick";

        [TestMethod]
        public void ItIsSwitchedOnTheFirstTime() {
            CollectionAssert.AreEqual(new[] { Other, Own }, ExtraPluginIds.Enable(new[] { Other }, Assembly, false));
            CollectionAssert.AreEqual(new[] { Own }, ExtraPluginIds.Enable(null, Assembly, false));
        }

        [TestMethod]
        public void AnEarlierChoiceIsKeptUnderTheNewId() {
            CollectionAssert.AreEqual(new[] { Own, Other }, ExtraPluginIds.Enable(new[] { Gone, Old, Other }, Assembly, true));
            CollectionAssert.AreEqual(new[] { Other }, ExtraPluginIds.Enable(new[] { Gone, Other }, Assembly, true));
        }

        [TestMethod]
        public void OtherPluginsAreNotTouched() {
            Assert.AreEqual(Other, ExtraPluginIds.Move(Other, Assembly));
            Assert.IsNull(ExtraPluginIds.Move(Gone, Assembly));
        }
    }
}
