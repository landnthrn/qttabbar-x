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
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // the list of tabs for ctrl + tab, in the colors of the menus and the options window. it's drawn here
    // instead of with WPF, because the first WPF window takes about a second to show.
    internal sealed class TabSwitchForm : Form {
        private const int MAXITEM = 11;

        private readonly Container components = new Container();
        private readonly ToolTip toolTipSwitcher;
        private readonly Font fntMenu;
        private readonly Font fntMenuBold;
        private readonly float scale;
        // which tab is in each row, and where the row is.
        private readonly Dictionary<int, Rectangle> dicItemRcts = new Dictionary<int, Rectangle>();
        private List<PathData> lstPaths = new List<PathData>();
        private bool fIsShown;
        private int iHoveredIndex = -1;
        private int initialSelectedIndex;
        private int selectedIndex;

        public event ItemCheckEventHandler Switched;

        public TabSwitchForm() {
            toolTipSwitcher = new ToolTip(components) { ShowAlways = true };
            fntMenu = SystemFonts.MenuFont;
            fntMenuBold = new Font(fntMenu, FontStyle.Bold);
            using(Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            AutoScaleMode = AutoScaleMode.None;
            ControlBox = MaximizeBox = MinimizeBox = ShowIcon = ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void Dispose(bool disposing) {
            if(disposing) {
                components.Dispose();
                fntMenu.Dispose();
                fntMenuBold.Dispose();
            }
            base.Dispose(disposing);
        }

        public bool IsShown { get { return fIsShown; } }
        public int SelectedIndex { get { return selectedIndex; } }

        private int S(int value) {
            return (int)Math.Round(value * scale);
        }

        private int RowHeight { get { return Math.Max(S(28), fntMenu.Height + S(8)); } }
        private int TitleHeight { get { return RowHeight + S(6); } }

        public void ShowSwitcher(IntPtr hwndExplr, int indexCurrent, List<PathData> lstPaths) {
            initialSelectedIndex = selectedIndex = indexCurrent;
            this.lstPaths = lstPaths;
            iHoveredIndex = -1;
            int cx = S(420);
            int cy = TitleHeight + RowHeight * Math.Min(MAXITEM, lstPaths.Count) + S(12);
            RECT rect;
            PInvoke.GetWindowRect(hwndExplr, out rect);
            int x = rect.left + (rect.Width - cx) / 2;
            int y = rect.top + (rect.Height - cy) / 2;
            PInvoke.SetWindowPos(Handle, (IntPtr)(-1), x, y, cx, cy, 0x18);
            Invalidate();
            PInvoke.ShowWindow(Handle, 4);
            fIsShown = true;
        }

        public int Switch(bool fShift) {
            selectedIndex = (selectedIndex + (fShift ? -1 : 1) + lstPaths.Count) % lstPaths.Count;
            iHoveredIndex = -1;
            if(toolTipSwitcher.Active) toolTipSwitcher.Hide(this);
            Invalidate();
            return selectedIndex;
        }

        public void HideSwitcher(bool fSwitch) {
            Close(fSwitch ? selectedIndex : -1);
        }

        private void Close(int index) {
            if(!fIsShown) return;
            fIsShown = false;
            PInvoke.ShowWindow(Handle, 0);
            if(index != -1 && Switched != null) {
                Switched(this, new ItemCheckEventArgs(index, CheckState.Checked, CheckState.Checked));
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            dicItemRcts.Clear();
            int count = lstPaths.Count;
            if(count == 0) return;
            Graphics g = e.Graphics;
            MenuColors colors = MenuColors.Current;
            g.Clear(colors.Back);
            using(Pen pen = new Pen(colors.Border)) {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                g.DrawLine(pen, 0, TitleHeight, Width, TitleHeight);
            }

            Rectangle title = new Rectangle(S(12), 0, Width - S(24), TitleHeight);
            string path = PathShortener.Shorten(GetTitleText(lstPaths[selectedIndex]),
                    text => TextRenderer.MeasureText(g, text, fntMenu, Size.Empty, Flags).Width <= title.Width);
            TextRenderer.DrawText(g, path, fntMenu, title, colors.Dim, Flags | TextFormatFlags.HorizontalCenter);

            // the selected tab stays in the middle, the others move around it.
            int rows = Math.Min(MAXITEM, count);
            int first = selectedIndex - (rows - 1) / 2 + count;
            for(int i = 0; i < rows; i++) {
                int index = (first + i) % count;
                Rectangle row = new Rectangle(S(6), TitleHeight + S(6) + i * RowHeight, Width - S(12), RowHeight);
                dicItemRcts[index] = row;
                DrawRow(g, colors, index, row);
            }
        }

        private const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        private void DrawRow(Graphics g, MenuColors colors, int index, Rectangle row) {
            bool selected = index == selectedIndex;
            if(selected || index == iHoveredIndex) {
                Rectangle back = new Rectangle(row.X, row.Y + S(1), row.Width, row.Height - S(2));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using(GraphicsPath shape = RoundedRectangle(back, S(4)))
                using(SolidBrush brush = new SolidBrush(selected ? colors.Marked : colors.Hover)) {
                    g.FillPath(brush, shape);
                }
                g.SmoothingMode = SmoothingMode.None;
                if(selected) {
                    using(SolidBrush brush = new SolidBrush(colors.Accent)) {
                        g.FillRectangle(brush, row.X, row.Y + S(6), S(3), row.Height - S(12));
                    }
                }
            }

            PathData tab = lstPaths[index];
            Font font = index == initialSelectedIndex ? fntMenuBold : fntMenu;
            Rectangle number = new Rectangle(row.X + S(6), row.Y, S(24), row.Height);
            TextRenderer.DrawText(g, (index + 1).ToString(), font, number,
                    selected ? colors.Text : colors.Dim, Flags | TextFormatFlags.Right);

            int size = S(16);
            Rectangle icon = new Rectangle(number.Right + S(10), row.Y + (row.Height - size) / 2, size, size);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Image image = GetImage(tab);
            if(image != null) g.DrawImage(image, icon);
            if(tab.fLocked) LockIcon.Draw(g, icon);

            Rectangle name = Rectangle.FromLTRB(icon.Right + S(8), row.Y, row.Right - S(8), row.Bottom);
            TextRenderer.DrawText(g, tab.strDisplay, font, name, colors.Text, Flags | TextFormatFlags.EndEllipsis);
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius) {
            int size = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, size, size, 180, 90);
            path.AddArc(bounds.Right - size, bounds.Y, size, size, 270, 90);
            path.AddArc(bounds.Right - size, bounds.Bottom - size, size, size, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - size, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Image GetImage(PathData pathData) {
            string strImageKey = pathData.strImageKey;
            if(!QTUtility.ImageListGlobal.Images.ContainsKey(strImageKey)) {
                strImageKey = QTUtility.GetImageKey(pathData.strPath, null);
            }
            return QTUtility.ImageListGlobal.Images[strImageKey];
        }

        private static string GetTitleText(PathData pathData) {
            string strPath = pathData.strPath;
            if(strPath.StartsWith("::")) {
                return pathData.strDisplay;
            }
            int index = strPath.IndexOf("???");
            int length = strPath.IndexOf("*?*?*");
            if(index != -1) {
                return strPath.Substring(0, index);
            }
            if(length != -1) {
                strPath = strPath.Substring(0, length);
            }
            return strPath;
        }

        private int RowAt(Point point) {
            foreach(KeyValuePair<int, Rectangle> row in dicItemRcts) {
                if(row.Value.Contains(point)) return row.Key;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            int index = RowAt(e.Location);
            if(index == iHoveredIndex) return;
            iHoveredIndex = index;
            toolTipSwitcher.Active = false;
            if(index != -1) {
                toolTipSwitcher.SetToolTip(this, GetTitleText(lstPaths[index]));
                toolTipSwitcher.Active = true;
            }
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if(iHoveredIndex == -1) return;
            iHoveredIndex = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            int index = RowAt(e.Location);
            if(e.Button == MouseButtons.Left && index != -1) Close(index);
        }

        protected override void WndProc(ref Message m) {
            if(m.Msg == WM.MOUSEACTIVATE) {
                // explorer keeps the focus, but the click still counts.
                m.Result = (IntPtr)3;
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams {
            get {
                CreateParams createParams = base.CreateParams;
                createParams.ClassStyle |= 0x20000;     // CS_DROPSHADOW
                createParams.ExStyle |= 0x08000080;     // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return createParams;
            }
        }
    }

    internal sealed class PathData {
        public readonly string strDisplay;
        public readonly string strImageKey;
        public readonly string strPath;
        public readonly bool fLocked;

        public PathData(string strDisplay, string strPath, string strImageKey, bool fLocked) {
            this.strDisplay = strDisplay;
            this.strPath = strPath;
            this.strImageKey = strImageKey;
            this.fLocked = fLocked;
        }
    }
}
