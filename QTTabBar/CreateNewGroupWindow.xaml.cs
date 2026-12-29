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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace QTTabBarLib {
    // makes a group from tabs, or adds them to one that exists.
    internal partial class CreateNewGroupWindow : Window {
        private readonly QTabItem clickedTab;
        private readonly List<QTabItem> tabs;
        // the name the group really got, after OK.
        public string GroupName { get; private set; }

        // for tabs that are already chosen.
        public CreateNewGroupWindow(List<QTabItem> tabs, IntPtr owner) : this(tabs[0], tabs, owner) {
            cmbTabs.SelectedIndex = 1;
            cmbTabs.Visibility = lblTabs.Visibility = Visibility.Collapsed;
        }

        public CreateNewGroupWindow(QTabItem clickedTab, IEnumerable<QTabItem> tabs, IntPtr owner, bool addToExisting = false) {
            this.clickedTab = clickedTab;
            this.tabs = tabs.ToList();
            WpfResourceLoader.LoadComponent(this, "createnewgroupwindow.xaml");
            OptionsDialog.ApplyColors(this, QTUtility.InNightMode);
            new WindowInteropHelper(this).Owner = owner;
            for(int i = 0; i < cmbTabs.Items.Count; i++) {
                ((ComboBoxItem)cmbTabs.Items[i]).IsEnabled = ChosenTabs(i).Any();
            }
            txtName.Text = QTUtility2.MakePathDisplayText(clickedTab.CurrentPath, false);
            if(addToExisting) {
                Title = QTUtility.TextResourcesDic["TabBar_Menu"][4];
                lblName.Content = QTUtility.TextResourcesDic["NewGroup_Tabs"][5];
                txtName.Visibility = Visibility.Collapsed;
                cmbGroup.Visibility = Visibility.Visible;
                cmbGroup.ItemsSource = GroupsManager.Groups.ToList();
                cmbGroup.SelectedIndex = 0;
                btnOK.IsEnabled = cmbGroup.Items.Count > 0;
            }
            Loaded += (sender, e) => {
                Activate();
                if(addToExisting) {
                    cmbGroup.Focus();
                    return;
                }
                txtName.Focus();
                txtName.SelectAll();
            };
        }

        // the choices of the dropdown: this tab, all, all locked, all unlocked.
        private IEnumerable<QTabItem> ChosenTabs(int choice) {
            switch(choice) {
                case 1: return tabs;
                case 2: return tabs.Where(tab => tab.TabLocked);
                case 3: return tabs.Where(tab => !tab.TabLocked);
                default: return new QTabItem[] { clickedTab };
            }
        }

        private void txtName_TextChanged(object sender, TextChangedEventArgs e) {
            btnOK.IsEnabled = txtName.Text.Trim().Length > 0;
        }

        private void btnOK_Click(object sender, RoutedEventArgs e) {
            List<QTabItem> chosen = ChosenTabs(cmbTabs.SelectedIndex).ToList();
            if(cmbGroup.Visibility == Visibility.Visible) {
                GroupName = ((Group)cmbGroup.SelectedItem).Name;
                GroupsManager.AddTabs(GroupName, chosen);
                DialogResult = true;
                return;
            }
            string name = txtName.Text.Trim(), free = name;
            for(int i = 1; GroupsManager.GetGroup(free) != null; i++) {
                free = name + " (" + i + ")";
            }
            GroupsManager.AddGroup(free, chosen.Select(tab => tab.CurrentPath),
                    chosen.Where(tab => tab.TabLocked).Select(tab => tab.CurrentPath));
            GroupName = free;
            DialogResult = true;
        }
    }
}
