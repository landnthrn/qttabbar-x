using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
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
        // false for colors that were saved before they had an opacity.
        [DataMember]
        public bool HasOpacity { get; set; }

        public TabColor() {
        }

        public TabColor(string name, Color color) {
            Name = name;
            Color = color;
            HasOpacity = true;
        }
    }

    // colors of single tabs. they are remembered for the folder, or belong to the tab, depending on the setting.
    public static class TabColors {
        public const int StyleFull = 0;
        public const int StyleFadeUp = 1;
        public const int StyleCircle = 2;
        public const int StyleFadeDown = 3;
        public const int StyleFadeRight = 4;    // strongest at the right
        public const int StyleFadeLeft = 5;     // strongest at the left
        public const int StyleOutline = 6;
        public const int StyleUnderline = 7;
        public const int CircleLeftOfText = 0;
        public const int CircleLeftOfIcon = 1;
        public const int CircleRightOfText = 2;
        public const int CircleSpace = 15;      // with the gap next to it
        private const int CircleSize = 10;
        private const string KeyPath = RegConst.Root + "TabColors";

        public static List<TabColor> MakeDefault() {
            return new List<TabColor> {
                new TabColor("Green", Color.FromArgb(175, 97, 198, 56)),
                new TabColor("Blue", Color.FromArgb(175, 47, 112, 209)),
                new TabColor("Red", Color.FromArgb(175, 244, 67, 54)),
                new TabColor("Purple", Color.FromArgb(175, 98, 57, 217)),
                new TabColor("Pink", Color.FromArgb(175, 190, 46, 203))
            };
        }

        public static bool IsFade(int style) {
            return style == StyleFadeUp || style >= StyleFadeDown && style <= StyleFadeLeft;
        }

        // the other styles leave the background of the tab as it is.
        public static bool FillsTab(int style) {
            return style != StyleCircle && style != StyleOutline && style != StyleUnderline;
        }

        // what a color looked like before colors had an opacity.
        public static Color WithOldOpacity(Color color, int style) {
            return Color.FromArgb(style == StyleFull ? 125 : 175, color);
        }

        // text for the registry. numbers in there are from before colors had an opacity.
        public static string Write(Color color) {
            return "#" + color.ToArgb().ToString("X8");
        }

        public static Color Read(object saved, int style) {
            if(saved is int) return WithOldOpacity(Color.FromArgb((int)saved), style);
            string text = saved as string;
            int argb;
            return text != null && text.Length == 9 && text[0] == '#' &&
                    int.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out argb)
                    ? Color.FromArgb(argb) : Color.Empty;
        }

        public static Color Get(string path) {
            if(string.IsNullOrEmpty(path)) return Color.Empty;
            using(RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath)) {
                return key == null ? Color.Empty : Read(key.GetValue(path), Config.Skin.TabColorStyle);
            }
        }

        public static void Set(string path, Color color) {
            if(string.IsNullOrEmpty(path)) return;
            using(RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath)) {
                if(color.IsEmpty) {
                    key.DeleteValue(path, false);
                }
                else {
                    key.SetValue(path, Write(color), RegistryValueKind.String);
                }
            }
        }

        public static Color ForActive(Color color) {
            return Strengthen(color, 75);
        }

        public static Color ForHovered(Color color) {
            return Strengthen(color, 35);
        }

        // a color of the tab menu on the active or hovered tab.
        internal static Color ForState(Color color, bool selected, bool hot) {
            int percent = Config.Skin.TabColorBrightness;
            return selected ? Strengthen(color, percent) : hot ? Strengthen(color, percent / 2) : color;
        }

        // the color on the active tab. it gets less see-through, and brighter if there is not much left of that.
        public static Color Strengthen(Color color, int percent) {
            double part = percent / 100.0, opacity = color.A / 255.0;
            Color bright = AccentColor.Mix(color, Color.White, 0.35 * part * Math.Pow(opacity, 4));
            return Color.FromArgb(color.A + (int)Math.Round((255 - color.A) * part), bright);
        }

        public static void Fill(Graphics g, Rectangle rect, Color color, int style) {
            if(rect.Width <= 0 || rect.Height <= 0 || color.A == 0) return;
            using(Brush brush = MakeBrush(rect, color, style)) {
                g.FillRectangle(brush, rect);
            }
        }

        public static Brush MakeBrush(Rectangle rect, Color color, int style) {
            if(!IsFade(style)) return new SolidBrush(color);
            bool vertical = style == StyleFadeUp || style == StyleFadeDown;
            bool colorLast = style == StyleFadeUp || style == StyleFadeRight;
            // one pixel bigger on both sides, or the brush starts over in the first or last line.
            Rectangle area = vertical ? Rectangle.Inflate(rect, 0, 1) : Rectangle.Inflate(rect, 1, 0);
            Color clear = Color.FromArgb(0, color);
            return new LinearGradientBrush(area, colorLast ? clear : color, colorLast ? color : clear,
                    vertical ? LinearGradientMode.Vertical : LinearGradientMode.Horizontal);
        }

        // how much of the color is at a place, from 0 to 1.
        public static double PartAt(int style, int x, int y, int width, int height) {
            switch(style) {
                case StyleFadeUp: return (y + 1.0) / height;
                case StyleFadeDown: return (height - y) / (double)height;
                case StyleFadeLeft: return (width - x) / (double)width;
                case StyleFadeRight: return (x + 1.0) / width;
                default: return 1;
            }
        }

        // colors a picture of a tab, and leaves its see-through parts as they are.
        public static void Tint(Bitmap bitmap, Color color, int style) {
            int width = bitmap.Width, height = bitmap.Height;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int[] pixels = new int[width * height];
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            for(int y = 0; y < height; y++) {
                for(int x = 0; x < width; x++) {
                    double part = color.A / 255.0 * PartAt(style, x, y, width, height);
                    Color pixel = Color.FromArgb(pixels[y * width + x]);
                    pixels[y * width + x] = Color.FromArgb(pixel.A, AccentColor.Mix(pixel, color, part)).ToArgb();
                }
            }
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bitmap.UnlockBits(data);
        }

        internal static void PaintCircle(Graphics g, int x, Rectangle tab, Color color, Func<int, int> scale) {
            SmoothingMode smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = scale(CircleSize);
            Rectangle circle = new Rectangle(x, tab.Y + (tab.Height - size) / 2, size, size);
            using(SolidBrush brush = new SolidBrush(color))
            using(Pen border = new Pen(Color.FromArgb(70, QTUtility.InNightMode ? Color.White : Color.Black))) {
                g.FillEllipse(brush, circle);
                g.DrawEllipse(border, circle);
            }
            g.SmoothingMode = smoothing;
        }

        // the text keeps its color as long as it can be read on a tab that is colored as a whole.
        public static Color TextOn(Color color, int style, Color text) {
            if(color.IsEmpty || style != StyleFull) return text;
            Color behind = QTUtility.InNightMode ? Color.FromArgb(32, 32, 32) : Color.White;
            Color back = AccentColor.Mix(behind, color, color.A / 255.0);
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

    // the colors of the tabs in the window that was closed last, for tabs that keep their color themselves.
    public static class SavedTabColors {
        public const string ValueName = "TabColorsOnLastClosedWindow";

        public static string[] Write(IEnumerable<KeyValuePair<string, Color>> tabs) {
            return tabs.Where(tab => !tab.Value.IsEmpty).Select(tab => TabColors.Write(tab.Value) + tab.Key).ToArray();
        }

        public static List<KeyValuePair<string, Color>> Read(RegistryKey key) {
            return Read(key.GetValue(ValueName) as string[]);
        }

        public static List<KeyValuePair<string, Color>> Read(string[] saved) {
            return (saved ?? new string[0]).Where(text => text.Length > 9)
                    .Select(text => new KeyValuePair<string, Color>(text.Substring(9), TabColors.Read(text.Substring(0, 9), 0))).ToList();
        }

        // a folder can be open in several tabs, so every color is only used once.
        public static Color Take(List<KeyValuePair<string, Color>> colors, string path, Color otherwise) {
            int index = colors.FindIndex(color => string.Equals(color.Key, path, StringComparison.OrdinalIgnoreCase));
            if(index < 0) return otherwise;
            Color found = colors[index].Value;
            colors.RemoveAt(index);
            return found;
        }
    }
}
