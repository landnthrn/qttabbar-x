using System;
using System.Drawing;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // windows' accent color or the user's own one, and the shades of it that stay readable on a given background.
    internal static class AccentColor {
        // used when windows gives no color.
        internal static readonly Color Fallback = Color.FromArgb(109, 73, 253);

        internal static Color Current {
            get {
                return Config.Skin.UseCustomAccentColor ? Config.Skin.CustomAccentColor : OfWindows;
            }
        }

        internal static Color OfWindows {
            get {
                try {
                    uint color;
                    bool opaque;
                    if(PInvoke.DwmGetColorizationColor(out color, out opaque) == 0) {
                        return Color.FromArgb(255, (int)(color >> 16 & 0xff), (int)(color >> 8 & 0xff), (int)(color & 0xff));
                    }
                }
                catch(Exception) {
                }
                return Fallback;
            }
        }

        // for filled shapes and borders: only has to stand out from the background.
        internal static Color Fill(Color accent, Color back) {
            return WithContrast(accent, back, 2);
        }

        // for links.
        internal static Color Link(Color accent, Color back) {
            return WithContrast(accent, back, 4.5);
        }

        // background of selected and checked things. normal text has to stay readable on it.
        internal static Color Mark(Color accent, Color back, Color text) {
            for(int percent = 28; percent > 0; percent -= 4) {
                Color mark = Mix(back, accent, percent / 100.0);
                if(Contrast(mark, text) >= 7) return mark;
            }
            return back;
        }

        // text on top of Fill.
        internal static Color TextOn(Color fill) {
            return Contrast(fill, Color.White) >= 2.6 ? Color.White : Color.FromArgb(28, 28, 30);
        }

        internal static Color Mix(Color from, Color to, double part) {
            return Color.FromArgb(
                    (int)Math.Round(from.R + (to.R - from.R) * part),
                    (int)Math.Round(from.G + (to.G - from.G) * part),
                    (int)Math.Round(from.B + (to.B - from.B) * part));
        }

        // WCAG contrast: 1 is no difference, 21 is black on white.
        internal static double Contrast(Color a, Color b) {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static Color WithContrast(Color color, Color back, double needed) {
            Color target = Luminance(back) < 0.18 ? Color.White : Color.Black;
            Color result = color;
            for(int i = 1; i <= 20 && Contrast(result, back) < needed; i++) {
                result = Mix(color, target, i / 20.0);
            }
            return result;
        }

        private static double Luminance(Color color) {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        private static double Linear(byte value) {
            double v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }
}
