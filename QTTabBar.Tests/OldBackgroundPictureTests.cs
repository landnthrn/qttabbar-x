using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class OldBackgroundPictureTests {
        private string folder;

        [TestInitialize]
        public void MakeFolder() {
            folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
        }

        [TestCleanup]
        public void RemoveFolder() {
            Directory.Delete(folder, true);
        }

        private Config._Skin Read(string values) {
            string file = Path.Combine(folder, "config.ini");
            File.WriteAllText(file, "[hook]\r\nenabled=false\r\n[image]\r\n" + values, Encoding.Unicode);
            Config._Skin skin = new Config._Skin();
            Assert.IsTrue(OldBackgroundPicture.Read(file, skin));
            return skin;
        }

        [TestMethod]
        public void NothingChangesWithoutTheFile() {
            Config._Skin skin = new Config._Skin();
            Assert.IsFalse(OldBackgroundPicture.Read(Path.Combine(folder, "config.ini"), skin));
            Assert.IsFalse(skin.UseBackgroundPicture);
        }

        [TestMethod]
        public void AllValuesAreTakenOver() {
            string picture = Path.Combine(folder, "\u5199\u771f.jpg");
            File.WriteAllText(picture, "");
            Config._Skin skin = Read("enabled=true\r\nimgPath=" + picture + "\r\nposType=5\r\nimgAlpha=92\r\nrandom=true\r\nrandomFolder=" + folder + "\r\nfolder=none\r\n");
            Assert.IsTrue(skin.UseBackgroundPicture);
            Assert.AreEqual(picture, skin.BackgroundPictureFile);
            Assert.AreEqual(5, skin.BackgroundPicturePosition);
            Assert.AreEqual(36, skin.BackgroundPictureOpacity);
            Assert.IsTrue(skin.CycleBackgroundPictures);
            Assert.AreEqual(folder, skin.BackgroundPictureFolder);
        }

        [TestMethod]
        public void TheFirstPictureOfTheFolderIsUsedWithoutAChosenOne() {
            File.WriteAllText(Path.Combine(folder, "a.txt"), "");
            File.WriteAllText(Path.Combine(folder, "c.png"), "");
            File.WriteAllText(Path.Combine(folder, "b.PNG"), "");
            Assert.AreEqual(Path.Combine(folder, "b.PNG"), Read("imgPath=\r\nfolder=" + folder).BackgroundPictureFile);
        }

        [TestMethod]
        public void ItStaysOffWithoutAnyPicture() {
            Assert.IsFalse(Read("enabled=true\r\nfolder=" + Path.Combine(folder, "missing")).UseBackgroundPicture);
        }
    }
}
