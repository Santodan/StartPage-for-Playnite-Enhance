using System;
using System.Collections.Specialized;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LandingPage.Controls
{
    // Step 25.16 (owner report: Playnite crashed with more than 800 games in a shelf): a cover grid used to build every game,
    // and Playnite is a 32-bit program, so its memory ran out. This panel only builds the rows near the visible part. Items
    // have one width (the shelf's card width); every row is as high as its highest card.
    // Step 26.2: in a grouped shelf every group has a panel of its own inside the scrolling list. Such a panel is as high as all
    // its rows, does not scroll itself, and builds the rows near the visible part of the list.
    public sealed class VirtualizingWrapPanel : VirtualizingPanel, IScrollInfo
    {
        private const double WheelStep = 48, MinimumGuess = 60;
        private readonly Dictionary<int, double> heights = new Dictionary<int, double>();
        private double[] tops = { 0 };
        private double itemWidth, rowHeight, offset;
        private int columns = 1, itemCount;
        private Size extent, viewport;

        // Covers built right now (tests and diagnostics).
        internal int RealizedCount => InternalChildren.Count;
        internal int Columns => columns;
        internal int MostRealized { get; private set; }

        protected override Size MeasureOverride(Size available)
        {
            var children = InternalChildren; // creates the generator
            var owner = ItemsControl.GetItemsOwner(this);
            // The items of this panel: all of them, or those of its group.
            var count = (ItemContainerGenerator as ItemContainerGenerator)?.Items.Count ?? 0;
            var grouped = IsInGroup;
            var width = double.IsInfinity(available.Width) ? SystemParameters.PrimaryScreenWidth : available.Width;
            var height = double.IsInfinity(available.Height) ? SystemParameters.PrimaryScreenHeight : available.Height;
            if (count != itemCount) { heights.Clear(); itemCount = count; }
            if (count == 0 || ItemContainerGenerator == null)
            {
                if (children.Count > 0) Release(0, -1);
                tops = new double[] { 0 }; offset = 0; UpdateScroll(new Size(width, 0), new Size(width, height));
                return new Size(0, 0);
            }
            // The column width comes from the shelf options, never from a card: until its bindings are ready a card has the size
            // of its text or of the placeholder picture, and columns that follow it build other new cards without an end.
            var card = CardSize(owner);
            if (Math.Abs(card.Width - itemWidth) > .5) { itemWidth = card.Width; rowHeight = card.Height; heights.Clear(); }
            if (grouped) return MeasureGroup(count, width);
            int first = 0, last = 0;
            StartBuilding();
            // Another pass when the end of the list turned out to be different.
            for (var pass = 0; pass < 3; pass++)
            {
                var fit = Math.Max(1, (int)Math.Floor((width + .5) / Math.Max(1, itemWidth)));
                if (fit != columns) { columns = fit; heights.Clear(); }
                var rows = (count + columns - 1) / columns;
                PlaceRows(rows);
                offset = Math.Max(0, Math.Min(offset, tops[rows] - height));
                var top = RowAt(offset); var before = tops[top];
                BuildNear(rows, count, offset, offset + height, height / 2, out var firstRow, out var lastRow);
                first = firstRow * columns; last = Math.Min(count, (lastRow + 1) * columns) - 1;
                MostRealized = Math.Max(MostRealized, children.Count);
                PlaceRows(rows);
                // Rows above that turn out higher or lower than expected do not move what is in sight.
                offset = Math.Max(0, offset + tops[top] - before);
                if (offset <= Math.Max(0, tops[rows] - height) + .5) break;
            }
            Release(first, last);
            BuildRest();
            UpdateScroll(new Size(width, tops[tops.Length - 1]), new Size(width, height));
            return new Size(double.IsInfinity(available.Width) ? columns * itemWidth : width, Math.Min(height, extent.Height));
        }

        // ---- Step 26.2: a group in a scrolling list ----
        private ScrollViewer list; private int builtFirst, builtLast = -1; private bool checking;
        private bool IsInGroup => (TemplatedParent as FrameworkElement)?.TemplatedParent is GroupItem;

        private Size MeasureGroup(int count, double width)
        {
            Follow();
            var fit = Math.Max(1, (int)Math.Floor((width + .5) / Math.Max(1, itemWidth)));
            if (fit != columns) { columns = fit; heights.Clear(); }
            var rows = (count + columns - 1) / columns;
            offset = 0; PlaceRows(rows);
            StartBuilding();
            builtFirst = 0; builtLast = -1;
            // Without a place in the list yet nothing is built; the check after the layout brings the visible rows.
            if (RowsNear(.5, out _, out var bottom))
            {
                var cache = list.ViewportHeight * .5; bottom -= cache;
                BuildNear(rows, count, bottom - list.ViewportHeight, bottom, cache, out builtFirst, out builtLast);
                MostRealized = Math.Max(MostRealized, InternalChildren.Count);
                PlaceRows(rows);
            }
            Release(builtFirst * columns, Math.Min(count, (builtLast + 1) * columns) - 1);
            BuildRest();
            // As wide as its cards, so small groups still stand beside each other.
            return new Size(Math.Min(count, columns) * itemWidth, tops[rows]);
        }

        // The first row near the visible part of the list and where that part ends; false when this group is not near it.
        private bool RowsNear(double extra, out int row, out double bottom)
        {
            row = 0; bottom = 0;
            if (list == null || !IsLoaded || tops.Length < 2 || list.ViewportHeight <= 0 || !list.IsAncestorOf(this)) return false;
            var top = -TransformToAncestor(list).Transform(new Point()).Y; var room = list.ViewportHeight * extra;
            bottom = top + list.ViewportHeight + room; top -= room;
            if (bottom <= 0 || top >= tops[tops.Length - 1]) return false;
            row = RowAt(Math.Max(0, top));
            return true;
        }

        private void Follow()
        {
            if (list != null) return;
            DependencyObject parent = this;
            while (parent != null && !(parent is ScrollViewer)) parent = VisualTreeHelper.GetParent(parent);
            list = parent as ScrollViewer; if (list == null) return;
            list.ScrollChanged += ListScrolled; Unloaded += Leave; Loaded += Return;
        }
        private void Leave(object sender, RoutedEventArgs args) { if (list != null) list.ScrollChanged -= ListScrolled; list = null; Unloaded -= Leave; Loaded -= Return; Loaded += Return; }
        private void Return(object sender, RoutedEventArgs args) { Loaded -= Return; if (list == null) InvalidateMeasure(); else CheckSoon(); }
        private void ListScrolled(object sender, ScrollChangedEventArgs args)
        {
            if (!ReferenceEquals(args.OriginalSource, list)) return;
            if (args.VerticalChange != 0) scrolled = Environment.TickCount;
            CheckRows();
        }

        private void CheckSoon()
        {
            if (checking) return;
            checking = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() => { checking = false; CheckRows(); }));
        }

        // Builds again only when rows close to the visible part are missing, or when the whole group went out of sight.
        private void CheckRows()
        {
            if (list == null || !IsLoaded) return;
            if (RowsNear(.25, out var row, out var bottom))
            {
                var last = row; while (last + 2 < tops.Length && tops[last + 1] < bottom) last++;
                if (row < builtFirst || last > builtLast) InvalidateMeasure();
            }
            else if (builtLast >= builtFirst && !RowsNear(.5, out _, out _)) InvalidateMeasure();
        }

        protected override Size ArrangeOverride(Size final)
        {
            if (list != null) CheckSoon();
            for (var index = 0; index < InternalChildren.Count; index++)
            {
                var item = ItemContainerGenerator.IndexFromGeneratorPosition(new GeneratorPosition(index, 0));
                if (item < 0) continue;
                var row = Math.Min(item / columns, tops.Length - 2);
                InternalChildren[index].Arrange(new Rect(item % columns * itemWidth, tops[row] - offset, itemWidth, Math.Max(0, tops[row + 1] - tops[row])));
            }
            return final;
        }

        // Rows that were never built get the usual height.
        private void PlaceRows(int rows)
        {
            if (tops.Length != rows + 1) tops = new double[rows + 1];
            for (var row = 0; row < rows; row++) tops[row + 1] = tops[row] + (heights.TryGetValue(row, out var height) ? height : rowHeight);
        }

        private int RowAt(double y)
        {
            var row = Array.BinarySearch(tops, y); if (row < 0) row = ~row - 1;
            return Math.Max(0, Math.Min(tops.Length - 2, row));
        }

        // ---- Step 26.2 (owner report: scrolling a cover grid stutters) ----
        // A row of cards with their info takes a few hundred milliseconds. While the grid scrolls, cards are built for a few
        // milliseconds at a time, those in sight first; the rows just outside are always built in the time left over.
        // Most of a new card's time goes to connecting its bindings, so the cards that leave are used again for those that arrive.
        internal static double StepMs = 8; internal static int StepCards = 2; internal static bool Reuse = true;
        private readonly System.Diagnostics.Stopwatch step = new System.Diagnostics.Stopwatch();
        private int scrolled = Environment.TickCount - 100000, builtNow; private bool missing, continuing;
        private bool Scrolling => unchecked(Environment.TickCount - scrolled) < 1000;

        private void StartBuilding() { step.Restart(); builtNow = 0; missing = false; }
        private void BuildRest()
        {
            if (!missing || continuing) return;
            continuing = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => { continuing = false; InvalidateMeasure(); }));
        }

        private void BuildNear(int rows, int count, double viewTop, double viewBottom, double cache, out int firstRow, out int lastRow)
        {
            void Row(int row, bool all, int most) => Realize(row * columns, Math.Min(count, (row + 1) * columns) - 1, all, most);
            // First give back what is out of range, to use it for the new cards.
            Release(RowAt(Math.Max(0, viewTop - cache)) * columns, Math.Min(count, (RowAt(Math.Max(0, viewBottom + cache)) + 1) * columns) - 1);
            var top = viewTop >= tops[rows] ? rows : RowAt(Math.Max(0, viewTop)); var next = top; var y = tops[top]; var atOnce = !Scrolling;
            for (; next < rows && y < viewBottom; next++) { Row(next, atOnce, StepCards * 2); y += heights[next]; }
            for (; next < rows && y < viewBottom + cache; next++) { Row(next, false, StepCards); y += heights[next]; }
            firstRow = Math.Min(top, RowAt(Math.Max(0, viewTop - cache))); lastRow = next - 1;
            for (var row = top - 1; row >= firstRow; row--) Row(row, false, StepCards);
        }

        // Builds and measures the items of one row; without `all` it stops when the time of this step is over.
        private void Realize(int first, int last, bool all, int most)
        {
            var generator = ItemContainerGenerator;
            var start = generator.GeneratorPositionFromIndex(first);
            var place = start.Offset == 0 ? start.Index : start.Index + 1;
            double height = 0; var settled = true;
            using (generator.StartAt(start, GeneratorDirection.Forward, true))
                for (var item = first; item <= last; item++, place++)
                {
                    if (!all && builtNow > 0 && (builtNow >= most || step.Elapsed.TotalMilliseconds >= StepMs) && generator.GeneratorPositionFromIndex(item).Offset != 0) { missing = true; settled = false; break; }
                    if (!(generator.GenerateNext(out var isNew) is UIElement child)) break;
                    if (isNew || !ReferenceEquals(VisualTreeHelper.GetParent(child), this))
                    {
                        builtNow++;
                        if (place >= InternalChildren.Count) AddInternalChild(child); else InsertInternalChild(place, child);
                        generator.PrepareItemContainer(child);
                    }
                    child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    if (IsReady(child)) height = Math.Max(height, child.DesiredSize.Height); else settled = false;
                }
            // A row with cards that are still filling in keeps its height, or counts as a usual row; it is measured again later.
            if (settled && height > rowHeight) rowHeight = height;
            heights[first / columns] = settled && height > 0 ? height : Math.Max(height, heights.TryGetValue(first / columns, out var known) ? known : rowHeight);
        }

        // A card (ShelfGridTemplate in the item style GameListItem) is as wide as the shelf option, with the spacing around it.
        // The height is the picture's, the least a card can have.
        private static Size CardSize(ItemsControl owner)
        {
            if (!((owner?.DataContext as ViewModels.ShelveViewModel)?.ShelveProperties is Models.ShelveProperties shelf)) return new Size(MinimumGuess, MinimumGuess);
            var height = shelf.UseCustomAspectRatio && shelf.CoverAspectRatio > 0 ? shelf.CardWidth / shelf.CoverAspectRatio : shelf.CardWidth * 1.4;
            return new Size(Math.Max(1, shelf.CardWidth + 2 * shelf.GameSpacing), Math.Max(MinimumGuess, height + 2 * shelf.GameSpacing));
        }

        // The root of the card template has its width, and was measured with it.
        private static bool IsReady(DependencyObject card)
        {
            while (card != null && !(card is ContentPresenter)) card = VisualTreeHelper.GetChildrenCount(card) > 0 ? VisualTreeHelper.GetChild(card, 0) : null;
            return card != null && VisualTreeHelper.GetChildrenCount(card) > 0 && VisualTreeHelper.GetChild(card, 0) is FrameworkElement root && !double.IsNaN(root.Width) && root.IsMeasureValid;
        }

        // Gives back the items outside this range, except the one with the keyboard focus.
        private void Release(int first, int last)
        {
            for (var index = InternalChildren.Count - 1; index >= 0; index--)
            {
                var position = new GeneratorPosition(index, 0);
                var item = ItemContainerGenerator.IndexFromGeneratorPosition(position);
                if ((item >= first && item <= last) || InternalChildren[index].IsKeyboardFocusWithin) continue;
                // The card under the mouse keeps its hover state to itself and is not used again.
                var card = InternalChildren[index];
                if (Reuse && !card.IsMouseOver && !ShelfHover.GetIsHovered(card)) ((IRecyclingItemContainerGenerator)ItemContainerGenerator).Recycle(position, 1);
                else ItemContainerGenerator.Remove(position, 1);
                RemoveInternalChildRange(index, 1);
            }
        }

        protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
        {
            base.OnItemsChanged(sender, args);
            switch (args.Action)
            {
                case NotifyCollectionChangedAction.Remove: case NotifyCollectionChangedAction.Replace: DropRange(args.Position, args.ItemUICount); break;
                case NotifyCollectionChangedAction.Move: DropRange(args.OldPosition, args.ItemUICount); break;
            }
            heights.Clear(); InvalidateMeasure();
        }

        private void DropRange(GeneratorPosition position, int count)
        {
            var index = position.Offset > 0 ? position.Index + 1 : position.Index;
            if (count > 0 && index >= 0 && index < InternalChildren.Count) RemoveInternalChildRange(index, Math.Min(count, InternalChildren.Count - index));
        }

        protected override void BringIndexIntoView(int index)
        {
            if (index < 0 || index >= itemCount || tops.Length < 2) return;
            var row = Math.Min(index / columns, tops.Length - 2);
            if (tops[row] < offset) SetVerticalOffset(tops[row]);
            else if (tops[row + 1] > offset + viewport.Height) SetVerticalOffset(tops[row + 1] - viewport.Height);
            UpdateLayout();
        }

        // ---- IScrollInfo ----
        private void UpdateScroll(Size newExtent, Size newViewport)
        {
            if (extent == newExtent && viewport == newViewport) return;
            extent = newExtent; viewport = newViewport; ScrollOwner?.InvalidateScrollInfo();
        }
        public bool CanVerticallyScroll { get; set; }
        public bool CanHorizontallyScroll { get; set; }
        public double ExtentWidth => extent.Width;
        public double ExtentHeight => extent.Height;
        public double ViewportWidth => viewport.Width;
        public double ViewportHeight => viewport.Height;
        public double HorizontalOffset => 0;
        public double VerticalOffset => offset;
        public ScrollViewer ScrollOwner { get; set; }
        public void SetHorizontalOffset(double value) { }
        public void SetVerticalOffset(double value)
        {
            value = Math.Max(0, Math.Min(double.IsNaN(value) ? 0 : value, extent.Height - viewport.Height));
            if (Math.Abs(value - offset) < .01) return;
            offset = value; scrolled = Environment.TickCount; ScrollOwner?.InvalidateScrollInfo(); InvalidateMeasure();
        }
        public void LineUp() => SetVerticalOffset(offset - 16);
        public void LineDown() => SetVerticalOffset(offset + 16);
        public void LineLeft() { }
        public void LineRight() { }
        public void PageUp() => SetVerticalOffset(offset - viewport.Height);
        public void PageDown() => SetVerticalOffset(offset + viewport.Height);
        public void PageLeft() { }
        public void PageRight() { }
        public void MouseWheelUp() => SetVerticalOffset(offset - WheelStep);
        public void MouseWheelDown() => SetVerticalOffset(offset + WheelStep);
        public void MouseWheelLeft() { }
        public void MouseWheelRight() { }
        public Rect MakeVisible(Visual visual, Rect rectangle)
        {
            if (visual == null || rectangle.IsEmpty || !IsAncestorOf(visual)) return Rect.Empty;
            var area = visual.TransformToAncestor(this).TransformBounds(rectangle);
            if (area.Top < 0) SetVerticalOffset(offset + area.Top);
            else if (area.Bottom > viewport.Height) SetVerticalOffset(offset + Math.Min(area.Top, area.Bottom - viewport.Height));
            return area;
        }
    }
}
