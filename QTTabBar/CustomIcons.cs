//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace QTTabBarLib {
    // icons that the user picked. they can be .ico files or images.
    internal static class CustomIcons {
        private const int NormalSize = 16;

        private static bool IsIco(string file) {
            return Path.GetExtension(file).PathEquals(".ico");
        }

        // null if there is no file that works. size only matters for .ico files, which have several.
        public static Bitmap Load(bool use, string file, int size) {
            if(!use || string.IsNullOrEmpty(file)) return null;
            try {
                if(!File.Exists(file)) return null;
                if(!IsIco(file)) return QTabControl.LoadBitmapWithoutLock(file);
                byte[] data = File.ReadAllBytes(file);
                ArraySegment<byte>? png;
                Size best = IcoSizes.Best(data, size, out png);
                if(png != null) {
                    using(MemoryStream stream = new MemoryStream(data, png.Value.Offset, png.Value.Count))
                    using(Bitmap bitmap = new Bitmap(stream)) {
                        return new Bitmap(bitmap);
                    }
                }
                using(MemoryStream stream = new MemoryStream(data))
                using(Icon icon = new Icon(stream, best)) {
                    return icon.ToBitmap();
                }
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "custom icon");
                return null;
            }
        }

        // the size to show it in, without display scaling. for .ico files it's always the normal one.
        public static Size ShownSize(string file, Bitmap image) {
            return IsIco(file) ? new Size(NormalSize, NormalSize) : image.Size;
        }

        // a picture of a fixed size, with the icon in the middle.
        public static Bitmap Fitted(bool use, string file, int size) {
            using(Bitmap icon = Load(use, file, size)) {
                if(icon == null) return null;
                Bitmap result = new Bitmap(size, size);
                using(Graphics g = Graphics.FromImage(result)) {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    Rectangle all = new Rectangle(0, 0, size, size);
                    g.DrawImage(icon, TabButtonImageGeometry.CenterWithin(all, TabButtonImageGeometry.FitWithin(icon.Size, all.Size)));
                }
                return result;
            }
        }
    }
}
