using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace XtremePlayer.Controls
{
    /// <summary>
    /// A virtualizing wrap panel with uniform tile dimensions for high-performance media grids.
    /// </summary>
    public class VirtualizingWrapPanel : VirtualizingPanel, IScrollInfo
    {
        public static readonly DependencyProperty ItemWidthProperty =
            DependencyProperty.Register(nameof(ItemWidth), typeof(double), typeof(VirtualizingWrapPanel),
                new FrameworkPropertyMetadata(172.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MinItemWidthProperty =
            DependencyProperty.Register(nameof(MinItemWidth), typeof(double), typeof(VirtualizingWrapPanel),
                new FrameworkPropertyMetadata(162.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MaxItemWidthProperty =
            DependencyProperty.Register(nameof(MaxItemWidth), typeof(double), typeof(VirtualizingWrapPanel),
                new FrameworkPropertyMetadata(212.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty StretchItemsProperty =
            DependencyProperty.Register(nameof(StretchItems), typeof(bool), typeof(VirtualizingWrapPanel),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty ItemHeightProperty =
            DependencyProperty.Register(nameof(ItemHeight), typeof(double), typeof(VirtualizingWrapPanel),
                new FrameworkPropertyMetadata(278.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double ItemWidth
        {
            get => (double)GetValue(ItemWidthProperty);
            set => SetValue(ItemWidthProperty, value);
        }

        public double MinItemWidth
        {
            get => (double)GetValue(MinItemWidthProperty);
            set => SetValue(MinItemWidthProperty, value);
        }

        public double MaxItemWidth
        {
            get => (double)GetValue(MaxItemWidthProperty);
            set => SetValue(MaxItemWidthProperty, value);
        }

        public bool StretchItems
        {
            get => (bool)GetValue(StretchItemsProperty);
            set => SetValue(StretchItemsProperty, value);
        }

        public double ItemHeight
        {
            get => (double)GetValue(ItemHeightProperty);
            set => SetValue(ItemHeightProperty, value);
        }

        private Size _extent = new(0, 0);
        private Size _viewport = new(0, 0);
        private Point _offset = new(0, 0);

        public bool CanVerticallyScroll { get; set; }
        public bool CanHorizontallyScroll { get; set; }
        public double ExtentWidth => _extent.Width;
        public double ExtentHeight => _extent.Height;
        public double ViewportWidth => _viewport.Width;
        public double ViewportHeight => _viewport.Height;
        public double HorizontalOffset => _offset.X;
        public double VerticalOffset => _offset.Y;
        public ScrollViewer? ScrollOwner { get; set; }

        private (int ItemsPerRow, double CellWidth) CalculateRowLayout(double availableWidth)
        {
            if (double.IsInfinity(availableWidth) || availableWidth <= 0)
                return (1, ItemWidth > 0 ? ItemWidth : 172.0);

            if (!StretchItems)
            {
                double fixedW = ItemWidth > 0 ? ItemWidth : 172.0;
                int fixedCols = Math.Max(1, (int)Math.Floor(availableWidth / fixedW));
                return (fixedCols, fixedW);
            }

            double minW = MinItemWidth > 0 ? MinItemWidth : (ItemWidth > 0 ? ItemWidth : 162.0);
            int cols = Math.Max(1, (int)Math.Floor(availableWidth / minW));
            double maxW = MaxItemWidth > 0 ? Math.Max(minW, MaxItemWidth) : double.PositiveInfinity;
            double cellW = Math.Min(maxW, availableWidth / cols);
            return (cols, cellW);
        }

        protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
        {
            if (args.Action == NotifyCollectionChangedAction.Reset)
            {
                _offset = new Point(0, 0);
            }
            base.OnItemsChanged(sender, args);
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var itemsControl = ItemsControl.GetItemsOwner(this);
            int itemCount = itemsControl?.Items.Count ?? 0;

            double availW = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
            double availH = double.IsInfinity(availableSize.Height) ? 600 : availableSize.Height;

            var (itemsPerRow, cellWidth) = CalculateRowLayout(availW);
            int totalRows = itemCount == 0 ? 0 : (int)Math.Ceiling((double)itemCount / itemsPerRow);

            var newExtent = new Size(itemsPerRow * cellWidth, totalRows * ItemHeight);
            var newViewport = new Size(availW, availH);

            double maxOffsetY = Math.Max(0, newExtent.Height - newViewport.Height);
            double clampedY = Math.Clamp(_offset.Y, 0, maxOffsetY);

            if (newExtent != _extent || newViewport != _viewport || Math.Abs(clampedY - _offset.Y) > 0.1)
            {
                _extent = newExtent;
                _viewport = newViewport;
                _offset = new Point(0, clampedY);
                ScrollOwner?.InvalidateScrollInfo();
            }

            // Touch InternalChildren before accessing ItemContainerGenerator
            UIElementCollection children = InternalChildren;
            IItemContainerGenerator? generator = ItemContainerGenerator;

            if (generator == null || itemCount == 0)
            {
                CleanUpItems(0, -1);
                return new Size(
                    double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
                    double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
            }

            int firstVisibleRow = Math.Max(0, (int)Math.Floor(_offset.Y / ItemHeight));
            int lastVisibleRow = Math.Min(totalRows - 1, (int)Math.Floor((_offset.Y + availH) / ItemHeight) + 1);

            int firstVisibleIndex = firstVisibleRow * itemsPerRow;
            int lastVisibleIndex = Math.Min(itemCount - 1, (lastVisibleRow + 1) * itemsPerRow - 1);

            CleanUpItems(firstVisibleIndex, lastVisibleIndex);

            var startPos = generator.GeneratorPositionFromIndex(firstVisibleIndex);
            int childIndex = startPos.Offset == 0 ? startPos.Index : startPos.Index + 1;

            var itemSize = new Size(cellWidth, ItemHeight);
            using (generator.StartAt(startPos, GeneratorDirection.Forward, true))
            {
                for (int itemIndex = firstVisibleIndex; itemIndex <= lastVisibleIndex; itemIndex++, childIndex++)
                {
                    if (generator.GenerateNext(out bool newlyRealized) is not UIElement child)
                        continue;

                    if (newlyRealized)
                    {
                        if (childIndex >= children.Count)
                            AddInternalChild(child);
                        else
                            InsertInternalChild(childIndex, child);

                        generator.PrepareItemContainer(child);
                    }

                    child.Measure(itemSize);
                }
            }

            return new Size(
                double.IsInfinity(availableSize.Width) ? _extent.Width : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? _extent.Height : availableSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            IItemContainerGenerator? generator = ItemContainerGenerator;
            if (generator == null) return finalSize;

            var (itemsPerRow, cellWidth) = CalculateRowLayout(finalSize.Width);

            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                int index = generator.IndexFromGeneratorPosition(new GeneratorPosition(i, 0));
                if (index < 0) continue;

                int row = index / itemsPerRow;
                int col = index % itemsPerRow;
                double x = col * cellWidth;
                double y = row * ItemHeight - _offset.Y;

                child.Arrange(new Rect(x, y, cellWidth, ItemHeight));
            }

            return finalSize;
        }

        private void CleanUpItems(int minDesiredGenerated, int maxDesiredGenerated)
        {
            UIElementCollection children = InternalChildren;
            IItemContainerGenerator? generator = ItemContainerGenerator;
            if (generator == null) return;

            for (int i = children.Count - 1; i >= 0; i--)
            {
                var childGenPos = new GeneratorPosition(i, 0);
                int itemIndex = generator.IndexFromGeneratorPosition(childGenPos);

                if (itemIndex < minDesiredGenerated || itemIndex > maxDesiredGenerated)
                {
                    if (itemIndex >= 0)
                        generator.Remove(childGenPos, 1);
                    RemoveInternalChildRange(i, 1);
                }
            }
        }

        public void LineUp() => SetVerticalOffset(_offset.Y - 48);
        public void LineDown() => SetVerticalOffset(_offset.Y + 48);
        public void LineLeft() { }
        public void LineRight() { }
        public void PageUp() => SetVerticalOffset(_offset.Y - _viewport.Height);
        public void PageDown() => SetVerticalOffset(_offset.Y + _viewport.Height);
        public void PageLeft() { }
        public void PageRight() { }
        public void MouseWheelUp() => SetVerticalOffset(_offset.Y - 96);
        public void MouseWheelDown() => SetVerticalOffset(_offset.Y + 96);
        public void MouseWheelLeft() { }
        public void MouseWheelRight() { }
        public void SetHorizontalOffset(double offset) { }

        public void SetVerticalOffset(double offset)
        {
            double maxOffset = Math.Max(0, _extent.Height - _viewport.Height);
            double clamped = Math.Clamp(offset, 0, maxOffset);
            if (Math.Abs(clamped - _offset.Y) > 0.1)
            {
                _offset.Y = clamped;
                InvalidateMeasure();
                ScrollOwner?.InvalidateScrollInfo();
            }
        }

        public Rect MakeVisible(Visual visual, Rect rectangle)
        {
            if (visual is UIElement el)
            {
                int index = ItemsControl.GetItemsOwner(this)?.ItemContainerGenerator.IndexFromContainer(el) ?? -1;
                if (index >= 0)
                {
                    var (itemsPerRow, _) = CalculateRowLayout(_viewport.Width);
                    int row = index / itemsPerRow;
                    double top = row * ItemHeight;
                    double bottom = top + ItemHeight;
                    if (top < _offset.Y)
                        SetVerticalOffset(top);
                    else if (bottom > _offset.Y + _viewport.Height)
                        SetVerticalOffset(bottom - _viewport.Height);
                }
            }
            return rectangle;
        }
    }
}
