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
using System.Linq;
using System.Windows.Forms;

namespace QTTabBarLib {
    // what the tab manager window does with the tabs of this explorer window.
    public sealed partial class QTTabBarClass {
        private readonly Queue<QTabItem> tabsForWindows = new Queue<QTabItem>();
        private Timer timerForWindows;

        internal void ShowTabManager(QTabItem clickedTab) {
            if(NowModalDialogShown) return;
            Action afterwards = null;
            NowModalDialogShown = true;
            try {
                TabManagerWindow window = new TabManagerWindow(tabControl1.TabPages, clickedTab ?? CurrentTab, ExplorerHandle) {
                    Reorder = OrderTabs,
                    Clone = tabs => tabs.ForEach(tab => CloneTabButton(tab, null, false, -1)),
                    OpenTogether = OpenTabsInNewWindow,
                    OpenSeparately = OpenInSeparateWindows,
                    CloneWindow = tabs => OpenTabsInNewWindow(tabs, false),
                    CloseAll = tabs => CloseChosenTabs(tabs, false)
                };
                window.ShowDialog();
                afterwards = window.Afterwards;
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "ShowTabManager");
            }
            NowModalDialogShown = false;
            // explorer can't go to another folder while a window blocks it.
            if(afterwards != null) BeginInvoke(afterwards);
        }

        private void OrderTabs(List<QTabItem> tabs) {
            for(int i = 0; i < tabs.Count; i++) {
                int index = tabControl1.TabPages.IndexOf(tabs[i]);
                if(index > i) tabControl1.TabPages.Relocate(index, i);
            }
            TryCallButtonBar(bbar => bbar.RefreshButtons());
        }

        // also locked tabs. an explorer window needs a tab, so when all are closed, it gets a new one first.
        // tabs that moved to another window don't count as recently closed.
        private void CloseChosenTabs(List<QTabItem> tabs, bool moved) {
            if(tabControl1.TabPages.All(tabs.Contains)) {
                int count = tabControl1.TabCount;
                using(IDLWrapper wrapper = new IDLWrapper(Config.Window.DefaultLocation)) {
                    OpenNewTab(wrapper, true, true);
                }
                if(tabControl1.TabCount == count) tabs.Remove(CurrentTab);
            }
            CloseTabs(tabs, true, moved);
        }

        // one at a time: opened together, some of them would be pulled back in as tabs.
        private void OpenInSeparateWindows(List<QTabItem> tabs) {
            foreach(QTabItem tab in tabs) tabsForWindows.Enqueue(tab);
            if(timerForWindows != null) return;
            timerForWindows = new Timer { Interval = 1500 };
            timerForWindows.Tick += (sender, e) => OpenNextWindow();
            timerForWindows.Start();
            OpenNextWindow();
        }

        private void OpenNextWindow() {
            if(tabsForWindows.Count > 0 && !IsDisposed) {
                QTabItem tab = tabsForWindows.Dequeue();
                if(tabControl1.TabPages.Contains(tab)) OpenTabsInNewWindow(new List<QTabItem> { tab });
            }
            if(tabsForWindows.Count > 0 && !IsDisposed || timerForWindows == null) return;
            timerForWindows.Dispose();
            timerForWindows = null;
        }
    }
}
