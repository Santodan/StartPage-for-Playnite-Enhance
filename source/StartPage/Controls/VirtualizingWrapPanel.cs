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
    // have one width (the shelf's card width); every row is as high as its highest card. Not for grouped shelves.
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
            var count = owner?.Items.Count ?? 0;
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
            int first = 0, last = 0;
            // Another pass when the end of the list turned out to be different.
            for (var pass = 0; pass < 3; pass++)
            {
                var fit = Math.Max(1, (int)Math.Floor((width + .5) / Math.Max(1, itemWidth)));
                if (fit != columns) { columns = fit; heights.Clear(); }
                var rows = (count + columns - 1) / columns;
                PlaceRows(rows);
                offset = Math.Max(0, Math.Min(offset, tops[rows] - height));
                var cache = height / 2;
                var row = RowAt(Math.Max(0, offset - cache)); first = row * columns; last = first - 1;
                for (var bottom = tops[row]; row < rows && bottom < offset + height + cache; row++)
                {
                    last = Math.Min(count, (row + 1) * columns) - 1;
                    Realize(row * columns, last);
                    bottom += heights[row];
                }
                MostRealized = Math.Max(MostRealized, children.Count);
                PlaceRows(rows);
                if (offset <= Math.Max(0, tops[rows] - height) + .5) break;
            }
            Release(first, last);
            UpdateScroll(new Size(width, tops[tops.Length - 1]), new Size(width, height));
            return new Size(double.IsInfinity(available.Width) ? columns * itemWidth : width, Math.Min(height, extent.Height));
        }

        protected override Size ArrangeOverride(Size final)
        {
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

        // Builds and measures the items of one row.
        private void Realize(int first, int last)
        {
            var generator = ItemContainerGenerator;
            var start = generator.GeneratorPositionFromIndex(first);
            var place = start.Offset == 0 ? start.Index : start.Index + 1;
            double height = 0; var settled = true;
            using (generator.StartAt(start, GeneratorDirection.Forward, true))
                for (var item = first; item <= last; item++, place++)
                {
                    if (!(generator.GenerateNext(out var isNew) is UIElement child)) break;
                    if (isNew)
                    {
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
                ItemContainerGenerator.Remove(position, 1); RemoveInternalChildRange(index, 1);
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
            offset = value; ScrollOwner?.InvalidateScrollInfo(); InvalidateMeasure();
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
