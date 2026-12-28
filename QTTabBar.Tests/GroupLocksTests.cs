using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class GroupLocksTests {
        [TestMethod]
        public void OldGroupsHaveNoLocks() {
            CollectionAssert.AreEqual(new[] { false, false }, GroupLocks.Match(new[] { @"C:\A", @"C:\B" }, null));
        }

        [TestMethod]
        public void LocksFollowTheirFolderWhateverTheOrder() {
            CollectionAssert.AreEqual(new[] { false, true, true },
                    GroupLocks.Match(new[] { @"C:\A", @"C:\B", @"C:\C" }, new[] { @"c:\c", @"C:\B", @"C:\Gone" }));
        }

        [TestMethod]
        public void OneLockCountsForOneOfTwoSameFolders() {
            CollectionAssert.AreEqual(new[] { true, false }, GroupLocks.Match(new[] { @"C:\A", @"C:\A" }, new[] { @"C:\A" }));
            CollectionAssert.AreEqual(new[] { true, true }, GroupLocks.Match(new[] { @"C:\A", @"C:\A" }, new[] { @"C:\A", @"C:\A" }));
        }
    }
}
