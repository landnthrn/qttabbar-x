//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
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
    // what is behind the tabs, or behind the buttons of the button bar.
    [Serializable]
    [DataContract]
    public class BarBackground {
        public const int Automatic = 0;     // fits light and dark mode, and lets fluent glass through
        public const int Nothing = 1;       // what explorer has there
        public const int SingleColor = 2;
        public const int Picture = 3;

        [DataMember]
        public int Kind { get; set; }
        [DataMember]
        public Color Color { get; set; }
        [DataMember]
        public int Style { get; set; }      // like the styles in TabColors, without the circle
        [DataMember]
        public string PictureFile { get; set; }
        [DataMember]
        public int PictureOpacity { get; set; }
        [DataMember]
        public StretchMode Stretch { get; set; }
        [DataMember]
        public Padding Margin { get; set; }

        public BarBackground() {
            Color = AccentColor.Fallback;
            PictureFile = "";
            PictureOpacity = 100;
            Stretch = StretchMode.Tile;
        }

        // brings values from outside into their range.
        public BarBackground Checked() {
            Kind = QTUtility.ValidateMinMax(Kind, Automatic, Picture);
            if(Style != TabColors.StyleFull && !TabColors.IsFade(Style)) Style = TabColors.StyleFull;
            PictureFile = PictureFile ?? "";
            PictureOpacity = QTUtility.ValidateMinMax(PictureOpacity, 1, 100);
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
                if(Kind == Automatic) return AutomaticColor;
                return Kind == SingleColor ? AccentColor.Mix(AutomaticColor, Color, Color.A / 255.0) : Color.Empty;
            }
        }

        private static Color AutomaticColor {
            get { return QTUtility.InNightMode ? Color.Black : Color.White; }
        }

        // the settings from when both bars had one background together.
        public static BarBackground FromOldSettings(bool useColor, Color color, int style, bool usePicture, string file,
                StretchMode stretch, Padding margin, bool glass) {
            BarBackground background = new BarBackground { Kind = Nothing, PictureFile = file ?? "", Stretch = stretch, Margin = margin };
            if(!color.IsEmpty) background.Color = color;
            if(style == 1) background.Style = TabColors.StyleFadeUp;
            if(usePicture && background.PictureFile.Length > 0) {
                background.Kind = Picture;
            }
            else if(useColor) {
                int argb = color.ToArgb();
                bool isDefault = style == 0 && (argb == Color.White.ToArgb() || argb == Color.Black.ToArgb() || argb == Color.WhiteSmoke.ToArgb());
                // the glass was always in front of the color.
                background.Kind = isDefault || glass ? Automatic : SingleColor;
            }
            return background.Checked();
        }

        // paints one bar. every bar has its own, because it keeps the picture.
        internal sealed class Painter : IDisposable {
            private Bitmap picture;
            private string pictureFile;
            private VisualStyleRenderer parentRenderer;

            // reads the picture again the next time.
            public void Refresh() {
                if(picture != null) picture.Dispose();
                picture = null;
                pictureFile = null;
            }

            public void Dispose() {
                Refresh();
            }

            // for OnPaintBackground of a bar. see-through controls on the bar get here too.
            public void PaintBar(PaintEventArgs e, Control bar, IntPtr rebar, bool glass, BarBackground background) {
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
                Paint(e.Graphics, bar.ClientRectangle, background);
            }

            // starts from fully see-through. it's put together first, because a window can't mix see-through colors itself.
            private void PaintOnGlass(PaintEventArgs e, Control bar, BarBackground background) {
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

            public void Paint(Graphics g, Rectangle rect, BarBackground background) {
                if(rect.Width <= 0 || rect.Height <= 0) return;
                if(background.Kind == Automatic) {
                    if(!FluentGlassManager.Enabled) TabColors.Fill(g, rect, AutomaticColor, TabColors.StyleFull);
                }
                else if(background.Kind == SingleColor) {
                    TabColors.Fill(g, rect, background.Color, background.Style);
                }
                else if(background.Kind == Picture) {
                    PaintPicture(g, rect, background);
                }
            }

            private void PaintPicture(Graphics g, Rectangle rect, BarBackground background) {
                if(pictureFile != background.PictureFile) {
                    Refresh();
                    pictureFile = background.PictureFile;
                    try {
                        if(File.Exists(pictureFile)) picture = QTabControl.LoadBitmapWithoutLock(pictureFile);
                    }
                    catch(Exception ex) {
                        QTUtility2.MakeErrorLog(ex, "background picture of a bar");
                    }
                }
                if(picture == null) return;
                GraphicsState state = g.Save();
                using(ImageAttributes attributes = new ImageAttributes()) {
                    attributes.SetColorMatrix(new ColorMatrix { Matrix33 = background.PictureOpacity / 100f });
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    g.IntersectClip(rect);
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    if(background.Stretch == StretchMode.Full) {
                        PaintStretched(g, rect, background.Margin, attributes);
                    }
                    else {
                        bool tile = background.Stretch == StretchMode.Tile;
                        for(int y = rect.Top; y < rect.Bottom; y += picture.Height) {
                            for(int x = rect.Left; x < rect.Right; x += picture.Width) {
                                Draw(g, new Rectangle(x, y, picture.Width, picture.Height), new Rectangle(Point.Empty, picture.Size), attributes);
                                if(!tile) break;
                            }
                            if(!tile) break;
                        }
                    }
                }
                g.Restore(state);
            }

            // the edges keep their size, only what is between them is stretched.
            private void PaintStretched(Graphics g, Rectangle rect, Padding margin, ImageAttributes attributes) {
                int[] toX = { rect.Left, rect.Left + margin.Left, rect.Right - margin.Right, rect.Right };
                int[] toY = { rect.Top, rect.Top + margin.Top, rect.Bottom - margin.Bottom, rect.Bottom };
                int[] fromX = { 0, margin.Left, picture.Width - margin.Right, picture.Width };
                int[] fromY = { 0, margin.Top, picture.Height - margin.Bottom, picture.Height };
                for(int y = 0; y < 3; y++) {
                    for(int x = 0; x < 3; x++) {
                        Draw(g, Rectangle.FromLTRB(toX[x], toY[y], toX[x + 1], toY[y + 1]),
                                Rectangle.FromLTRB(fromX[x], fromY[y], fromX[x + 1], fromY[y + 1]), attributes);
                    }
                }
            }

            private void Draw(Graphics g, Rectangle to, Rectangle from, ImageAttributes attributes) {
                if(to.Width <= 0 || to.Height <= 0 || from.Width <= 0 || from.Height <= 0) return;
                g.DrawImage(picture, to, from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel, attributes);
            }
        }
    }
}
