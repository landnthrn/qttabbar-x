//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.
//    Copyright (C) 2007-2021  Quizo, Paul Accisano
//
//    QTTabBar is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    QTTabBar is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with QTTabBar.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class SkinTests {
        private const string Key = @"Software\QTTabBar\Config\Skin\";
        private const string Head = "Windows Registry Editor Version 5.00\r\n\r\n[HKEY_CURRENT_USER\\Software\\QTTabBar\\Config\\Skin]\r\n";

        private static AreaBackground Old(bool useColor, Color color, int style, bool usePicture, string file, bool glass) {
            return AreaBackground.FromOldSettings(useColor, color, style, usePicture, file, StretchMode.Full,
                    System.Windows.Forms.Padding.Empty, glass);
        }

        private static void AreOn(bool fitMode, bool color, bool picture, AreaBackground background) {
            Assert.AreEqual(fitMode, background.FitMode);
            Assert.AreEqual(color, background.UseColor);
            Assert.AreEqual(picture, background.UsePicture);
        }

        [TestMethod]
        public void OldBarColorIsKept() {
            AreaBackground background = Old(true, Color.Red, 0, false, "", false);
            AreOn(false, true, false, background);
            Assert.AreEqual(Color.Red.ToArgb(), background.Color.ToArgb());
            Assert.AreEqual(TabColors.StyleFadeUp, Old(true, Color.Red, 1, false, "", false).Style);
        }

        [TestMethod]
        public void OldDefaultBarColorsFitTheMode() {
            AreOn(true, false, false, Old(true, Color.White, 0, false, "", false));
            AreOn(true, false, false, Old(true, Color.Black, 0, false, "", false));
            AreOn(true, false, false, Old(true, Color.Red, 0, false, "", true));
        }

        [TestMethod]
        public void OldPictureGoesBeforeTheColor() {
            AreOn(false, false, true, Old(true, Color.Red, 0, true, @"C:\a.png", false));
            AreOn(false, true, false, Old(true, Color.Red, 0, true, "", false));
            AreOn(false, false, false, Old(false, Color.Red, 0, false, "", false));
        }

        [TestMethod]
        public void OldKindsAreConvertedOnce() {
            AreOn(true, false, false, new AreaBackground { Kind = 0 }.Checked());
            AreOn(false, false, false, new AreaBackground { Kind = 1 }.Checked());
            AreOn(false, true, false, new AreaBackground { Kind = 2 }.Checked());
            AreaBackground background = new AreaBackground { Kind = 3 }.Checked();
            AreOn(false, false, true, background);
            background.UseColor = true;
            AreOn(false, true, true, background.Checked());
        }

        [TestMethod]
        public void OldTabPictureAndColorAreKept() {
            AreaBackground background = AreaBackground.FromOldTabSettings(true, Color.Red, TabColors.StyleFadeRight, true, @"C:\a.png",
                    new System.Windows.Forms.Padding(3));
            Assert.IsTrue(background.UseColor && background.UsePicture);
            Assert.AreEqual(Color.Red, background.Color);
            Assert.AreEqual(TabColors.StyleFadeRight, background.Style);
            Assert.AreEqual(StretchMode.Full, background.Stretch);
            Assert.AreEqual(new System.Windows.Forms.Padding(3, 3, 4, 4), background.Margin);
        }

        [TestMethod]
        public void BrokenBackgroundValuesAreRepaired() {
            AreaBackground background = new AreaBackground { Style = TabColors.StyleCircle, PictureFile = null, PictureOpacity = 0, Stretch = (StretchMode)9 }.Checked();
            Assert.AreEqual(TabColors.StyleFull, background.Style);
            Assert.AreEqual("", background.PictureFile);
            Assert.AreEqual(1, background.PictureOpacity);
            Assert.AreEqual(StretchMode.Fill, background.Stretch);
        }

        [TestMethod]
        public void FillingPictureIsNotDistorted() {
            Assert.AreEqual(new Rectangle(0, 40, 200, 20), TabSkinGeometry.PartThatFills(new Size(100, 10), new Size(200, 100)));
            Assert.AreEqual(new Rectangle(50, 0, 100, 100), TabSkinGeometry.PartThatFills(new Size(10, 10), new Size(200, 100)));
        }

        [TestMethod]
        public void BestSizeInAnIcoFileIsFound() {
            byte[] file = new byte[6 + 3 * 16];
            file[4] = 3;
            file[6] = 32;
            file[22] = 0;       // 256
            file[38] = 16;
            ArraySegment<byte>? png;
            Assert.AreEqual(16, IcoSizes.Best(file, 15, out png).Width);
            Assert.AreEqual(32, IcoSizes.Best(file, 24, out png).Width);
            Assert.AreEqual(256, IcoSizes.Best(file, 48, out png).Width);
            Assert.IsNull(png);
            Assert.AreEqual(20, IcoSizes.Best(new byte[2], 20, out png).Width);
        }

        [TestMethod]
        public void SkinFileIsRead() {
            Dictionary<string, object> values = RegFileReader.Read(Head +
                    "\"TabHeight\"=dword:0000001e\r\n\"TabImageFile\"=\"C:\\\\a b\\\\c.png\"\r\n\"TabColors\"=\"[{\\\"Name\\\":\\\"x\\\"}]\"\r\n", Key);
            Assert.AreEqual(3, values.Count);
            Assert.AreEqual(30, values["TabHeight"]);
            Assert.AreEqual(@"C:\a b\c.png", values["TabImageFile"]);
            Assert.AreEqual("[{\"Name\":\"x\"}]", values["TabColors"]);
        }

        [TestMethod]
        public void SkinFileOfAnOlderVersionIsRead() {
            Dictionary<string, object> values = RegFileReader.Read(Head + "\"TabColors\"=\"[{\"Name\":\"x\"}]\"\n", Key);
            Assert.AreEqual("[{\"Name\":\"x\"}]", values["TabColors"]);
        }

        [TestMethod]
        public void OtherKeysInAFileAreIgnored() {
            Assert.AreEqual(0, RegFileReader.Read("[HKEY_CURRENT_USER\\Software\\Other]\r\n\"TabHeight\"=dword:00000001\r\n", Key).Count);
            Assert.AreEqual(1, RegFileReader.Read(Head + "\"TabHeight\"=dword:00000001\r\n[HKEY_CURRENT_USER\\Run]\r\n\"Bad\"=\"x\"\r\n", Key).Count);
        }
    }
}
