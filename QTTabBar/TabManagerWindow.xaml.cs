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
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Image = System.Drawing.Image;

namespace QTTabBarLib {
    // a checklist of the open tabs, with buttons that work on all ticked ones.
    internal partial class TabManagerWindow : Window {
        private readonly ObservableCollection<TabRow> tabs;
        private readonly TickRows rows;

        // these work right away.
        public Action<List<QTabItem>> Reorder;
        // these close the window first. the chosen one is in Afterwards.
        public Action<List<QTabItem>> Clone, OpenTogether, OpenSeparately, CloneWindow, CloseAll;
        public Action Afterwards { get; private set; }

        public TabManagerWindow(IEnumerable<QTabItem> tabs, QTabItem clickedTab, IntPtr owner) {
            this.tabs = new ObservableCollection<TabRow>(tabs.Select(tab => new TabRow(tab) { IsTicked = tab == clickedTab }));
            WpfResourceLoader.LoadComponent(this, "tabmanagerwindow.xaml");
            OptionsDialog.ApplyColors(this, QTUtility.InNightMode);
            new WindowInteropHelper(this).Owner = owner;
            lstTabs.ItemsSource = this.tabs;
            lstTabs.Height = 30 * Math.Max(5, Math.Min(this.tabs.Count, 14)) + 2;
            rows = new TickRows(lstTabs) { Drop = DropRows, Ticked = ShowCount };
            TabRow clicked = this.tabs.FirstOrDefault(row => row.IsTicked);
            ShowCount();
            Loaded += (sender, e) => {
                Activate();
                lstTabs.Focus();
                if(clicked == null) return;
                lstTabs.ScrollIntoView(clicked);
                lstTabs.SelectedItem = clicked;
                lstTabs.UpdateLayout();
                ((UIElement)lstTabs.ItemContainerGenerator.ContainerFromItem(clicked)).Focus();
            };
        }

        private List<TabRow> Ticked {
            get { return tabs.Where(row => row.IsTicked).ToList(); }
        }

        private List<QTabItem> TickedTabs {
            get { return Ticked.Select(row => row.Tab).ToList(); }
        }

        private static string Text(int index, params object[] values) {
            return string.Format(QTUtility.TextResourcesDic["TabManager"][index], values);
        }

        private void ShowCount() {
            int count = Ticked.Count;
            pnlTabs.IsEnabled = pnlGroups.IsEnabled = btnNewWindow.IsEnabled = btnSeparateWindows.IsEnabled = count > 0;
            txtStatus.Text = Text(10, count, tabs.Count);
        }

        // ticks exactly these rows. when they already are the ticked ones, clears them instead.
        private void Tick(Func<TabRow, bool> wanted, int noneText) {
            if(!tabs.Any(wanted)) {
                txtStatus.Text = Text(noneText);
                return;
            }
            bool clear = tabs.All(row => row.IsTicked == wanted(row));
            foreach(TabRow row in tabs) row.IsTicked = !clear && wanted(row);
            ShowCount();
        }

        private void btnAll_Click(object sender, RoutedEventArgs e) {
            Tick(row => true, 10);
        }

        private void btnAllLocked_Click(object sender, RoutedEventArgs e) {
            Tick(row => row.IsLocked, 11);
        }

        private void btnAllUnlocked_Click(object sender, RoutedEventArgs e) {
            Tick(row => !row.IsLocked, 12);
        }

        private void DropRows(RowLanding landing, IList moving, bool copy) {
            RowMoves.Move(moving, row => tabs, tabs, landing.Index);
            Reorder(tabs.Select(row => row.Tab).ToList());
        }

        private void lstTabs_KeyDown(object sender, KeyEventArgs e) {
            if(e.Key == Key.Space && lstTabs.SelectedItem != null) {
                rows.Toggle(lstTabs.SelectedItem, Keyboard.Modifiers == ModifierKeys.Shift);
            }
            else if(e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control) {
                foreach(TabRow row in tabs) row.IsTicked = true;
                ShowCount();
            }
            else return;
            e.Handled = true;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e) {
            if(e.Key == Key.Escape) Close();
        }

        // locks all ticked tabs, or unlocks them when all are locked.
        private void btnLock_Click(object sender, RoutedEventArgs e) {
            List<TabRow> ticked = Ticked;
            bool locked = ticked.Any(row => !row.IsLocked);
            foreach(TabRow row in ticked) row.IsLocked = locked;
        }

        private void btnCopyPaths_Click(object sender, RoutedEventArgs e) {
            List<string> paths = TickedTabs.Select(QTTabBarClass.GetRealFolder).Where(path => path != null).ToList();
            if(paths.Count > 0) QTUtility2.SetStringClipboard(string.Join("\r\n", paths));
            txtStatus.Text = paths.Count > 0 ? Text(13, paths.Count) : Text(18);
        }

        private void CloseAnd(Action<List<QTabItem>> action) {
            List<QTabItem> ticked = TickedTabs;
            Afterwards = () => action(ticked);
            Close();
        }

        private void btnClone_Click(object sender, RoutedEventArgs e) {
            CloseAnd(Clone);
        }

        private void btnNewWindow_Click(object sender, RoutedEventArgs e) {
            CloseAnd(OpenTogether);
        }

        private void btnSeparateWindows_Click(object sender, RoutedEventArgs e) {
            CloseAnd(OpenSeparately);
        }

        // all tabs, ticked or not.
        private void btnCloneWindow_Click(object sender, RoutedEventArgs e) {
            List<QTabItem> all = tabs.Select(row => row.Tab).ToList();
            Afterwards = () => CloneWindow(all);
            Close();
        }

        private void btnCloseTabs_Click(object sender, RoutedEventArgs e) {
            CloseAnd(CloseAll);
        }

        private void btnCreateGroup_Click(object sender, RoutedEventArgs e) {
            CreateNewGroupWindow window = new CreateNewGroupWindow(TickedTabs, new WindowInteropHelper(this).Handle);
            if(window.ShowDialog() == true) txtStatus.Text = Text(17, window.GroupName);
        }

        private void btnAddToGroup_Click(object sender, RoutedEventArgs e) {
            if(GroupsManager.GroupCount == 0) {
                txtStatus.Text = Text(16);
                return;
            }
            ContextMenu menu = new ContextMenu { PlacementTarget = btnAddToGroup, Placement = PlacementMode.Bottom };
            foreach(Group group in GroupsManager.Groups) {
                string name = group.Name;
                MenuItem item = new MenuItem { Header = name.Replace("_", "__"), Icon = MenuIcon(group.Icon) };
                item.Click += (o, args) => AddToGroup(name);
                menu.Items.Add(item);
            }
            btnAddToGroup.ContextMenu = menu;
            menu.Closed += (o, args) => btnAddToGroup.ContextMenu = null;
            menu.IsOpen = true;
        }

        private static System.Windows.Controls.Image MenuIcon(Image icon) {
            return new System.Windows.Controls.Image {
                Source = (ImageSource)new OptionsDialog.BitmapToImageSourceConverter().Convert(icon, typeof(ImageSource), null, null),
                Width = 16,
                Height = 16
            };
        }

        private void AddToGroup(string name) {
            int added = GroupsManager.AddTabs(name, TickedTabs);
            txtStatus.Text = added > 0 ? Text(14, name, added) : Text(15, name);
        }

        // ticks instead of the selection of the list. dragging takes all ticked rows, or only the pressed one
        // when that isn't ticked.
        private sealed class TickRows : ListBoxRows {
            private object last;
            public Action Ticked;

            public TickRows(ListBox box) : base(box) {
                Pick = row => IsMarked(row) ? MarkedRows.ToList() : new List<object> { row };
            }

            protected override bool IsMarked(object row) {
                return ((TabRow)row).IsTicked;
            }

            protected override void Mark(object row, bool on) {
                ((TabRow)row).IsTicked = on;
            }

            protected override bool FastClicksCount {
                get { return true; }
            }

            protected override Action ReleaseAction(object row, ModifierKeys keys) {
                return () => Toggle(row, keys == ModifierKeys.Shift);
            }

            // shift gives everything since the last ticked row the same state as that row.
            public void Toggle(object row, bool range) {
                List<object> all = Rows.ToList();
                int from = all.IndexOf(last), to = all.IndexOf(row);
                if(range && from >= 0) {
                    bool on = IsMarked(last);
                    for(int i = Math.Min(from, to); i <= Math.Max(from, to); i++) Mark(all[i], on);
                }
                else Mark(row, !IsMarked(row));
                last = row;
                Ticked();
            }
        }

        // INotifyPropertyChanged is implemented automatically by notify property weaver!
        #pragma warning disable 0067 // "The event 'PropertyChanged' is never used"
        private sealed class TabRow : INotifyPropertyChanged {
            public event PropertyChangedEventHandler PropertyChanged;
            private readonly Image plainIcon;
            private bool isLocked;

            public QTabItem Tab { get; private set; }
            public string Name { get; private set; }
            public string Path { get; private set; }
            public bool IsTicked { get; set; }

            public bool IsLocked {
                get { return isLocked; }
                set {
                    isLocked = value;
                    Tab.TabLocked = value;
                    Icon = value ? LockIcon.On(plainIcon) : plainIcon;
                }
            }

            public Image Icon { get; private set; }

            public TabRow(QTabItem tab) {
                Tab = tab;
                Name = tab.Text;
                Path = QTTabBarClass.GetRealFolder(tab);
                plainIcon = QTUtility.GetIcon(tab.CurrentPath, false).ToBitmap();
                isLocked = tab.TabLocked;
                Icon = isLocked ? LockIcon.On(plainIcon) : plainIcon;
            }
        }
    }
}
