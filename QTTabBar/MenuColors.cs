using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace QTTabBarLib {
    // colors of the right-click menus, for windows' light and dark mode.
    internal sealed class MenuColors {
        private static readonly MenuColors Light = new MenuColors {
            Back = Color.FromArgb(249, 249, 249),
            Hover = Color.FromArgb(229, 229, 233),
            Marked = Color.FromArgb(226, 219, 255),
            Border = Color.FromArgb(204, 204, 204),
            Line = Color.FromArgb(222, 222, 222),
            Text = Color.Black,
            Dim = Color.FromArgb(128, 128, 128),
            Field = Color.White
        };

        private static readonly MenuColors Dark = new MenuColors {
            Back = Color.FromArgb(38, 38, 41),
            Hover = Color.FromArgb(54, 54, 60),
            Marked = Color.FromArgb(58, 48, 104),
            Border = Color.FromArgb(70, 70, 76),
            Line = Color.FromArgb(70, 70, 76),
            Text = Color.FromArgb(235, 235, 235),
            Dim = Color.FromArgb(130, 130, 136),
            Field = Color.FromArgb(28, 28, 30)
        };

        private static readonly ConditionalWeakTable<Image, object> darkIcons = new ConditionalWeakTable<Image, object>();

        internal Color Back, Hover, Marked, Border, Line, Text, Dim, Field;

        internal static MenuColors Current {
            get { return For(QTUtility.InNightMode); }
        }

        internal static MenuColors For(bool dark) {
            return dark ? Dark : Light;
        }

        // black line icons can't be seen on a dark menu, so they get the color of the text.
        internal bool NeedsRecolor(Image image) {
            if(this != Dark || image == null) return false;
            lock(darkIcons) {
                object known;
                if(!darkIcons.TryGetValue(image, out known)) {
                    known = IsDarkIcon(image as Bitmap);
                    darkIcons.Add(image, known);
                }
                return (bool)known;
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

        // true for an icon that is drawn in black or dark gray only.
        internal static bool IsDarkIcon(Bitmap bitmap) {
            if(bitmap == null || bitmap.Width > 48 || bitmap.Height > 48) return false;
            int visible = 0, clear = 0;
            for(int y = 0; y < bitmap.Height; y++) {
                for(int x = 0; x < bitmap.Width; x++) {
                    Color color = bitmap.GetPixel(x, y);
                    if(color.A < 32) {
                        clear++;
                        continue;
                    }
                    if(color.R > 96 || color.G > 96 || color.B > 96) return false;
                    visible++;
                }
            }
            return visible > 0 && clear > 0;
        }
    }
}
