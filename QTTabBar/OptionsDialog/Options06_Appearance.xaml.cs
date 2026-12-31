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


using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace QTTabBarLib {
    internal partial class Options06_Appearance : OptionsDialogTab {

        public static bool IsWindows11 {
            get {
                // Environment.OSVersion stops at windows 8 for programs that don't say they know newer ones.
                using(Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) {
                    int build;
                    return key != null && int.TryParse(key.GetValue("CurrentBuildNumber") as string, out build) && build >= 22000;
                }
            }
        }

        public Options06_Appearance() {
            WpfResourceLoader.LoadComponent(this, "optionsdialog/options06_appearance.xaml");

            ListBoxRows rows = new ListBoxRows(lstTabColors);
            rows.Drop = (landing, moving, copy) => {
                List<TabColor> colors = WorkingConfig.skin.TabColors;
                RowMoves.Move(moving, row => colors, colors, landing.Index);
                lstTabColors.Items.Refresh();
                rows.MarkOnly(moving);
            };
        }

        // what the section is for, and how to get a transparent explorer on windows 10. the programs for it are named as {0}, {1} and {2}.
        private void ShowTransparencyTip() {
            string[] texts = QTUtility.TextResourcesDic["Options_FluentGlass"];
            string text = IsWindows11 ? texts[11] : texts[11] + "\n\n" + texts[9];
            txtTransparency.Inlines.Clear();
            string[] projects = { "Maplespe/ExplorerBlurMica", "Maplespe/DWMBlurGlass", "ALTaleX531/OpenGlass" };
            foreach(string part in Regex.Split(text, @"(\{[0-2]\})")) {
                if(part.Length != 3 || part[0] != '{') {
                    txtTransparency.Inlines.Add(new Run(part));
                    continue;
                }
                string project = projects[part[1] - '0'];
                Hyperlink link = new Hyperlink(new Run(project.Substring(project.IndexOf('/') + 1))) { NavigateUri = new System.Uri("https://github.com/" + project) };
                link.RequestNavigate += (sender, e) => Process.Start(e.Uri.AbsoluteUri);
                txtTransparency.Inlines.Add(link);
            }
        }

        private BackgroundPicture savedPicture;

        public override void InitializeConfig() {
            // the rest is done through bindings
            ShowTransparencyTip();
            savedPicture = BackgroundPicture.Load(BackgroundPicture.ConfigFile);
            pnlBackgroundPicture.DataContext = BackgroundPicture.Load(BackgroundPicture.ConfigFile);
        }

        public override void ResetConfig() {
            WorkingConfig.skin = new Config._Skin();
            DataContext = WorkingConfig.skin;
            pnlBackgroundPicture.DataContext = new BackgroundPicture();
        }

        public override void CommitConfig()
        {
            BackgroundPicture picture = (BackgroundPicture)pnlBackgroundPicture.DataContext;
            if(savedPicture != null && !picture.Matches(savedPicture)) {
                try {
                    if(picture.Save(BackgroundPicture.ConfigFile)) savedPicture = BackgroundPicture.Load(BackgroundPicture.ConfigFile);
                }
                catch(System.Exception ex) {
                    QTUtility2.MakeErrorLog(ex, "saving the background picture");
                }
            }

        }

        // the color is in the tag of the button, which is bound to the setting.
        private void btnColorWithOpacity_Click(object sender, RoutedEventArgs e) {
            PickColor((Button)sender, true);
        }

        private void btnAddTabColor_Click(object sender, RoutedEventArgs e) {
            WorkingConfig.skin.TabColors.Add(new TabColor(QTUtility.TextResourcesDic["Options_TabColors"][5],
                    System.Drawing.Color.FromArgb(175, 128, 128, 128)));
            lstTabColors.Items.Refresh();
        }

        private void btnRemoveTabColor_Click(object sender, RoutedEventArgs e) {
            WorkingConfig.skin.TabColors.Remove((TabColor)((Button)sender).DataContext);
            lstTabColors.Items.Refresh();
        }

        private void btnImportSkin_Click(object sender, RoutedEventArgs e) {
            using(System.Windows.Forms.OpenFileDialog dialog = new System.Windows.Forms.OpenFileDialog()) {
                dialog.Filter = "Registry file (*.reg)|*.reg";
                dialog.RestoreDirectory = true;
                if(System.Windows.Forms.DialogResult.OK != dialog.ShowDialog()) return;
                try {
                    IDictionary<string, object> values = RegFileReader.Read(File.ReadAllText(dialog.FileName), RegConst.Root_Config_Skin);
                    if(values.Count > 0) {
                        WorkingConfig.skin = ConfigManager.MakeSkin(values);
                        DataContext = WorkingConfig.skin;
                        return;
                    }
                }
                catch(System.Exception ex) {
                    QTUtility2.MakeErrorLog(ex, "importing a skin");
                }
                MessageBox.Show(QTUtility.TextResourcesDic["Options_Appearance"][2],
                        QTUtility.TextResourcesDic["OptionsDialog"][3], MessageBoxButton.OK, MessageBoxImage.Hand);
            }
        }

        private void btnExportSkin_Click(object sender, RoutedEventArgs e)
        {
            // 导出皮肤.
            using (System.Windows.Forms.SaveFileDialog sf = new System.Windows.Forms.SaveFileDialog())
            {
                sf.Filter = "Registry file (*.reg)|*.reg";
                sf.RestoreDirectory = true;
                System.DateTime dt = System.DateTime.Now;
                sf.FileName = "QTTabBarSettingsSkin-" + dt.Year + "-" + dt.Month + "-" + dt.Day + ".reg";
                if (System.Windows.Forms.DialogResult.OK == sf.ShowDialog())
                {
                    RegFileWriter.Export(RegConst.Root_Config_Skin, sf.FileName);
                }
            }
        }
    }
}
