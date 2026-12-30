using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class BatchRenameTests {
        private string folder;

        [TestInitialize]
        public void MakeFolder() {
            folder = Path.Combine(Path.GetTempPath(), "BatchRenameTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TestCleanup]
        public void RemoveFolder() {
            Directory.Delete(folder, true);
        }

        // every file contains its first name, so it's clear which one it is afterwards.
        private void Make(params string[] names) {
            foreach(string name in names) {
                string path = Path.Combine(folder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, name);
            }
        }

        private string Now() {
            return string.Join(", ", Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                    .Select(path => path.Substring(folder.Length + 1) + "=" + File.ReadAllText(path)).OrderBy(x => x, StringComparer.Ordinal));
        }

        private List<RenameItem> Plan(RenameRules rules, bool folders = false, bool subfolders = false) {
            List<RenameItem> items = BatchRename.Collect(folder, true, folders, subfolders, 5000);
            BatchRename.Plan(items, rules);
            return items;
        }

        private static RenameItem Item(string folder, string oldName, string newName) {
            return new RenameItem { Folder = folder, OldName = oldName, NewName = newName };
        }

        [TestMethod]
        public void NumbersFollowTheOrderInExplorer() {
            Make("p10.jpg", "p2.jpg", "p1.png");
            Assert.AreEqual("Trip 001.png, Trip 002.jpg, Trip 003.jpg",
                    string.Join(", ", Plan(new RenameRules { NewName = "Trip ###" }).Select(item => item.NewName)));
            Assert.AreEqual("a 5.png, a 6.jpg, a 7.jpg",
                    string.Join(", ", Plan(new RenameRules { NewName = "a", FirstNumber = 5 }).Select(item => item.NewName)));
        }

        [TestMethod]
        public void FindAndReplaceTakesTheTextAsItIs() {
            Make("A.b (1).txt");
            Assert.AreEqual("$1.b (1).txt", Plan(new RenameRules { Find = "a", Replace = "$1" })[0].NewName);
            Assert.AreEqual("A.b (1).txt", Plan(new RenameRules { Find = "a", Replace = "x", MatchCase = true })[0].NewName);
            Assert.AreEqual("A.b .txt", Plan(new RenameRules { Find = "(1)" })[0].NewName);
            Assert.AreEqual("A.b (1).txt", Plan(new RenameRules { Find = "txt", Replace = "md" })[0].NewName);
            Assert.AreEqual("A.b (1).md", Plan(new RenameRules { Find = "txt", Replace = "md", ChangeExtension = true })[0].NewName);
            Assert.AreEqual("b.A (1).txt", Plan(new RenameRules { Find = @"(\w)\.(\w)", Replace = "$2.$1", UseRegex = true })[0].NewName);
            Assert.AreEqual("a.b (1).txt", Plan(new RenameRules { Letters = LetterCase.Lower })[0].NewName);
        }

        [TestMethod]
        public void BadNamesAreNotRenamed() {
            Make("one.txt", "two.txt");
            foreach(string bad in new[] { "a:b", "a/b", "a\\b", "..\\x", "a?", " a" }) {
                Assert.AreEqual(RenameProblem.BadName, Plan(new RenameRules { Find = "one", Replace = bad })[0].Problem, bad);
            }
            Assert.AreEqual(RenameProblem.BadName, Plan(new RenameRules { Find = "one", Replace = "con" })[0].Problem);
            Assert.AreEqual(RenameProblem.BadName, Plan(new RenameRules { Find = "one.txt", Replace = "", ChangeExtension = true })[0].Problem);
            Assert.AreEqual(RenameProblem.TooLong, Plan(new RenameRules { Find = "one", Replace = new string('a', 260) })[0].Problem);
        }

        [TestMethod]
        public void NothingIsOverwritten() {
            Make("a.txt", "b.txt", "x1.txt", "x2.txt");
            List<RenameItem> items = Plan(new RenameRules { Find = "a", Replace = "b" });
            Assert.AreEqual(RenameProblem.NameTaken, items[0].Problem);
            Assert.AreEqual(0, BatchRename.Execute(items, false).Count);

            items = Plan(new RenameRules { Find = "x.", Replace = "y", UseRegex = true });
            Assert.AreEqual(1, items.Count(item => item.Problem == RenameProblem.NameTaken));
            BatchRename.Execute(items, false);
            Assert.AreEqual("a.txt=a.txt, b.txt=b.txt, x2.txt=x2.txt, y.txt=x1.txt", Now());
        }

        [TestMethod]
        public void AFileThatAppearsLaterIsNotOverwritten() {
            Make("a.txt");
            List<RenameItem> items = Plan(new RenameRules { Find = "a", Replace = "b" });
            Make("b.txt");
            Assert.AreEqual(0, BatchRename.Execute(items, false).Count);
            Assert.AreEqual(RenameProblem.Failed, items[0].Problem);
            Assert.IsNotNull(items[0].Error);
            Assert.AreEqual("a.txt=a.txt, b.txt=b.txt", Now());
        }

        [TestMethod]
        public void NamesCanMoveUpOrSwap() {
            Make("1.txt", "2.txt", "3.txt");
            List<RenameItem> items = Plan(new RenameRules { NewName = "#", FirstNumber = 2 });
            Assert.IsTrue(items.All(item => item.Problem == RenameProblem.None));
            List<RenameItem> undo = BatchRename.Execute(items, false);
            Assert.AreEqual("2.txt=1.txt, 3.txt=2.txt, 4.txt=3.txt", Now());
            Assert.AreEqual(3, BatchRename.Execute(undo, true).Count);
            Assert.AreEqual("1.txt=1.txt, 2.txt=2.txt, 3.txt=3.txt", Now());

            BatchRename.Execute(new List<RenameItem> { Item(folder, "1.txt", "2.txt"), Item(folder, "2.txt", "1.txt") }, false);
            Assert.AreEqual("1.txt=2.txt, 2.txt=1.txt, 3.txt=3.txt", Now());
        }

        [TestMethod]
        public void AFileInUseKeepsItsNameAndNothingGetsLost() {
            Make("1.txt", "2.txt", "3.txt");
            List<RenameItem> items = Plan(new RenameRules { NewName = "#", FirstNumber = 2 });
            using(File.Open(Path.Combine(folder, "2.txt"), FileMode.Open, FileAccess.Read, FileShare.Read)) {
                BatchRename.Execute(items, false);
            }
            Assert.AreEqual("1.txt=1.txt, 2.txt=2.txt, 4.txt=3.txt", Now());
            Assert.AreEqual(2, items.Count(item => item.Problem == RenameProblem.Failed));
        }

        [TestMethod]
        public void OnlyTheLettersCanChange() {
            Make(@"Sub\One.txt", "Two.txt");
            List<RenameItem> undo = BatchRename.Execute(Plan(new RenameRules { Letters = LetterCase.Upper }, true, true), false);
            Assert.AreEqual(@"SUB\ONE.txt=Sub\One.txt, TWO.txt=Two.txt", Now());
            BatchRename.Execute(undo, true);
            Assert.AreEqual(@"Sub\One.txt=Sub\One.txt, Two.txt=Two.txt", Now());
        }

        [TestMethod]
        public void FoldersInFoldersAndBack() {
            Make(@"a\a\a.txt", @"a\a2.txt");
            List<RenameItem> items = Plan(new RenameRules { Find = "a", Replace = "b" }, true, true);
            Assert.AreEqual(4, items.Count);
            List<RenameItem> undo = BatchRename.Execute(items, false);
            Assert.AreEqual(@"b\b2.txt=a\a2.txt, b\b\b.txt=a\a\a.txt", Now());
            Assert.AreEqual(4, BatchRename.Execute(undo, true).Count);
            Assert.AreEqual(@"a\a2.txt=a\a2.txt, a\a\a.txt=a\a\a.txt", Now());
        }

        [TestMethod]
        public void HiddenFilesAreLeftAlone() {
            Make("a.txt", "desktop.ini");
            File.SetAttributes(Path.Combine(folder, "desktop.ini"), FileAttributes.Hidden);
            Assert.AreEqual("a.txt", Plan(new RenameRules()).Single().OldName);
            Make(@"sub\b.txt");
            Assert.AreEqual(1, Plan(new RenameRules()).Count);
            Assert.AreEqual(2, Plan(new RenameRules(), false, true).Count);
        }
    }
}
