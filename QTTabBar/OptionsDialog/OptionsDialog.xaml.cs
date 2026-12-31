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
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QTTabBarLib.Interop;
using Rectangle = System.Drawing.Rectangle;
using Font = System.Drawing.Font;
using Bitmap = System.Drawing.Bitmap;
using Keys = System.Windows.Forms.Keys;
using Screen = System.Windows.Forms.Screen;
using System.Reflection;
using System.IO;
using System.Text;
using Binding = System.Windows.Data.Binding;
using Button = System.Windows.Controls.Button;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using TreeView = System.Windows.Controls.TreeView;
using UserControl = System.Windows.Controls.UserControl;


namespace QTTabBarLib {
    /// <summary>
    /// Interaction logic for OptionsDialog.xaml
    /// </summary>
    internal partial class OptionsDialog : Window {
        private static OptionsDialog instance;
        private static Thread instanceThread;
        private static readonly object instanceSync = new object();
        private Config WorkingConfig;
        private static bool reopen;
        
        #region ---------- Static Methods ----------

        public static void Open() {
            InstanceManager.ExecuteOnServerProcess(OpenInternal, false);
        }

        private static void OpenInternal() {
            OptionsDialog dialog;
            lock(instanceSync) {
                dialog = instance;
                if(dialog == null) {
                    if(instanceThread == null || !instanceThread.IsAlive) {
                        instanceThread = new Thread(ThreadEntry) { IsBackground = true };
                        instanceThread.SetApartmentState(ApartmentState.STA);
                        instanceThread.Start();
                    }
                    return;
                }
            }

            if(dialog.Dispatcher.HasShutdownStarted || dialog.Dispatcher.HasShutdownFinished) {
                lock(instanceSync) {
                    if(ReferenceEquals(instance, dialog)) {
                        instance = null;
                    }
                }
                OpenInternal();
                return;
            }

            dialog.Dispatcher.BeginInvoke(new Action(() => {
                if(dialog.WindowState == WindowState.Minimized) {
                    dialog.WindowState = WindowState.Normal;
                }
                dialog.Topmost = true;
                dialog.Activate();
                dialog.Topmost = false;
            }));
        }

        public static void ForceClose() {
            OptionsDialog dialog;
            lock(instanceSync) {
                dialog = instance;
            }
            if(dialog != null && !dialog.Dispatcher.HasShutdownStarted) {
                dialog.Dispatcher.BeginInvoke(new Action(dialog.Close));
            }
        }

        private static void ThreadEntry() {
            // In .NET 4+, unhandled exceptions on any thread crash the process.
            // Register dispatcher handler first so Show()/layout exceptions are caught.
            Dispatcher.CurrentDispatcher.UnhandledException += (sender, e) => {
                QTUtility2.MakeErrorLog(e.Exception, "OptionsDialog Dispatcher unhandled exception");
                e.Handled = true;
                Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Input);
            };

            OptionsDialog dialog = null;
            try {
                dialog = new OptionsDialog();
                lock(instanceSync) {
                    instance = dialog;
                }
                dialog.Closed += (sender, e) => {
                    Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Input);
                };
                dialog.Show();

                if (dialog.lstCategories != null && dialog.WorkingConfig != null) {
                    // saved as the number of the page, which stays the same when the order changes.
                    dialog.lstCategories.SelectedItem = dialog.tabbedPanel.Items.Cast<object>()
                            .FirstOrDefault(tab => ((OptionsDialogTab)tab).Index == dialog.WorkingConfig.desktop.lstSelectedIndex) ?? dialog.tabbedPanel.Items[0];
                }

                Dispatcher.Run();
            }
            catch (Exception ex) {
                QTUtility2.MakeErrorLog(ex, "OptionsDialog ThreadEntry fatal error");
            }
            finally {
                lock(instanceSync) {
                    if(ReferenceEquals(instance, dialog)) {
                        instance = null;
                    }
                    if(instanceThread == Thread.CurrentThread) {
                        instanceThread = null;
                    }
                }
                if(reopen) {
                    reopen = false;
                    OpenInternal();
                }
            }
        }

        // shows settings that were changed without the dialog.
        internal void Reopen() {
            reopen = true;
            Close();
        }

        #endregion

        private OptionsDialog() {
            try {
                Initialized += (sender, args) => Topmost = true;
                ContentRendered += (sender, args) => Topmost = false;
                // SetProcessDPIAware是Vista以上才有的函数，这样直接调用会使得程序不兼容XP
                PInvoke.SetProcessDPIAware();
                // QTUtility2.log("QTUtility OptionsDialog SetProcessDPIAware 不兼容XP");
                QTUtility.InNightMode = QTUtility.getNightMode();
                WpfResourceLoader.LoadComponent(this, "optionsdialog/optionsdialog.xaml");
                ApplyColors(this, QTUtility.InNightMode);
                Height = Math.Min(Height, SystemParameters.WorkArea.Height);
                Width = Math.Min(Width, SystemParameters.WorkArea.Width);
                MinWidth = Math.Min(MinWidth, Width);
                
                // this.LoadViewFromUri("/QTTabBar;component/optionsdialog/optionsdialog.xaml");
                // this.DataContext = container.Resolve<LoginViewModel>((typeof(LoginView),this));


                //   QTUtility2.log("InitializeComponent end");
                Version assemblyVersion = typeof(OptionsDialog).Assembly.GetName().Version;
                this.Title = string.Format("{0} {1} Stable", this.Title.Trim(), assemblyVersion);

             //   QTUtility2.log("set title end");           
                tabbedPanel.ItemsSource = new OptionsDialogTab[] {
                    new Options05_General        { Index = 4 },
                    new Options06_Appearance     { Index = 5 },
                    new Options04_Tooltips       { Index = 3 },
                    new Options01_Window         { Index = 0 },
                    new Options02_Tabs           { Index = 1 },
                    new Options03_Tweaks         { Index = 2 },
                    new Options15_DragDrop       { Index = 7 },
                    new Options07_Mouse          { Index = 6 },
                    new Options08_Keys           { Index = 8 },
                    new Options09_Groups         { Index = 9 },
                    new Options10_Apps           { Index = 10 },
                    new Options11_ButtonBar      { Index = 11 },
                    new Options12_Plugins        { Index = 12 },
                    new Options13_Language       { Index = 13 },
                    new Options14_About          { Index = 14 }
                };

               // QTUtility2.log("tabbedPanel.ItemsSource end");    

                // For some reason, on XP, the Options dialog starts up with a blank tab
                // This is the only way I've found to fix it
                // TODO: Investigate and see if there's a better way
                Loaded += (sender, args) => {
                    tabbedPanel.SelectedIndex = 1;
                    tabbedPanel.SelectedIndex = 0;
                };

                WorkingConfig = QTUtility2.DeepClone(ConfigManager.LoadedConfig);
                foreach(OptionsDialogTab tab in tabbedPanel.Items) {
                    tab.WorkingConfig = WorkingConfig;
                    tab.InitializeConfig();
                }
                tabbedPanel.Items.OfType<Options11_ButtonBar>().Single().PluginsNeeded =
                        tabbedPanel.Items.OfType<Options12_Plugins>().Single().EnableLater;
              //  QTUtility2.log("InitializeConfig end");

                //////////// setting by qwop .
                setByQwop();
              //  QTUtility2.log("利用主屏幕的宽度设置，选项窗体的宽度， 和绝对高度 end");
            }
            catch (Exception exception)
            {
                QTUtility2.MakeErrorLog(exception, "OptionsDialog constructor");
                throw;
            }
        }

        // colors and corners for a window with the styles of OptionsDialogResources.xaml.
        internal static void ApplyColors(Window window, bool dark) {
            ResourceDictionary colors = window.Resources;
            SetColor(colors, "OptBack",        dark ? "#1C1C1E" : "#FFFFFF");
            SetColor(colors, "OptField",       dark ? "#262629" : "#F6F6F8");
            SetColor(colors, "OptButton",      dark ? "#2E2E32" : "#FFFFFF");
            SetColor(colors, "OptHover",       dark ? "#36363C" : "#E8E8ED");
            SetColor(colors, "OptBorder",      dark ? "#46464C" : "#CDCDD4");
            SetColor(colors, "OptThumb",       dark ? "#55555C" : "#BDBDC5");
            SetColor(colors, "OptText",        dark ? "#EBEBEB" : "#1C1C1E");
            SetColor(colors, "OptDim",         dark ? "#96969B" : "#6B6B72");

            System.Drawing.Color accent = AccentColor.Current;
            System.Drawing.Color back = dark ? System.Drawing.Color.FromArgb(38, 38, 41) : System.Drawing.Color.White;
            System.Drawing.Color text = dark ? System.Drawing.Color.FromArgb(235, 235, 235) : System.Drawing.Color.FromArgb(28, 28, 30);
            System.Drawing.Color fill = AccentColor.Fill(accent, back);
            SetColor(colors, "OptMark",        AccentColor.Mark(accent, back, text));
            SetColor(colors, "OptLink",        AccentColor.Link(accent, back));
            SetColor(colors, "OptAccent",      fill);
            SetColor(colors, "OptAccentHover", AccentColor.Mix(fill, text, 0.15));
            SetColor(colors, "OptAccentText",  AccentColor.TextOn(fill));

            bool boxy = Config.Skin.ButtonLook == 1;
            colors["OptCorner"]         = new CornerRadius(boxy ? 0 : 4);
            colors["OptItemCorner"]     = new CornerRadius(boxy ? 0 : 3);
            colors["OptItemMargin"]     = boxy ? new Thickness(0) : new Thickness(3, 1, 3, 1);
            colors["OptPopupPadding"]   = boxy ? new Thickness(0) : new Thickness(0, 3, 0, 3);
            colors["OptFocusRadius"]    = boxy ? 0.0 : 4.0;

            if(new WindowInteropHelper(window).Handle != IntPtr.Zero) {
                ApplyTitleBar(window, dark);
            }
            else {
                window.SourceInitialized += (sender, args) => ApplyTitleBar(window, dark);
            }
        }

        private static void ApplyTitleBar(Window window, bool dark) {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            int value = dark ? 1 : 0;
            // dark title bar. the number was 19 in older versions of windows 10.
            if(PInvoke.DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int)) != 0) {
                PInvoke.DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
            }
            if(window.IsActive) {
                // windows 10 only draws the title bar again when the window is activated.
                PInvoke.SendMessage(hwnd, WM.NCACTIVATE, IntPtr.Zero, IntPtr.Zero);
                PInvoke.SendMessage(hwnd, WM.NCACTIVATE, (IntPtr)1, IntPtr.Zero);
            }
        }

        private static void SetColor(ResourceDictionary colors, string key, System.Drawing.Color color) {
            SetColor(colors, key, System.Drawing.ColorTranslator.ToHtml(color));
        }

        private static void SetColor(ResourceDictionary colors, string key, string color) {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            colors[key] = brush;
        }

        #region setting by qwop
        /// <summary>
        /// 利用主屏幕的宽度设置，选项窗体的宽度， 和绝对高度。
        /// 可以生成 WorkingConfig 配置 初始化的 值。 
        /// 方法: generateInitConfig()
        /// </summary>
        private void setByQwop() {
            /*POINT point;
            if (false && PInvoke.GetCursorPos(out point))
            {
                // this.Left = point.x;
                // this.Top = point.y; //  rect.Height * (0.15);
            }
            else
            {
                Rectangle rect = Screen.PrimaryScreen.Bounds;
                // this.Left = ((rect.Width - this.Width) / 2);
                this.Left = rect.Width / 3;
                this.Top = -((rect.Height) / 2);
            }*/

            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            // 双屏幕打开逻辑问题
            /*var bMulScreens = Screen.AllScreens.Length > 1;
            var screenWidth = 0;
            if (bMulScreens)
            {
                for (var i = 0; i < Screen.AllScreens.Length; i++)
                {
                    screenWidth += Screen.AllScreens[i].WorkingArea.Width;
                }
            }
            else
            {
                screenWidth += Screen.PrimaryScreen.WorkingArea.Width;
            }

            Rectangle rect = Screen.PrimaryScreen.Bounds;
            this.Left = ((screenWidth - this.Width) / 2) - 10;
            this.Top = 0; */

            // StartPosition = FormStartPosition.CenterParent;
            ///////////////////// change last selected index.
            // lstCategories.SelectedIndex = WorkingConfig.desktop.lstSelectedIndex;

            ////////////////////////////////////////
            // generateInitConfig();
            // 设置 Esc 关闭窗口
            this.KeyDown += ModifyPrice_KeyDown;
        }

        private void ModifyPrice_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)//Esc键  
            {
                this.Close();
            }
        }

        /// <summary>
        /// 反射当前的 WorkingConfig 配置的内部属性所有的值
        /// 如果内部的值为空则生成赋空.
        /// Author: qwop
        /// Date:   2012-07-03
        /// </summary>
        private void generateInitConfig() {
            StreamWriter sw = File.CreateText("c:\\qttabbar_default_config_init.txt");

            PropertyInfo[] configProperties = WorkingConfig.GetType().GetProperties();
            Object _configObj = null;
            PropertyInfo[] _configObjProperties = null;
            foreach (PropertyInfo p in configProperties)
            {
                _configObj = p.GetValue(WorkingConfig, null);

                if (_configObj != null)
                {
                    _configObjProperties = _configObj.GetType().GetProperties();
                    sw.WriteLine(_configObj);
                    foreach (PropertyInfo _configProperty in _configObjProperties)
                    {
                        StringBuilder b = new StringBuilder();

                        object po = _configProperty.GetValue(_configObj, null);

                        if (null != po)
                            if (_configProperty.PropertyType == typeof(String))
                            {
                                b.Append("\"").Append(_configProperty.GetValue(_configObj, null)).Append("\"");
                            }
                            else if (_configProperty.PropertyType.IsArray) /* property type is array. */
                            {
                                /* join like this "new System.Int32[] {1, 2, 3}; " */
                                Array arr = (Array)_configProperty.GetValue(_configObj, null);
                                b.Append("new ").Append(arr.GetType()).Append("{");
                                for (int i = 0; i < arr.Length; i++)
                                {
                                    b.Append(arr.GetValue(i)).Append(",");
                                }
                                b.Append("}");
                            }
                            else
                            {
                                b.Append(_configProperty.GetValue(_configObj, null).ToString().ToLower());
                            }
                        else
                        {
                            b.Append("null");
                        }
                        b.Append(";");
                        sw.WriteLine(_configProperty.Name + "\t=\t" + b.ToString());
                    }// end for each 
                }
                sw.WriteLine();
            }
            sw.Flush();
            sw.Close();         
        }
        #endregion

        private void UpdateOptions() {
            foreach(OptionsDialogTab tab in tabbedPanel.Items) {
                tab.CommitConfig();
            }
            ConfigManager.LoadedConfig = QTUtility2.DeepClone(WorkingConfig);
            ConfigManager.WriteConfig();
            ConfigManager.UpdateConfig();
            ApplyColors(this, QTUtility.InNightMode);
        }

        private void CategoryListBoxItem_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e) {
            lstCategories.Focus();
            e.Handled = true;
        }

        private void CategoryListBoxItem_PreviewMouseDown(object sender, MouseButtonEventArgs e) {
            ListBoxItem lbt = ((ListBoxItem)sender);
            lbt.Focus();
            lbt.IsSelected = true;
            e.Handled = true;

            WorkingConfig.desktop.lstSelectedIndex = ((OptionsDialogTab)lstCategories.SelectedItem).Index;
        }

        private void CategoryListBoxItem_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            
//            ListBoxItem lbt = ((ListBoxItem)sender);
//           
//            lbt.Focus();
//            lbt.IsSelected = true;
//            e.Handled = true;
//
//            // the last selected list box item.
//            WorkingConfig.desktop.lstSelectedIndex = lstCategories.SelectedIndex;
//
//
//           
/*
            if (e.Delta < 0)
            {
                MessageBox.Show("fucdk you:" + e.Delta);
            }
            else
            {
                MessageBox.Show("fucdk you:" + e.Delta);
            }
*/
        }


        private void lstCategories_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {

  /*          
            int index = WorkingConfig.desktop.lstSelectedIndex;
            int maxSize = 14 - 1;
            int minSize = 0;
            if (e.Delta < 0)
            {
                if (index == minSize)
                {
                    index = maxSize;
                }
                else
                {
                    index--;
                }
            }
            else
            {
                if (index == maxSize)
                {
                    index = minSize;
                }
                else
                {
                    index++;
                }
            }

            bool up = true, traverseFolders = true;
            ITreeViewItem sel = lstCategories.SelectedItem as ITreeViewItem;
            if (sel == null) return;
            IList list = sel.ParentList;
            index = list.IndexOf(sel);
            if (index == -1) return;
            bool expanded = sel.IsExpanded;
            if (up && index == 0)
            {
                if (!traverseFolders || sel.ParentItem == null) return;
                IList parentList = sel.ParentItem.ParentList;
                int parentIndex = parentList.IndexOf(sel.ParentItem);
                if (parentIndex == -1) return;
                list.RemoveAt(index);
                parentList.Insert(parentIndex, sel);
            }
            else if (!up && index == list.Count - 1)
            {
                if (!traverseFolders || sel.ParentItem == null) return;
                IList parentList = sel.ParentItem.ParentList;
                int parentIndex = parentList.IndexOf(sel.ParentItem);
                if (parentIndex == -1) return;
                list.RemoveAt(index);
                parentList.Insert(parentIndex + 1, sel);
            }
            else
            {
                ITreeViewItem next = (ITreeViewItem)list[index + (up ? -1 : 1)];
                if (traverseFolders && next.ChildrenList != null && (next.IsExpanded || next.ChildrenList.Count == 0))
                {
                    list.RemoveAt(index);
                    list = next.ChildrenList;
                    list.Insert(up ? list.Count : 0, sel);
                    next.IsExpanded = true;
                }
                else
                {
                    list.RemoveAt(index);
                    list.Insert(index + (up ? -1 : 1), sel);
                }
            }
            sel.IsExpanded = expanded;
            sel.IsSelected = true;
*/
           
//			MessageBox.Show( "" + index  + " " + lstCategories.Items[index].ToString() );
         /*   ListBoxItem lbt = (ListBoxItem)lstCategories.Items[index];
			lbt.Focus();
			lbt.IsSelected = true;
			e.Handled = true;
			lstCategories.SelectedIndex = WorkingConfig.desktop.lstSelectedIndex = index; */
        }

        private void btnResetPage_Click(object sender, RoutedEventArgs e) {
            MessageBoxResult response = MessageBox.Show(
                    QTUtility.TextResourcesDic["OptionsDialog"][1],
                    QTUtility.TextResourcesDic["OptionsDialog"][3],
                    MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            if(response == MessageBoxResult.OK) {
                ((OptionsDialogTab)tabbedPanel.SelectedItem).ResetConfig();   
            }
        }

        private void btnResetAll_Click(object sender, RoutedEventArgs e) {
            MessageBoxResult response = MessageBox.Show(
                    QTUtility.TextResourcesDic["OptionsDialog"][2],
                    QTUtility.TextResourcesDic["OptionsDialog"][3],
                    MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            if(response == MessageBoxResult.OK) {
                foreach(OptionsDialogTab tab in tabbedPanel.Items) {
                    tab.ResetConfig();
                }
            }
        }

        private void btnOK_Click(object sender, RoutedEventArgs e) {
            UpdateOptions();
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e) {
            Close();
        }

        private void btnApply_Click(object sender, RoutedEventArgs e) {
            UpdateOptions();
            foreach(OptionsDialogTab tab in tabbedPanel.Items) {
                tab.InitializeConfig();
            }
        }

        internal bool ProcessNewHotkey(KeyEventArgs e, Keys current, out Keys finalKey) {
            finalKey = Keys.None;
            Key wpfKey = (e.Key == Key.System ? e.SystemKey : e.Key);
            ModifierKeys wpfModKeys = Keyboard.Modifiers;

            // Ignore modifier keys.
            if(wpfKey == Key.LeftShift || wpfKey == Key.RightShift
                    || wpfKey == Key.LeftCtrl || wpfKey == Key.RightCtrl
                    || wpfKey == Key.LeftAlt || wpfKey == Key.RightAlt
                    || wpfKey == Key.LWin || wpfKey == Key.RWin) {
                return false;
            }

            Keys hotkey = (Keys)KeyInterop.VirtualKeyFromKey(wpfKey);
            // Urgh, so many conversions between WPF and WinForms...
            Keys modkey = Keys.None;
            if((wpfModKeys & ModifierKeys.Alt) != 0)        modkey |= Keys.Alt;
            if((wpfModKeys & ModifierKeys.Control) != 0)    modkey |= Keys.Control;
            if((wpfModKeys & ModifierKeys.Shift) != 0)      modkey |= Keys.Shift;

            // don't allow keystrokes without at least one modifier key
            if(modkey == Keys.None) {
                return false;
            }

            modkey |= hotkey;
            if(modkey == current) {
                // trying to assign the same hotkey
                finalKey = current;
                return true;
            }

            // keys not allowed even with any modifier keys 
            switch(hotkey) {
                case Keys.None:
                case Keys.Enter:
                case Keys.ControlKey:
                case Keys.ShiftKey:
                case Keys.Menu:				// Alt itself
                case Keys.NumLock:
                case Keys.ProcessKey:
                case Keys.IMEConvert:
                case Keys.IMENonconvert:
                case Keys.KanaMode:
                case Keys.KanjiMode:
                    return false;
            }

            // keys not allowed as one key
            switch(modkey) {
                case Keys.LWin:
                case Keys.RWin:
                case Keys.Delete:
                case Keys.Apps:
                case Keys.Tab:
                case Keys.Left:
                case Keys.Up:
                case Keys.Right:
                case Keys.Down:
                    return false;
            }

            // invalid key combinations 
            switch(modkey) {
                case Keys.Control | Keys.C:
                case Keys.Control | Keys.A:
                case Keys.Control | Keys.Z:
                case Keys.Control | Keys.V:
                case Keys.Control | Keys.X:
                // case Keys.Alt | Keys.Left:
                // case Keys.Alt | Keys.Right:
                case Keys.Alt | Keys.F4:
                    QTUtility.SoundPlay();
                    return false;
            }

            // check for key conflicts
            string Conflict =
                    QTUtility.TextResourcesDic["Options_Page08_Keys"][6] +
                    Environment.NewLine + "{0}" + Environment.NewLine + Environment.NewLine +
                    QTUtility.TextResourcesDic["Options_Page08_Keys"][7];
            IHotkeyEntry conflictingEntry = tabbedPanel.Items
                    .OfType<IHotkeyContainer>()
                    .SelectMany(hc => hc.GetHotkeyEntries())
                    .FirstOrDefault(entry => entry.ShortcutKey == modkey);
            if(conflictingEntry != null) {
                if(MessageBoxResult.OK != MessageBox.Show(
                        string.Format(Conflict, conflictingEntry.KeyActionText),
                        QTUtility.TextResourcesDic["Options_Page08_Keys"][8],
                        MessageBoxButton.OKCancel, MessageBoxImage.Warning)) {
                    return false;
                }
                conflictingEntry.ShortcutKey = Keys.None;              
            }
            finalKey = modkey;
            return true;
        }

        #region ---------- Converters ----------

        // Inverts the value of a boolean
        internal class BoolInverterConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                return value is bool ? !(bool)value : value;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                return value is bool ? !(bool)value : value;
            }
        }

        // Converts between booleans and one using logical and.
        internal class LogicalAndMultiConverter : IMultiValueConverter {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) {
                return values.All(b => b is bool && (bool)b);
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) {
                return new object[] { value };
            }
        }

        // Converts between many booleans and a string by StringJoining them.
        internal class BoolJoinMultiConverter : IMultiValueConverter {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) {
                return values.StringJoin(",");
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) {
                return ((string)value).Split(',').Select(s => (object)bool.Parse(s)).ToArray();
            }
        }

        // Converts between a boolean and a string by comparing the string to the 
        // passed parameter.
        [ValueConversion(typeof(string), typeof(bool))]
        internal class StringEqualityConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                return (string)parameter == (string)value;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                return (bool)value ? parameter : Binding.DoNothing;
            }
        }

        // Converts Bitmaps to ImageSources.
        [ValueConversion(typeof(Bitmap), typeof(ImageSource))]
        internal class BitmapToImageSourceConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                if(value == null || !(value is Bitmap)) return null;
                Bitmap bitmap = (Bitmap)value;
                MenuColors colors = MenuColors.Current;
                if(colors.NeedsRecolor(bitmap)) {
                    using(Bitmap recolored = colors.Recolor(bitmap)) {
                        return ToImageSource(recolored);
                    }
                }
                return ToImageSource(bitmap);
            }

            private static ImageSource ToImageSource(Bitmap bitmap) {
                IntPtr hBitmap = bitmap.GetHbitmap();
                try {
                    return Imaging.CreateBitmapSourceFromHBitmap(hBitmap, IntPtr.Zero,
                            Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                }
                finally {
                    PInvoke.DeleteObject(hBitmap);
                }
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                throw new NotSupportedException();
            }
        }

        // Converts between Colors and Brushes
        [ValueConversion(typeof(System.Drawing.Color), typeof(Brush))]
        internal class ColorToBrushConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                var c = (System.Drawing.Color)(value ?? System.Drawing.Color.Red);
                return new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                throw new NotSupportedException();
            }
        }

        // Converts between Fonts and strings.
        [ValueConversion(typeof(Font), typeof(string))]
        internal class FontStringConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                if(value == null) return "";
                Font font = (Font)value;
                return string.Format("{0}, {1} pt", font.Name, Math.Round(font.SizeInPoints));
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                throw new NotSupportedException();
            }
        }

        // the first column of a tree starts further right, but its cells are still as wide as the column.
        // this is the margin that keeps them inside, for the level of the row.
        internal class LevelToMarginConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                return new Thickness(0, 0, 20 + 18 * (int)value, 0);
            }
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                throw new NotSupportedException();
            }
        }

        // Converts an object to its class name.
        // You can create ObjectToTypeConverter instead of this,
        // but VS2010 WPF Designer would refuse an expression like {x:Type SomeClass+NestedClass}
        [ValueConversion(typeof(object), typeof(string))]
        internal class ObjectToClassNameConverter : IValueConverter {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
                return value == null ? null : value.GetType().Name;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
                throw new NotSupportedException();
            }
        }

        #endregion
    }

    internal interface IHotkeyEntry {
        Keys ShortcutKey { get; set; }
        string KeyActionText { get; }
    }

    internal interface IHotkeyContainer {
        IEnumerable<IHotkeyEntry> GetHotkeyEntries();
    }

    /// <summary>
    /// The base class for the tab pages of the OptionsDialog.
    /// Contains a few things common to more than one page.
    /// </summary>
    internal abstract class OptionsDialogTab : UserControl {
        public static readonly DependencyProperty WorkingConfigProperty =
                DependencyProperty.Register("WorkingConfig", typeof(Config), typeof(OptionsDialogTab),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        protected OptionsDialogTab() {
            SetResourceReference(ForegroundProperty, "OptText");
        }

        public Config WorkingConfig {
            get { return (Config)GetValue(WorkingConfigProperty); }
            set { SetValue(WorkingConfigProperty, value); }
        }

        // This is the index of the resource string that will be displayed in the category list.
        public int Index { get; set; }

        // false for the pages where ResetConfig does nothing.
        public virtual bool CanReset { get { return true; } }

        // Called when the options dialog is first shown, and when the user clicks Apply (after commit)
        public abstract void InitializeConfig();

        // Called when the user clicks the Reset buttons.
        public abstract void ResetConfig();

        // Called when the user clicks Apply or OK.
        public abstract void CommitConfig();
        

        #region ---------- Interfaces / Helper Classes ----------

        // Interface for Binding Classes that have some editable component
        internal interface IEditableEntry {
            bool IsEditing { get; set; }
        }

        // Interface for Binding Classes that belong to a ParentedCollection list.
        internal interface IChildItem {
            IList ParentList { get; set; }
            ITreeViewItem ParentItem { get; set; }
        }

        // interface for TreeView items, to control selectedness and expandedness. IsSelected is the one row the
        // tree itself knows about. IsMarked is for all selected rows.
        internal interface ITreeViewItem : IChildItem {
            bool IsSelected { get; set; }
            bool IsMarked { get; set; }
            bool IsExpanded { get; set; }
            IList ChildrenList { get; }
        }

        // A subclass of ObservableCollection that allows the parent list and item to be accessed from its children.
        protected sealed class ParentedCollection<TChild> : ObservableCollection<TChild>
            where TChild : class, IChildItem {
            private ITreeViewItem ParentItem;
            public ParentedCollection(ITreeViewItem parentItem, IEnumerable<TChild> collection = null) {
                ParentItem = parentItem;
                if(collection != null) {
                    foreach(TChild child in collection) {
                        child.ParentItem = ParentItem;
                        child.ParentList = this;
                        Add(child);
                    }
                }
                CollectionChanged += ParentedCollection_CollectionChanged;
            }

            private void ParentedCollection_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
                if(e.NewItems != null) {
                    foreach(TChild newItem in e.NewItems) {
                        newItem.ParentItem = ParentItem;
                        newItem.ParentList = this;
                    }
                }
                if(e.OldItems != null) {
                    foreach(TChild oldItem in e.OldItems) {
                        oldItem.ParentItem = null;
                        oldItem.ParentList = null;
                    }
                }
            }
        }

        #endregion

        // keeps the first column as wide as the room next to the others, also when the window is resized.
        protected static void FillFirstColumn(FrameworkElement list, GridViewColumnCollection columns) {
            list.SizeChanged += (sender, e) => {
                double others = columns.Skip(1).Sum(column => column.ActualWidth > 0 ? column.ActualWidth : column.Width);
                columns[0].Width = Math.Max(160, e.NewSize.Width - others - 36);
            };
        }

        // the color is in the tag of the button, which is bound to the setting.
        protected void btnColorChoose_Click(object sender, RoutedEventArgs e) {
            PickColor((Button)sender, false);
        }

        protected static void PickColor(Button button, bool withOpacity) {
            System.Drawing.Color color = ColorPickerWindow.Pick((System.Drawing.Color)button.Tag,
                    new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(button)).Handle, withOpacity);
            if(!color.IsEmpty) button.Tag = color;
        }

        // Common Font Chooser button click handler.
        protected void btnFontChoose_Click(object sender, RoutedEventArgs e) {
            var button = (Button)sender;
            try
            {
                using (var dialog = new System.Windows.Forms.FontDialog())
                {
                    dialog.Font = (Font)button.Tag;
                    dialog.ShowEffects = false;
                    dialog.AllowVerticalFonts = false;
                    if (System.Windows.Forms.DialogResult.OK == dialog.ShowDialog())
                    {
                        button.Tag = dialog.Font;
                    }
                }
            }
            catch (Exception ex)
            {
                QTUtility2.MakeErrorLog(ex, "btnFontChoose_Click");

            }
        }
    }
}
