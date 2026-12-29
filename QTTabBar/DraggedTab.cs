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
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // what the tab bar of another window is told about a tab that is dragged over it. windows can be separate
    // processes, so this is sent as a small request that only has data in it.
    [Serializable]
    internal sealed class DraggedTab {
        private readonly IntPtr tabBar;
        private readonly Point? place;  // on the screen. none when the tab isn't over the tab bar anymore.
        private readonly QTabItem tab;  // only when it is dropped

        internal DraggedTab(IntPtr tabBar, Point? place, QTabItem tab = null) {
            this.tabBar = tabBar;
            this.place = place;
            this.tab = tab;
        }

        // false if the other window can't take it.
        internal bool Send() {
            return InstanceManager.TryDispatchTo(tabBar, TryQueue);
        }

        internal bool TryQueue() {
            return InstanceManager.TryLocalBeginInvoke(tabBar, bar => bar.TakeDraggedTab(place, tab));
        }
    }

    // dragging a tab to the tab bar of another window.
    public sealed partial class QTTabBarClass {
        private const string TabBarMark = "QTTabBarX.TabBar";
        // the tab bar of another window under the dragged tab.
        private IntPtr dragTargetBar;
        private bool onlyTabGiven;

        // so other windows can recognize it, also from another process.
        internal static void MarkAsTabBar(IntPtr handle, bool on) {
            if(on) SetProp(handle, TabBarMark, (IntPtr)1);
            else RemoveProp(handle, TabBarMark);
        }

        private IntPtr OtherTabBarUnderMouse() {
            for(IntPtr hwnd = PInvoke.WindowFromPoint(MousePosition); hwnd != IntPtr.Zero; hwnd = PInvoke.GetParent(hwnd)) {
                if(GetProp(hwnd, TabBarMark) == IntPtr.Zero) continue;
                // a window with an open dialog can't take a tab.
                return hwnd != Handle && IsWindowEnabled(PInvoke.GetAncestor(hwnd, 2)) ? hwnd : IntPtr.Zero;
            }
            return IntPtr.Zero;
        }

        private void SetDragTarget(IntPtr tabBar) {
            if(dragTargetBar != IntPtr.Zero && dragTargetBar != tabBar) new DraggedTab(dragTargetBar, null).Send();
            dragTargetBar = tabBar;
        }

        // like inside of one tab bar: dragging moves the tab, and ctrl copies it when that setting is on.
        private static bool IsCopyToOtherBar {
            get {
                return Config.DragDrop.TabBarDropTargetEnabled && Config.DragDrop.TabBarDropAllowDuplicate &&
                        (ModifierKeys & Keys.Control) == Keys.Control;
            }
        }

        // true while the tab is over the tab bar of another window.
        private bool DragOverOtherBar() {
            QTabItem item = tabDragOutItem ?? (NowTabDragging ? DraggingTab : null);
            if(item == null || MouseButtons == MouseButtons.None || !CanDragTabOut(item) || !IsDragOutToNewWindow()) {
                SetDragTarget(IntPtr.Zero);
                return false;
            }
            SetDragTarget(OtherTabBarUnderMouse());
            if(dragTargetBar == IntPtr.Zero) return false;
            tabDragOutItem = item;
            tabDragCrossedLine = true;
            tabDuplicateDropIndex = -1;
            Cursor.Current = GetCursor(!IsCopyToOtherBar);
            new DraggedTab(dragTargetBar, MousePosition).Send();
            return true;
        }

        private void GiveTab(QTabItem tab, IntPtr tabBar, bool copy) {
            if(!new DraggedTab(tabBar, MousePosition, tab.Clone(true)).Send()) {
                QTUtility.SoundPlay();
                return;
            }
            WindowUtils.BringExplorerToFront(PInvoke.GetAncestor(tabBar, 2));
            if(copy) return;
            if(tabControl1.TabCount > 1) {
                CloseChosenTabs(new List<QTabItem> { tab }, true);
                return;
            }
            // the only tab lives on in the other window, so closing this one must not save it for restoring.
            tab.TabLocked = false;
            onlyTabGiven = true;
            WindowUtils.CloseExplorer(ExplorerHandle, 2, true);
        }

        // called for the window under the mouse.
        internal void TakeDraggedTab(Point? place, QTabItem tab) {
            if(place == null) {
                tabControl1.ClearLanding();
                return;
            }
            int index = tabControl1.MarkLanding(tabControl1.PointToClient(place.Value));
            if(tab == null) return;
            tabControl1.ClearLanding();
            tab.ResetOwner(tabControl1);
            tab.ImageKey = tab.CurrentPath;
            tab.RefreshRectangle();
            int last = tabControl1.TabCount - 1;
            if(index < last) tabControl1.TabPages.Relocate(last, index);
            QTabItem.CheckSubTexts(tabControl1);
            tabControl1.SelectTab(tab);
            TryCallButtonBar(bbar => bbar.RefreshButtons());
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetProp(IntPtr hwnd, string name, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetProp(IntPtr hwnd, string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr RemoveProp(IntPtr hwnd, string name);
        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hwnd);
    }
}
