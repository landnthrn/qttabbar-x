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

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Image = System.Drawing.Image;
using Keys = System.Windows.Forms.Keys;
using System;

namespace QTTabBarLib {
    internal partial class Options09_Groups : OptionsDialogTab, IHotkeyContainer {
        private ParentedCollection<GroupEntry> CurrentGroups;
        private readonly TreeRows rows;

        public Options09_Groups() {
            WpfResourceLoader.LoadComponent(this, "optionsdialog/options09_groups.xaml");
            FillFirstColumn(tvwGroups, tvwGroups.Columns);
            // groups are at the top level, tabs are in groups.
            rows = new TreeRows(tvwGroups, (parent, moving) =>
                    parent == null ? moving[0] is GroupEntry : parent is GroupEntry && moving[0] is FolderEntry) {
                CanCopy = true,
                Pick = row => row is GroupEntry
                        ? (IList)rows.Marked<GroupEntry>().ToList()
                        : rows.Marked<FolderEntry>().ToList(),
                Drop = DropRows
            };
            rows.MarksChanged += UpdateButtons;
        }

        public override void InitializeConfig() {
            try {
            tvwGroups.ItemsSource = CurrentGroups = new ParentedCollection<GroupEntry>(null,
                    GroupsManager.Groups.Select(g => new GroupEntry(
                    g.Name, g.ShortcutKey, g.Startup, g.GetPathsWithLocks().Select(p => new FolderEntry(p.Key) { Locked = p.Value }))));
            UpdateButtons();
            }
            catch (Exception exception)
            {
                QTUtility2.MakeErrorLog(exception, "Options09_Groups InitializeConfig");

            }
        }

        public override void ResetConfig() {
            // Should we do anything here?
        }

        public override void CommitConfig() {
            try {
            GroupsManager.Groups = new List<Group>(
                    CurrentGroups.Select(g => new Group(
                    g.Name, g.ShortcutKey, g.Startup, g.Folders.Select(f => f.Path).ToList(),
                    g.Folders.Where(f => f.Locked).Select(f => f.Path))));
            }
            catch (Exception exception)
            {
                QTUtility2.MakeErrorLog(exception, "Options09_Groups CommitConfig");

            }

        }

        public IEnumerable<IHotkeyEntry> GetHotkeyEntries() {
            return CurrentGroups.Cast<IHotkeyEntry>();
        }

        private void btnGroupsAddGroup_Click(object sender, RoutedEventArgs e) {
            GroupEntry item = new GroupEntry(QTUtility.TextResourcesDic["Options_Page09_Groups"][6]);
            tvwGroups.Focus();
            IList col = (IList)tvwGroups.ItemsSource;
            ITreeViewItem sel = rows.Marked<ITreeViewItem>().LastOrDefault();
            int idx = sel == null
                    ? tvwGroups.Items.Count
                    : CurrentGroups.IndexOf((GroupEntry)(sel.ParentItem ?? sel)) + 1;
            col.Insert(idx, item);
            item.IsSelected = true;
            item.IsEditing = true;
        }

        private void UpdateButtons() {
            bool onlyGroups = rows.Marked<GroupEntry>().Any() && !rows.Marked<FolderEntry>().Any();
            btnGroupsDuplicate.IsEnabled = onlyGroups;
        }

        // the copies have no shortcut and no startup, those can only belong to one group.
        private void btnGroupsDuplicate_Click(object sender, RoutedEventArgs e) {
            List<GroupEntry> copies = new List<GroupEntry>();
            foreach(GroupEntry group in rows.Marked<GroupEntry>().ToList()) {
                GroupEntry copy = new GroupEntry(RowMoves.CopyName(group.Name, CurrentGroups.Select(g => g.Name)),
                        Keys.None, false, group.Folders.Select(f => new FolderEntry(f.Path) { Locked = f.Locked }));
                CurrentGroups.Insert(CurrentGroups.IndexOf(group) + 1, copy);
                copies.Add(copy);
            }
            tvwGroups.Focus();
            rows.Select(copies);
        }

        // puts the folder into every selected group, and below every selected tab.
        private void btnGroupsAddFolder_Click(object sender, RoutedEventArgs e) {
            bool newGroup = CurrentGroups.Count == 0;
            List<GroupEntry> groups = rows.Marked<ITreeViewItem>()
                    .Select(item => (GroupEntry)(item.ParentItem ?? item)).Distinct().ToList();
            if(groups.Count == 0 && !newGroup) return;

            IList<string> paths = FoldersDialog.Show(Window.GetWindow(this));
            if(paths.Count == 0) return;

            if(newGroup) {
                GroupEntry group = new GroupEntry(QTUtility.TextResourcesDic["Options_Page09_Groups"][6]);
                CurrentGroups.Add(group);
                groups.Add(group);
            }
            List<FolderEntry> added = new List<FolderEntry>();
            foreach(GroupEntry group in groups) {
                FolderEntry above = group.Folders.LastOrDefault(f => f.IsMarked);
                int index = above == null ? group.Folders.Count : group.Folders.IndexOf(above) + 1;
                List<FolderEntry> folders = RowMoves.WithoutKnown(
                        paths.Select(path => new FolderEntry(path)), group.Folders, f => f.Path);
                foreach(FolderEntry folder in folders) group.Folders.Insert(index++, folder);
                if(folders.Count > 0) group.IsExpanded = true;
                added.AddRange(folders);
            }
            tvwGroups.Focus();
            if(newGroup) {
                groups[0].IsSelected = true;
                groups[0].IsEditing = true;
            }
            else if(added.Count > 0) {
                rows.Select(added);
            }
        }

        private void btnGroupsRemoveNode_Click(object sender, RoutedEventArgs e) {
            rows.Remove(rows.OutermostMarked());
        }

        // locks all selected tabs, or unlocks them when all are locked. a group stands for all its tabs.
        private void btnGroupsLock_Click(object sender, RoutedEventArgs e) {
            List<FolderEntry> tabs = rows.Marked<FolderEntry>()
                    .Concat(rows.Marked<GroupEntry>().SelectMany(g => g.Folders)).Distinct().ToList();
            bool locked = tabs.Any(f => !f.Locked);
            foreach(FolderEntry tab in tabs) tab.Locked = locked;
        }

        private void DropRows(RowLanding landing, IList moving, bool copy) {
            GroupEntry group = landing.Parent as GroupEntry;
            if(group == null) {
                rows.Move(moving, CurrentGroups, landing.Index);
                return;
            }
            // a folder that's already in the group isn't added a second time.
            List<FolderEntry> tabs = moving.Cast<FolderEntry>().ToList();
            List<FolderEntry> wanted = RowMoves.WithoutKnown(tabs, group.Folders, f => f.Path);
            group.IsExpanded = true;
            if(copy) {
                wanted = wanted.Where(f => f.ParentItem != group)
                        .Select(f => new FolderEntry(f.Path) { Locked = f.Locked }).ToList();
                int index = landing.Index;
                foreach(FolderEntry tab in wanted) group.Folders.Insert(index++, tab);
                if(wanted.Count > 0) rows.Select(wanted);
                return;
            }
            foreach(FolderEntry known in tabs.Except(wanted)) known.ParentList.Remove(known);
            rows.Move(wanted, group.Folders, landing.Index);
        }

        private void tvwGroups_MouseDown(object sender, MouseButtonEventArgs e) {
            IEditableEntry entry = ((TreeView)sender).SelectedItem as IEditableEntry;
            if(entry != null) entry.IsEditing = false;
        }

        #region ---------- Binding Classes ----------
        // INotifyPropertyChanged is implemented automatically by Notify Property Weaver!
        #pragma warning disable 0067 // "The event 'PropertyChanged' is never used"
        // ReSharper disable MemberCanBePrivate.Local
        // ReSharper disable UnusedMember.Local
        // ReSharper disable UnusedAutoPropertyAccessor.Local

        private class FolderEntry : INotifyPropertyChanged, IEditableEntry, ITreeViewItem {
            public event PropertyChangedEventHandler PropertyChanged;
            public IList ParentList { get; set; }
            public ITreeViewItem ParentItem { get; set; }
            public string Path { get; set; }
            public bool Locked { get; set; }
            public bool IsEditing { get; set; }
            public bool IsSelected { get; set; }
            public bool IsMarked { get; set; }
            public bool IsExpanded { get; set; }
            public IList ChildrenList { get { return null; } }

            public string DisplayText {
                get {
                    return QTUtility2.MakePathDisplayText(Path, true);
                }
            }
            public Image PlainIcon {
                get {
                    return QTUtility.GetIcon(Path, false).ToBitmap();
                }
            }
            public Image Icon {
                get {
                    return Locked ? LockIcon.On(PlainIcon) : PlainIcon;
                }
            }
            public bool IsVirtualFolder {
                get {
                    return Path.StartsWith("::");
                }
            }

            public FolderEntry(string path) {
                Path = path;
            }

            public FolderEntry() {
            }
        }

        private class GroupEntry : INotifyPropertyChanged, IEditableEntry, ITreeViewItem, IHotkeyEntry {
            public event PropertyChangedEventHandler PropertyChanged;
            public IList ParentList { get; set; }
            public ITreeViewItem ParentItem { get; set; }
            public string Name { get; set; }
            public Image Icon { get; private set; }
            public ParentedCollection<FolderEntry> Folders { get; private set; }
            public bool Startup { get; set; }
            public Keys ShortcutKey { get; set; }

            public string KeyActionText {
                get {
                    string GroupPrefix = QTUtility.TextResourcesDic["Options_Page09_Groups"][7];
                    return string.Format(GroupPrefix, Name);
                }
            }
            public bool IsEditing { get; set; }
            public bool IsSelected { get; set; }
            public bool IsMarked { get; set; }
            public bool IsExpanded { get; set; }
            public IList ChildrenList { get { return Folders; }}

            private void Folders_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
                if(e.OldItems != null) {
                    foreach(FolderEntry child in e.OldItems) {
                        child.PropertyChanged -= FolderEntry_PropertyChanged;
                    }
                }
                if(e.NewItems != null) {
                    foreach(FolderEntry child in e.NewItems) {
                        child.PropertyChanged += FolderEntry_PropertyChanged;
                    }
                }
                RefreshIcon();
            }

            private void FolderEntry_PropertyChanged(object sender, PropertyChangedEventArgs e) {
                if(Folders.Count > 0 && sender == Folders.First()) {
                    RefreshIcon();
                }
            }

            private void RefreshIcon() {
                Icon = Folders.Count == 0 ? QTUtility.ImageListGlobal.Images["folder"] : Folders.First().PlainIcon;
            }

            public GroupEntry(string name, Keys shortcutKey, bool startup, IEnumerable<FolderEntry> folders) {
                Name = name;
                Startup = startup;
                ShortcutKey = shortcutKey;
                Folders = new ParentedCollection<FolderEntry>(this, folders);
                Folders.CollectionChanged += Folders_CollectionChanged;
                RefreshIcon();
            }

            public GroupEntry(string name) {
                Name = name;
                Folders = new ParentedCollection<FolderEntry>(this);
                Folders.CollectionChanged += Folders_CollectionChanged;
                RefreshIcon();
            }

            public GroupEntry() {
                Folders.CollectionChanged += Folders_CollectionChanged;
                RefreshIcon();
            }
        }

        #endregion
    }
}
