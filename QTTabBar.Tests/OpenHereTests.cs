using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class OpenHereTests {
        private static string[] Split(string command, params string[] files) {
            string program, arguments;
            OpenHere.Split(command, path => System.Array.IndexOf(files, path) >= 0, out program, out arguments);
            return new[] { program, arguments };
        }

        [TestMethod]
        public void CommandsAreReadLikeInWindowsRun() {
            CollectionAssert.AreEqual(new[] { "cmd.exe", "" }, Split("cmd.exe"));
            CollectionAssert.AreEqual(new[] { "conhost.exe", "powershell.exe -NoProfile -NoLogo" },
                    Split("conhost.exe powershell.exe -NoProfile -NoLogo"));
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\x.exe", "-a \"b c\"" },
                    Split("\"C:\\Program Files\\x.exe\" -a \"b c\""));
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\x.exe", "-a" },
                    Split(@"C:\Program Files\x.exe -a", @"C:\Program Files\x.exe"));
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\x.exe", "" },
                    Split(@"C:\Program Files\x.exe", @"C:\Program Files\x.exe"));
        }

        [TestMethod]
        public void OddFolderNamesStayInsideTheirQuotes() {
            Assert.AreEqual("/d /s /c \"pushd \"C:\\a & b's\" && start \"\" \"C:\\x.exe\"\"",
                    OpenHere.ElevatedArguments(@"C:\x.exe", "", @"C:\a & b's"));
            StringAssert.Contains(OpenHere.ElevatedArguments(@"C:\x.exe", "", @"C:\100%TEMP%"), "\"C:\\100\"^%\"TEMP\"^%\"\"");
        }

        [TestMethod]
        public void ArgumentsReachTheProgramUnchanged() {
            StringAssert.Contains(OpenHere.ElevatedArguments(@"C:\x.exe", "-c \"a & b\" & c", @"C:\"), "\"C:\\x.exe\" -c \"a & b\" ^& c");
        }
    }
}
