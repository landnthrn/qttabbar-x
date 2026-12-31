//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.Serialization;

namespace QTTabBarLib {
    // a line on the tabs: the edge at the top and left, the outline or the underline.
    [Serializable]
    [DataContract]
    public class TabLine {
        internal const int MaxThickness = 10;

        [DataMember]
        public bool On { get; set; }
        [DataMember]
        public int Thickness { get; set; }
        [DataMember]
        public bool AutoColor { get; set; }     // follows light and dark mode
        [DataMember]
        public Color Color { get; set; }        // when it doesn't

        public TabLine() : this(false, 1) {
        }

        public TabLine(bool on, int thickness) {
            On = on;
            Thickness = thickness;
            AutoColor = true;
            Color = ModeColor;
        }

        private static Color ModeColor {
            get { return QTUtility.InNightMode ? Color.White : Color.FromArgb(64, 64, 64); }
        }

        // brings values from outside into their range.
        public TabLine Checked() {
            Thickness = QTUtility.ValidateMinMax(Thickness, 1, MaxThickness);
            if(Color.IsEmpty) Color = ModeColor;
            return this;
        }

        // the line is weaker on tabs that aren't active.
        internal Color ColorFor(bool selected, bool hot) {
            Color color = AutoColor ? ModeColor : Color;
            return Color.FromArgb(color.A * (selected ? 100 : hot ? 65 : 40) / 100, color);
        }
    }

    // draws the tabs. what they have on them is cut to their shape.
    internal static class TabStyles {
        internal const int Boxes = 0;
        internal const int RoundedTops = 1;
        internal const int Pills = 2;

        internal struct Look {
            internal bool Selected, Hot;
            internal Color Color;
            internal int ColorStyle;
            internal Bitmap Picture;                    // in the size of the shape, or null
            internal bool HasPrevious, HasNext;         // in the same row
            internal bool PreviousSelected, NextSelected;
            internal bool HideUnderline;                // while it moves from tab to tab
        }

        private static Color Ink(int opacity) {
            return Color.FromArgb(opacity, QTUtility.InNightMode ? Color.White : Color.Black);
        }

        // white on black is harder to see than black on white.
        private static Color Soft(int opacity) {
            return Ink(QTUtility.InNightMode ? opacity * 17 / 10 : opacity);
        }

        private static bool HasEdge(int style) {
            return style != Pills && Config.Skin.TabEdge.On;
        }

        // the area of the tab that gets filled. pictures have to be made in this size.
        internal static Rectangle ShapeOf(int style, Rectangle tab, Func<int, int> scale) {
            // outlines of neighbors need space between them.
            int space = Config.Skin.TabOutline.On ? 1 : 0;
            switch(style) {
                case RoundedTops: return Rectangle.FromLTRB(tab.Left + scale(space), tab.Top + scale(2), tab.Right - scale(1 + space), tab.Bottom);
                case Pills: return Rectangle.FromLTRB(tab.Left + scale(2), tab.Top + scale(2), tab.Right - scale(2), tab.Bottom - scale(2));
                default: return tab;
            }
        }

        private static int UnderlineThickness(Rectangle shape, Func<int, int> scale) {
            return Math.Max(1, Math.Min(scale(Config.Skin.TabUnderline.Thickness), shape.Height / 2));
        }

        // the underline stays inside of the other lines and away from round corners.
        internal static Rectangle UnderlineOf(int style, Rectangle shape, Func<int, int> scale) {
            bool top = Config.Skin.UnderlineOnTop;
            int border = Config.Skin.TabOutline.On ? scale(Config.Skin.TabOutline.Thickness) : 0;
            if(top && HasEdge(style)) border = Math.Max(border, scale(Config.Skin.TabEdge.Thickness));
            // next to another line it needs a gap, or they look like one.
            if(border > 0) border += scale(2);
            int side = Math.Max(border, scale(2));
            if(style == Pills) side = Math.Max(side, (int)Math.Ceiling(PillRadius(shape, scale)));
            else if(style == RoundedTops && top) side = Math.Max(side, (int)Math.Ceiling(TopRadius(shape, scale)));
            int thickness = UnderlineThickness(shape, scale);
            int width = Math.Max(thickness, shape.Width - side * 2);
            if(Config.Skin.UnderlineShort) width = Math.Min(width, Math.Max(scale(18), shape.Width * 2 / 5));
            return new Rectangle(shape.Left + (shape.Width - width) / 2, top ? shape.Top + border : shape.Bottom - border - thickness, width, thickness);
        }

        internal static void Draw(Graphics g, int style, Rectangle tab, Look look, Func<int, int> scale) {
            Rectangle shape = ShapeOf(style, tab, scale);
            if(shape.Width < 8 || shape.Height < 8) return;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using(GraphicsPath path = MakePath(style, shape, look.Selected, scale)) {
                if(look.Picture != null) {
                    using(TextureBrush brush = new TextureBrush(look.Picture, WrapMode.TileFlipXY)) {
                        brush.TranslateTransform(shape.X, shape.Y);
                        g.FillPath(brush, path);
                    }
                }
                if(!look.Color.IsEmpty) {
                    using(Brush brush = TabColors.MakeBrush(shape, look.Color, look.ColorStyle)) {
                        g.FillPath(brush, path);
                    }
                }
                else if(look.Hot && !look.Selected) {
                    Fill(g, path, Soft(20));
                }
                else if(look.Picture == null) {
                    if(look.Selected) Fill(g, path, Soft(38));
                    else if(style == Pills) Fill(g, path, Soft(10));
                }
            }
            if(style == Boxes) DrawBoxLines(g, shape, look, scale);
            else if(style == RoundedTops) DrawRoundedLines(g, tab, shape, look, scale);
            else if(Config.Skin.TabOutline.On) {
                float thickness = scale(Config.Skin.TabOutline.Thickness);
                using(GraphicsPath line = Rounded(Inside(shape, thickness), PillRadius(shape, scale) - thickness / 2)) {
                    Stroke(g, line, Config.Skin.TabOutline.ColorFor(look.Selected, look.Hot), thickness);
                }
            }
            if(Config.Skin.TabUnderline.On && look.Selected && !look.HideUnderline) DrawUnderline(g, UnderlineOf(style, shape, scale));
            g.Restore(state);
        }

        // straight lines that meet in the corners without covering each other.
        private static void DrawBoxLines(Graphics g, Rectangle shape, Look look, Func<int, int> scale) {
            TabLine edge = Config.Skin.TabEdge, outline = Config.Skin.TabOutline;
            // the active tab reaches over its neighbors, their lines would shine through there.
            bool hasLeft = !look.PreviousSelected, hasRight = !look.NextSelected;
            int end = outline.On ? scale(outline.Thickness) : 1;
            int right = hasRight ? end : 0;
            Color endColor = outline.On ? outline.ColorFor(look.Selected, look.Hot)
                    // the other side of the edge is the opposite of it: dark in dark mode, light in light mode.
                    : Color.FromArgb(look.Selected ? 115 : look.Hot ? 85 : 55, edge.On && !QTUtility.InNightMode ? Color.White : Color.Black);
            if(hasRight) Fill(g, new Rectangle(shape.Right - end, shape.Top, end, shape.Height - end), endColor);
            Fill(g, new Rectangle(shape.Left, shape.Bottom - end, shape.Width, end), endColor);
            if(!edge.On && !outline.On) return;
            // between two outlines, one line is enough.
            if(!edge.On && look.HasPrevious && !look.Selected) hasLeft = false;
            int start = scale((edge.On ? edge : outline).Thickness);
            Color startColor = (edge.On ? edge : outline).ColorFor(look.Selected, look.Hot);
            Fill(g, new Rectangle(shape.Left, shape.Top, shape.Width - right, start), startColor);
            if(hasLeft) Fill(g, new Rectangle(shape.Left, shape.Top + start, start, shape.Height - start - end), startColor);
        }

        private static void DrawRoundedLines(Graphics g, Rectangle tab, Rectangle shape, Look look, Func<int, int> scale) {
            TabLine edge = Config.Skin.TabEdge, outline = Config.Skin.TabOutline;
            if(outline.On) {
                float thickness = scale(outline.Thickness);
                using(GraphicsPath line = MakeRoundedLine(shape, look.Selected, !edge.On, true, thickness, scale)) {
                    Stroke(g, line, outline.ColorFor(look.Selected, look.Hot), thickness);
                }
            }
            if(edge.On) {
                float thickness = scale(edge.Thickness);
                using(GraphicsPath line = MakeRoundedLine(shape, look.Selected, true, false, thickness, scale)) {
                    Stroke(g, line, edge.ColorFor(look.Selected, look.Hot), thickness);
                }
            }
            if(!outline.On && !edge.On && look.HasNext && !look.Selected && !look.NextSelected) {
                int start = shape.Top + (int)TopRadius(shape, scale) / 2;
                Fill(g, Rectangle.FromLTRB(shape.Right, start, tab.Right, shape.Bottom), Ink(QTUtility.InNightMode ? 75 : 55));
            }
        }

        internal static void DrawUnderline(Graphics g, RectangleF line) {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using(GraphicsPath path = Rounded(line, Math.Min(line.Height / 2, 3))) {
                Fill(g, path, Config.Skin.TabUnderline.ColorFor(true, false));
            }
            g.Restore(state);
        }

        // the line on its way from one tab to another. both are the shape of the tab when it is active.
        internal static void DrawMovingUnderline(Graphics g, int style, Rectangle from, Rectangle to, float progress, Func<int, int> scale) {
            RectangleF a = UnderlineOf(style, from, scale), b = UnderlineOf(style, to, scale);
            Func<float, float, float> between = (x, y) => x + (y - x) * progress;
            DrawUnderline(g, new RectangleF(between(a.X, b.X), between(a.Y, b.Y), between(a.Width, b.Width), a.Height));
        }

        private static void Fill(Graphics g, GraphicsPath path, Color color) {
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillPath(brush, path);
            }
        }

        private static void Fill(Graphics g, Rectangle rect, Color color) {
            if(rect.Width <= 0 || rect.Height <= 0) return;
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillRectangle(brush, rect);
            }
        }

        private static void Stroke(Graphics g, GraphicsPath path, Color color, float thickness) {
            using(Pen pen = new Pen(color, thickness)) {
                g.DrawPath(pen, path);
            }
        }

        // where the middle of a line has to be so that all of it is inside.
        private static RectangleF Inside(Rectangle shape, float thickness) {
            return RectangleF.Inflate(shape, -thickness / 2, -thickness / 2);
        }

        private static float PillRadius(Rectangle shape, Func<int, int> scale) {
            return Config.Skin.PillsRound ? Math.Min(shape.Width, shape.Height) / 2f : scale(5);
        }

        private static float TopRadius(Rectangle shape, Func<int, int> scale) {
            return Math.Min(scale(8), shape.Height / 2f);
        }

        private static GraphicsPath MakePath(int style, Rectangle shape, bool selected, Func<int, int> scale) {
            if(style == Pills) return Rounded(shape, PillRadius(shape, scale));
            if(style == RoundedTops) {
                GraphicsPath tab = MakeRoundedLine(shape, selected, true, true, 0, scale);
                tab.CloseFigure();
                return tab;
            }
            GraphicsPath path = new GraphicsPath();
            path.AddRectangle(shape);
            return path;
        }

        // a tab with round corners at the top, or only one half of it: the left and top, or the right and bottom.
        // the active one can have a base that reaches over the neighbors. it's open at the bottom then.
        private static GraphicsPath MakeRoundedLine(Rectangle shape, bool selected, bool start, bool end, float thickness, Func<int, int> scale) {
            RectangleF line = Inside(shape, thickness);
            float round = Math.Max(1, TopRadius(shape, scale) * 2 - thickness);
            bool extended = selected && Config.Skin.RoundedTopsFlared;
            float foot = Math.Min(scale(6), shape.Height / 3f) * 2;
            GraphicsPath path = new GraphicsPath();
            if(start) {
                // at the start of the bar there is no room for the base.
                if(extended && shape.Left >= foot / 2) path.AddArc(line.Left - foot, line.Bottom - foot, foot, foot, 90, -90);
                else path.AddLine(line.Left, extended ? shape.Bottom : line.Bottom - (end ? 0 : thickness / 2), line.Left, line.Top + round / 2);
                path.AddArc(line.Left, line.Top, round, round, 180, 90);
                if(!end) path.AddLine(line.Left + round / 2, line.Top, line.Right - round / 2, line.Top);
            }
            if(end) {
                path.AddArc(line.Right - round, line.Top, round, round, 270, 90);
                if(extended) {
                    path.AddArc(line.Right, line.Bottom - foot, foot, foot, 180, -90);
                }
                else {
                    path.AddLine(line.Right, line.Top + round / 2, line.Right, line.Bottom);
                    path.AddLine(line.Right, line.Bottom, start ? line.Left : shape.Left, line.Bottom);
                    if(start) path.CloseFigure();
                }
            }
            return path;
        }

        private static GraphicsPath Rounded(RectangleF rect, float radius) {
            GraphicsPath path = new GraphicsPath();
            float size = Math.Max(1, Math.Min(radius * 2, Math.Min(rect.Width, rect.Height)));
            path.AddArc(rect.Left, rect.Top, size, size, 180, 90);
            path.AddArc(rect.Right - size, rect.Top, size, size, 270, 90);
            path.AddArc(rect.Right - size, rect.Bottom - size, size, size, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
