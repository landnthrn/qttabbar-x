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
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    public class ListViewMonitor : IDisposable {
        public event EventHandler ListViewChanged;
        // Windows native Explorer tabs create one ShellTabWindowClass container per tab.
        // Every container can own its own SHELLDLL_DefView, so monitor all containers
        // and recapture when the active one changes.
        private List<NativeWindowController> containerControllers = new List<NativeWindowController>();
        private NativeWindowController explorerController;
        private List<AbstractListView> liveViews = new List<AbstractListView>();
        private ShellBrowserEx ShellBrowser;
        private IntPtr hwndExplorer;
        private IntPtr hwndSubDirTipMessageReflect;
        private bool fDisposed;

        internal ListViewMonitor(ShellBrowserEx shellBrowser, IntPtr hwndExplorer, IntPtr hwndSubDirTipMessageReflect) {
            ShellBrowser = shellBrowser;
            this.hwndExplorer = hwndExplorer;
            this.hwndSubDirTipMessageReflect = hwndSubDirTipMessageReflect;
            if(QTUtility.IsXP) {
                AddContainer(hwndExplorer);
            }
            else {
                IntPtr hwndContainer = IntPtr.Zero;
                while((hwndContainer = PInvoke.FindWindowEx(hwndExplorer, hwndContainer, "ShellTabWindowClass", null)) != IntPtr.Zero) {
                    AddContainer(hwndContainer);
                }
                explorerController = new NativeWindowController(hwndExplorer);
                explorerController.MessageCaptured += ExplorerController_MessageCaptured;
            }
        }

        public AbstractListView CurrentListView { get; private set; }
        public AbstractListView PreviousListView { get; private set; }

        private void AddContainer(IntPtr hwnd) {
            if(hwnd == IntPtr.Zero || containerControllers.Exists(existing => existing.Handle == hwnd)) return;
            NativeWindowController controller = new NativeWindowController(hwnd);
            controller.MessageCaptured += ContainerController_MessageCaptured;
            containerControllers.Add(controller);
        }

        private IntPtr ActiveContainer() {
            return QTUtility.IsXP ? hwndExplorer : WindowUtils.GetShellTabWindowClass(hwndExplorer);
        }

        private bool ExplorerController_MessageCaptured(ref Message msg) {
            if(msg.Msg == WM.PARENTNOTIFY &&
               PInvoke.LoWord((int)msg.WParam) == WM.CREATE &&
               PInvoke.GetClassName(msg.LParam) == "ShellTabWindowClass") {
                AddContainer(msg.LParam);
            }
            return false;
        }

        private bool ContainerController_MessageCaptured(ref Message msg) {
            if(msg.Msg == WM.PARENTNOTIFY &&
               PInvoke.LoWord((int)msg.WParam) == WM.CREATE) {
                string name = PInvoke.GetClassName(msg.LParam);
                if(name == "SHELLDLL_DefView" && msg.HWnd == ActiveContainer()) {
                    RecaptureHandles(msg.LParam, true);
                }
            }
            else if(msg.Msg == WM.WINDOWPOSCHANGED && msg.HWnd == ActiveContainer()) {
                WINDOWPOS wp = (WINDOWPOS)Marshal.PtrToStructure(msg.LParam, typeof(WINDOWPOS));
                if((wp.flags & SWP.NOZORDER) == 0) {
                    if(containerControllers.Count > 1) {
                        // Switching native tabs creates and shows nothing - the incoming tab's
                        // container is just moved to the top of the z-order. This is the only
                        // signal that a different tab's existing view is now the one on screen.
                        IntPtr hwndShellView = WindowUtils.FindChildWindow(msg.HWnd,
                                hwnd => PInvoke.GetClassName(hwnd) == "SHELLDLL_DefView");
                        if(hwndShellView != IntPtr.Zero) {
                            RecaptureHandles(hwndShellView);
                        }
                    }
                    else {
                        // Single native tab: no tab-switch signal ever comes, so if Explorer
                        // recreated the list view in place - leaving the current view bound to a
                        // now-dead window - this relayout is our chance to notice and re-bind it.
                        EnsureCurrentViewLive();
                    }
                }
            }
            return false;
        }

        public void Initialize() {
            IntPtr searchRoot = ActiveContainer();
            if(searchRoot == IntPtr.Zero) {
                searchRoot = hwndExplorer;
            }
            IntPtr hwndShellView = WindowUtils.FindChildWindow(searchRoot,
                    hwnd => PInvoke.GetClassName(hwnd) == "SHELLDLL_DefView");
            if(hwndShellView == IntPtr.Zero && searchRoot != hwndExplorer) {
                hwndShellView = WindowUtils.FindChildWindow(hwndExplorer,
                        hwnd => PInvoke.GetClassName(hwnd) == "SHELLDLL_DefView");
            }
            if(hwndShellView == IntPtr.Zero) {
                if(CurrentListView != null) {
                    DetachAndDisposeView(CurrentListView);
                }
                CurrentListView = new AbstractListView();
                ListViewChanged(this, null);
            }
            else {
                RecaptureHandles(hwndShellView);
            }
        }

        private static bool IsReusableView(AbstractListView view) {
            return view != null && view.Handle != IntPtr.Zero && PInvoke.IsWindow(view.Handle);
        }

        private void DetachAndDisposeView(AbstractListView view) {
            if(view == null) return;
            view.ListViewDestroyed -= ListView_Destroyed;
            liveViews.Remove(view);
            if(ReferenceEquals(CurrentListView, view)) CurrentListView = null;
            if(ReferenceEquals(PreviousListView, view)) PreviousListView = null;
            view.Dispose();
        }

        private void PruneDeadViews(AbstractListView preservedView) {
            for(int i = liveViews.Count - 1; i >= 0; i--) {
                AbstractListView view = liveViews[i];
                if(ReferenceEquals(view, preservedView)) continue;
                if(!IsReusableView(view)) {
                    DetachAndDisposeView(view);
                }
            }
        }

        // The active tab's list view can be recreated in place (certain in-tab navigations
        // on Windows 11) without our subclass ever receiving WM_DESTROY, leaving CurrentListView
        // bound to a dead window. It then gets no mouse messages, so double-click silently stops
        // working while Explorer-native back/forward (which never touch this subclass) keep going.
        // With a single native tab there is no tab-switch or DefView-create signal to recapture on,
        // so nothing re-binds it until the user opens another tab - exactly the "make a new tab and
        // it starts working again" workaround. Callers with a reliable per-navigation or relayout
        // signal call this to heal the current view immediately. Cheap no-op while it is still alive.
        public void EnsureCurrentViewLive() {
            if(fDisposed || CurrentListView == null) return;
            // Handle == Zero is a legitimate virtual-folder placeholder (Home etc.), not a dead view.
            if(CurrentListView.Handle == IntPtr.Zero || PInvoke.IsWindow(CurrentListView.Handle)) return;
            IntPtr hwndShellView = WindowUtils.FindChildWindow(ActiveContainer(),
                    hwnd => PInvoke.GetClassName(hwnd) == "SHELLDLL_DefView");
            if(hwndShellView != IntPtr.Zero) {
                RecaptureHandles(hwndShellView, forceNew: true);
            }
        }

        // forceNew is set by callers that just watched a brand-new list view get
        // created (SHELLDLL_DefView CREATE). Such an HWND can never legitimately be an
        // existing live tab, so we must not short-circuit on a handle match or reuse a
        // cached view for it - a match there is a recycled-handle impostor, not a tab
        // the user switched back to (that path is the WINDOWPOSCHANGED trigger, which
        // passes forceNew=false and keeps the reuse fast-path).
        private void RecaptureHandles(IntPtr hwndShellView, bool forceNew = false) {
            bool fIsSysListView = false;
            IntPtr hwndListView = WindowUtils.FindChildWindow(hwndShellView, hwnd => {
                string name = PInvoke.GetClassName(hwnd);
                if(name == "SysListView32") {
                    fIsSysListView = true;
                    return true;
                }
                else if(!QTUtility.IsXP && name == "DirectUIHWND") {
                    fIsSysListView = false;
                    return true;
                }
                return false;
            });

            PruneDeadViews(CurrentListView);

            if(CurrentListView != null) {
                if(!forceNew && CurrentListView.Handle == hwndListView &&
                        (hwndListView == IntPtr.Zero || IsReusableView(CurrentListView))) {
                    return;
                }
                AbstractListView oldCurrent = CurrentListView;
                if(forceNew && oldCurrent.Handle == hwndListView) {
                    DetachAndDisposeView(oldCurrent);
                }
                else if(IsReusableView(oldCurrent)) {
                    PreviousListView = oldCurrent;
                    // Nothing else tells the outgoing view's tooltips it is no longer on screen: a
                    // native tab switch (e.g. Ctrl+Tab with the mouse still over a file) produces no
                    // mouse-leave or hot-item change, so a preview would stay up over the new tab.
                    PreviousListView.HideThumbnailTooltip(0);
                    PreviousListView.HideSubDirTip();
                }
                else {
                    DetachAndDisposeView(oldCurrent);
                }
            }

            AbstractListView live = hwndListView == IntPtr.Zero ? null
                    : liveViews.Find(view => view.Handle == hwndListView);
            if(live != null && forceNew) {
                DetachAndDisposeView(live);
                live = null;
            }
            if(live != null) {
                CurrentListView = live;
                UpdateBackgroundWindow(hwndListView, fIsSysListView);
                ShellBrowser.RebindFolderView(hwndExplorer, hwndShellView);
                ListViewChanged(this, null);
                return;
            }

            if(hwndListView == IntPtr.Zero) {
                QTUtility2.log("new AbstractListView");
                CurrentListView = new AbstractListView();
            }
            else if(fIsSysListView) {
                QTUtility2.log("new ExtendedSysListView32");
                CurrentListView = new ExtendedSysListView32(ShellBrowser, hwndShellView, hwndListView, hwndSubDirTipMessageReflect);
            }
            else {
                QTUtility2.log("new ExtendedItemsView");
                CurrentListView = new ExtendedItemsView(ShellBrowser, hwndShellView, hwndListView, hwndSubDirTipMessageReflect);
            }
            UpdateBackgroundWindow(hwndListView, fIsSysListView);
            CurrentListView.ListViewDestroyed += ListView_Destroyed;
            liveViews.Add(CurrentListView);
            ShellBrowser.RebindFolderView(hwndExplorer, hwndShellView);
            ListViewChanged(this, null);
        }

        private void UpdateBackgroundWindow(IntPtr hwndListView, bool fIsSysListView) {
            if(fIsSysListView || hwndListView == IntPtr.Zero) return;
            try {
                using(IDLWrapper path = ShellBrowser.GetShellPath()) {
                    HookLibManager.UpdateBackgroundWindow(hwndListView,
                        path != null && path.Available ? path.Path : String.Empty);
                }
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "Explorer background initial path");
            }
        }

        private void ListView_Destroyed(object sender, EventArgs args) {
            AbstractListView view = (AbstractListView)sender;
            bool wasCurrent = ReferenceEquals(view, CurrentListView);
            AbstractListView fallback = wasCurrent ? PreviousListView : null;

            view.ListViewDestroyed -= ListView_Destroyed;
            liveViews.Remove(view);
            if(ReferenceEquals(CurrentListView, view)) CurrentListView = null;
            if(ReferenceEquals(PreviousListView, view)) PreviousListView = null;
            view.Dispose();

            if(wasCurrent) {
                if(fallback != null && !ReferenceEquals(fallback, view) &&
                        IsReusableView(fallback) && liveViews.Contains(fallback)) {
                    CurrentListView = fallback;
                }
                else {
                    DetachAndDisposeView(fallback);
                    CurrentListView = new AbstractListView();
                }
                PreviousListView = null;
                ListViewChanged(this, null);
            }
        }

        #region IDisposable Members

        public void Dispose() {
            if(fDisposed) return;
            if(explorerController != null) {
                explorerController.MessageCaptured -= ExplorerController_MessageCaptured;
                explorerController = null;
            }
            foreach(NativeWindowController controller in containerControllers) {
                controller.MessageCaptured -= ContainerController_MessageCaptured;
            }
            containerControllers.Clear();
            foreach(AbstractListView view in liveViews) {
                if(view != CurrentListView) view.Dispose();
            }
            liveViews.Clear();
            if(CurrentListView != null) {
                CurrentListView.Dispose();
                CurrentListView = null;
            }
            fDisposed = true;
        }

        #endregion
    }
}
