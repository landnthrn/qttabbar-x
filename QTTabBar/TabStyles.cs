//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace QTTabBarLib {
    // draws tabs in the styles other than boxes. what they have on them is cut to their shape.
    internal static class TabStyles {
        internal const int Boxes = 0;
        internal const int RoundedTops = 1;
        internal const int Pills = 2;
        internal const int Underline = 3;

        internal struct Look {
            internal bool Selected, Hot;
            internal Color Color;
            internal int ColorStyle;
            internal Bitmap Picture;    // in the size of the shape, or null
            internal bool Separator;    // a line to the next tab
            internal bool HideLine;     // while the line moves from tab to tab
        }

        private static Color Ink(int opacity) {
            return Color.FromArgb(opacity, QTUtility.InNightMode ? Color.White : Color.Black);
        }

        // white on black is harder to see than black on white.
        private static Color Soft(int opacity) {
            return Ink(QTUtility.InNightMode ? opacity * 17 / 10 : opacity);
        }

        // for tabs without a color or picture.
        internal static Color PlainFill(bool selected, bool hot) {
            return selected ? Soft(38) : hot ? Soft(20) : Color.Transparent;
        }

        // the area of the tab that gets filled. pictures have to be made in this size.
        internal static Rectangle ShapeOf(int style, Rectangle tab, Func<int, int> scale) {
            switch(style) {
                case RoundedTops: return Rectangle.FromLTRB(tab.Left, tab.Top + scale(2), tab.Right - 1, tab.Bottom);
                case Pills: return Rectangle.FromLTRB(tab.Left + scale(2), tab.Top + scale(2), tab.Right - scale(2), tab.Bottom - scale(2));
                default: return tab;
            }
        }

        internal static Rectangle LineOf(Rectangle tab, Func<int, int> scale) {
            int width = Config.Skin.UnderlineShort ? Math.Min(tab.Width, Math.Max(scale(18), tab.Width * 2 / 5)) : tab.Width - scale(4);
            return new Rectangle(tab.Left + (tab.Width - width) / 2, Config.Skin.UnderlineOnTop ? tab.Top : tab.Bottom - scale(3), width, scale(3));
        }

        internal static void Draw(Graphics g, int style, Rectangle tab, Look look, Func<int, int> scale) {
            Rectangle shape = ShapeOf(style, tab, scale);
            if(shape.Width < 8 || shape.Height < 8) return;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using(GraphicsPath path = MakePath(style, shape, look.Selected, scale)) {
                bool plain = look.Color.IsEmpty && look.Picture == null;
                if(plain) {
                    if(style == Pills && !look.Selected && !look.Hot) Fill(g, path, Soft(10));
                    else if(style != Underline || !look.Selected) Fill(g, path, PlainFill(look.Selected, look.Hot));
                }
                if(look.Picture != null) {
                    using(TextureBrush brush = new TextureBrush(look.Picture, WrapMode.TileFlipXY)) {
                        brush.TranslateTransform(shape.X, shape.Y);
                        g.FillPath(brush, path);
                    }
                    // the other tabs step back a little, or the active one wouldn't stand out.
                    if(!look.Selected && look.Color.IsEmpty) {
                        Fill(g, path, Color.FromArgb(look.Hot ? 45 : 95, QTUtility.InNightMode ? Color.Black : Color.White));
                    }
                }
                if(!look.Color.IsEmpty) {
                    using(Brush brush = TabColors.MakeBrush(shape, look.Color, look.ColorStyle)) {
                        g.FillPath(brush, path);
                    }
                    if(look.Hot && !look.Selected) Fill(g, path, Soft(16));
                }
                if(style == Pills && Config.Skin.PillsOutline) {
                    using(GraphicsPath line = Rounded(new RectangleF(shape.X + 0.5f, shape.Y + 0.5f, shape.Width - 1, shape.Height - 1), PillRadius(shape, scale)))
                    using(Pen pen = new Pen(Ink(look.Selected ? 150 : look.Hot ? 95 : 60))) {
                        g.DrawPath(pen, line);
                    }
                }
            }
            if(look.Separator) {
                int space = shape.Height / 4;
                Fill(g, new Rectangle(tab.Right - 1, shape.Top + space, 1, shape.Height - space * 2), Ink(55));
            }
            if(style == Underline && look.Selected && !look.HideLine) {
                Color color = look.Color.IsEmpty && look.Picture == null ? LineColor
                        // the line has to be seen on what the tab has.
                        : AccentColor.Mix(look.Color.IsEmpty ? LineColor : look.Color, QTUtility.InNightMode ? Color.White : Color.Black, 0.45);
                DrawLine(g, LineOf(tab, scale), color);
            }
            g.Restore(state);
        }

        private static Color LineColor {
            get { return AccentColor.Fill(AccentColor.Current, QTUtility.InNightMode ? Color.FromArgb(32, 32, 32) : Color.WhiteSmoke); }
        }

        private static void DrawLine(Graphics g, RectangleF line, Color color) {
            using(GraphicsPath path = Rounded(line, line.Height / 2)) {
                Fill(g, path, color);
            }
        }

        // the line on its way from one tab to another.
        internal static void DrawMovingLine(Graphics g, Rectangle from, Rectangle to, float progress, Func<int, int> scale) {
            RectangleF a = LineOf(from, scale), b = LineOf(to, scale);
            Func<float, float, float> between = (x, y) => x + (y - x) * progress;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            DrawLine(g, new RectangleF(between(a.X, b.X), between(a.Y, b.Y), between(a.Width, b.Width), a.Height), LineColor);
            g.Restore(state);
        }

        private static void Fill(Graphics g, GraphicsPath path, Color color) {
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillPath(brush, path);
            }
        }

        private static void Fill(Graphics g, Rectangle rect, Color color) {
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillRectangle(brush, rect);
            }
        }

        private static float PillRadius(Rectangle shape, Func<int, int> scale) {
            return Config.Skin.PillsRound ? Math.Min(shape.Width, shape.Height) / 2f : scale(5);
        }

        private static GraphicsPath MakePath(int style, Rectangle shape, bool selected, Func<int, int> scale) {
            if(style == Pills) return Rounded(shape, PillRadius(shape, scale));
            GraphicsPath path = new GraphicsPath();
            if(style != RoundedTops) {
                path.AddRectangle(shape);
                return path;
            }
            float round = Math.Min(scale(8), shape.Height / 2f) * 2;
            path.AddArc(shape.Left, shape.Top, round, round, 180, 90);
            path.AddArc(shape.Right - round, shape.Top, round, round, 270, 90);
            if(selected && Config.Skin.RoundedTopsFlared) {
                // the feet reach over the neighbors. at the start of the bar there is no room for one.
                float foot = Math.Min(scale(6), shape.Height / 3f) * 2;
                path.AddArc(shape.Right, shape.Bottom - foot, foot, foot, 180, -90);
                if(shape.Left >= foot / 2) path.AddArc(shape.Left - foot, shape.Bottom - foot, foot, foot, 90, -90);
                else path.AddLine(shape.Right, shape.Bottom, shape.Left, shape.Bottom);
            }
            else {
                path.AddLine(shape.Right, shape.Bottom, shape.Left, shape.Bottom);
            }
            path.CloseFigure();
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
