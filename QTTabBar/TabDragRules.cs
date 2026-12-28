using System;
using System.Drawing;

namespace QTTabBarLib {
    // distances that decide when a pressed tab counts as dragged. in pixels at 96 DPI.
    internal static class TabDragRules {
        internal const int CopyDistance = 12;
        internal const int DragOutDistance = 60;

        internal static int Scale(int pixels, int dpi) {
            return (int)Math.Round(pixels * Math.Max(96, dpi) / 96.0);
        }

        // true once the point is at least "distance" pixels away from the rectangle.
        internal static bool IsPast(Rectangle area, Point point, int distance, int dpi) {
            int limit = Scale(distance, dpi);
            return point.X <= area.Left - limit || point.X >= area.Right - 1 + limit ||
                    point.Y <= area.Top - limit || point.Y >= area.Bottom - 1 + limit;
        }
    }
}
