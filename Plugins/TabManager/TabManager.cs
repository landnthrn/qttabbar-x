// tab manager: a checklist of the open tabs, with actions for all ticked ones.
// the assembly title and version are part of the plugin IDs saved in the user's settings, so they stay fixed.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QTPlugin;
using QTPlugin.Interop;

namespace TabManager {
    [Plugin(PluginType.Background, Author = "landnthrn", Name = "Tab Manager", Version = "1.2.0.0",
        Description = "Lock, clone, copy, group or close several tabs at once. Right-click a tab.")]
    public class TabManagerPlugin : IPluginClient {
        private const string MenuText = "Tab Manager...";
        private IPluginServer server;
        private Timer timer;
        private readonly Queue<ITab> windows = new Queue<ITab>();

        public void Open(IPluginServer pluginServer, IShellBrowser shellBrowser) {
            server = pluginServer;
            server.RegisterMenu(this, MenuType.Tab, MenuText, true);
        }

        public void Close(EndCode endCode) {
            StopTimer();
            windows.Clear();
            if(server != null && endCode != EndCode.WindowClosed) server.RegisterMenu(this, MenuType.Tab, MenuText, false);
            server = null;
        }

        public bool QueryShortcutKeys(out string[] actions) {
            actions = new string[] { "Tab Manager" };
            return true;
        }

        public void OnShortcutKeyPressed(int index) { ShowPicker(server.SelectedTab); }
        public void OnMenuItemClick(MenuType menuType, string menuText, ITab tab) { ShowPicker(tab ?? server.SelectedTab); }
        public void OnOption() { }
        public bool HasOption { get { return false; } }

        private void ShowPicker(ITab clicked) {
            if(server == null) return;
            int index = clicked == null ? -1 : clicked.Index;
            NativeWindow owner = new NativeWindow();
            owner.AssignHandle(server.ExplorerHandle);
            server.ExecuteCommand(Commands.SetModalState, true);
            try {
                using(TabPicker picker = new TabPicker(server, index)) {
                    picker.ShowDialog(owner);
                    foreach(ITab tab in picker.OpenInWindows) windows.Enqueue(tab);
                }
            }
            finally {
                if(server != null) server.ExecuteCommand(Commands.SetModalState, false);
                owner.ReleaseHandle();
            }
            OpenNextWindow(null, null);
        }

        // one at a time: opened together, QTTabBar would pull some of them back in as tabs.
        private void OpenNextWindow(object sender, EventArgs e) {
            if(server == null || windows.Count == 0) { StopTimer(); return; }
            OpenWindow(windows.Dequeue());
            if(windows.Count > 0 && timer == null) {
                timer = new Timer();
                timer.Interval = 1500;
                timer.Tick += OpenNextWindow;
                timer.Start();
            }
        }

        // QTTabBar's own way of opening a tab in a new window. its settings decide if the tab leaves this one.
        private void OpenWindow(ITab tab) {
            if(tab.Index < 0) return;
            MethodInfo open = tab.GetType().GetMethod("OpenInNewWindow");
            if(open == null) server.CreateWindow(tab.Address);
            else open.Invoke(tab, null);
        }

        private void StopTimer() {
            if(timer == null) return;
            timer.Stop();
            timer.Dispose();
            timer = null;
        }
    }

    // colors and text are drawn by hand, so explorer theme mods can't make them unreadable.
    internal static class Look {
        public static Color Back, Field, Hover, Border, Text, Dim, Accent, AccentText;
        public static bool Dark;
        private static MethodInfo drawLock;

        // the colors and the lock icon of QTTabBar's own menus. they aren't part of the plugin API.
        public static void Load(IPluginServer server) {
            Dark = true;
            Back = Color.FromArgb(28, 28, 30);
            Field = Color.FromArgb(38, 38, 41);
            Hover = Color.FromArgb(54, 54, 60);
            Border = Color.FromArgb(70, 70, 76);
            Text = Color.FromArgb(235, 235, 235);
            Dim = Color.FromArgb(150, 150, 155);
            Accent = Color.FromArgb(109, 73, 253);
            AccentText = Color.White;
            try {
                const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Assembly host = server.GetType().Assembly;
                drawLock = host.GetType("QTTabBarLib.LockIcon", true).GetMethod("Draw", any);
                Type type = host.GetType("QTTabBarLib.MenuColors", true);
                object colors = type.GetProperty("Current", any).GetValue(null, null);
                Func<string, Color> get = delegate(string name) { return (Color)type.GetField(name, any).GetValue(colors); };
                Text = get("Text");
                Dark = Text.GetBrightness() > 0.5f;
                // the window has the color of the options window, the fields the one of the menus.
                Back = get("Field");
                Field = get("Back");
                Hover = get("Hover");
                Border = get("Border");
                Dim = get("Dim");
                Accent = (Color)type.GetProperty("Accent", any).GetValue(colors, null);
                AccentText = (Color)host.GetType("QTTabBarLib.AccentColor", true).GetMethod("TextOn", any).Invoke(null, new object[] { Accent });
            }
            catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine("TabManager: " + ex);
            }
        }

        public static void DrawLock(Graphics g, Rectangle area) {
            if(drawLock != null) drawLock.Invoke(null, new object[] { g, area });
        }

        public static void Draw(Graphics g, string text, Font font, Color color, RectangleF area, StringAlignment align, bool path = false) {
            using(SolidBrush brush = new SolidBrush(color))
            using(StringFormat format = new StringFormat(StringFormatFlags.NoWrap)) {
                format.Alignment = align;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = path ? StringTrimming.EllipsisPath : StringTrimming.EllipsisCharacter;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.DrawString(text, font, brush, area, format);
            }
        }
    }

    // the group list of "Add to group", in the same colors.
    internal sealed class DarkMenu : ToolStripRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
            using(SolidBrush brush = new SolidBrush(Look.Field)) e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            using(Pen pen = new Pen(Look.Border)) e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            using(SolidBrush brush = new SolidBrush(e.Item.Selected ? Look.Hover : Look.Field)) e.Graphics.FillRectangle(brush, 2, 0, e.Item.Width - 4, e.Item.Height);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            Look.Draw(e.Graphics, e.Item.Text.Replace("&&", "&"), e.TextFont, Look.Text, e.TextRectangle, StringAlignment.Near);
        }
    }

    internal sealed class FlatButton : Button {
        private bool hot;
        public bool Quiet;

        public FlatButton() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e) {
            Color back = Quiet ? Look.Back : Look.Field;
            if(hot && Enabled) back = Look.Hover;
            using(SolidBrush brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, ClientRectangle);
            if(Focused || !Quiet) {
                using(Pen pen = new Pen(Focused ? Look.Accent : Look.Border)) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
            Look.Draw(e.Graphics, Text, Font, Enabled ? Look.Text : Look.Dim, ClientRectangle, StringAlignment.Center);
        }
    }

    internal sealed class TabPicker : Form {
        private sealed class Row {
            public ITab Tab;
            public string Name, Path;
            public bool Locked, Ticked;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private readonly IPluginServer server;
        private readonly List<Row> rows = new List<Row>();
        private readonly List<Button> actions = new List<Button>();
        private readonly ListBox list = new ListBox();
        private readonly TextBox groupName = new TextBox();
        private readonly float scale;
        private string status = "";
        private Rectangle statusArea, groupArea;
        private Button addToGroup;
        private ContextMenuStrip groupMenu;
        private int lastClicked = -1;

        // filled in when "New windows" is used. the plugin opens them after this window closes.
        public readonly List<ITab> OpenInWindows = new List<ITab>();

        public TabPicker(IPluginServer pluginServer, int clickedIndex) {
            server = pluginServer;
            Look.Load(server);
            using(Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            ITab[] tabs = server.GetTabs();
            for(int i = 0; i < tabs.Length; i++) {
                rows.Add(new Row { Tab = tabs[i], Name = tabs[i].Text, Path = tabs[i].Address.Path ?? "", Locked = tabs[i].Locked, Ticked = i == clickedIndex });
            }
            BuildWindow(clickedIndex);
        }

        private int S(int value) { return (int)Math.Round(value * scale); }

        private void BuildWindow(int clickedIndex) {
            Text = "Tab Manager";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = ShowInTaskbar = ShowIcon = false;
            KeyPreview = DoubleBuffered = true;
            BackColor = Look.Back;
            ForeColor = Look.Text;

            int width = S(620), pad = S(12), gap = S(6), high = S(28), y = pad;

            AddButton("Select/Deselect All", pad, y, S(136), high, true, delegate { TogglePick(rows); });
            AddButton("All Locked", pad + S(136) + gap, y, S(92), high, true, delegate { TogglePick(rows.FindAll(delegate(Row row) { return row.Locked; }), "No locked tabs"); });
            AddButton("All Unlocked", pad + S(136) + S(92) + gap * 2, y, S(92), high, true, delegate { TogglePick(rows.FindAll(delegate(Row row) { return !row.Locked; }), "No unlocked tabs"); });
            y += high + gap;

            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = S(26);
            list.IntegralHeight = false;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Look.Field;
            list.ForeColor = Look.Text;
            list.SetBounds(pad, y, width - pad * 2, S(26) * Math.Max(5, Math.Min(rows.Count, 14)));
            foreach(Row row in rows) list.Items.Add(row.Name);
            list.DrawItem += DrawRow;
            list.MouseDown += ClickRow;
            list.KeyDown += KeyRow;
            if(clickedIndex >= 0 && clickedIndex < rows.Count) list.SelectedIndex = lastClicked = clickedIndex;
            Controls.Add(list);
            y += list.Height + gap;

            statusArea = new Rectangle(pad, y, width - pad * 2, S(20));
            y += statusArea.Height + gap;

            int wide = (width - pad * 2 - gap * 5) / 6;
            string[] names = { "Lock", "Unlock", "Clone", "Copy paths", "New windows", "Close tabs" };
            EventHandler[] clicks = { delegate { SetLocked(true); }, delegate { SetLocked(false); }, CloneTabs, CopyPaths, NewWindows, CloseTabs };
            for(int i = 0; i < names.Length; i++) actions.Add(AddButton(names[i], pad + i * (wide + gap), y, wide, high, false, clicks[i]));
            y += high + gap * 2;

            int save = S(124), add = S(124), label = S(82);
            groupArea = new Rectangle(pad, y, label, high);
            Panel frame = new Panel();
            frame.BackColor = Look.Field;
            frame.SetBounds(pad + label, y, width - pad * 2 - save - add - gap * 2 - label, high);
            groupName.BorderStyle = BorderStyle.None;
            groupName.BackColor = Look.Field;
            groupName.ForeColor = Look.Text;
            groupName.SetBounds(S(8), (high - groupName.PreferredHeight) / 2, frame.Width - S(16), groupName.PreferredHeight);
            groupName.KeyDown += delegate(object sender, KeyEventArgs e) { if(e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SaveGroup(null, null); } };
            frame.Controls.Add(groupName);
            frame.Paint += delegate(object sender, PaintEventArgs e) {
                using(Pen pen = new Pen(Look.Border)) e.Graphics.DrawRectangle(pen, 0, 0, frame.Width - 1, frame.Height - 1);
            };
            Controls.Add(frame);
            actions.Add(AddButton("Save as new group", width - pad - add - gap - save, y, save, high, false, SaveGroup));
            addToGroup = AddButton("Add to group \u25BE", width - pad - add, y, add, high, false, ShowGroups);
            actions.Add(addToGroup);
            y += high + pad;

            ClientSize = new Size(width, y);
            ActiveControl = list;
            Refill();
        }

        private Button AddButton(string text, int x, int y, int width, int height, bool quiet, EventHandler click) {
            FlatButton button = new FlatButton();
            button.Text = text;
            button.Quiet = quiet;
            button.SetBounds(x, y, width, height);
            button.Click += click;
            Controls.Add(button);
            return button;
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            try { int on = Look.Dark ? 1 : 0; if(DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            Look.Draw(e.Graphics, status, Font, Look.Dim, statusArea, StringAlignment.Near);
            Look.Draw(e.Graphics, "Group name", Font, Look.Text, groupArea, StringAlignment.Near);
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keys) {
            if(keys == Keys.Escape) { Close(); return true; }
            if(keys == (Keys.Control | Keys.A) && !groupName.Focused) { foreach(Row row in rows) row.Ticked = true; Refill(); return true; }
            return base.ProcessCmdKey(ref message, keys);
        }

        // ----- list -----------------------------------------------------------------

        private void DrawRow(object sender, DrawItemEventArgs e) {
            if(e.Index < 0 || e.Index >= rows.Count) return;
            Row row = rows[e.Index];
            Rectangle r = e.Bounds;
            bool current = e.Index == list.SelectedIndex;
            using(SolidBrush brush = new SolidBrush(current ? Look.Hover : Look.Field)) e.Graphics.FillRectangle(brush, r);

            int size = S(14);
            Rectangle box = new Rectangle(r.X + S(8), r.Y + (r.Height - size) / 2, size, size);
            using(SolidBrush brush = new SolidBrush(row.Ticked ? Look.Accent : Look.Back)) e.Graphics.FillRectangle(brush, box);
            using(Pen pen = new Pen(row.Ticked ? Look.Accent : Look.Dim)) e.Graphics.DrawRectangle(pen, box);
            if(row.Ticked) {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(Pen pen = new Pen(Look.AccentText, 1.8f * scale)) {
                    e.Graphics.DrawLines(pen, new PointF[] {
                        new PointF(box.X + size * .22f, box.Y + size * .52f), new PointF(box.X + size * .43f, box.Y + size * .73f), new PointF(box.X + size * .8f, box.Y + size * .3f) });
                }
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
            }

            int left = box.Right + S(8), names = S(190), locks = S(30);
            Look.Draw(e.Graphics, row.Name, Font, Look.Text, new RectangleF(left, r.Y, names, r.Height), StringAlignment.Near);
            Look.Draw(e.Graphics, row.Path.StartsWith("::") ? "" : row.Path, Font, Look.Dim, new RectangleF(left + names, r.Y, r.Right - left - names - locks, r.Height), StringAlignment.Near, true);
            if(row.Locked) Look.DrawLock(e.Graphics, new Rectangle(r.Right - S(24), r.Y + (r.Height - S(16)) / 2, S(16), S(16)));
        }

        private void ClickRow(object sender, MouseEventArgs e) {
            if(e.Button != MouseButtons.Left) return;
            int index = list.IndexFromPoint(e.Location);
            if(index < 0 || index >= rows.Count) return;
            Toggle(index, (ModifierKeys & Keys.Shift) != 0);
        }

        private void KeyRow(object sender, KeyEventArgs e) {
            if(e.KeyCode != Keys.Space || list.SelectedIndex < 0) return;
            e.SuppressKeyPress = true;
            Toggle(list.SelectedIndex, e.Shift);
        }

        // shift gives everything since the last ticked row the same state as that row.
        private void Toggle(int index, bool range) {
            if(range && lastClicked >= 0) {
                bool on = rows[lastClicked].Ticked;
                for(int i = Math.Min(index, lastClicked); i <= Math.Max(index, lastClicked); i++) rows[i].Ticked = on;
            }
            else rows[index].Ticked = !rows[index].Ticked;
            lastClicked = index;
            Refill();
        }

        // ticks exactly these rows. when they already are the ticked ones, clears them instead.
        private void TogglePick(List<Row> picked, string none = "") {
            if(picked.Count == 0) { Say(none); return; }
            bool clear = rows.TrueForAll(delegate(Row row) { return row.Ticked == picked.Contains(row); });
            foreach(Row row in rows) row.Ticked = !clear && picked.Contains(row);
            Refill();
        }

        private List<Row> Ticked() { return rows.FindAll(delegate(Row row) { return row.Ticked && row.Tab.Index >= 0; }); }

        private void Refill() {
            int count = Ticked().Count;
            foreach(Button button in actions) button.Enabled = count > 0;
            Say(count + " of " + rows.Count + " ticked");
            list.Invalidate();
        }

        private void Say(string text) { status = text; Invalidate(statusArea); }

        // ----- actions ----------------------------------------------------------------

        private void SetLocked(bool locked) {
            List<Row> ticked = Ticked();
            foreach(Row row in ticked) { row.Tab.Locked = locked; row.Locked = locked; }
            list.Invalidate();
            Say((locked ? "Locked " : "Unlocked ") + Count(ticked.Count));
        }

        private void CopyPaths(object sender, EventArgs e) {
            List<string> paths = new List<string>();
            foreach(Row row in Ticked()) if(row.Path.Length > 0 && !row.Path.StartsWith("::")) paths.Add(row.Path);
            if(paths.Count == 0) { Say("Those tabs have no path to copy"); return; }
            try { Clipboard.SetText(string.Join("\r\n", paths.ToArray())); Say("Copied " + paths.Count + (paths.Count == 1 ? " path" : " paths")); }
            catch(ExternalException) { Say("The clipboard is busy. Try again."); }
        }

        private void SaveGroup(object sender, EventArgs e) {
            List<Row> ticked = Ticked();
            string name = groupName.Text.Trim();
            if(ticked.Count == 0) return;
            if(name.Length == 0) { Say("Type a group name first"); groupName.Focus(); return; }
            if(Array.IndexOf(server.Groups, name) >= 0) { Say("There's already a group called " + name + ". Use Add to group."); groupName.Focus(); return; }
            List<string> paths = new List<string>();
            foreach(Row row in ticked) if(row.Path.Length > 0 && !HasPath(paths, row.Path)) paths.Add(row.Path);
            if(paths.Count > 0 && server.AddGroup(name, paths.ToArray())) { groupName.Text = ""; Say("Saved group " + name + " with " + paths.Count + (paths.Count == 1 ? " folder" : " folders")); }
            else Say("The group could not be saved");
        }

        private void ShowGroups(object sender, EventArgs e) {
            string[] groups = server.Groups;
            if(groups == null || groups.Length == 0) { Say("There are no groups yet. Save a new one first."); return; }
            if(groupMenu != null) groupMenu.Dispose();
            groupMenu = new ContextMenuStrip();
            groupMenu.Renderer = new DarkMenu();
            groupMenu.BackColor = Look.Field;
            groupMenu.Font = Font;
            groupMenu.ShowImageMargin = false;
            foreach(string group in groups) {
                string name = group;
                groupMenu.Items.Add(name.Replace("&", "&&"), null, delegate { AddToGroup(name); });
            }
            groupMenu.Show(addToGroup, new Point(0, addToGroup.Height));
        }

        // the plugin API can only create and remove groups. doing that here would lose the group's place in the
        // menu, its shortcut and its open-at-startup setting, so the folders go straight into QTTabBar's own list.
        private void AddToGroup(string name) {
            try {
                Type manager = server.GetType().Assembly.GetType("QTTabBarLib.GroupsManager", true);
                const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                object group = manager.GetMethod("GetGroup", any).Invoke(null, new object[] { name });
                if(group == null) { Say("The group " + name + " is gone"); return; }
                List<string> paths = (List<string>)group.GetType().GetProperty("Paths", any).GetValue(group, null);
                MethodInfo addPath = group.GetType().GetMethod("AddPath", any);

                int added = 0, there = 0;
                foreach(Row row in Ticked()) {
                    if(row.Path.Length == 0) continue;
                    if(HasPath(paths, row.Path)) { there++; continue; }
                    addPath.Invoke(group, new object[] { row.Path, row.Tab.Locked });
                    added++;
                }
                if(added > 0) manager.GetMethod("SaveGroups", any).Invoke(null, null);

                if(added == 0 && there == 0) Say("Those tabs have no path to add");
                else if(added == 0) Say(there == 1 ? "Already in " + name : "All of them are already in " + name);
                else Say("Added " + added + (added == 1 ? " folder" : " folders") + " to " + name + (there > 0 ? ", " + there + " already there" : ""));
            }
            catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine("TabManager: " + ex);
                Say("The group could not be changed");
            }
        }

        private static bool HasPath(List<string> paths, string path) {
            string wanted = path.TrimEnd('\\');
            return paths.Exists(delegate(string other) { return string.Equals((other ?? "").TrimEnd('\\'), wanted, StringComparison.OrdinalIgnoreCase); });
        }

        protected override void Dispose(bool disposing) {
            if(disposing && groupMenu != null) groupMenu.Dispose();
            base.Dispose(disposing);
        }

        private void CloneTabs(object sender, EventArgs e) {
            foreach(Row row in Ticked()) row.Tab.Clone(-1, false);
            Close();
        }

        private void NewWindows(object sender, EventArgs e) {
            foreach(Row row in Ticked()) OpenInWindows.Add(row.Tab);
            Close();
        }

        // locked tabs get unlocked first. one tab always stays, because closing the last one isn't possible.
        private void CloseTabs(object sender, EventArgs e) {
            List<Row> closing = Ticked();
            Row current = closing.Find(delegate(Row row) { return row.Tab.Selected; });
            if(current != null) { closing.Remove(current); closing.Add(current); }
            int open = server.GetTabs().Length;
            foreach(Row row in closing) {
                if(open <= 1) break;
                if(row.Tab.Locked) row.Tab.Locked = false;
                if(row.Tab.Close()) open--;
            }
            Close();
        }

        private static string Count(int count) { return count + (count == 1 ? " tab" : " tabs"); }
    }
}
