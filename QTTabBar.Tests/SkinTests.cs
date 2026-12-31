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

        private static void AreOn(bool color, bool picture, AreaBackground background) {
            Assert.AreEqual(color, background.UseColor);
            Assert.AreEqual(picture, background.UsePicture);
        }

        [TestMethod]
        public void OldBarColorIsKept() {
            AreaBackground background = Old(true, Color.Red, 0, false, "", false);
            AreOn(true, false, background);
            Assert.AreEqual(Color.Red.ToArgb(), background.Color.ToArgb());
            Assert.AreEqual(TabColors.StyleFadeUp, Old(true, Color.Red, 1, false, "", false).Style);
        }

        [TestMethod]
        public void OldDefaultBarColorsAreDropped() {
            AreOn(false, false, Old(true, Color.White, 0, false, "", false));
            AreOn(false, false, Old(true, Color.Black, 0, false, "", false));
            AreOn(false, false, Old(true, Color.Red, 0, false, "", true));
        }

        [TestMethod]
        public void OldPictureGoesBeforeTheColor() {
            AreOn(false, true, Old(true, Color.Red, 0, true, @"C:\a.png", false));
            AreOn(true, false, Old(true, Color.Red, 0, true, "", false));
            AreOn(false, false, Old(false, Color.Red, 0, false, "", false));
        }

        [TestMethod]
        public void OldKindsAreConvertedOnce() {
            AreOn(false, false, new AreaBackground { Kind = 0 }.Checked());
            AreOn(false, false, new AreaBackground { Kind = 1 }.Checked());
            AreOn(true, false, new AreaBackground { Kind = 2 }.Checked());
            AreaBackground background = new AreaBackground { Kind = 3 }.Checked();
            AreOn(false, true, background);
            background.UseColor = true;
            AreOn(true, true, background.Checked());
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
        public void BarsAreOnlyCoveredWhenExplorerIsInTheOtherMode() {
            const int white = 0xffffff, darkGray = 0x202020, seeThrough = 0, outside = -1;
            Assert.IsTrue(AreaBackground.IsFromOtherMode(white, true, false));
            Assert.IsFalse(AreaBackground.IsFromOtherMode(darkGray, true, false));
            Assert.IsFalse(AreaBackground.IsFromOtherMode(white, false, true));
            Assert.IsFalse(AreaBackground.IsFromOtherMode(darkGray, false, false));
            Assert.IsTrue(AreaBackground.IsFromOtherMode(darkGray, false, true));
            Assert.IsFalse(AreaBackground.IsFromOtherMode(seeThrough, false, true));
            Assert.IsFalse(AreaBackground.IsFromOtherMode(outside, true, false));
        }

        private static Config._Skin Skin(params object[] values) {
            Dictionary<string, object> saved = new Dictionary<string, object>();
            for(int i = 0; i < values.Length; i += 2) saved.Add((string)values[i], values[i + 1]);
            return ConfigManager.MakeSkin(saved);
        }

        private const int TopLeft = 0, AllCorners = 2;

        private static string Json(params object[] values) {
            string text = "";
            for(int i = 0; i < values.Length; i += 2) text += (i > 0 ? "," : "") + "\"" + values[i] + "\":" + values[i + 1];
            return "{" + text + "}";
        }

        private static string Json(Color color) {
            return "{\"knownColor\":0,\"name\":null,\"state\":2,\"value\":" + (uint)color.ToArgb() + "}";
        }

        private static string OldLine(bool on, Color color) {
            return Json("AutoColor", "false", "Color", Json(color), "On", on ? "true" : "false", "Thickness", 2);
        }

        [TestMethod]
        public void OldTabStylesAreKept() {
            Assert.IsTrue(Skin().TabOutline.On && Skin().OutlineStyle == TopLeft);
            Assert.IsFalse(Skin("OriginalTabLook", 1).TabOutline.On);
            Assert.IsFalse(Skin("TabStyle", 0, "BoxesHighlight", 0, "PillsOutline", 1).TabOutline.On);
            Assert.AreEqual(TopLeft, Skin("TabStyle", 0, "PillsOutline", 1).OutlineStyle);
            Config._Skin pills = Skin("TabStyle", 2, "PillsOutline", 1, "PillsRound", 1);
            Assert.IsTrue(pills.TabStyle == 2 && pills.TabOutline.On && pills.OutlineStyle == AllCorners);
            Assert.IsFalse(Skin("TabStyle", 2).TabOutline.On);
            Assert.AreEqual(4, Skin("TabStyle", 2, "PillsRound", 0).TabStyle);
            Config._Skin underline = Skin("TabStyle", 3, "UnderlineShort", 1);
            Assert.IsTrue(underline.TabStyle == 0 && underline.TabUnderline.On && underline.UnderlineShort && !underline.TabOutline.On);
        }

        [TestMethod]
        public void OldEdgeBecomesAnOutlineStyle() {
            Config._Skin skin = Skin("TabStyle", 0, "TabEdge", OldLine(true, Color.Red), "TabOutline", OldLine(false, Color.Blue), "TabUnderline", OldLine(true, Color.Lime));
            Assert.IsTrue(skin.TabOutline.On && !skin.TabOutline.AutoColor);
            Assert.AreEqual(TopLeft, skin.OutlineStyle);
            Assert.AreEqual(2, skin.TabOutline.Thickness);
            Assert.AreEqual(Color.Red.ToArgb(), skin.TabOutline.ActiveColor.ToArgb());
            Assert.AreEqual(Color.FromArgb(165, Color.Red).ToArgb(), skin.TabOutline.HotColor.ToArgb());
            Assert.AreEqual(Color.FromArgb(102, Color.Red).ToArgb(), skin.TabOutline.InactiveColor.ToArgb());
            Assert.IsTrue(skin.TabUnderline.ActiveColor.A == 255 && skin.TabUnderline.HotColor.A == 0 && skin.TabUnderline.InactiveColor.A == 0);
            skin = Skin("TabStyle", 1, "TabEdge", OldLine(true, Color.Red), "TabOutline", OldLine(true, Color.Blue));
            Assert.AreEqual(AllCorners, skin.OutlineStyle);
            Assert.AreEqual(Color.Blue.ToArgb(), skin.TabOutline.ActiveColor.ToArgb());
        }

        [TestMethod]
        public void OldTabHeightLooksTheSame() {
            Config._Skin boxes = Skin("TabStyle", 0, "TabHeight", 30), rounded = Skin("TabStyle", 1, "TabHeight", 30);
            Assert.IsTrue(boxes.TabHeight == 28 && boxes.ActiveTabExtraHeight == 2);
            Assert.IsTrue(rounded.TabHeight == 30 && rounded.ActiveTabExtraHeight == 0);
            Config._Skin saved = Skin("TabStyle", 0, "TabHeight", 30, "OutlineStyle", 1, "ActiveTabExtraHeight", 5);
            Assert.IsTrue(saved.TabHeight == 30 && saved.ActiveTabExtraHeight == 5);
            Assert.AreEqual(20, Skin("OutlineStyle", 1, "ActiveTabExtraHeight", 99).ActiveTabExtraHeight);
        }

        [TestMethod]
        public void PickedTextColorsAreKept() {
            string red = Json(Color.Red);
            Config._Skin skin = Skin("SkinAutoColorChangeClose", 1, "TabTextActiveColor", red, "ToolBarTextShadowColor", red, "TabHotTitleShadow", 0);
            Assert.IsFalse(skin.TabTextAutoColor);
            Assert.AreEqual(Color.Red.ToArgb(), skin.TabTextActiveColor.ToArgb());
            Assert.IsFalse(skin.ToolBarShadowAutoColor);
            Assert.AreEqual(Color.Red.ToArgb(), skin.ToolBarTextShadowHotColor.ToArgb());
            Assert.IsTrue(!skin.TabShadowAutoColor && skin.TabShadHotColor.A == 0 && skin.TabShadActiveColor.A == 255);
            Assert.IsTrue(skin.ToolBarTextAutoColor);
            Assert.IsTrue(Skin("SkinAutoColorChangeClose", 0, "TabTextActiveColor", red).TabTextAutoColor);
            Assert.IsTrue(Skin().TabTextAutoColor && Skin().TabShadowAutoColor);
        }

        [TestMethod]
        public void OldTabColorIsKeptForAllStates() {
            Config._Skin skin = Skin("ActiveTabColorStrength", 100);
            Assert.AreEqual(255, skin.TabActiveColor.A);
            Assert.AreEqual(new AreaBackground().Color.A, skin.TabBackground.Color.A);
            Assert.IsTrue(skin.TabHotColor.A > skin.TabBackground.Color.A && skin.TabHotColor.A < 255);
        }

        [TestMethod]
        public void BrokenTabLinesAreRepaired() {
            Assert.AreEqual(1, new TabLine { Thickness = 0 }.Checked().Thickness);
            Assert.AreEqual(10, new TabLine { Thickness = 99 }.Checked().Thickness);
            TabLine line = new TabLine { ActiveColor = Color.Empty }.Checked();
            Assert.IsFalse(line.ActiveColor.IsEmpty || line.InactiveColor.IsEmpty);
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
