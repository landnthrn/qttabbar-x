//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.
//    Copyright (C) 2007-2021  Quizo, Paul Accisano
//
//    QTTabBar is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    QTTabBar is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with QTTabBar.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    public sealed class ToolStripClasses : ToolStrip {
        private bool fMA;

        public event EventHandler MouseActivated;

        public void HideToolTip() {
            if(ShowItemToolTips) {
                BindingFlags bindingAttr = BindingFlags.NonPublic | BindingFlags.Instance;
                try {
                    typeof(ToolStrip).GetMethod("UpdateToolTip", bindingAttr).Invoke(this, new object[1]);
                    Type type = Type.GetType("System.Windows.Forms.MouseHoverTimer, System.Windows.Forms, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
                    PropertyInfo property = typeof(ToolStrip).GetProperty("MouseHoverTimer", bindingAttr);
                    type.GetMethod("Cancel", Type.EmptyTypes).Invoke(property.GetValue(this, null), null);
                }
                catch(Exception exception) {
                    QTUtility2.MakeErrorLog(exception);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs mea) {
            if(OverflowButton.DropDown.Visible) return;
            if(Items.OfType<ToolStripDropDownItem>().Any(item =>
                    item.Visible && item.HasDropDownItems && item.DropDown.Visible)) {
                return;
            }
            base.OnMouseMove(mea);
        }

        internal void RaiseOnResize() {
            OnResize(EventArgs.Empty);
        }

        protected override void WndProc(ref Message m) {
            if(m.Msg == WM.MOUSEACTIVATE) {
                fMA = false;
                if(0x201 == QTUtility2.GET_Y_LPARAM(m.LParam)) {
                    base.WndProc(ref m);
                    if(2 == ((int)m.Result)) {
                        fMA = true;
                    }
                    return;
                }
            }
            else if(m.Msg == WM.LBUTTONUP) {
                if(fMA && (MouseActivated != null)) {
                    base.WndProc(ref m);
                    MouseActivated(this, EventArgs.Empty);
                    fMA = false;
                    return;
                }
                fMA = false;
            }
            base.WndProc(ref m);
        }

        protected override bool DefaultShowItemToolTips {
            get {
                return false;
            }
        }
    }

    internal sealed class ToolStripTrackBar : ToolStripControlHost {
        private bool fSuppressEvent;

        public event EventHandler ValueChanged;
        
        /**
         * 工具栏 半透明组件
         */
        public ToolStripTrackBar()
            : base(new TrackBar()) {
            TrackBar control = (TrackBar)Control;
            // control.MaximumSize = new Size(80, 0x16);
            control.MaximumSize = new Size(800, 1000);
            control.Maximum = 0xff;
            control.Minimum = 20;
            control.Value = 0xff;
            control.SmallChange = 15;
            control.LargeChange = 0x1a;
            control.TickFrequency = 0x1a;
            control.AutoSize = false;
        }

        protected override void OnSubscribeControlEvents(Control control) {
            base.OnSubscribeControlEvents(control);
            TrackBar bar = (TrackBar)control;
            bar.ValueChanged += OnValueChange;
        }

        private void OnValueChange(object sender, EventArgs e) {
            if(!fSuppressEvent && (ValueChanged != null)) {
                ValueChanged(this, e);
            }
        }

        public void SetValueWithoutEvent(int value) {
            TrackBar control = (TrackBar)Control;
            if((control.Minimum <= value) && (value <= control.Maximum)) {
                fSuppressEvent = true;
                control.Value = value;
                fSuppressEvent = false;
            }
        }

        public int Value {
            get {
                return ((TrackBar)Control).Value;
            }
        }
    }

    // 搜索框
    internal sealed class ToolStripSearchBox : ToolStripControlHost {
        private bool fLocked;
        private bool fNowDragging;
        private bool fSuppressTextChangeEvent;
        private const int GRIPWIDTH = 12;
        private const int MAXWIDTH = 0x400;
        private const int MINWIDTH = 0x20;
        private string strDefText;
        private TextBox tb;
        private const int TBSIZE_LARGE = 0x18;
        private const int TBSIZE_SMALL = 0x12;

        public event CancelEventHandler ErasingText;

        public event EventHandler ResizeComplete;

        public ToolStripSearchBox(bool fLarge, bool fLocked, string strDefText, int tbWidth)
            : base(CreateControlInstance(fLarge, strDefText, tbWidth)) {
            AutoSize = false;
            Padding = fLarge ? new Padding(4, 0, 4, 0) : new Padding(2, 0, 2, 0);
            tb = (TextBox)Control;
            this.strDefText = strDefText;
            this.fLocked = fLocked;
        }

        private static Control CreateControlInstance(bool fLarge, string strDefText, int tbWidth) {
            TextBox box = new TextBox();
            box.AutoSize = QTUtility.IsXP;
            box.ForeColor = SystemColors.GrayText;
            box.Text = strDefText;
            box.ImeMode = ImeMode.NoControl;
            box.Size = new Size(tbWidth, fLarge ? 0x18 : 0x12);
            box.Font = new Font(SystemFonts.IconTitleFont.FontFamily, fLarge ? 9f : (!QTUtility.IsXP ? 8.25f : 9f));
            return box;
        }

        private bool IsMouseOnTheEdge(Point pnt) {
            if(pnt.X <= (tb.Width - 12)) {
                return false;
            }
            return ((pnt.Y < tb.Bottom) && (pnt.Y > tb.TabIndex));
        }

        protected override void OnBoundsChanged() {
            base.OnBoundsChanged();
            if((Parent != null) && !Parent.Disposing) {
                Parent.Refresh();
            }
        }

        protected override void OnGotFocus(EventArgs e) {
            if(tb.Text == strDefText) {
                tb.ForeColor = SystemColors.ControlText;
                fSuppressTextChangeEvent = true;
                tb.Text = string.Empty;
                fSuppressTextChangeEvent = false;
            }
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e) {
            fNowDragging = false;
            if((tb.Text.Length == 0) && (ErasingText != null)) {
                CancelEventArgs args = new CancelEventArgs();
                ErasingText(this, args);
                if(!args.Cancel) {
                    fSuppressTextChangeEvent = true;
                    tb.ForeColor = SystemColors.GrayText;
                    tb.Text = strDefText;
                    fSuppressTextChangeEvent = false;
                }
            }
            base.OnLostFocus(e);
        }

        protected override void OnMouseDown(MouseEventArgs e) {
            if((!fLocked && IsMouseOnTheEdge(e.Location)) && (e.Button == MouseButtons.Left)) {
                StartDrag(true);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseLeave(EventArgs e) {
            fNowDragging = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            if(!fLocked) {
                if(IsMouseOnTheEdge(e.Location)) {
                    tb.Cursor = Cursors.VSplit;
                }
                else {
                    tb.Cursor = Cursors.IBeam;
                }
                if(fNowDragging) {
                    int min = 32;
                    int max = 1024;
                    ToolStrip owner = Owner;
                    if(((owner != null) && !owner.Disposing) && !(owner is ToolStripOverflow)) {
                        max = (owner.DisplayRectangle.Width - Bounds.X) - 24;
                    }
                    Width = Math.Max(Math.Min(e.X + 12, max), min);
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs mevent) {
            if(!fLocked) {
                StartDrag(false);
            }
            base.OnMouseUp(mevent);
        }

        protected override void OnTextChanged(EventArgs e) {
            if(!fSuppressTextChangeEvent) {
                base.OnTextChanged(e);
            }
        }

        public void RefreshText() {
            fSuppressTextChangeEvent = true;
            if(tb.Focused) {
                tb.ForeColor = SystemColors.ControlText;
                tb.Text = string.Empty;
            }
            else {
                tb.ForeColor = SystemColors.GrayText;
                tb.Text = strDefText;
            }
            fSuppressTextChangeEvent = false;
        }

        private void StartDrag(bool fStart) {
            fNowDragging = fStart;
            if(!fStart && (ResizeComplete != null)) {
                ResizeComplete(this, EventArgs.Empty);
            }
        }

        public TextBox TextBox {
            get {
                return tb;
            }
        }
    }

    internal sealed class ToolbarRenderer : ToolStripSystemRenderer, IDisposable {
        // only the buttons on the button bar have a background.
        private readonly bool hasBackgrounds;
        private readonly AreaBackground.Painter background = new AreaBackground.Painter();
        private readonly AreaBackground.Painter hotBackground = new AreaBackground.Painter();

        public ToolbarRenderer(bool hasBackgrounds = false) {
            this.hasBackgrounds = hasBackgrounds;
        }

        public void RefreshBackgrounds() {
            background.Refresh();
            hotBackground.Refresh();
        }

        public void Dispose() {
            RefreshBackgrounds();
        }

        private void PaintBackground(ToolStripItemRenderEventArgs e) {
            if(!hasBackgrounds) return;
            bool hot = e.Item.Enabled && (e.Item.Selected || e.Item.Pressed);
            AreaBackground settings = Config.Skin.ButtonBackground;
            Rectangle area = new Rectangle(Point.Empty, e.Item.Size);
            if(hot && hotBackground.HasPicture(settings, Config.Skin.ButtonHotImageFile)) {
                hotBackground.PaintPicture(e.Graphics, area, settings, Config.Skin.ButtonHotImageFile);
            }
            else {
                background.PaintPicture(e.Graphics, area, settings, settings.PictureFile);
            }
            if(settings.UseColor) TabColors.Fill(e.Graphics, area, ColorOf(hot), settings.Style);
        }

        private static Color ColorOf(bool hot) {
            return hot ? Config.Skin.ButtonHotColor : Config.Skin.ButtonBackground.Color;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            ToolStripItem item = e.Item;
            if(item.Enabled && !string.IsNullOrEmpty(e.Text)) {
                bool hot = item.Selected || item.Pressed;
                Rectangle shadow = e.TextRectangle;
                shadow.Offset(1, 1);
                DrawText(e, shadow, Config.Skin.ButtonShadowColor(hot));
                Color color = Config.Skin.ButtonTextColor(hot);
                AreaBackground settings = Config.Skin.ButtonBackground;
                if(hasBackgrounds && settings.UseColor) color = TabColors.TextOn(ColorOf(hot), settings.Style, color);
                DrawText(e, e.TextRectangle, color);
                return;
            }
            base.OnRenderItemText(e);
        }

        // TextRenderer ignores the opacity of a color.
        private static void DrawText(ToolStripItemTextRenderEventArgs e, Rectangle rect, Color color) {
            if(color.A == 0 || rect.Width <= 0 || rect.Height <= 0) return;
            if(color.A == 255 || e.TextDirection != ToolStripTextDirection.Horizontal) {
                TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, rect, color, e.TextFormat);
                return;
            }
            using(Bitmap text = new Bitmap(rect.Width, rect.Height)) {
                using(Graphics g = Graphics.FromImage(text)) {
                    g.Clear(Color.Black);
                    TextRenderer.DrawText(g, e.Text, e.TextFont, new Rectangle(Point.Empty, rect.Size), Color.White, e.TextFormat);
                }
                // the brighter a pixel is, the more of it belongs to the text.
                using(ImageAttributes attributes = new ImageAttributes()) {
                    float part = color.A / 255f / 3;
                    attributes.SetColorMatrix(new ColorMatrix(new[] {
                        new[] { 0, 0, 0, part, 0 },
                        new[] { 0, 0, 0, part, 0 },
                        new[] { 0, 0, 0, part, 0 },
                        new float[] { 0, 0, 0, 0, 0 },
                        new[] { color.R / 255f, color.G / 255f, color.B / 255f, 0, 1 }
                    }));
                    e.Graphics.DrawImage(text, rect, 0, 0, rect.Width, rect.Height, GraphicsUnit.Pixel, attributes);
                }
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
        }

        // a hovered button has no box. its icon is only drawn bigger, everything around it stays in place.
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            if(!e.Item.Enabled || e.Image == null || e.ImageRectangle.IsEmpty || !e.Item.Selected && !e.Item.Pressed) {
                base.OnRenderItemImage(e);
                return;
            }
            int grow = Math.Max(1, e.ImageRectangle.Width / 8);
            GraphicsState state = e.Graphics.Save();
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.DrawImage(e.Image, Rectangle.Inflate(e.ImageRectangle, grow, grow));
            e.Graphics.Restore(state);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) {
            PaintBackground(e);
            ToolStripButton button = e.Item as ToolStripButton;
            if(button == null || !button.Checked) return;
            using(SolidBrush brush = new SolidBrush(Color.FromArgb(50, QTUtility.InNightMode ? Color.White : Color.Black))) {
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, button.Size));
            }
        }

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) {
            PaintBackground(e);
        }

        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e) {
            PaintBackground(e);
            ToolStripSplitButton button = e.Item as ToolStripSplitButton;
            if(button == null || !button.Selected && !button.Pressed || !VisualStyleRenderer.IsSupported) {
                base.OnRenderSplitButtonBackground(e);
                return;
            }
            new VisualStyleRenderer(VisualStyleElement.ToolBar.SplitButtonDropDown.Normal).DrawBackground(e.Graphics, button.DropDownButtonBounds);
        }

        /*protected override void OnRenderOverflowButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.ToolStrip.OverflowButton.Enabled)
            {
                /*if (e.ToolStrip.OverflowButton.Pressed)
                {
                    LinearGradientBrush lgb = new LinearGradientBrush(e.ToolStrip.OverflowButton.Bounds, ofPressedColor1, ofPressedColor2, ofPressedAngle);
                    e.Graphics.FillRectangle(lgb, e.Graphics.ClipBounds);
                    lgb.Dispose();

                }
                else if (e.ToolStrip.OverflowButton.Selected)
                {
                    LinearGradientBrush lgb = new LinearGradientBrush(e.ToolStrip.OverflowButton.Bounds, ofHighlightColor1, ofHighlightColor2, ofHighlightAngle);
                    e.Graphics.FillRectangle(lgb, e.Graphics.ClipBounds);
                    lgb.Dispose();
                }#1#
            }
            var dToutiaoX1080IntellijIdea3Png = @"D:\toutiao\1920x1080-intellij-idea3.png";
            // var dToutiaoX1080IntellijIdea3Png = @"D:\Users\Administrator\Documents\Tencent Files\531299332\Image\Group2\IY\S2\IYS2F)882TXGVT[JIR[`4BY.bmp";

            using (FreeBitmap freeBitmap = new FreeBitmap(dToutiaoX1080IntellijIdea3Png))
            using (Bitmap bmp = freeBitmap.Clone())
            {
                bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                // QTUtility2.log("SetWaterMarkImage " + dToutiaoX1080IntellijIdea3Png);
                e.Graphics.DrawImage(bmp,
                    new Rectangle(0, e.ToolStrip.OverflowButton.Height - bmp.Height, e.ToolStrip.OverflowButton.Bounds.Width, e.ToolStrip.OverflowButton.Bounds.Height));
            }
        }*/
    }

    internal sealed class VistaMenuRenderer : ToolStripSystemRenderer {
        private bool fNoPrefix;

        public VistaMenuRenderer(bool fNoPrefix) {
            this.fNoPrefix = fNoPrefix;
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
            e.ArrowColor = e.Item.Enabled ? MenuColors.Current.Text : MenuColors.Current.Dim;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) {
            // same background as the rest of the menu.
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
            ToolStripDropDownMenu toolStrip = e.ToolStrip as ToolStripDropDownMenu;
            if(toolStrip == null) return;
            MenuColors colors = MenuColors.Current;
            Rectangle rect = e.ImageRectangle;
            if(rect.IsEmpty) rect = new Rectangle(6, (e.Item.Height - 16) / 2, 16, 16);

            // without a column of its own, the check shares the place with the item's icon.
            if(e.Item.Image != null && !toolStrip.ShowCheckMargin) {
                rect.Inflate(2, 2);
                using(SolidBrush brush = new SolidBrush(colors.Marked)) {
                    e.Graphics.FillRectangle(brush, rect);
                }
                return;
            }
            float size = Math.Min(rect.Width, rect.Height);
            float x = rect.X + (rect.Width - size) / 2, y = rect.Y + (rect.Height - size) / 2;
            SmoothingMode mode = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using(Pen pen = new Pen(e.Item.Enabled ? colors.Text : colors.Dim, size / 10)) {
                e.Graphics.DrawLines(pen, new PointF[] {
                    new PointF(x + size * .2f, y + size * .52f),
                    new PointF(x + size * .42f, y + size * .74f),
                    new PointF(x + size * .82f, y + size * .28f)
                });
            }
            e.Graphics.SmoothingMode = mode;
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            QMenuItem item = e.Item as QMenuItem;
            bool cut = item != null && item.IsCut;
            MenuColors colors = MenuColors.Current;
            bool recolor = colors.NeedsRecolor(e.Item.Image);
            if((cut || recolor) && ((e.ImageRectangle != Rectangle.Empty) && (e.Image != null))) {
                ColorMatrix newColorMatrix = recolor ? colors.RecolorMatrix() : new ColorMatrix();
                using(ImageAttributes attributes = new ImageAttributes()) {
                    newColorMatrix.Matrix33 = cut || !e.Item.Enabled ? 0.5f : 1f;
                    attributes.SetColorMatrix(newColorMatrix);
                    Image image = recolor ? e.Item.Image : e.Image;
                    Size size = image.Size;
                    e.Graphics.DrawImage(image, e.ImageRectangle, 0, 0, size.Width, size.Height, GraphicsUnit.Pixel, attributes);
                    return;
                }
            }
            base.OnRenderItemImage(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            e.TextColor = e.Item.Enabled ? MenuColors.Current.Text : MenuColors.Current.Dim;
            if(e.Item.RightToLeft == RightToLeft.No) {
                Rectangle textRectangle = e.TextRectangle;
                textRectangle.X -= 6;
                e.TextRectangle = textRectangle;
            }
            if(fNoPrefix) {
                e.TextFormat |= TextFormatFlags.NoPrefix;
            }
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            bool marked = e.Item.BackColor != e.ToolStrip.BackColor;
            if(!marked && !e.Item.Selected) return;
            MenuColors colors = MenuColors.Current;
            using(SolidBrush brush = new SolidBrush(e.Item.Selected ? colors.Hover : colors.Marked)) {
                e.Graphics.FillRectangle(brush, new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height));
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) {
            int y = e.Item.Height / 2;
            using(Pen pen = new Pen(MenuColors.Current.Line)) {
                e.Graphics.DrawLine(pen, new Point(8, y), new Point(e.Item.Width - 9, y));
            }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
            using(SolidBrush brush = new SolidBrush(MenuColors.Current.Back)) {
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            using(Pen pen = new Pen(MenuColors.Current.Border)) {
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }
    }

    internal sealed class XPMenuRenderer : ToolStripSystemRenderer {
        private bool fNoPrefix;

        public XPMenuRenderer(bool fNoPrefix) {
            this.fNoPrefix = fNoPrefix;
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            ToolStripMenuItem item = e.Item as ToolStripMenuItem;
            if((item != null) && item.Checked) {
                Rectangle imageRectangle = e.ImageRectangle;
                imageRectangle.Inflate(1, 1);
                using(SolidBrush brush = new SolidBrush(Color.FromArgb(0x80, SystemColors.Highlight))) {
                    e.Graphics.FillRectangle(brush, imageRectangle);
                    e.Graphics.DrawRectangle(SystemPens.Highlight, imageRectangle);
                }
            }
            QMenuItem item2 = e.Item as QMenuItem;
            if(((item2 != null) && item2.IsCut) && ((e.ImageRectangle != Rectangle.Empty) && (e.Image != null))) {
                ColorMatrix newColorMatrix = new ColorMatrix();
                using(ImageAttributes attributes = new ImageAttributes()) {
                    newColorMatrix.Matrix33 = 0.5f;
                    attributes.SetColorMatrix(newColorMatrix);
                    Size size = e.Image.Size;
                    e.Graphics.DrawImage(e.Image, e.ImageRectangle, 0, 0, size.Width, size.Height, GraphicsUnit.Pixel, attributes);
                    return;
                }
            }
            base.OnRenderItemImage(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            if(fNoPrefix) {
                e.TextFormat |= TextFormatFlags.NoPrefix;
            }
            e.TextColor = e.Item.Selected ? SystemColors.HighlightText : SystemColors.MenuText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            if((e.Item.BackColor != e.ToolStrip.BackColor) && !e.Item.Selected) {
                using(SolidBrush brush = new SolidBrush(e.Item.BackColor)) {
                    e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                    return;
                }
            }
            e.Graphics.FillRectangle(e.Item.Selected ? SystemBrushes.MenuHighlight : SystemBrushes.Menu, new Rectangle(Point.Empty, e.Item.Size));
        }
    }

    internal sealed class DefaultMenuRenderer : ToolStripProfessionalRenderer {
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            QMenuItem item = e.Item as QMenuItem;
            if(((item != null) && item.IsCut) && ((e.ImageRectangle != Rectangle.Empty) && (e.Image != null))) {
                ColorMatrix newColorMatrix = new ColorMatrix();
                using(ImageAttributes attributes = new ImageAttributes()) {
                    newColorMatrix.Matrix33 = 0.5f;
                    attributes.SetColorMatrix(newColorMatrix);
                    Size size = e.Image.Size;
                    e.Graphics.DrawImage(e.Image, e.ImageRectangle, 0, 0, size.Width, size.Height, GraphicsUnit.Pixel, attributes);
                    return;
                }
            }
            base.OnRenderItemImage(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            e.TextFormat |= TextFormatFlags.NoPrefix;
            base.OnRenderItemText(e);
        }
    }
}
