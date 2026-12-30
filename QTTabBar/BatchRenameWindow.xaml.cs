using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using MessageBoxIcon = System.Windows.Forms.MessageBoxIcon;

namespace QTTabBarLib {
    // opened by the batch rename plugin. shows the new names while typing.
    internal partial class BatchRenameWindow : Window {
        private const int MaxItems = 5000;
        private readonly string folder;
        private readonly HashSet<string> selected;
        private List<RenameItem> items = new List<RenameItem>();
        private List<RenameItem> undo;

        // a line of the list. State: 0 stays as it is, 1 gets the new name, 2 can't be renamed.
        private sealed class Line {
            public string OldText { get; set; }
            public string NewText { get; set; }
            public string Note { get; set; }
            public int State { get; set; }
        }

        // selected: names in the folder.
        public BatchRenameWindow(string folder, IEnumerable<string> selected, IntPtr owner) {
            this.folder = folder;
            this.selected = new HashSet<string>(selected, StringComparer.OrdinalIgnoreCase);
            WpfResourceLoader.LoadComponent(this, "batchrenamewindow.xaml");
            OptionsDialog.ApplyColors(this, QTUtility.InNightMode);
            new WindowInteropHelper(this).Owner = owner;
            Title += " - " + QTUtility2.MakePathDisplayText(folder, false);
            if(this.selected.Count > 0) {
                chkSelected.Content = Text(15, this.selected.Count);
                chkSelected.IsChecked = true;
                chkSelected.Visibility = Visibility.Visible;
            }
            DependencyPropertyDescriptor value = DependencyPropertyDescriptor.FromProperty(Spinner.ValueProperty, typeof(Spinner));
            value.AddValueChanged(spnFirst, rules_Changed);
            // the descriptor would keep the window in memory.
            Closed += (sender, e) => value.RemoveValueChanged(spnFirst, rules_Changed);
            Loaded += (sender, e) => {
                Activate();
                txtFind.Focus();
            };
            Load();
        }

        private static string Text(int index, params object[] values) {
            return string.Format(QTUtility.TextResourcesDic["BatchRename"][index], values);
        }

        private void Load() {
            bool onlySelected = chkSelected.IsChecked == true;
            chkFiles.IsEnabled = chkFolders.IsEnabled = chkSubfolders.IsEnabled = !onlySelected;
            items = onlySelected
                    ? BatchRename.Collect(folder, true, true, false, int.MaxValue).Where(item => selected.Contains(item.OldName)).ToList()
                    : BatchRename.Collect(folder, chkFiles.IsChecked == true, chkFolders.IsChecked == true, chkSubfolders.IsChecked == true, MaxItems);
            Plan();
        }

        private void Plan() {
            RenameRules rules = new RenameRules {
                NewName = txtNewName.Text,
                FirstNumber = spnFirst.Value,
                Find = txtFind.Text,
                Replace = txtReplace.Text,
                MatchCase = chkMatchCase.IsChecked == true,
                UseRegex = chkRegex.IsChecked == true,
                ChangeExtension = chkExtension.IsChecked == true,
                Letters = (LetterCase)cmbLetters.SelectedIndex
            };
            try {
                BatchRename.Plan(items, rules);
            }
            catch(ArgumentException) {
                btnRename.IsEnabled = false;
                txtStatus.Text = Text(21);
                return;
            }
            ShowItems();
            int count = items.Count(item => item.Changes && item.Problem == RenameProblem.None);
            btnRename.IsEnabled = count > 0;
            int problems = items.Count(item => item.Problem != RenameProblem.None);
            string status = Text(22, count, items.Count);
            if(problems > 0) status += " " + Text(23, problems);
            if(items.Count >= MaxItems && chkSelected.IsChecked != true) status += " " + Text(24, MaxItems);
            txtStatus.Text = status;
        }

        private void ShowItems() {
            lstItems.ItemsSource = items.Select(item => {
                string inside = item.Folder.Length > folder.Length ? item.Folder.Substring(folder.Length).Trim('\\') + "\\" : "";
                return new Line {
                    OldText = inside + item.OldName,
                    NewText = item.Changes ? item.NewName : "",
                    State = item.Problem != RenameProblem.None ? 2 : item.Changes ? 1 : 0,
                    Note = item.Problem == RenameProblem.None ? "" : item.Error ?? Text(24 + (int)item.Problem)
                };
            }).ToList();
        }

        private void rules_Changed(object sender, EventArgs e) {
            if(IsInitialized && btnRename != null) Plan();
        }

        private void source_Changed(object sender, RoutedEventArgs e) {
            Load();
        }

        private void btnRename_Click(object sender, RoutedEventArgs e) {
            int count = items.Count(item => item.Changes && item.Problem == RenameProblem.None);
            if(MessageBox.Show(this, Text(29, count), Text(0), MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
                    != MessageBoxResult.Yes) return;
            Run(items, false);
        }

        private void btnUndo_Click(object sender, RoutedEventArgs e) {
            Run(undo, true);
        }

        private void Run(List<RenameItem> work, bool back) {
            Mouse.OverrideCursor = Cursors.Wait;
            List<RenameItem> done;
            try {
                done = BatchRename.Execute(work, back);
            }
            finally {
                Mouse.OverrideCursor = null;
            }
            undo = back ? null : done;
            btnUndo.IsEnabled = !back && done.Count > 0;
            // the selected ones are followed to their new names.
            foreach(RenameItem item in done.Where(item => item.Folder == folder && selected.Remove(item.NewName)).ToList()) {
                selected.Add(item.OldName);
            }
            List<RenameItem> failed = work.Where(item => item.Problem == RenameProblem.Failed).ToList();
            // with the same rules, the new names would be changed once more.
            txtFind.Text = txtReplace.Text = txtNewName.Text = "";
            cmbLetters.SelectedIndex = 0;
            Load();
            if(failed.Count > 0) {
                items = failed;
                ShowItems();
                btnRename.IsEnabled = false;
            }
            txtStatus.Text = Text(back ? 31 : 30, done.Count) + (failed.Count > 0 ? " " + Text(23, failed.Count) : "");
        }

        private void Window_KeyDown(object sender, KeyEventArgs e) {
            if(e.Key == Key.Escape) Close();
        }
    }

    public sealed partial class QTTabBarClass {
        internal void ShowBatchRename(QTabItem clickedTab) {
            if(NowModalDialogShown) return;
            NowModalDialogShown = true;
            try {
                QTabItem tab = clickedTab ?? CurrentTab;
                string folder = GetRealFolder(tab);
                if(folder == null || !Directory.Exists(folder)) {
                    MessageForm.Show(ExplorerHandle, QTUtility.TextResourcesDic["BatchRename"][32],
                            QTUtility.TextResourcesDic["BatchRename"][0], MessageBoxIcon.Asterisk, 5000);
                }
                else {
                    new BatchRenameWindow(folder, tab == CurrentTab ? SelectedNames(folder) : new string[0], ExplorerHandle).ShowDialog();
                }
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "ShowBatchRename");
            }
            NowModalDialogShown = false;
        }

        // only what is right in the folder: a search shows items from other places too.
        private IEnumerable<string> SelectedNames(string folder) {
            QTPlugin.Address[] selected;
            if(!ShellBrowser.TryGetSelection(out selected, false)) return new string[0];
            return selected.Where(item => !string.IsNullOrEmpty(item.Path) && item.Path.IndexOf("::") != 0
                    && string.Equals(Path.GetDirectoryName(item.Path), folder.Length > 3 ? folder.TrimEnd('\\') : folder, StringComparison.OrdinalIgnoreCase))
                    .Select(item => Path.GetFileName(item.Path)).ToList();
        }
    }
}
