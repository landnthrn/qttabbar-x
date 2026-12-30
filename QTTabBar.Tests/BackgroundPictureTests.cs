using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class BackgroundPictureTests {
        private const string Ini = "[hook]\r\nenabled=false\r\n\r\n[image]\r\nenabled=false\r\n# 位置\r\nposType=3\r\nimgAlpha= 255\r\n" +
                "folder=Image\r\ncustom=false\r\nimgPath=\r\n\r\n#[C:\\x]\r\n#img=a.png\r\n[C:\\y]\r\nimg=b.png\r\nposType=9\r\n";

        [TestMethod]
        public void OnlyTheImageSectionChanges() {
            string text = BackgroundPicture.SetValues(Ini, new Dictionary<string, string> { { "enabled", "true" }, { "posType", "6" }, { "imgAlpha", "10" }, { "random", "true" } });
            Assert.AreEqual(Ini.Replace("[image]\r\nenabled=false", "[image]\r\nrandom=true\r\nenabled=true")
                    .Replace("posType=3", "posType=6").Replace("imgAlpha= 255", "imgAlpha=10"), text);
        }

        [TestMethod]
        public void AMissingSectionIsAdded() {
            var values = new Dictionary<string, string> { { "enabled", "true" } };
            Assert.AreEqual("[image]\r\nenabled=true\r\n", BackgroundPicture.SetValues("", values));
            Assert.AreEqual("[hook]\r\nenabled=false\r\n[image]\r\nenabled=true\r\n", BackgroundPicture.SetValues("[hook]\r\nenabled=false\r\n", values));
        }

        [TestMethod]
        public void SavedSettingsAreReadBackTheSame() {
            string file = Path.GetTempFileName();
            try {
                File.WriteAllText(file, Ini, new UTF8Encoding(false));
                BackgroundPicture before = BackgroundPicture.Load(file);
                Assert.IsTrue(before.Matches(new BackgroundPicture()));
                var picture = new BackgroundPicture { Enabled = true, PictureFile = @"C:\фото\写真 é.png", Position = 5, Opacity = 37, Random = true, Folder = @"D:\pics" };
                Assert.IsTrue(picture.Save(file));
                Assert.IsTrue(BackgroundPicture.Load(file).Matches(picture));
                Assert.IsFalse(before.Matches(picture));
                picture.Random = false;
                Assert.IsTrue(picture.Save(file));
                string text = BackgroundPicture.ReadText(File.ReadAllBytes(file));
                Assert.IsTrue(BackgroundPicture.Load(file).Matches(picture));
                StringAssert.Contains(text, "\r\nfolder=none\r\n");
                StringAssert.Contains(text, "# 位置\r\n");
                StringAssert.Contains(text, "[C:\\y]\r\nimg=b.png\r\nposType=9");
            }
            finally {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void EveryOpacitySurvivesSaving() {
            for(int percent = 1; percent <= 100; percent++) {
                Assert.AreEqual(percent, (int)System.Math.Round((int)System.Math.Round(percent * 2.55) / 2.55));
            }
        }
    }
}
