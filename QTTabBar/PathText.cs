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
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace QTTabBarLib {
    // shows a path or name on one line. when there's no room for all of it, a path loses folders in the
    // middle and the tooltip shows the full text.
    public class PathText : FrameworkElement {
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
                "Text", typeof(string), typeof(PathText), new FrameworkPropertyMetadata("",
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
                typeof(PathText), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush,
                FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        public string Text {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public Brush Foreground {
            get { return (Brush)GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        private FormattedText Format(string text) {
            return new FormattedText(text ?? "", CultureInfo.CurrentCulture, FlowDirection,
                    new Typeface(TextElement.GetFontFamily(this), TextElement.GetFontStyle(this),
                            TextElement.GetFontWeight(this), TextElement.GetFontStretch(this)),
                    TextElement.GetFontSize(this), Foreground, null, TextOptions.GetTextFormattingMode(this),
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        protected override Size MeasureOverride(Size available) {
            FormattedText full = Format(Text);
            return new Size(Math.Min(Math.Ceiling(full.WidthIncludingTrailingWhitespace), available.Width), full.Height);
        }

        protected override Size ArrangeOverride(Size size) {
            string text = Text ?? "";
            ToolTip = Shorten(text, size.Width) == text ? null : text;
            return size;
        }

        private string Shorten(string text, double width) {
            return PathShortener.Shorten(text, part => Format(part).WidthIncludingTrailingWhitespace <= width + 0.5);
        }

        protected override void OnRender(DrawingContext context) {
            // the transparent back makes all of it clickable.
            context.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            context.DrawText(Format(Shorten(Text, RenderSize.Width)), new Point());
        }
    }
}
