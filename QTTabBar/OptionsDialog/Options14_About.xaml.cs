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

using System.Diagnostics;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace QTTabBarLib {
    internal partial class Options14_About : OptionsDialogTab {
        public Options14_About() {
            WpfResourceLoader.LoadComponent(this, "optionsdialog/options14_about.xaml");
            AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((sender, e) => Process.Start(e.Uri.AbsoluteUri)));
        }

        public override void InitializeConfig() {
            txtVersion.Text = "QTTabBar-X " + QTUtility2.MakeVersionString();
        }

        public override bool CanReset { get { return false; } }

        public override void ResetConfig() {    
        }

        public override void CommitConfig() {
        }
    }
}
