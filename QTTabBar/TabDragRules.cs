using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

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

        // where a tab from another window lands: the index it gets, and the line that shows it.
        internal static int FindLanding(IList<Rectangle> tabs, Point point, int lineWidth, out Rectangle line) {
            line = Rectangle.Empty;
            if(tabs.Count == 0) return 0;
            // with several rows, only the nearest one counts.
            Rectangle nearest = tabs.OrderBy(tab => Math.Max(0, Math.Max(tab.Top - point.Y, point.Y - tab.Bottom + 1))).First();
            int middle = nearest.Top + nearest.Height / 2;
            int index = 0, x = 0;
            for(int i = 0; i < tabs.Count; i++) {
                if(middle < tabs[i].Top || middle >= tabs[i].Bottom) continue;
                index = i;
                x = tabs[i].Left;
                if(point.X < tabs[i].Left + tabs[i].Width / 2) break;
                index = i + 1;
                x = tabs[i].Right;
            }
            line = new Rectangle(Math.Max(0, x - lineWidth / 2), nearest.Top, lineWidth, nearest.Height);
            return index;
        }
    }
}
