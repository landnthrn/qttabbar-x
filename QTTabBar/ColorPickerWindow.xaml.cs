using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace QTTabBarLib {
    internal partial class ColorPickerWindow : Window {
        // hue is 0-360, the other two 0-1.
        private double hue, saturation, brightness;
        private Color color;
        private byte opacity = 255;
        private bool updating;

        private ColorPickerWindow(System.Drawing.Color start, IntPtr owner, bool withOpacity) {
            WpfResourceLoader.LoadComponent(this, "colorpickerwindow.xaml");
            OptionsDialog.ApplyColors(this, QTUtility.InNightMode);
            new WindowInteropHelper(this).Owner = owner;
            DependencyPropertyDescriptor value = DependencyPropertyDescriptor.FromProperty(Spinner.ValueProperty, typeof(Spinner));
            Spinner[] spinners = { spnRed, spnGreen, spnBlue, spnOpacity };
            foreach(Spinner spinner in spinners) {
                value.AddValueChanged(spinner, spinner_ValueChanged);
            }
            // the descriptor would keep the window in memory.
            Closed += (sender, e) => {
                foreach(Spinner spinner in spinners) {
                    value.RemoveValueChanged(spinner, spinner_ValueChanged);
                }
            };
            Loaded += (sender, e) => {
                Activate();
                txtHex.Focus();
                txtHex.SelectAll();
            };
            if(withOpacity) opacity = start.A;
            else opacityFrame.Visibility = lblOpacity.Visibility = spnOpacity.Visibility = Visibility.Collapsed;
            SetColor(Color.FromRgb(start.R, start.G, start.B), null);
        }

        // the chosen color, or the empty one after cancel.
        public static System.Drawing.Color Pick(System.Drawing.Color start, IntPtr owner, bool withOpacity) {
            if(start.IsEmpty) start = System.Drawing.Color.FromArgb(withOpacity ? 175 : 255, AccentColor.Current);
            ColorPickerWindow window = new ColorPickerWindow(start, owner, withOpacity);
            if(window.ShowDialog() != true) return System.Drawing.Color.Empty;
            return System.Drawing.Color.FromArgb(window.opacity, window.color.R, window.color.G, window.color.B);
        }

        private void SetColor(Color newColor, object source) {
            System.Drawing.Color c = System.Drawing.Color.FromArgb(newColor.R, newColor.G, newColor.B);
            double max = Math.Max(c.R, Math.Max(c.G, c.B)), min = Math.Min(c.R, Math.Min(c.G, c.B));
            // grays have no hue and black has no saturation, so those stay where they are.
            if(max != min) hue = c.GetHue();
            if(max > 0) saturation = (max - min) / max;
            brightness = max / 255;
            Show(newColor, source);
        }

        private void Show(Color newColor, object source) {
            updating = true;
            color = newColor;
            fullColor.Fill = new SolidColorBrush(FromHsv(hue, 1, 1));
            preview.Background = new SolidColorBrush(Color.FromArgb(opacity, color.R, color.G, color.B));
            opaqueEnd.Color = color;
            clearEnd.Color = Color.FromArgb(0, color.R, color.G, color.B);
            Canvas.SetTop(opacityMark, (1 - opacity / 255.0) * opacities.Height);
            Canvas.SetLeft(shadeMark, saturation * shades.Width);
            Canvas.SetTop(shadeMark, (1 - brightness) * shades.Height);
            Canvas.SetTop(hueMark, hue / 360 * hues.Height);
            if(source != txtHex) txtHex.Text = string.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
            if(!(source is Spinner)) {
                spnRed.Value = color.R;
                spnGreen.Value = color.G;
                spnBlue.Value = color.B;
                spnOpacity.Value = (int)Math.Round(opacity / 2.55);
            }
            updating = false;
        }

        // who picks a color wants to see it.
        private void ShowIfClear() {
            if(opacity != 0) return;
            opacity = 255;
            updating = true;
            spnOpacity.Value = 100;
            updating = false;
        }

        internal static Color FromHsv(double hue, double saturation, double brightness) {
            Func<double, byte> part = n => {
                double k = (n + hue / 60) % 6;
                return (byte)Math.Round(255 * brightness * (1 - saturation * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1))));
            };
            return Color.FromRgb(part(5), part(3), part(1));
        }

        private void area_MouseDown(object sender, MouseButtonEventArgs e) {
            ((UIElement)sender).CaptureMouse();
            area_MouseMove(sender, e);
        }

        private void area_MouseMove(object sender, MouseEventArgs e) {
            FrameworkElement area = (FrameworkElement)sender;
            if(!area.IsMouseCaptured) return;
            Point point = e.GetPosition(area);
            double x = Math.Max(0, Math.Min(1, point.X / area.Width)), y = Math.Max(0, Math.Min(1, point.Y / area.Height));
            if(area == opacities) {
                opacity = (byte)Math.Round(255 * (1 - y));
                Show(color, area);
                return;
            }
            if(area == hues) {
                hue = y * 360;
            }
            else {
                saturation = x;
                brightness = 1 - y;
            }
            ShowIfClear();
            Show(FromHsv(hue, saturation, brightness), area);
        }

        private void area_MouseUp(object sender, MouseButtonEventArgs e) {
            ((UIElement)sender).ReleaseMouseCapture();
        }

        private void txtHex_TextChanged(object sender, TextChangedEventArgs e) {
            string text = txtHex.Text.Trim().TrimStart('#');
            int number;
            if(updating || text.Length != 6 || !int.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number)) return;
            ShowIfClear();
            SetColor(Color.FromRgb((byte)(number >> 16), (byte)(number >> 8), (byte)number), txtHex);
        }

        private void spinner_ValueChanged(object sender, EventArgs e) {
            if(updating) return;
            if(sender == spnOpacity) {
                opacity = (byte)Math.Round(spnOpacity.Value * 2.55);
                Show(color, sender);
                return;
            }
            ShowIfClear();
            SetColor(Color.FromRgb((byte)spnRed.Value, (byte)spnGreen.Value, (byte)spnBlue.Value), sender);
        }

        private void btnOK_Click(object sender, RoutedEventArgs e) {
            DialogResult = true;
        }
    }
}
