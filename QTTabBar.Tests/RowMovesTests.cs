using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class RowMovesTests {
        [TestMethod]
        public void CopiesGetTheNextFreeNumber() {
            Assert.AreEqual("Work (2)", RowMoves.CopyName("Work", new[] { "Work" }));
            Assert.AreEqual("Work (4)", RowMoves.CopyName("Work", new[] { "Work", "work (2)", "Work (3)" }));
            Assert.AreEqual("Work (3)", RowMoves.CopyName("Work (2)", new[] { "Work", "Work (2)" }));
        }

        private static string Move(string moving, int index) {
            List<string> list = "a b c d e".Split(' ').ToList();
            RowMoves.Move(moving.Split(' '), row => list, list, index);
            return string.Join(" ", list);
        }

        [TestMethod]
        public void MovesInsideAList() {
            Assert.AreEqual("b c a d e", Move("a", 3));
            Assert.AreEqual("d a b c e", Move("d", 0));
            Assert.AreEqual("b c d e a", Move("a", 5));
            Assert.AreEqual("a c e b d", Move("b d", 5));
            Assert.AreEqual("a c b d e", Move("b d", 3));
        }

        [TestMethod]
        public void DroppingOnItsOwnPlaceChangesNothing() {
            Assert.AreEqual("a b c d e", Move("b", 1));
            Assert.AreEqual("a b c d e", Move("b", 2));
            Assert.AreEqual("a b c d e", Move("b c", 2));
        }

        [TestMethod]
        public void MovesFromSeveralLists() {
            List<string> one = new List<string> { "a", "b" }, two = new List<string> { "c", "d" };
            RowMoves.Move(new[] { "a", "d" }, row => one.Contains((string)row) ? one : (IList)two, two, 1);
            Assert.AreEqual("b", string.Join(" ", one));
            Assert.AreEqual("c a d", string.Join(" ", two));
        }

        [TestMethod]
        public void LeavesOutKnownFolders() {
            object[] there = { @"C:\A", @"C:\B\" };
            Func<object, string> path = row => (string)row;
            Assert.AreEqual(@"C:\C", string.Join("|", RowMoves.WithoutKnown(new object[] { @"c:\a\", @"C:\C", @"C:\c", @"C:\b" }, there, path)));
            // rows of the list itself always stay.
            Assert.AreEqual(1, RowMoves.WithoutKnown(new[] { there[0] }, there, path).Count);
        }
    }

    [TestClass]
    public class PathShortenerTests {
        private static string Fit(string path, int length) {
            return PathShortener.Shorten(path, text => text.Length <= length);
        }

        [TestMethod]
        public void KeepsWhatFits() {
            Assert.AreEqual(@"C:\Users\me", Fit(@"C:\Users\me", 11));
            Assert.AreEqual(@"C:\", Fit(@"C:\", 3));
            Assert.AreEqual("", Fit(null, 3));
        }

        [TestMethod]
        public void LeavesOutTheMiddle() {
            const string path = @"C:\Users\me\Documents\Work\project-zone";
            Assert.AreEqual(@"C:\Users\...\Work\project-zone", Fit(path, 31));
            Assert.AreEqual(@"C:\Users\...\project-zone", Fit(path, 25));
            Assert.AreEqual(@"C:\...\project-zone", Fit(path, 20));
            Assert.AreEqual(@"...\project-zone", Fit(path, 16));
            Assert.AreEqual("project...", Fit(path, 10));
            Assert.AreEqual("...", Fit(path, 1));
        }

        [TestMethod]
        public void KeepsNetworkRootsAndShortensNames() {
            Assert.AreEqual(@"\\server\share\...\deep", Fit(@"\\server\share\one\two\deep", 24));
            Assert.AreEqual("A long gro...", Fit("A long group name", 13));
        }
    }
}
