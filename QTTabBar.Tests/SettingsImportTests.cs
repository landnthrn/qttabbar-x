using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;

namespace QTTabBarLib {
    [TestClass]
    public class SettingsImportTests {
        private const string Root = @"Software\QTTabBar\";
        private const string TestRoot = @"Software\QTTabBarScratchTest\Import\";
        private const string Head = "Windows Registry Editor Version 5.00\r\n\r\n";

        private static string Key(string name) {
            return "\r\n[HKEY_CURRENT_USER\\Software\\QTTabBar\\" + name + "]\r\n";
        }

        [TestCleanup]
        public void RemoveScratchKey() {
            Registry.CurrentUser.DeleteSubKeyTree(TestRoot.TrimEnd('\\'), false);
        }

        [TestMethod]
        public void AllKindsOfValuesAreRead() {
            var values = SettingsImport.Read(Head + Key(@"Config\Tabs") +
                    "\"\"=\"nameless\"\r\n@=\"nameless too\"\r\n\"number\"=dword:ffffffff\r\n\"bytes\"=hex:01,02,\\\r\n  03\r\n" +
                    "\"none\"=hex:\r\n\"long\"=hex(b):01,00,00,00,00,00,00,00\r\n\"expand\"=hex(2):61,00,00,00\r\n" +
                    "\"list\"=hex(7):61,00,00,00,62,00,63,00,00,00,00,00\r\n\"empty\"=hex(7):00,00,00,00\r\n" +
                    "\"C:\\\\a = \\\"b\\\"\"=\"x\"\r\n\"lines\"=\"one\r\n[two]\r\nend\\\\\"\r\n\"odd\"=hex(ff):00\r\n\"gone\"=-\r\n", Root)[@"Config\Tabs"];
            Assert.AreEqual("nameless too", values[""].Value);
            Assert.AreEqual(-1, values["number"].Value);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, (byte[])values["bytes"].Value);
            Assert.AreEqual(0, ((byte[])values["none"].Value).Length);
            Assert.AreEqual(1L, values["long"].Value);
            Assert.AreEqual("a", values["expand"].Value);
            CollectionAssert.AreEqual(new[] { "a", "bc" }, (string[])values["list"].Value);
            Assert.AreEqual(0, ((string[])values["empty"].Value).Length);
            Assert.AreEqual("x", values["C:\\a = \"b\""].Value);
            Assert.AreEqual("one\r\n[two]\r\nend\\", values["lines"].Value);
            Assert.AreEqual(10, values.Count);
        }

        [TestMethod]
        public void TextOfAnOlderVersionIsRead() {
            var keys = SettingsImport.Read(Head + Key(@"Config\Skin") + "\"TabColors\"=\"[{\"Name\":\"x\"}]\"\r\n\"TabHeight\"=dword:0000001e\r\n", Root);
            Assert.AreEqual("[{\"Name\":\"x\"}]", keys[@"Config\Skin"]["TabColors"].Value);
            Assert.AreEqual(30, keys[@"Config\Skin"]["TabHeight"].Value);
        }

        [TestMethod]
        public void OnlySettingsAreTaken() {
            var keys = SettingsImport.Read(Head + "[HKEY_CURRENT_USER\\Software\\QTTabBar]\r\n\"TabsLocked2\"=\"x\"\r\n" +
                    "[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Run]\r\n\"Bad\"=\"x\"\r\n" +
                    "[HKEY_LOCAL_MACHINE\\Software\\QTTabBar\\Config\\Tabs]\r\n\"Bad\"=\"x\"\r\n" +
                    Key(@"Plugins\Paths") + "\"0\"=\"x.dll\"\r\n" + Key("RecentFiles") + "\"0\"=\"x\"\r\n" + Key("ConfigX") + "\"0\"=\"x\"\r\n" +
                    Key(@"Config\Tabs") + "\"a\"=\"b\"\r\n" + Key(@"Groups\0") + "\"\"=\"g\"\r\n", Root);
            CollectionAssert.AreEquivalent(new[] { @"Config\Tabs", @"Groups\0" }, new List<string>(keys.Keys));
        }

        [TestMethod]
        public void OtherFilesHaveNoSettings() {
            foreach(string text in new[] { "", "hello", "\0\u0001[[\"=\\", Head, Head + Key("Groups\\0") + "\"\"=\"g\"\r\n", Head + "[HKEY_CURRENT_USER\\Software\\Other\\Config\\Tabs]\r\n\"a\"=\"b\"" }) {
                Assert.AreEqual(0, SettingsImport.Read(text, Root).Count);
            }
        }

        [TestMethod]
        public void AWholeFileReplacesAllSettings() {
            Fill();
            SettingsImport.Write(SettingsImport.Read(Head + Key(@"Config\Tabs") + "\"new\"=dword:00000001\r\n", Root), TestRoot);
            using(RegistryKey key = Registry.CurrentUser.OpenSubKey(TestRoot)) {
                CollectionAssert.AreEquivalent(new[] { "Config", "RecentFiles" }, key.GetSubKeyNames());
                CollectionAssert.AreEquivalent(new[] { "Tabs" }, key.OpenSubKey("Config").GetSubKeyNames());
                CollectionAssert.AreEquivalent(new[] { "new" }, key.OpenSubKey(@"Config\Tabs").GetValueNames());
            }
        }

        [TestMethod]
        public void ASkinReplacesOnlyTheSkin() {
            Fill();
            SettingsImport.Write(SettingsImport.Read(Head + Key(@"Config\Skin") + "\"new\"=\"x\"\r\n", Root), TestRoot);
            using(RegistryKey key = Registry.CurrentUser.OpenSubKey(TestRoot)) {
                CollectionAssert.AreEquivalent(new[] { "Config", "Groups", "RecentFiles" }, key.GetSubKeyNames());
                CollectionAssert.AreEquivalent(new[] { "old" }, key.OpenSubKey(@"Config\Tabs").GetValueNames());
                CollectionAssert.AreEquivalent(new[] { "new" }, key.OpenSubKey(@"Config\Skin").GetValueNames());
            }
        }

        private static void Fill() {
            foreach(string name in new[] { @"Config\Tabs", @"Config\Skin", @"Groups\0", "RecentFiles" }) {
                using(RegistryKey key = Registry.CurrentUser.CreateSubKey(TestRoot + name)) {
                    key.SetValue("old", "x");
                }
            }
        }
    }
}
