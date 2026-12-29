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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace QTTabBarLib {
    // the small lock on a folder icon, like on locked tabs. uses the custom lock image if there is one.
    internal static class LockIcon {
        private static Bitmap custom;
        private static string customFile;

        public static void Draw(Graphics g, Rectangle icon) {
            Bitmap own = GetCustom();
            Image image = own ?? Resources_Image.imgLocked;
            // the built-in lock is 9 x 11, made for an icon of 16.
            Size room = new Size(icon.Width * 11 / 16, icon.Height * 11 / 16);
            Size size = TabButtonImageGeometry.FitWithin(own == null ? new Size(room.Width * 9 / 11, room.Height) : own.Size, room);
            GraphicsState state = g.Save();
            g.InterpolationMode = size == image.Size ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, new Rectangle(icon.Right - size.Width, icon.Bottom - size.Height, size.Width, size.Height));
            g.Restore(state);
            if(own == null) image.Dispose();
        }

        // a copy of the icon with the lock on it.
        public static Bitmap On(Image icon) {
            Bitmap result = new Bitmap(icon.Width, icon.Height);
            using(Graphics g = Graphics.FromImage(result)) {
                Rectangle all = new Rectangle(0, 0, icon.Width, icon.Height);
                g.DrawImage(icon, all);
                Draw(g, all);
            }
            return result;
        }

        private static Bitmap GetCustom() {
            string file = Config.Skin.UseLockIconImage ? Config.Skin.LockIconImageFile : null;
            if(file == customFile) return custom;
            customFile = file;
            custom = null;
            if(string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
            try {
                custom = QTabControl.LoadBitmapWithoutLock(file);
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "LockIcon.GetCustom");
            }
            return custom;
        }
    }
}
