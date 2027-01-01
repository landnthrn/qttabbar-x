using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class LanguageTests {
        [DataTestMethod]
        [DataRow("en-US", 0)]
        [DataRow("zh-CN", 1)]
        [DataRow("zh-TW", 0)]
        [DataRow("de-DE", 2)]
        [DataRow("de-AT", 2)]
        [DataRow("pt-BR", 3)]
        [DataRow("es-MX", 4)]
        [DataRow("fr-FR", 5)]
        [DataRow("tr-TR", 6)]
        [DataRow("ru-RU", 7)]
        [DataRow("ja-JP", 0)]
        [DataRow("", 0)]
        public void TheLanguageOfWindowsIsUsed(string culture, int expected) {
            Assert.AreEqual(expected, Config._Lang.LanguageOf(culture));
        }
    }
}
