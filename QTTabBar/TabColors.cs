using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using Microsoft.Win32;

namespace QTTabBarLib {
    // a color to choose from in the menu of a tab.
    [Serializable]
    [DataContract]
    public class TabColor {
        [DataMember]
        public string Name { get; set; }
        [DataMember]
        public Color Color { get; set; }
    }

    // colors of single tabs. they are remembered for the folder.
    internal static class TabColors {
        public const int StyleFull = 0;
        public const int StyleFade = 1;
        public const int StyleCircle = 2;
        public const int CircleSpace = 18;
        private const int CircleSize = 14;
        private const string KeyPath = RegConst.Root + "TabColors";

        public static List<TabColor> MakeDefault() {
            return new List<TabColor> {
                new TabColor { Name = "Yellow", Color = Color.FromArgb(255, 193, 7) },
                new TabColor { Name = "Green", Color = Color.FromArgb(139, 195, 74) },
                new TabColor { Name = "Blue", Color = Color.FromArgb(3, 169, 244) },
                new TabColor { Name = "Red", Color = Color.FromArgb(244, 67, 54) },
                new TabColor { Name = "Purple", Color = Color.FromArgb(156, 39, 176) }
            };
        }

        public static Color Get(string path) {
            if(string.IsNullOrEmpty(path)) return Color.Empty;
            using(RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath)) {
                object value = key == null ? null : key.GetValue(path);
                return value is int ? Color.FromArgb((int)value) : Color.Empty;
            }
        }

        public static void Set(string path, Color color) {
            if(string.IsNullOrEmpty(path)) return;
            using(RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath)) {
                if(color.IsEmpty) {
                    key.DeleteValue(path, false);
                }
                else {
                    key.SetValue(path, color.ToArgb(), RegistryValueKind.DWord);
                }
            }
        }

        private static int Alpha(bool selected, bool fade) {
            return selected ? 235 : fade ? 175 : 125;
        }

        public static void Paint(Graphics g, Rectangle rect, Color color, bool selected) {
            if(rect.Width <= 0 || rect.Height <= 0) return;
            bool fade = Config.Skin.TabColorStyle == StyleFade;
            color = Color.FromArgb(Alpha(selected, fade), color);
            if(fade) {
                PaintFade(g, rect, color);
                return;
            }
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillRectangle(brush, rect);
            }
        }

        // the color at the bottom, more and more see-through towards the top.
        public static void PaintFade(Graphics g, Rectangle rect, Color color) {
            // one pixel taller, or the brush starts over in the first line.
            Rectangle area = new Rectangle(rect.X, rect.Y - 1, rect.Width, rect.Height + 1);
            using(LinearGradientBrush brush = new LinearGradientBrush(area, Color.FromArgb(0, color), color, LinearGradientMode.Vertical)) {
                g.FillRectangle(brush, rect);
            }
        }

        // colors a picture of a tab, and leaves its see-through parts as they are.
        public static void Tint(Bitmap bitmap, Color color, bool selected) {
            bool fade = Config.Skin.TabColorStyle == StyleFade;
            int width = bitmap.Width, height = bitmap.Height, alpha = Alpha(selected, fade);
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int[] pixels = new int[width * height];
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            for(int y = 0; y < height; y++) {
                double part = alpha / 255.0 * (fade ? (y + 1.0) / height : 1);
                for(int x = 0; x < width; x++) {
                    Color pixel = Color.FromArgb(pixels[y * width + x]);
                    pixels[y * width + x] = Color.FromArgb(pixel.A, AccentColor.Mix(pixel, color, part)).ToArgb();
                }
            }
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bitmap.UnlockBits(data);
        }

        public static void PaintCircle(Graphics g, Rectangle space, Color color) {
            SmoothingMode smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = CircleSize * space.Width / CircleSpace;
            RectangleF circle = new RectangleF(space.X + (space.Width - size) / 2f, space.Y + (space.Height - size) / 2f, size, size);
            using(SolidBrush brush = new SolidBrush(Color.FromArgb(255, color)))
            using(Pen border = new Pen(Color.FromArgb(70, QTUtility.InNightMode ? Color.White : Color.Black))) {
                g.FillEllipse(brush, circle);
                g.DrawEllipse(border, circle);
            }
            g.SmoothingMode = smoothing;
        }

        // the text keeps its color as long as it can be read on a tab that is colored as a whole.
        public static Color TextOn(Color color, Color text, bool selected) {
            if(color.IsEmpty || Config.Skin.TabColorStyle != StyleFull) return text;
            Color behind = QTUtility.InNightMode ? Color.FromArgb(32, 32, 32) : Color.White;
            Color back = AccentColor.Mix(behind, color, Alpha(selected, false) / 255.0);
            if(AccentColor.Contrast(back, text) >= 3) return text;
            return AccentColor.Contrast(back, Color.White) >= AccentColor.Contrast(back, Color.Black) ? Color.White : Color.Black;
        }

        // the small picture in the menu.
        public static Bitmap MakeSwatch(Color color, bool ticked) {
            Bitmap bitmap = new Bitmap(16, 16);
            using(Graphics g = Graphics.FromImage(bitmap))
            using(SolidBrush brush = new SolidBrush(Color.FromArgb(255, color)))
            using(Pen border = new Pen(Color.FromArgb(150, 128, 128, 128)))
            using(Pen tick = new Pen(AccentColor.TextOn(color), 2)) {
                g.FillRectangle(brush, 1, 1, 14, 14);
                g.DrawRectangle(border, 0, 0, 15, 15);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if(ticked) g.DrawLines(tick, new Point[] { new Point(4, 8), new Point(7, 11), new Point(12, 5) });
            }
            return bitmap;
        }
    }
}
