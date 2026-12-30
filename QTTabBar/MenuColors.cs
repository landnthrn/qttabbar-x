using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace QTTabBarLib {
    // colors of the right-click menus, for windows' light and dark mode.
    internal sealed class MenuColors {
        private static readonly MenuColors Light = new MenuColors {
            Back = Color.FromArgb(249, 249, 249),
            Hover = Color.FromArgb(229, 229, 233),
            Border = Color.FromArgb(204, 204, 204),
            Line = Color.FromArgb(222, 222, 222),
            Text = Color.Black,
            Dim = Color.FromArgb(128, 128, 128),
            Field = Color.White
        };

        private static readonly MenuColors Dark = new MenuColors {
            Back = Color.FromArgb(38, 38, 41),
            Hover = Color.FromArgb(54, 54, 60),
            Border = Color.FromArgb(70, 70, 76),
            Line = Color.FromArgb(70, 70, 76),
            Text = Color.FromArgb(235, 235, 235),
            Dim = Color.FromArgb(130, 130, 136),
            Field = Color.FromArgb(28, 28, 30)
        };

        private readonly ConditionalWeakTable<Image, object> knownIcons = new ConditionalWeakTable<Image, object>();

        internal Color Back, Hover, Border, Line, Text, Dim, Field;

        // checked entries.
        internal Color Marked {
            get { return AccentColor.Mark(AccentColor.Current, Back, Text); }
        }

        internal Color Accent {
            get { return AccentColor.Fill(AccentColor.Current, Back); }
        }

        internal static MenuColors Current {
            get { return For(QTUtility.InNightMode); }
        }

        internal static MenuColors For(bool dark) {
            return dark ? Dark : Light;
        }

        // black line icons can't be seen on a dark menu, and light gray ones can't be seen
        // on a light menu, so they get the color of the text.
        internal bool NeedsRecolor(Image image) {
            if(image == null) return false;
            lock(knownIcons) {
                object known;
                if(!knownIcons.TryGetValue(image, out known)) {
                    known = IsLineIcon(image as Bitmap, this == Dark);
                    knownIcons.Add(image, known);
                }
                return (bool)known;
            }
        }

        // for a picture that shows a color, which can be black or white too.
        internal static void KeepColors(Image image) {
            foreach(MenuColors colors in new[] { Light, Dark }) {
                lock(colors.knownIcons) {
                    colors.knownIcons.Add(image, false);
                }
            }
        }

        internal ColorMatrix RecolorMatrix() {
            return new ColorMatrix(new[] {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new[] { Text.R / 255f, Text.G / 255f, Text.B / 255f, 0, 1 }
            });
        }

        internal Bitmap Recolor(Bitmap bitmap) {
            Bitmap result = new Bitmap(bitmap.Width, bitmap.Height);
            using(Graphics graphics = Graphics.FromImage(result))
            using(ImageAttributes attributes = new ImageAttributes()) {
                attributes.SetColorMatrix(RecolorMatrix());
                graphics.DrawImage(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                        0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel, attributes);
            }
            return result;
        }

        // true for an icon that is drawn only in black or dark gray (dark), or only in light gray.
        internal static bool IsLineIcon(Bitmap bitmap, bool dark) {
            if(bitmap == null || bitmap.Width > 48 || bitmap.Height > 48) return false;
            int visible = 0, clear = 0;
            for(int y = 0; y < bitmap.Height; y++) {
                for(int x = 0; x < bitmap.Width; x++) {
                    Color color = bitmap.GetPixel(x, y);
                    if(color.A < 32) {
                        clear++;
                        continue;
                    }
                    int min = Math.Min(color.R, Math.Min(color.G, color.B));
                    int max = Math.Max(color.R, Math.Max(color.G, color.B));
                    if(dark ? max > 96 : min < 176 || max - min > 16) return false;
                    visible++;
                }
            }
            return visible > 0 && clear > 0;
        }
    }
}
