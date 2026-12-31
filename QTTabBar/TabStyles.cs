//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.Serialization;

namespace QTTabBarLib {
    // a line on the tabs: the outline or the underline.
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
        public Color ActiveColor { get; set; }  // when it doesn't
        [DataMember]
        public Color InactiveColor { get; set; }
        [DataMember]
        public Color HotColor { get; set; }
        // from older versions: one color, that was weaker on tabs that aren't active.
        [DataMember(EmitDefaultValue = false)]
        public Color Color { get; set; }

        public TabLine() : this(false, 1, 40, 65) {
        }

        // the last two are how much of the color is on tabs that aren't active, in percent.
        public TabLine(bool on, int thickness, int inactive, int hot) {
            On = on;
            Thickness = thickness;
            AutoColor = true;
            SetColors(ModeColor, inactive, hot);
        }

        private static Color ModeColor {
            get { return QTUtility.InNightMode ? Color.White : Color.FromArgb(64, 64, 64); }
        }

        private void SetColors(Color color, int inactive, int hot) {
            ActiveColor = color;
            InactiveColor = Color.FromArgb(color.A * inactive / 100, color);
            HotColor = Color.FromArgb(color.A * hot / 100, color);
        }

        internal void ReadOldColor(int inactive, int hot) {
            if(ActiveColor.IsEmpty) SetColors(Color.IsEmpty ? ModeColor : Color, inactive, hot);
            Color = Color.Empty;
        }

        // brings values from outside into their range.
        public TabLine Checked() {
            Thickness = QTUtility.ValidateMinMax(Thickness, 1, MaxThickness);
            ReadOldColor(40, 65);
            return this;
        }

        // the last two are the same as in the constructor.
        internal Color ColorFor(bool selected, bool hot, int inactivePart, int hotPart) {
            if(!AutoColor) return selected ? ActiveColor : hot ? HotColor : InactiveColor;
            return Color.FromArgb(255 * (selected ? 100 : hot ? hotPart : inactivePart) / 100, ModeColor);
        }
    }

    // draws the tabs. what they have on them is cut to their shape.
    internal static class TabStyles {
        // 3 was the underline, before it became an option of every style.
        internal const int Boxes = 0;
        internal const int RoundedTops = 1;
        internal const int Pills = 2;
        internal const int RoundedBoxes = 4;

        internal const int TopLeftCorner = 0;
        internal const int TopCorners = 1;
        internal const int AllCorners = 2;

        internal struct Look {
            internal bool Selected, Hot;
            internal Color Color;
            internal int ColorStyle;
            internal Color LineColor;                   // for the outline or underline of a tab with a color of its own
            internal Bitmap Picture;                    // in the size of the shape, or null
            internal bool SharesOutline;                // with the tab before it
            internal bool HasNext;                      // in the same row
            internal bool PreviousSelected, NextSelected;
            internal bool HideUnderline;                // while it moves from tab to tab
        }

        // a line of one tab: with the settings for all tabs, or with those for tabs with a color.
        private struct Line {
            internal Color Color;
            internal int Thickness, Style;
            internal bool OnTop, Short;

            internal bool Visible {
                get { return Color.A > 0; }
            }
        }

        private static Line OutlineOf(Look look, Func<int, int> scale) {
            Config._Skin skin = Config.Skin;
            if(!look.LineColor.IsEmpty && skin.TabColorStyle == TabColors.StyleOutline) {
                return new Line { Color = look.LineColor, Thickness = scale(skin.TabColorOutlineThickness), Style = skin.TabColorOutlineStyle };
            }
            return new Line {
                Color = skin.TabOutline.On ? skin.TabOutline.ColorFor(look.Selected, look.Hot, 40, 65) : Color.Empty,
                Thickness = scale(skin.TabOutline.Thickness),
                Style = skin.OutlineStyle
            };
        }

        private static Line UnderlineOf(Look look, Func<int, int> scale) {
            Config._Skin skin = Config.Skin;
            if(!look.LineColor.IsEmpty && skin.TabColorStyle == TabColors.StyleUnderline) {
                return new Line {
                    Color = look.LineColor, Thickness = scale(skin.TabColorUnderlineThickness),
                    OnTop = skin.TabColorUnderlineOnTop, Short = skin.TabColorUnderlineShort
                };
            }
            return new Line {
                Color = skin.TabUnderline.On && !look.HideUnderline ? skin.TabUnderline.ColorFor(look.Selected, look.Hot, 0, 0) : Color.Empty,
                Thickness = scale(skin.TabUnderline.Thickness),
                OnTop = skin.UnderlineOnTop, Short = skin.UnderlineShort
            };
        }

        private static Color Ink(int opacity) {
            return Color.FromArgb(opacity, QTUtility.InNightMode ? Color.White : Color.Black);
        }

        // white on black is harder to see than black on white.
        private static Color Soft(int opacity) {
            return Ink(QTUtility.InNightMode ? opacity * 17 / 10 : opacity);
        }

        // outlines that go down on the right side need space between them.
        private static bool NeedsSpace {
            get {
                return Config.Skin.TabOutline.On && Config.Skin.OutlineStyle != TopLeftCorner ||
                        Config.Skin.TabColorStyle == TabColors.StyleOutline;
            }
        }

        // the area of the tab that gets filled. pictures have to be made in this size.
        internal static Rectangle ShapeOf(int style, Rectangle tab, Func<int, int> scale) {
            int space = NeedsSpace ? 1 : 0;
            switch(style) {
                case RoundedTops: return Rectangle.FromLTRB(tab.Left + scale(space), tab.Top + scale(2), tab.Right - scale(1 + space), tab.Bottom);
                case RoundedBoxes:
                case Pills: return Rectangle.FromLTRB(tab.Left + scale(2), tab.Top + scale(2), tab.Right - scale(2), tab.Bottom - scale(2));
                default: return tab;
            }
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
                    else if(style == Pills || style == RoundedBoxes) Fill(g, path, Soft(10));
                }
            }
            DrawLines(g, style, tab, shape, look, scale);
            g.Restore(state);
        }

        // only the line of a tab with a color of its own.
        internal static void DrawColorLine(Graphics g, Rectangle tab, Color color, Func<int, int> scale) {
            Look look = new Look { LineColor = color };
            Line underline = UnderlineOf(look, scale);
            if(Config.Skin.TabColorStyle == TabColors.StyleUnderline) DrawUnderline(g, Boxes, tab, false, underline, scale);
            else DrawBoxOutline(g, tab, OutlineOf(look, scale), Color.Empty, true, true);
        }

        private static void DrawLines(Graphics g, int style, Rectangle tab, Rectangle shape, Look look, Func<int, int> scale) {
            Line outline = OutlineOf(look, scale), underline = UnderlineOf(look, scale);
            GraphicsState state = g.Save();
            // the underline takes the place of the outline.
            if(underline.Visible && !underline.Short) g.SetClip(PlaceOf(shape, underline, scale), CombineMode.Exclude);
            if(style == Boxes) {
                // the other side of the outline is the opposite of it: dark in dark mode, light in light mode.
                Color opposite = Color.FromArgb(look.Selected ? 115 : look.Hot ? 85 : 55, outline.Visible && !QTUtility.InNightMode ? Color.White : Color.Black);
                // the active tab reaches over its neighbors, their lines would shine through there.
                DrawBoxOutline(g, shape, outline, opposite, !look.PreviousSelected && !look.SharesOutline, !look.NextSelected);
            }
            else if(outline.Visible) {
                using(GraphicsPath line = MakeOutline(style, shape, look.Selected, outline, scale)) {
                    if(outline.Style == AllCorners || style == RoundedTops && outline.Style == TopCorners) {
                        using(Pen pen = new Pen(outline.Color, outline.Thickness)) g.DrawPath(pen, line);
                    }
                    else DrawFadingOutline(g, style, shape, line, outline, scale);
                }
            }
            else if(style == RoundedTops && look.HasNext && !look.Selected && !look.NextSelected) {
                int start = shape.Top + (int)TopRadius(shape, scale) / 2;
                Fill(g, Rectangle.FromLTRB(shape.Right, start, tab.Right, shape.Bottom), Ink(QTUtility.InNightMode ? 75 : 55));
            }
            g.Restore(state);
            if(underline.Visible) DrawUnderline(g, style, shape, look.Selected, underline, scale);
        }

        // straight lines that meet in the corners without covering each other.
        private static void DrawBoxOutline(Graphics g, Rectangle shape, Line outline, Color opposite, bool hasLeft, bool hasRight) {
            int start = outline.Visible ? outline.Thickness : 0;
            int right = outline.Visible && outline.Style != TopLeftCorner ? start : opposite.IsEmpty ? 0 : 1;
            int bottom = outline.Visible && outline.Style == AllCorners ? start : opposite.IsEmpty ? 0 : 1;
            int rightWidth = hasRight ? right : 0;
            Rectangle side = new Rectangle(shape.Right - rightWidth, shape.Top, rightWidth, shape.Height - bottom);
            Fill(g, side, outline.Visible && outline.Style != TopLeftCorner ? outline.Color : opposite);
            Fill(g, new Rectangle(shape.Left, shape.Bottom - bottom, shape.Width, bottom), outline.Visible && outline.Style == AllCorners ? outline.Color : opposite);
            if(!outline.Visible) return;
            Fill(g, new Rectangle(shape.Left, shape.Top, shape.Width - rightWidth, start), outline.Color);
            if(hasLeft) Fill(g, new Rectangle(shape.Left, shape.Top + start, start, shape.Height - start - bottom), outline.Color);
        }

        // where the outline ends in a round corner, it gets weaker until it's gone.
        private static void DrawFadingOutline(Graphics g, int style, Rectangle shape, GraphicsPath line, Line outline, Func<int, int> scale) {
            float radius = style == RoundedTops ? TopRadius(shape, scale) : CornerRadius(style, shape, scale);
            float length = scale(8), rest = Math.Max(0, radius - scale(10));
            int middle = shape.Left + shape.Width / 2;
            Rectangle area = Rectangle.Inflate(shape, scale(8) + outline.Thickness, outline.Thickness);
            bool endsAtTheRight = outline.Style == TopLeftCorner;
            GraphicsState state = g.Save();
            if(endsAtTheRight) {
                g.SetClip(Rectangle.FromLTRB(middle, area.Top, area.Right, area.Bottom), CombineMode.Intersect);
                using(LinearGradientBrush brush = FadingBrush(area, outline.Color, shape.Right - rest - length - area.Left, length, false)) {
                    using(Pen pen = new Pen(brush, outline.Thickness)) g.DrawPath(pen, line);
                }
                g.Restore(state);
                state = g.Save();
                g.SetClip(Rectangle.FromLTRB(area.Left, area.Top, middle, area.Bottom), CombineMode.Intersect);
            }
            if(style == RoundedTops) {
                using(Pen pen = new Pen(outline.Color, outline.Thickness)) g.DrawPath(pen, line);
            }
            else {
                using(LinearGradientBrush brush = FadingBrush(area, outline.Color, shape.Bottom - rest - length - area.Top, length, true)) {
                    using(Pen pen = new Pen(brush, outline.Thickness)) g.DrawPath(pen, line);
                }
            }
            g.Restore(state);
        }

        private static LinearGradientBrush FadingBrush(Rectangle area, Color color, float start, float length, bool down) {
            float whole = down ? area.Height : area.Width;
            Color clear = Color.FromArgb(0, color);
            float from = Math.Max(0.01f, Math.Min(0.98f, start / whole)), to = Math.Max(from + 0.01f, Math.Min(0.99f, (start + length) / whole));
            return new LinearGradientBrush(area, color, clear, down ? LinearGradientMode.Vertical : LinearGradientMode.Horizontal) {
                InterpolationColors = new ColorBlend { Colors = new[] { color, color, clear, clear }, Positions = new[] { 0, from, to, 1 } }
            };
        }

        // the part of the tab that belongs to the underline. the base of the active tab is wider than its shape.
        private static Rectangle PlaceOf(Rectangle shape, Line line, Func<int, int> scale) {
            int thickness = Math.Max(1, Math.Min(line.Thickness, shape.Height / 2));
            Rectangle place = new Rectangle(shape.Left, line.OnTop ? shape.Top : shape.Bottom - thickness, shape.Width, thickness);
            if(!line.Short) return Rectangle.Inflate(place, scale(8), 0);
            int width = Math.Max(thickness, Math.Min(shape.Width - scale(4), Math.Max(scale(18), shape.Width * 2 / 5)));
            return new Rectangle(shape.Left + (shape.Width - width) / 2, place.Y, width, thickness);
        }

        // the lowest or highest part of the tab in another color, so it always fits to its shape.
        private static void DrawUnderline(Graphics g, int style, Rectangle shape, bool selected, Line line, Func<int, int> scale) {
            Rectangle place = PlaceOf(shape, line, scale);
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if(!line.Short) g.SetClip(place, CombineMode.Intersect);
            using(GraphicsPath path = line.Short ? Rounded(place, Math.Min(place.Height / 2f, 3)) : MakePath(style, shape, selected, scale)) {
                Fill(g, path, line.Color);
            }
            g.Restore(state);
        }

        // the line on its way from one tab to another. both are the shape of the tab when it is active.
        internal static void DrawMovingUnderline(Graphics g, int style, Rectangle from, Rectangle to, float progress, Func<int, int> scale) {
            Func<int, int, int> between = (x, y) => (int)Math.Round(x + (y - x) * progress);
            Line line = UnderlineOf(new Look { Selected = true }, scale);
            Rectangle shape = Rectangle.FromLTRB(between(from.Left, to.Left), between(from.Top, to.Top), between(from.Right, to.Right), between(from.Bottom, to.Bottom));
            if(line.Visible && shape.Width >= 8 && shape.Height >= 8) DrawUnderline(g, style, shape, true, line, scale);
        }

        private static void Fill(Graphics g, GraphicsPath path, Color color) {
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillPath(brush, path);
            }
        }

        private static void Fill(Graphics g, Rectangle rect, Color color) {
            if(rect.Width <= 0 || rect.Height <= 0 || color.A == 0) return;
            using(SolidBrush brush = new SolidBrush(color)) {
                g.FillRectangle(brush, rect);
            }
        }

        // where the middle of a line has to be so that all of it is inside.
        private static RectangleF Inside(Rectangle shape, float thickness) {
            return RectangleF.Inflate(shape, -thickness / 2, -thickness / 2);
        }

        private static float CornerRadius(int style, Rectangle shape, Func<int, int> scale) {
            return style == Pills ? Math.Min(shape.Width, shape.Height) / 2f : scale(5);
        }

        private static float TopRadius(Rectangle shape, Func<int, int> scale) {
            return Math.Min(scale(8), shape.Height / 2f);
        }

        private static GraphicsPath MakePath(int style, Rectangle shape, bool selected, Func<int, int> scale) {
            if(style == Pills || style == RoundedBoxes) return Rounded(shape, CornerRadius(style, shape, scale));
            if(style == RoundedTops) {
                GraphicsPath tab = MakeRoundedTop(shape, selected, AllCorners, 0, scale);
                tab.CloseFigure();
                return tab;
            }
            GraphicsPath path = new GraphicsPath();
            path.AddRectangle(shape);
            return path;
        }

        // the ends of an open outline are in the corners.
        private static GraphicsPath MakeOutline(int style, Rectangle shape, bool selected, Line outline, Func<int, int> scale) {
            if(style == RoundedTops) return MakeRoundedTop(shape, selected, outline.Style, outline.Thickness, scale);
            RectangleF line = Inside(shape, outline.Thickness);
            float radius = CornerRadius(style, shape, scale) - outline.Thickness / 2f;
            if(outline.Style == AllCorners) return Rounded(line, radius);
            GraphicsPath path = new GraphicsPath();
            float size = Math.Max(1, Math.Min(radius * 2, Math.Min(line.Width, line.Height)));
            path.AddArc(line.Left, line.Bottom - size, size, size, 90, 90);
            path.AddArc(line.Left, line.Top, size, size, 180, 90);
            path.AddArc(line.Right - size, line.Top, size, size, 270, 90);
            if(outline.Style == TopCorners) path.AddArc(line.Right - size, line.Bottom - size, size, size, 0, 90);
            return path;
        }

        // a tab with round corners at the top. the active one can have a base that reaches over the neighbors.
        private static GraphicsPath MakeRoundedTop(Rectangle shape, bool selected, int outlineStyle, float thickness, Func<int, int> scale) {
            RectangleF line = Inside(shape, thickness);
            float round = Math.Max(1, TopRadius(shape, scale) * 2 - thickness);
            bool extended = selected && Config.Skin.RoundedTopsFlared;
            bool closed = outlineStyle == AllCorners && !extended;
            float foot = Math.Min(scale(6), shape.Height / 3f) * 2;
            float bottom = closed ? line.Bottom : shape.Bottom;
            GraphicsPath path = new GraphicsPath();
            // at the start of the bar there is no room for the base.
            if(extended && shape.Left >= foot / 2) path.AddArc(line.Left - foot, line.Bottom - foot, foot, foot, 90, -90);
            else path.AddLine(line.Left, bottom, line.Left, line.Top + round / 2);
            path.AddArc(line.Left, line.Top, round, round, 180, 90);
            path.AddArc(line.Right - round, line.Top, round, round, 270, 90);
            if(outlineStyle == TopLeftCorner) return path;
            if(extended) path.AddArc(line.Right, line.Bottom - foot, foot, foot, 180, -90);
            else path.AddLine(line.Right, line.Top + round / 2, line.Right, bottom);
            if(closed) path.CloseFigure();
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
