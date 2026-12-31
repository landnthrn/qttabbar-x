//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // the background of the tabs, of the tab bar or of the button bar. they all have the same settings.
    // a picture is painted first, and a color goes over it.
    [Serializable]
    [DataContract]
    public class AreaBackground {
        [DataMember]
        public bool UseColor { get; set; }
        [DataMember]
        public Color Color { get; set; }
        [DataMember]
        public int Style { get; set; }      // like the styles in TabColors, without the circle
        [DataMember]
        public bool UsePicture { get; set; }
        [DataMember]
        public string PictureFile { get; set; }
        [DataMember]
        public int PictureOpacity { get; set; }
        [DataMember]
        public StretchMode Stretch { get; set; }
        [DataMember]
        public Padding Margin { get; set; }
        // from when it was only one of them. 0: fit mode, 1: none, 2: color, 3: picture
        [DataMember(EmitDefaultValue = false)]
        public int? Kind { get; set; }

        public AreaBackground() {
            Color = Color.FromArgb(175, 47, 112, 209);
            Style = TabColors.StyleFadeUp;
            PictureFile = "";
            PictureOpacity = 100;
            Stretch = StretchMode.Fill;
        }

        // brings values from outside into their range.
        public AreaBackground Checked() {
            if(Kind != null) {
                UseColor = Kind == 2;
                UsePicture = Kind >= 3;
                Kind = null;
            }
            if(Style != TabColors.StyleFull && !TabColors.IsFade(Style)) Style = TabColors.StyleFull;
            PictureFile = PictureFile ?? "";
            PictureOpacity = QTUtility.ValidateMinMax(PictureOpacity, 1, 100);
            if(Stretch < StretchMode.Full || Stretch > StretchMode.Fill) Stretch = StretchMode.Fill;
            Padding margin = Margin;
            margin.Left = QTUtility.ValidateMinMax(margin.Left, 0, 99);
            margin.Top = QTUtility.ValidateMinMax(margin.Top, 0, 99);
            margin.Right = QTUtility.ValidateMinMax(margin.Right, 0, 99);
            margin.Bottom = QTUtility.ValidateMinMax(margin.Bottom, 0, 99);
            Margin = margin;
            return this;
        }

        // the bars paint their background themselves, so the rebar must not add it when they ask what is behind them.
        [ThreadStatic]
        internal static bool IsAskingRebar;

        // for controls that can't be see-through.
        internal Color ControlColor {
            get {
                // black is see-through on glass.
                Color behind = FluentGlassManager.Enabled && QTUtility.InNightMode ? Color.Black : ExplorerColor;
                return UseColor ? AccentColor.Mix(behind, Color, Color.A / 255.0) : behind;
            }
        }

        // what explorer has behind the files.
        private static Color ExplorerColor {
            get { return QTUtility.InNightMode ? ShellColors.NightModeViewBackColor : Color.White; }
        }

        // the bars keep what explorer paints there, so they blend in and stay see-through where explorer is. only when that
        // is from the other mode it's covered: a light bar in dark mode, or the light mode was chosen in a dark explorer.
        internal static void FitToMode(Graphics g, Rectangle rect, Point place) {
            IntPtr dc = g.GetHdc();
            int pixel;
            try {
                pixel = GetPixel(dc, place.X, place.Y);
            }
            finally {
                g.ReleaseHdc(dc);
            }
            if(IsFromOtherMode(pixel, QTUtility.InNightMode, Config.Skin.ColorMode == 1)) TabColors.Fill(g, rect, ExplorerColor, TabColors.StyleFull);
        }

        // black is also what see-through places are, and -1 is outside of the picture.
        public static bool IsFromOtherMode(int pixel, bool dark, bool lightWasChosen) {
            if(pixel <= 0) return false;
            bool isLight = QTUtility2.MakeColor(pixel).GetBrightness() > 0.5;
            return dark ? isLight : lightWasChosen && !isLight;
        }

        [DllImport("gdi32.dll")]
        private static extern int GetPixel(IntPtr hdc, int x, int y);

        // the settings from when both bars had one background together.
        public static AreaBackground FromOldSettings(bool useColor, Color color, int style, bool usePicture, string file,
                StretchMode stretch, Padding margin, bool glass) {
            AreaBackground background = new AreaBackground {
                Style = TabColors.StyleFull, PictureFile = file ?? "", Stretch = stretch, Margin = margin
            };
            if(!color.IsEmpty) background.Color = color;
            if(style == 1) background.Style = TabColors.StyleFadeUp;
            if(usePicture && background.PictureFile.Length > 0) {
                background.UsePicture = true;
            }
            else if(useColor) {
                int argb = color.ToArgb();
                bool isDefault = style == 0 && (argb == Color.White.ToArgb() || argb == Color.Black.ToArgb() || argb == Color.WhiteSmoke.ToArgb());
                // the glass was always in front of the color.
                background.UseColor = !isDefault && !glass;
            }
            return background.Checked();
        }

        // the settings from when tabs had a picture of three parts, and a color somewhere else.
        public static AreaBackground FromOldTabSettings(bool useColor, Color color, int style, bool usePicture, string file, Padding margin) {
            AreaBackground background = new AreaBackground {
                UseColor = useColor,
                UsePicture = usePicture && !string.IsNullOrEmpty(file),
                PictureFile = file ?? "",
                Style = style,
                Stretch = StretchMode.Full,
                // this one pixel was always added.
                Margin = usePicture ? margin + new Padding(0, 0, 1, 1) : margin
            };
            if(!color.IsEmpty) background.Color = color;
            return background.Checked();
        }

        // paints one bar, or the tabs of it. every bar has its own, because it keeps the picture.
        internal sealed class Painter : IDisposable {
            private Bitmap picture;
            private string pictureFile;
            // the picture in the sizes it's needed, because making it smaller takes long.
            private readonly Dictionary<Size, Bitmap> fitted = new Dictionary<Size, Bitmap>();
            private int fittedPixels;
            private float fittedScale;
            private VisualStyleRenderer parentRenderer;
            // makes the picture brighter, in percent.
            public int Brightness { get; set; }

            private void ClearFitted() {
                foreach(Bitmap bitmap in fitted.Values) bitmap.Dispose();
                fitted.Clear();
                fittedPixels = 0;
            }

            // reads the picture again the next time.
            public void Refresh() {
                ClearFitted();
                if(picture != null) picture.Dispose();
                picture = null;
                pictureFile = null;
            }

            public void Dispose() {
                Refresh();
            }

            // for OnPaintBackground of a bar. see-through controls on the bar get here too.
            public void PaintBar(PaintEventArgs e, Control bar, IntPtr rebar, bool glass, AreaBackground background) {
                if(glass) {
                    PaintOnGlass(e, bar, background);
                    return;
                }
                if(VisualStyleRenderer.IsSupported) {
                    if(parentRenderer == null) parentRenderer = new VisualStyleRenderer(VisualStyleElement.Rebar.Band.Normal);
                    IsAskingRebar = true;
                    try {
                        parentRenderer.DrawParentBackground(e.Graphics, e.ClipRectangle, bar);
                    }
                    finally {
                        IsAskingRebar = false;
                    }
                }
                else {
                    int color = rebar == IntPtr.Zero ? -1 : (int)PInvoke.SendMessage(rebar, 0x414, IntPtr.Zero, IntPtr.Zero);
                    using(SolidBrush brush = new SolidBrush(color < 0 ? SystemColors.Control : QTUtility2.MakeColor(color))) {
                        e.Graphics.FillRectangle(brush, e.ClipRectangle);
                    }
                }
                FitToMode(e.Graphics, bar.ClientRectangle, e.ClipRectangle.Location);
                Paint(e.Graphics, bar.ClientRectangle, background);
            }

            // starts from fully see-through. it's put together first, because a window can't mix see-through colors itself.
            private void PaintOnGlass(PaintEventArgs e, Control bar, AreaBackground background) {
                if(e.ClipRectangle.Width <= 0 || e.ClipRectangle.Height <= 0) return;
                IntPtr target = e.Graphics.GetHdc();
                try {
                    using(BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(target, e.ClipRectangle)) {
                        IntPtr dc = buffer.Graphics.GetHdc();
                        PatBlt(dc, e.ClipRectangle.X, e.ClipRectangle.Y, e.ClipRectangle.Width, e.ClipRectangle.Height, BLACKNESS);
                        buffer.Graphics.ReleaseHdc(dc);
                        Paint(buffer.Graphics, bar.ClientRectangle, background);
                        buffer.Render(target);
                    }
                }
                finally {
                    e.Graphics.ReleaseHdc(target);
                }
            }

            private const int BLACKNESS = 0x42;
            [DllImport("gdi32.dll")]
            private static extern bool PatBlt(IntPtr hdc, int x, int y, int width, int height, int operation);

            public void Paint(Graphics g, Rectangle rect, AreaBackground background) {
                if(rect.Width <= 0 || rect.Height <= 0) return;
                PaintPicture(g, rect, background, 1);
                if(background.UseColor) TabColors.Fill(g, rect, background.Color, background.Style);
            }

            // scale is for the edges that keep their size.
            public void PaintPicture(Graphics g, Rectangle rect, AreaBackground background, float scale) {
                Bitmap bitmap = Fitted(rect.Size, background, background.PictureFile, scale);
                if(bitmap == null) return;
                GraphicsState state = g.Save();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bitmap, rect);
                g.Restore(state);
            }

            // the picture for an area of this size, or null. it belongs to the painter.
            public Bitmap Fitted(Size size, AreaBackground background, string file, float scale) {
                if(size.Width <= 0 || size.Height <= 0 || !HasPicture(background, file)) return null;
                if(scale != fittedScale) ClearFitted();
                fittedScale = scale;
                Bitmap bitmap;
                if(!fitted.TryGetValue(size, out bitmap)) {
                    const int most = 2000000;
                    if(fittedPixels > most) ClearFitted();
                    bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                    using(Graphics graphics = Graphics.FromImage(bitmap)) {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        DrawPicture(graphics, new Rectangle(Point.Empty, size), picture, background, scale, Brightness);
                    }
                    fitted.Add(size, bitmap);
                    fittedPixels += size.Width * size.Height;
                }
                return bitmap;
            }

            // false if it's off or the file can't be used.
            public bool HasPicture(AreaBackground background, string file) {
                if(!background.UsePicture || string.IsNullOrEmpty(file)) return false;
                if(pictureFile != file) {
                    Refresh();
                    pictureFile = file;
                    try {
                        if(File.Exists(pictureFile)) picture = QTabControl.LoadBitmapWithoutLock(pictureFile);
                    }
                    catch(Exception ex) {
                        QTUtility2.MakeErrorLog(ex, "background picture");
                    }
                }
                return picture != null;
            }
        }

        // the picture as it's set up to fit, with its opacity.
        internal static void DrawPicture(Graphics g, Rectangle rect, Bitmap picture, AreaBackground background, float scale, int brightness = 0) {
            if(rect.Width <= 0 || rect.Height <= 0) return;
            GraphicsState state = g.Save();
            using(ImageAttributes attributes = new ImageAttributes()) {
                float factor = 1 + brightness * 0.006f, added = brightness * 0.002f;
                attributes.SetColorMatrix(new ColorMatrix {
                    Matrix00 = factor, Matrix11 = factor, Matrix22 = factor, Matrix40 = added, Matrix41 = added, Matrix42 = added,
                    Matrix33 = background.PictureOpacity / 100f
                });
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                g.IntersectClip(rect);
                switch(background.Stretch) {
                    case StretchMode.Full:
                        DrawStretched(g, rect, picture, background.Margin, scale, attributes);
                        break;

                    case StretchMode.Fill:
                        Draw(g, picture, rect, TabSkinGeometry.PartThatFills(rect.Size, picture.Size), attributes);
                        break;

                    default:
                        bool tile = background.Stretch == StretchMode.Tile;
                        for(int y = rect.Top; y < rect.Bottom; y += picture.Height) {
                            for(int x = rect.Left; x < rect.Right; x += picture.Width) {
                                Draw(g, picture, new Rectangle(x, y, picture.Width, picture.Height), new Rectangle(Point.Empty, picture.Size), attributes);
                                if(!tile) break;
                            }
                            if(!tile) break;
                        }
                        break;
                }
            }
            g.Restore(state);
        }

        // the edges keep their size, only what is between them is stretched.
        private static void DrawStretched(Graphics g, Rectangle rect, Bitmap picture, Padding margin, float scale, ImageAttributes attributes) {
            Func<int, int> scaled = value => (int)Math.Round(value * scale);
            int[] toX = { rect.Left, rect.Left + scaled(margin.Left), rect.Right - scaled(margin.Right), rect.Right };
            int[] toY = { rect.Top, rect.Top + scaled(margin.Top), rect.Bottom - scaled(margin.Bottom), rect.Bottom };
            int[] fromX = { 0, margin.Left, picture.Width - margin.Right, picture.Width };
            int[] fromY = { 0, margin.Top, picture.Height - margin.Bottom, picture.Height };
            for(int y = 0; y < 3; y++) {
                for(int x = 0; x < 3; x++) {
                    Draw(g, picture, Rectangle.FromLTRB(toX[x], toY[y], toX[x + 1], toY[y + 1]),
                            Rectangle.FromLTRB(fromX[x], fromY[y], fromX[x + 1], fromY[y + 1]), attributes);
                }
            }
        }

        private static void Draw(Graphics g, Bitmap picture, Rectangle to, Rectangle from, ImageAttributes attributes) {
            if(to.Width <= 0 || to.Height <= 0 || from.Width <= 0 || from.Height <= 0) return;
            g.DrawImage(picture, to, from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel, attributes);
        }
    }
}
