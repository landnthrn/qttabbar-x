using System.Drawing;
using System.Drawing.Drawing2D;

namespace QTTabBarLib {
    // the icons for when no own ones are chosen. they are drawn, so they are sharp in every size and fit light and dark mode.
    internal static class DefaultIcons {
        private const float Units = 15;     // all measures are for a square of this size
        private static readonly Color Hot = Color.FromArgb(232, 64, 64), Pressed = Color.FromArgb(190, 40, 40);

        private static Color Gray {
            get { return QTUtility.InNightMode ? Color.FromArgb(205, 205, 205) : Color.FromArgb(95, 95, 95); }
        }

        public static void DrawClose(Graphics g, Rectangle rect, bool hot, bool pressed) {
            GraphicsState state = Begin(g, rect);
            using(Pen pen = MakePen(pressed ? Pressed : hot ? Hot : Gray, 1.5f)) {
                g.DrawLine(pen, 4, 4, 11, 11);
                g.DrawLine(pen, 11, 4, 4, 11);
            }
            g.Restore(state);
        }

        // three lines, for the menu with the contents of a folder.
        public static void DrawList(Graphics g, Rectangle rect, bool pressed) {
            Color color = pressed ? QTUtility.InNightMode ? Color.White : Color.Black : Gray;
            GraphicsState state = Begin(g, rect);
            using(Pen pen = MakePen(color, 1.5f)) {
                for(float y = 3.5f; y < 12; y += 4) g.DrawLine(pen, 3, y, 12, y);
            }
            g.Restore(state);
        }

        private static GraphicsState Begin(Graphics g, Rectangle rect) {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(rect.X, rect.Y);
            g.ScaleTransform(rect.Width / Units, rect.Height / Units);
            return state;
        }

        private static Pen MakePen(Color color, float width) {
            return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }
    }
}
