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
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace QTTabBarLib {
    // where dragged rows would land.
    internal sealed class RowLanding {
        public RowList Target;
        public object Parent;   // the row they go into, null for the top level
        public int Index;
        public bool IsBox;      // a frame around the area instead of a line at its top
        public Rect Area;       // in the coordinates of the list
    }

    // adds to a list or tree: selecting several rows like in explorer, and dragging them to another place,
    // also in another list. escape cancels, and dragging near the edge scrolls.
    internal abstract class RowList {
        protected readonly ItemsControl List;
        private Point start;
        private object pressed;
        private Action onRelease;
        private Drag drag;

        // the lists that take rows from this one.
        public RowList[] Targets;
        // the rows to drag when dragging starts on a selected row.
        public Func<object, IList> Pick;
        public Action<RowLanding, IList, bool> Drop;
        public bool CanCopy;

        protected RowList(ItemsControl list) {
            List = list;
            Targets = new RowList[] { this };
            Pick = row => MarkedRows.ToList();
            list.PreviewMouseLeftButtonDown += List_MouseDown;
            list.PreviewMouseMove += List_MouseMove;
            list.PreviewMouseLeftButtonUp += List_MouseUp;
        }

        // ----- to be filled in for each kind of list -----

        // the visible rows from top to bottom, and the element that shows one.
        protected abstract IEnumerable<object> Rows { get; }
        // also the ones in closed rows.
        protected virtual IEnumerable<object> AllRows { get { return Rows; } }
        protected abstract FrameworkElement ElementOf(object row);
        protected abstract bool IsMarked(object row);
        protected abstract void Mark(object row, bool on);
        public abstract RowLanding FindLanding(Point point, IList rows);
        protected virtual void Clicked(object row, MouseButtonEventArgs e) { }
        protected virtual void Hover(RowLanding landing) { }
        // if the second click of a double click works like the first one.
        protected virtual bool FastClicksCount { get { return false; } }

        // what a press does when the button is released without dragging. without one, it works right away.
        protected virtual Action ReleaseAction(object row, ModifierKeys keys) {
            // it could be the start of dragging all selected rows.
            if(!IsMarked(row)) return null;
            if(keys == ModifierKeys.Control) return () => Mark(row, false);
            if(keys == ModifierKeys.None && MarkedRows.Skip(1).Any()) return () => MarkOnly(new object[] { row });
            return null;
        }

        // ----- selecting -----

        public IEnumerable<object> MarkedRows {
            get { return Rows.Where(IsMarked); }
        }

        public void MarkOnly(IEnumerable rows) {
            HashSet<object> wanted = new HashSet<object>(rows.Cast<object>());
            foreach(object row in AllRows.ToList()) {
                if(IsMarked(row) != wanted.Contains(row)) Mark(row, wanted.Contains(row));
            }
        }

        protected object RowAt(DependencyObject source) {
            // boxes, buttons and text fields in a row work on their own.
            for(; source != null && source != List; source = ParentOf(source)) {
                if(source is ButtonBase || source is TextBoxBase || source is ShortcutBox || source is ScrollBar) return null;
                FrameworkElement element = source as FrameworkElement;
                if(element != null && ItemsControl.ItemsControlFromItemContainer(element) != null) return element.DataContext;
            }
            return null;
        }

        private static DependencyObject ParentOf(DependencyObject child) {
            return child is Visual ? VisualTreeHelper.GetParent(child) : LogicalTreeHelper.GetParent(child);
        }

        private void List_MouseDown(object sender, MouseButtonEventArgs e) {
            onRelease = null;
            pressed = RowAt(e.OriginalSource as DependencyObject);
            if(pressed == null || e.ClickCount > 1 && !FastClicksCount) {
                pressed = null;
                return;
            }
            start = e.GetPosition(List);
            object row = pressed;
            ModifierKeys keys = Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift);
            onRelease = ReleaseAction(row, keys);
            if(onRelease != null) {
                ElementOf(row).Focus();
                e.Handled = true;
                return;
            }
            Clicked(row, e);
        }

        private void List_MouseMove(object sender, MouseEventArgs e) {
            if(drag != null || pressed == null) return;
            if(e.LeftButton != MouseButtonState.Pressed) {
                pressed = null;
                return;
            }
            Vector moved = e.GetPosition(List) - start;
            if(Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            IList rows = Pick(pressed);
            pressed = null;
            onRelease = null;
            if(rows.Count == 0) return;
            Drag started = drag = new Drag(this, rows);
            // an error in here would close the whole window.
            if(!started.Try(started.Start)) drag = null;
        }

        private void List_MouseUp(object sender, MouseButtonEventArgs e) {
            pressed = null;
            if(onRelease == null) return;
            onRelease();
            onRelease = null;
            e.Handled = true;
        }

        // ----- places -----

        protected Rect AreaOf(FrameworkElement element) {
            return element.TransformToAncestor(List).TransformBounds(new Rect(element.RenderSize));
        }

        // the part of the list that shows rows, without column headers and scroll bars.
        protected Rect View {
            get {
                DependencyObject part = FindChild<ItemsPresenter>(List);
                // a list that doesn't scroll itself must not find what scrolls the page around it.
                while(part != null && part != List && !(part is ScrollContentPresenter)) part = VisualTreeHelper.GetParent(part);
                return part == null || part == List ? new Rect(List.RenderSize) : AreaOf((FrameworkElement)part);
            }
        }

        protected static T FindChild<T>(DependencyObject parent) where T : DependencyObject {
            for(int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++) {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                T found = child as T ?? FindChild<T>(child);
                if(found != null) return found;
            }
            return null;
        }

        private void ScrollNear(Point point) {
            Rect view = View;
            double edge = Math.Min(18, view.Height / 4);
            ScrollViewer viewer = FindChild<ScrollViewer>(List);
            if(viewer == null) return;
            if(point.Y < view.Top + edge) viewer.LineUp();
            else if(point.Y > view.Bottom - edge) viewer.LineDown();
        }

        // ----- dragging -----

        private sealed class Drag {
            private readonly RowList source;
            private readonly IList rows;
            private readonly Window window;
            private readonly DispatcherTimer timer;
            private readonly Cursor cursorBefore;
            private RowLanding landing;
            private LandingMark mark;
            private bool ended;

            public Drag(RowList source, IList rows) {
                this.source = source;
                this.rows = rows;
                window = Window.GetWindow(source.List);
                cursorBefore = Mouse.OverrideCursor;
                timer = new DispatcherTimer(TimeSpan.FromMilliseconds(60), DispatcherPriority.Input, Tick, source.List.Dispatcher);
            }

            // the drag ends when something goes wrong.
            public bool Try(Action step) {
                try {
                    step();
                }
                catch(Exception ex) {
                    QTUtility2.MakeErrorLog(ex, "dragging rows");
                    End(false);
                }
                return !ended;
            }

            // ends right away if the button was already released.
            public void Start() {
                // before the list sees them: a ListBox lets go of the mouse when the button is released,
                // which would cancel the drag.
                source.List.PreviewMouseMove += Move;
                source.List.PreviewMouseLeftButtonUp += Up;
                source.List.LostMouseCapture += Lost;
                if(window != null) window.PreviewKeyDown += KeyDown;
                if(!Mouse.Capture(source.List, CaptureMode.Element)) End(false);
                if(ended) return;
                timer.Start();
                Track();
            }

            private bool Copy {
                get { return source.CanCopy && (Keyboard.Modifiers & ModifierKeys.Control) != 0; }
            }

            private void Track() {
                RowLanding found = null;
                foreach(RowList target in source.Targets) {
                    Point point = Mouse.GetPosition(target.List);
                    if(!new Rect(target.List.RenderSize).Contains(point)) continue;
                    found = target.FindLanding(point, rows);
                    if(found != null) found.Target = target;
                    break;
                }
                landing = found;
                Mouse.OverrideCursor = found == null ? Cursors.No : Copy ? Cursors.Cross : Cursors.Arrow;
                if(mark != null && (found == null || mark.AdornedElement != found.Target.List)) {
                    mark.Remove();
                    mark = null;
                }
                if(found == null) return;
                if(mark == null) mark = LandingMark.On(found.Target.List);
                if(mark != null) mark.Show(found, found.Target.View);
            }

            private void Tick(object sender, EventArgs e) {
                if(ended) return;
                Try(() => {
                    foreach(RowList target in source.Targets) {
                        Point point = Mouse.GetPosition(target.List);
                        if(point.X >= 0 && point.X <= target.List.ActualWidth) target.ScrollNear(point);
                    }
                    Track();
                    if(landing != null) landing.Target.Hover(landing);
                });
            }

            private void Move(object sender, MouseEventArgs e) {
                e.Handled = true;
                Try(Track);
            }

            private void Up(object sender, MouseButtonEventArgs e) {
                e.Handled = true;
                if(Try(Track)) Try(() => End(true));
            }

            private void Lost(object sender, MouseEventArgs e) {
                End(false);
            }

            private void KeyDown(object sender, KeyEventArgs e) {
                // the window would close with escape.
                e.Handled = true;
                if(e.Key == Key.Escape) End(false);
                else Try(Track);
            }

            private void End(bool drop) {
                if(ended) return;
                ended = true;
                bool copy = Copy;
                timer.Stop();
                source.List.PreviewMouseMove -= Move;
                source.List.PreviewMouseLeftButtonUp -= Up;
                source.List.LostMouseCapture -= Lost;
                if(window != null) window.PreviewKeyDown -= KeyDown;
                if(mark != null) mark.Remove();
                Mouse.OverrideCursor = cursorBefore;
                source.List.ReleaseMouseCapture();
                source.drag = null;
                if(drop && landing != null) source.Drop(landing, rows, copy);
            }
        }

        // the line or frame that shows where the rows land.
        private sealed class LandingMark : Adorner {
            private readonly AdornerLayer layer;
            private RowLanding landing;
            private Rect view;

            private LandingMark(UIElement list, AdornerLayer layer) : base(list) {
                this.layer = layer;
                IsHitTestVisible = false;
            }

            public static LandingMark On(UIElement list) {
                AdornerLayer layer = AdornerLayer.GetAdornerLayer(list);
                if(layer == null) return null;
                LandingMark mark = new LandingMark(list, layer);
                layer.Add(mark);
                return mark;
            }

            public void Show(RowLanding where, Rect visible) {
                landing = where;
                view = visible;
                InvalidateVisual();
            }

            public void Remove() {
                layer.Remove(this);
            }

            protected override void OnRender(DrawingContext context) {
                if(landing == null) return;
                Brush brush = TryFindResource("OptLink") as Brush ?? SystemColors.HighlightBrush;
                context.PushClip(new RectangleGeometry(Rect.Inflate(view, 0, 1)));
                Rect area = landing.Area;
                area.Width = Math.Max(0, view.Right - area.X - 2);
                if(landing.IsBox) {
                    area = Rect.Intersect(area, view);
                    if(area.Width > 3 && area.Height > 3) {
                        context.DrawRoundedRectangle(null, new Pen(brush, 2), Rect.Inflate(area, -1, -1), 3, 3);
                    }
                }
                else {
                    double y = Math.Round(Math.Max(view.Top + 1, Math.Min(view.Bottom - 1, area.Top)));
                    context.DrawRectangle(brush, null, new Rect(area.X, y - 1, area.Width, 2));
                    context.DrawEllipse(brush, null, new Point(area.X + 1, y), 3, 3);
                }
                context.Pop();
            }
        }
    }

    // for list boxes with SelectionMode Extended.
    internal class ListBoxRows : RowList {
        private readonly ListBox box;
        // rows that come from another list go to a fixed place, so only the whole list is marked.
        public bool IsSorted;

        public ListBoxRows(ListBox box) : base(box) {
            this.box = box;
            // the list box would select every row the mouse moves over while the button is down.
            box.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler((sender, e) => {
                if(Mouse.Captured == box) box.ReleaseMouseCapture();
            }), true);
        }

        protected override IEnumerable<object> Rows { get { return box.Items.Cast<object>(); } }

        protected override FrameworkElement ElementOf(object row) {
            return box.ItemContainerGenerator.ContainerFromItem(row) as FrameworkElement;
        }

        protected override bool IsMarked(object row) {
            return box.SelectedItems.Contains(row);
        }

        protected override void Mark(object row, bool on) {
            if(on) box.SelectedItems.Add(row);
            else box.SelectedItems.Remove(row);
        }

        public override RowLanding FindLanding(Point point, IList rows) {
            Rect view = View;
            if(IsSorted) {
                return rows.Count > 0 && box.Items.Contains(rows[0])
                        ? null
                        : new RowLanding { IsBox = true, Area = view };
            }
            RowLanding landing = new RowLanding { Index = box.Items.Count, Area = view };
            for(int i = 0; i < box.Items.Count; i++) {
                FrameworkElement element = ElementOf(box.Items[i]);
                if(element == null) continue;
                Rect area = AreaOf(element);
                if(point.Y < area.Top + area.Height / 2) {
                    landing.Index = i;
                    landing.Area = area;
                    return landing;
                }
                landing.Area = new Rect(area.BottomLeft, area.Size);
                landing.Index = i + 1;
            }
            return landing;
        }
    }

    // for trees. their own selection only knows one row, so the rows remember themselves if they are marked.
    internal sealed class TreeRows : RowList {
        public static readonly DependencyProperty IsMarkedProperty = DependencyProperty.RegisterAttached(
                "IsMarked", typeof(bool), typeof(TreeRows), new PropertyMetadata(false));
        public static bool GetIsMarked(DependencyObject element) { return (bool)element.GetValue(IsMarkedProperty); }
        public static void SetIsMarked(DependencyObject element, bool value) { element.SetValue(IsMarkedProperty, value); }

        private readonly TreeView tree;
        private readonly Func<OptionsDialogTab.ITreeViewItem, IList, bool> canHold;
        private OptionsDialogTab.ITreeViewItem anchor;
        private bool ownChange;
        private bool byKey;
        private object hovered;
        private DateTime hoveredSince;

        // canHold tells if rows can be put into a row, or into the top level for null.
        public TreeRows(TreeView tree, Func<OptionsDialogTab.ITreeViewItem, IList, bool> canHold) : base(tree) {
            this.tree = tree;
            this.canHold = canHold;
            tree.SelectedItemChanged += Tree_SelectedItemChanged;
            tree.PreviewKeyDown += Tree_PreviewKeyDown;
        }

        public IEnumerable<T> Marked<T>() {
            return MarkedRows.OfType<T>();
        }

        // once after any number of changes to the selection.
        public event Action MarksChanged;
        private bool changePending;

        private void TellChange() {
            if(changePending || MarksChanged == null) return;
            changePending = true;
            tree.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => {
                changePending = false;
                MarksChanged();
            }));
        }

        // selects rows that were just added or moved.
        public void Select(IEnumerable rows) {
            List<OptionsDialogTab.ITreeViewItem> items = rows.Cast<OptionsDialogTab.ITreeViewItem>().ToList();
            MarkOnly(items);
            if(items.Count == 0) return;
            anchor = items[0];
            ownChange = true;
            items[0].IsSelected = true;
            ownChange = false;
        }

        // the selected rows, without the ones inside a selected folder.
        public IList OutermostMarked() {
            List<object> marked = MarkedRows.ToList();
            return marked.Where(row => !IsInside(((OptionsDialogTab.ITreeViewItem)row).ParentItem, marked)).ToList();
        }

        public void Move(IList rows, IList target, int index) {
            // the tree closes rows that are taken out.
            List<OptionsDialogTab.ITreeViewItem> open = Walk(rows, true).Cast<OptionsDialogTab.ITreeViewItem>()
                    .Where(item => item.IsExpanded).ToList();
            ownChange = true;
            RowMoves.Move(rows, row => ((OptionsDialogTab.ITreeViewItem)row).ParentList, target, index);
            ownChange = false;
            foreach(OptionsDialogTab.ITreeViewItem item in open) item.IsExpanded = true;
            Select(rows);
        }

        // removes rows and selects the one that takes the place of the last one.
        public void Remove(IList rows) {
            if(rows.Count == 0) return;
            IList list = ((OptionsDialogTab.ITreeViewItem)rows[rows.Count - 1]).ParentList;
            int index = list.IndexOf(rows[rows.Count - 1]);
            ownChange = true;
            foreach(OptionsDialogTab.ITreeViewItem row in rows) {
                IList from = row.ParentList;
                if(from == list && from.IndexOf(row) < index) index--;
                from.Remove(row);
            }
            ownChange = false;
            if(list.Count > 0) Select(new object[] { list[Math.Min(index, list.Count - 1)] });
            TellChange();
        }

        protected override IEnumerable<object> Rows {
            get { return tree.ItemsSource == null ? new object[0] : Walk(tree.ItemsSource, false); }
        }

        protected override IEnumerable<object> AllRows {
            get { return tree.ItemsSource == null ? new object[0] : Walk(tree.ItemsSource, true); }
        }

        private static IEnumerable<object> Walk(IEnumerable items, bool closedToo) {
            foreach(OptionsDialogTab.ITreeViewItem item in items) {
                yield return item;
                if(item.ChildrenList == null || !closedToo && !item.IsExpanded) continue;
                foreach(object child in Walk(item.ChildrenList, closedToo)) yield return child;
            }
        }

        private TreeViewItem ContainerOf(object row) {
            OptionsDialogTab.ITreeViewItem parent = ((OptionsDialogTab.ITreeViewItem)row).ParentItem;
            ItemsControl owner = parent == null ? tree : (ItemsControl)ContainerOf(parent);
            return owner == null ? null : owner.ItemContainerGenerator.ContainerFromItem(row) as TreeViewItem;
        }

        protected override FrameworkElement ElementOf(object row) {
            return ContainerOf(row);
        }

        protected override bool IsMarked(object row) {
            return ((OptionsDialogTab.ITreeViewItem)row).IsMarked;
        }

        protected override void Mark(object row, bool on) {
            ((OptionsDialogTab.ITreeViewItem)row).IsMarked = on;
            TellChange();
        }

        private void MarkRange(object row, bool keep) {
            List<object> rows = Rows.ToList();
            int from = rows.IndexOf(anchor), to = rows.IndexOf(row);
            if(from < 0) from = to;
            IEnumerable<object> range = rows.Skip(Math.Min(from, to)).Take(Math.Abs(from - to) + 1);
            MarkOnly(keep ? range.Concat(MarkedRows).ToList() : range.ToList());
        }

        protected override void Clicked(object row, MouseButtonEventArgs e) {
            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0, ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if(!shift && !ctrl) return;     // the tree selects it by itself
            if(shift) MarkRange(row, ctrl);
            else {
                Mark(row, true);
                anchor = (OptionsDialogTab.ITreeViewItem)row;
            }
            ownChange = true;
            ElementOf(row).Focus();
            ownChange = false;
            e.Handled = true;
        }

        private void Tree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) {
            OptionsDialogTab.ITreeViewItem item = e.NewValue as OptionsDialogTab.ITreeViewItem;
            if(ownChange || item == null || item.IsMarked && !byKey) return;
            if(byKey && (Keyboard.Modifiers & ModifierKeys.Shift) != 0) {
                MarkRange(item, false);
                return;
            }
            MarkOnly(new object[] { item });
            anchor = item;
        }

        private void Tree_PreviewKeyDown(object sender, KeyEventArgs e) {
            if(e.OriginalSource is TextBoxBase || e.OriginalSource is ShortcutBox) return;
            if(e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control) {
                MarkOnly(Rows.ToList());
                e.Handled = true;
                return;
            }
            byKey = true;
            tree.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => byKey = false));
        }

        private static bool IsInside(OptionsDialogTab.ITreeViewItem item, IList rows) {
            for(; item != null; item = item.ParentItem) {
                if(rows.Contains(item)) return true;
            }
            return false;
        }

        private bool Holds(OptionsDialogTab.ITreeViewItem parent, IList rows) {
            return !IsInside(parent, rows) && canHold(parent, rows);
        }

        private Rect HeaderOf(object row) {
            FrameworkElement container = ElementOf(row);
            return container == null ? Rect.Empty : AreaOf(FindChild<Border>(container) ?? container);
        }

        private static double IndentOf(OptionsDialogTab.ITreeViewItem item) {
            int level = 0;
            for(; item != null; item = item.ParentItem) level++;
            return 4 + level * 19;
        }

        private RowLanding Into(OptionsDialogTab.ITreeViewItem item) {
            Rect header = HeaderOf(item);
            bool open = item.IsExpanded && item.ChildrenList.Count > 0;
            return new RowLanding {
                Parent = item,
                Index = open ? 0 : item.ChildrenList.Count,
                IsBox = !open,
                Area = open ? new Rect(IndentOf(item), header.Bottom, 0, 0) : header
            };
        }

        public override RowLanding FindLanding(Point point, IList rows) {
            OptionsDialogTab.ITreeViewItem item = null, last = null;
            foreach(OptionsDialogTab.ITreeViewItem row in Rows) {
                Rect header = HeaderOf(row);
                if(header.IsEmpty) continue;
                last = row;
                if(point.Y >= header.Bottom) continue;
                item = row;
                break;
            }
            if(item == null) {
                // below the last row
                if(Holds(null, rows)) {
                    double y = last == null ? View.Top : HeaderOf(last).Bottom;
                    return new RowLanding { Index = tree.Items.Count, Area = new Rect(IndentOf(null), y, 0, 0) };
                }
                while(last != null && last.ParentItem != null && !Holds(last, rows)) {
                    if(Holds(last.ParentItem, rows)) return Beside(last, true);
                    last = last.ParentItem;
                }
                return last != null && Holds(last, rows) ? Into(last) : null;
            }
            for(; item != null; item = item.ParentItem) {
                bool inside = item.ChildrenList != null && Holds(item, rows), beside = Holds(item.ParentItem, rows);
                Rect header = HeaderOf(item);
                bool open = item.IsExpanded && item.ChildrenList != null && item.ChildrenList.Count > 0;
                double part = (point.Y - header.Top) / header.Height;
                if(inside && (!beside || part > 0.25 && (part < 0.75 || open))) return Into(item);
                if(!beside) continue;
                Rect whole = AreaOf(ElementOf(item));
                return Beside(item, point.Y > whole.Top + whole.Height / 2);
            }
            return null;
        }

        private RowLanding Beside(OptionsDialogTab.ITreeViewItem item, bool after) {
            Rect whole = AreaOf(ElementOf(item));
            return new RowLanding {
                Parent = item.ParentItem,
                Index = item.ParentList.IndexOf(item) + (after ? 1 : 0),
                Area = new Rect(IndentOf(item.ParentItem), after ? whole.Bottom : whole.Top, 0, 0)
            };
        }

        // opens a closed row after a moment.
        protected override void Hover(RowLanding landing) {
            OptionsDialogTab.ITreeViewItem parent = landing.IsBox ? landing.Parent as OptionsDialogTab.ITreeViewItem : null;
            if(parent != hovered) {
                hovered = parent;
                hoveredSince = DateTime.UtcNow;
            }
            else if(parent != null && !parent.IsExpanded && (DateTime.UtcNow - hoveredSince).TotalMilliseconds > 600) {
                parent.IsExpanded = true;
            }
        }
    }
}
