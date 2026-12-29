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

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Keys = System.Windows.Forms.Keys;

namespace QTTabBarLib {
    // shows a shortcut. after a click it waits for the new one. escape or a click elsewhere cancels.
    public class ShortcutBox : Control {
        public static readonly DependencyProperty ShortcutProperty = DependencyProperty.Register(
                "Shortcut", typeof(Keys), typeof(ShortcutBox), new FrameworkPropertyMetadata(Keys.None,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((ShortcutBox)d).Refresh()));

        private static readonly DependencyPropertyKey KeyTextKey = DependencyProperty.RegisterReadOnly(
                "KeyText", typeof(string), typeof(ShortcutBox), new PropertyMetadata(""));
        public static readonly DependencyProperty KeyTextProperty = KeyTextKey.DependencyProperty;

        private static readonly DependencyPropertyKey IsAssignedKey = DependencyProperty.RegisterReadOnly(
                "IsAssigned", typeof(bool), typeof(ShortcutBox), new PropertyMetadata(false));
        public static readonly DependencyProperty IsAssignedProperty = IsAssignedKey.DependencyProperty;

        public static readonly DependencyProperty IsWaitingProperty = DependencyProperty.Register(
                "IsWaiting", typeof(bool), typeof(ShortcutBox),
                new PropertyMetadata(false, (d, e) => ((ShortcutBox)d).Refresh()));

        public Keys Shortcut {
            get { return (Keys)GetValue(ShortcutProperty); }
            set { SetValue(ShortcutProperty, value); }
        }

        public string KeyText { get { return (string)GetValue(KeyTextProperty); } }
        public bool IsAssigned { get { return (bool)GetValue(IsAssignedProperty); } }

        public bool IsWaiting {
            get { return (bool)GetValue(IsWaitingProperty); }
            set { SetValue(IsWaitingProperty, value); }
        }

        private void Refresh() {
            SetValue(IsAssignedKey, Shortcut != Keys.None);
            SetValue(KeyTextKey, IsWaiting
                    ? QTUtility.TextResourcesDic["Options_Lists"][3]
                    : Shortcut == Keys.None ? "" : QTUtility2.MakeKeyString(Shortcut));
        }

        public override void OnApplyTemplate() {
            base.OnApplyTemplate();
            ButtonBase clear = GetTemplateChild("PART_Clear") as ButtonBase;
            if(clear != null) clear.Click += (sender, e) => {
                IsWaiting = false;
                Shortcut = Keys.None;
            };
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
            base.OnMouseLeftButtonDown(e);
            Focus();
            IsWaiting = true;
            e.Handled = true;
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) {
            base.OnLostKeyboardFocus(e);
            IsWaiting = false;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e) {
            base.OnPreviewKeyDown(e);
            if(!IsWaiting) {
                if(e.Key == Key.Enter || e.Key == Key.Space) {
                    IsWaiting = true;
                    e.Handled = true;
                }
                return;
            }
            // every key belongs to this box while it waits, also escape, which closes the window otherwise.
            e.Handled = true;
            if(e.Key == Key.Escape) {
                IsWaiting = false;
                return;
            }
            OptionsDialog dialog = Window.GetWindow(this) as OptionsDialog;
            Keys keys;
            if(dialog == null || !dialog.ProcessNewHotkey(e, Shortcut, out keys)) return;
            Shortcut = keys;
            IsWaiting = false;
        }

        // alt alone would open the window's menu.
        protected override void OnPreviewKeyUp(KeyEventArgs e) {
            base.OnPreviewKeyUp(e);
            if(IsWaiting) e.Handled = true;
        }
    }
}
