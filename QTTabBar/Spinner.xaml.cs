using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QTTabBarLib {
    /// <summary>
    /// Interaction logic for Spinner.xaml
    /// </summary>
    public partial class Spinner : UserControl {

        public static readonly DependencyProperty ValueProperty = 
                DependencyProperty.Register("Value", typeof(int), typeof(Spinner),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (sender, e) => ((Spinner)sender).ShowValue()));
        public static readonly DependencyProperty MaxProperty =
                DependencyProperty.Register("Max", typeof(int), typeof(Spinner), 
                new FrameworkPropertyMetadata(10000, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty MinProperty =
                DependencyProperty.Register("Min", typeof(int), typeof(Spinner), 
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        // for a number that is added to another one.
        public bool ShowPlus { get; set; }

        private string ValueText {
            get { return (ShowPlus && Value >= 0 ? "+" : "") + Value; }
        }

        public int Max {
            get { return (int)GetValue(MaxProperty); }
            set { SetValue(MaxProperty, value); }
        }
        public int Min {
            get { return (int)GetValue(MinProperty); }
            set { SetValue(MinProperty, value); }
        }
        public int Value {
            get { return (int)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        public Spinner() {
            WpfResourceLoader.LoadComponent(this, "spinner.xaml");
            ShowValue();
        }

        // what is being typed stays as it is, as long as it means the same number.
        private void ShowValue() {
            int typed;
            if(txtValue != null && (!int.TryParse(txtValue.Text, out typed) || typed != Value)) txtValue.Text = ValueText;
        }

        private void SetValueInRange(int value) {
            value = Math.Max(Min, Math.Min(Max, value));
            // SetCurrentValue keeps the binding, also when the spinner is part of a template.
            if(Value != value) SetCurrentValue(ValueProperty, value);
        }

        // the end of typing: a number out of range becomes the nearest one, and no number brings the last one back.
        private void FinishTyping() {
            long typed;
            if(long.TryParse(txtValue.Text, out typed)) SetValueInRange((int)Math.Max(Min, Math.Min(Max, typed)));
            if(txtValue.Text != ValueText) txtValue.Text = ValueText;
        }

        // the start of a longer number can be out of range, so nothing is corrected while typing.
        private void txtValue_TextChanged(object sender, RoutedEventArgs e) {
            int typed;
            if(int.TryParse(txtValue.Text, out typed) && typed >= Min && typed <= Max) SetValueInRange(typed);
        }

        private void txtValue_PreviewTextInput(object sender, TextCompositionEventArgs e) {
            e.Handled = !e.Text.All(letter => char.IsDigit(letter) || letter == '-' && Min < 0 || letter == '+' && ShowPlus);
        }

        // the first click marks the number, so typing replaces it.
        private void txtValue_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if(txtValue.IsKeyboardFocused) return;
            txtValue.Focus();
            e.Handled = true;
        }

        private void txtValue_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) {
            txtValue.SelectAll();
        }

        private void txtValue_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) {
            FinishTyping();
        }

        private void scrollBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            FinishTyping();
        }

        private void txtValue_PreviewKeyDown(object sender, KeyEventArgs e) {
            if(e.Key == Key.Enter) {
                FinishTyping();
            }
            else if(e.Key == Key.Up || e.Key == Key.Down) {
                FinishTyping();
                SetValueInRange(Value + (e.Key == Key.Up ? 1 : -1));
                txtValue.SelectAll();
                e.Handled = true;
            }
        }
    }
}
