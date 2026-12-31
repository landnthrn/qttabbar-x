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

using System.Collections.Generic;
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QTTabBarLib;

namespace QTTabBar.Tests {
    [TestClass]
    public class SkinTests {
        private const string Key = @"Software\QTTabBar\Config\Skin\";
        private const string Head = "Windows Registry Editor Version 5.00\r\n\r\n[HKEY_CURRENT_USER\\Software\\QTTabBar\\Config\\Skin]\r\n";

        private static BarBackground Old(bool useColor, Color color, int style, bool usePicture, string file, bool glass) {
            return BarBackground.FromOldSettings(useColor, color, style, usePicture, file, StretchMode.Full,
                    System.Windows.Forms.Padding.Empty, glass);
        }

        [TestMethod]
        public void OldBarColorIsKept() {
            BarBackground background = Old(true, Color.Red, 0, false, "", false);
            Assert.AreEqual(BarBackground.SingleColor, background.Kind);
            Assert.AreEqual(Color.Red.ToArgb(), background.Color.ToArgb());
            Assert.AreEqual(TabColors.StyleFadeUp, Old(true, Color.Red, 1, false, "", false).Style);
        }

        [TestMethod]
        public void OldDefaultBarColorsBecomeAutomatic() {
            Assert.AreEqual(BarBackground.Automatic, Old(true, Color.White, 0, false, "", false).Kind);
            Assert.AreEqual(BarBackground.Automatic, Old(true, Color.Black, 0, false, "", false).Kind);
            Assert.AreEqual(BarBackground.Automatic, Old(true, Color.Red, 0, false, "", true).Kind);
        }

        [TestMethod]
        public void OldPictureGoesBeforeTheColor() {
            Assert.AreEqual(BarBackground.Picture, Old(true, Color.Red, 0, true, @"C:\a.png", false).Kind);
            Assert.AreEqual(BarBackground.SingleColor, Old(true, Color.Red, 0, true, "", false).Kind);
            Assert.AreEqual(BarBackground.Nothing, Old(false, Color.Red, 0, false, "", false).Kind);
        }

        [TestMethod]
        public void BrokenBackgroundValuesAreRepaired() {
            BarBackground background = new BarBackground { Kind = 9, Style = TabColors.StyleCircle, PictureFile = null, PictureOpacity = 0 }.Checked();
            Assert.AreEqual(BarBackground.Picture, background.Kind);
            Assert.AreEqual(TabColors.StyleFull, background.Style);
            Assert.AreEqual("", background.PictureFile);
            Assert.AreEqual(1, background.PictureOpacity);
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
