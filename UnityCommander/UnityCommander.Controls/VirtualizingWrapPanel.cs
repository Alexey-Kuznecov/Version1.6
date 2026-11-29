
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace UnityCommander.Controls;

public sealed class VirtualizingWrapPanel : VirtualizingPanel, IScrollInfo
{
    public static readonly DependencyProperty ItemWidthProperty =
        DependencyProperty.Register(
            nameof(ItemWidth),
            typeof(double),
            typeof(VirtualizingWrapPanel),
            new FrameworkPropertyMetadata(
                122.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemHeightProperty =
        DependencyProperty.Register(
            nameof(ItemHeight),
            typeof(double),
            typeof(VirtualizingWrapPanel),
            new FrameworkPropertyMetadata(
                132.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty HorizontalSpacingProperty =
        DependencyProperty.Register(
            nameof(HorizontalSpacing),
            typeof(double),
            typeof(VirtualizingWrapPanel),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty VerticalSpacingProperty =
        DependencyProperty.Register(
            nameof(VerticalSpacing),
            typeof(double),
            typeof(VirtualizingWrapPanel),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty CacheRowsProperty =
        DependencyProperty.Register(
            nameof(CacheRows),
            typeof(int),
            typeof(VirtualizingWrapPanel),
            new FrameworkPropertyMetadata(
                2,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double ItemWidth
    {
        get => (double)GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }

    public double ItemHeight
    {
        get => (double)GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public double HorizontalSpacing
    {
        get => (double)GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    public double VerticalSpacing
    {
        get => (double)GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    public int CacheRows
    {
        get => (int)GetValue(CacheRowsProperty);
        set => SetValue(CacheRowsProperty, value);
    }

    private int _columns = 1;
    private int _itemCount;
    private int _firstVisibleIndex;
    private int _lastVisibleIndex = -1;

    private double _extentWidth;
    private double _extentHeight;
    private double _viewportWidth;
    private double _viewportHeight;
    private double _horizontalOffset;
    private double _verticalOffset;

    public bool CanHorizontallyScroll { get; set; }

    public bool CanVerticallyScroll { get; set; } = true;

    public double ExtentWidth => _extentWidth;

    public double ExtentHeight => _extentHeight;

    public double ViewportWidth => _viewportWidth;

    public double ViewportHeight => _viewportHeight;

    public double HorizontalOffset => _horizontalOffset;

    public double VerticalOffset => _verticalOffset;

    public int FirstVisibleIndex { get; private set; } = -1;

    public int LastVisibleIndex { get; private set; } = -1;

    public event Action<int, int> VisibleRangeChanged;

    private int _reportedFirstVisibleIndex = -1;
    private int _reportedLastVisibleIndex = -1;

    public ScrollViewer ScrollOwner { get; set; }

    private void NotifyVisibleRangeChanged()
    {
        if (_reportedFirstVisibleIndex == FirstVisibleIndex &&
            _reportedLastVisibleIndex == LastVisibleIndex)
        {
            return;
        }

        _reportedFirstVisibleIndex = FirstVisibleIndex;
        _reportedLastVisibleIndex = LastVisibleIndex;

        VisibleRangeChanged?.Invoke(
            FirstVisibleIndex,
            LastVisibleIndex + 1);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var owner = ItemsControl.GetItemsOwner(this);

        if (owner == null)
            return availableSize;

        _itemCount = owner.Items.Count;

        var width = double.IsInfinity(availableSize.Width)
            ? Math.Max(ItemWidth, ScrollOwner?.ViewportWidth ?? ItemWidth)
            : availableSize.Width;

        var height = double.IsInfinity(availableSize.Height)
            ? ScrollOwner?.ViewportHeight ?? 0
            : availableSize.Height;

        width = Math.Max(0, width);
        height = Math.Max(0, height);

        _columns = Math.Max(
            1,
            (int)Math.Floor(
                (width + HorizontalSpacing) /
                Math.Max(1, ItemWidth + HorizontalSpacing)));

        Debug.WriteLine(
           $"[VWP] Measure | " +
           $"AvailableWidth={availableSize.Width:F2} | " +
           $"Width={width:F2} | " +
           $"Columns={_columns} | " +
           $"ScrollBar={ScrollOwner?.ComputedVerticalScrollBarVisibility} | " +
           $"ScrollBarSetting={ScrollOwner?.VerticalScrollBarVisibility} | " +
           $"ScrollViewerWidth={ScrollOwner?.ActualWidth:F2} | " +
           $"ViewportWidth={ScrollOwner?.ViewportWidth:F2}");

        var rowHeight = ItemHeight + VerticalSpacing;

        var rowCount = _itemCount == 0
            ? 0
            : (int)Math.Ceiling((double)_itemCount / _columns);

        var extentHeight = rowCount == 0
            ? 0
            : rowCount * rowHeight - VerticalSpacing;

        UpdateScrollInfo(
            width,
            extentHeight,
            width,
            height);

        // Точный диапазон строк, попадающих в viewport.
        var firstVisibleRow = rowHeight > 0
            ? (int)Math.Floor(_verticalOffset / rowHeight)
            : 0;

        var lastVisibleRow = rowHeight > 0
            ? (int)Math.Ceiling(
                (_verticalOffset + height) / rowHeight) - 1
            : -1;

        if (rowCount == 0 || height <= 0)
        {
            FirstVisibleIndex = -1;
            LastVisibleIndex = -1;
        }
        else
        {
            firstVisibleRow = Math.Clamp(firstVisibleRow, 0, rowCount - 1);
            lastVisibleRow = Math.Clamp(lastVisibleRow, 0, rowCount - 1);

            FirstVisibleIndex = firstVisibleRow * _columns;

            LastVisibleIndex = lastVisibleRow < firstVisibleRow
                ? -1
                : Math.Min(
                    _itemCount - 1,
                    (lastVisibleRow + 1) * _columns - 1);

            NotifyVisibleRangeChanged();
        }

        // Диапазон реализации элементов с учетом CacheRows.
        var firstRow = Math.Max(0, firstVisibleRow - CacheRows);
        var lastRow = Math.Min(
            rowCount - 1,
            lastVisibleRow + CacheRows);

        _firstVisibleIndex = rowCount == 0
            ? -1
            : firstRow * _columns;

        _lastVisibleIndex = rowCount == 0 || lastRow < firstRow
            ? -1
            : Math.Min(
                _itemCount - 1,
                (lastRow + 1) * _columns - 1);

        CleanupItems(_firstVisibleIndex, _lastVisibleIndex);

        if (_lastVisibleIndex >= _firstVisibleIndex)
        {
            RealizeItems(
                _firstVisibleIndex,
                _lastVisibleIndex);
        }

        return new Size(width, height);
    }

    private void RealizeItems(int firstIndex, int lastIndex)
    {
        var generator = ItemContainerGenerator;

        if (generator == null || firstIndex > lastIndex)
            return;

        var position = generator.GeneratorPositionFromIndex(firstIndex);

        var childIndex = position.Offset == 0
            ? position.Index
            : position.Index + 1;

        using (generator.StartAt(
            position,
            GeneratorDirection.Forward,
            true))
        {
            for (var itemIndex = firstIndex;
                 itemIndex <= lastIndex;
                 itemIndex++, childIndex++)
            {
                var generated = generator.GenerateNext(
                    out var newlyRealized);

                if (generated is not UIElement child)
                {
                    continue;
                }

                if (newlyRealized)
                {
                    childIndex = Math.Clamp(
                        childIndex,
                        0,
                        InternalChildren.Count);

                    InsertInternalChild(childIndex, child);
                    generator.PrepareItemContainer(child);
                }

                child.Measure(new Size(ItemWidth, ItemHeight));
            }
        }
    }

    private void CleanupItems(int firstIndex, int lastIndex)
    {
        var generator = ItemContainerGenerator;

        for (var childIndex = InternalChildren.Count - 1;
             childIndex >= 0;
             childIndex--)
        {
            var position = new GeneratorPosition(childIndex, 0);

            var itemIndex =
                generator.IndexFromGeneratorPosition(position);

            if (itemIndex >= firstIndex &&
                itemIndex <= lastIndex)
            {
                continue;
            }

            if (itemIndex >= 0)
            {
                generator.Remove(position, 1);
            }

            RemoveInternalChildRange(childIndex, 1);
        }
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var rowWidth = ItemWidth + HorizontalSpacing;
        var rowHeight = ItemHeight + VerticalSpacing;

        for (var childIndex = 0;
             childIndex < InternalChildren.Count;
             childIndex++)
        {
            var position = new GeneratorPosition(childIndex, 0);

            var itemIndex =
                ItemContainerGenerator.IndexFromGeneratorPosition(
                    position);

            if (itemIndex < 0 || itemIndex >= _itemCount)
                continue;

            var row = itemIndex / _columns;
            var column = itemIndex % _columns;

            var x = column * rowWidth;
            var y = row * rowHeight - _verticalOffset;

            InternalChildren[childIndex].Arrange(
                new Rect(x, y, ItemWidth, ItemHeight));
        }

        return finalSize;
    }

    private void UpdateScrollInfo(
        double extentWidth,
        double extentHeight,
        double viewportWidth,
        double viewportHeight)
    {
        var changed =
            !AreClose(_extentWidth, extentWidth) ||
            !AreClose(_extentHeight, extentHeight) ||
            !AreClose(_viewportWidth, viewportWidth) ||
            !AreClose(_viewportHeight, viewportHeight);

        _extentWidth = extentWidth;
        _extentHeight = extentHeight;
        _viewportWidth = viewportWidth;
        _viewportHeight = viewportHeight;

        var maxOffset = Math.Max(
            0,
            _extentHeight - _viewportHeight);

        _verticalOffset = Math.Clamp(
            _verticalOffset,
            0,
            maxOffset);

        if (changed)
            ScrollOwner?.InvalidateScrollInfo();
    }

    private static bool AreClose(double first, double second)
    {
        return Math.Abs(first - second) < 0.1;
    }

    public void SetHorizontalOffset(double offset)
    {
        if (!AreClose(_horizontalOffset, 0))
        {
            _horizontalOffset = 0;
            InvalidateMeasure();
        }
    }

    public void SetVerticalOffset(double offset)
    {
        var maxOffset = Math.Max(
            0,
            _extentHeight - _viewportHeight);

        offset = Math.Clamp(offset, 0, maxOffset);

        if (AreClose(_verticalOffset, offset))
            return;

        _verticalOffset = offset;

        InvalidateMeasure();
        InvalidateArrange();

        ScrollOwner?.InvalidateScrollInfo();
    }

    public void LineUp() =>
        SetVerticalOffset(_verticalOffset - 16);

    public void LineDown() =>
        SetVerticalOffset(_verticalOffset + 16);

    public void LineLeft() { }

    public void LineRight() { }

    public void PageUp() =>
        SetVerticalOffset(_verticalOffset - _viewportHeight);

    public void PageDown() =>
        SetVerticalOffset(_verticalOffset + _viewportHeight);

    public void PageLeft() { }

    public void PageRight() { }

    public void MouseWheelUp() =>
        SetVerticalOffset(_verticalOffset - 48);

    public void MouseWheelDown() =>
        SetVerticalOffset(_verticalOffset + 48);

    public void MouseWheelLeft() { }

    public void MouseWheelRight() { }

    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        var child = visual as UIElement;

        while (child != null &&
               !ReferenceEquals(child, this) &&
               !InternalChildren.Contains(child))
        {
            child = VisualTreeHelper.GetParent(child) as UIElement;
        }

        if (child == null || ReferenceEquals(child, this))
            return Rect.Empty;

        var childIndex = InternalChildren.IndexOf(child);

        if (childIndex < 0)
            return Rect.Empty;

        var position = new GeneratorPosition(childIndex, 0);

        var index = ItemContainerGenerator.IndexFromGeneratorPosition(position);

        if (index < 0)
            return Rect.Empty;

        BringIndexIntoView(index);

        return rectangle;
    }

    protected override void BringIndexIntoView(int index)
    {
        if (index < 0 || index >= _itemCount)
            return;

        var row = index / _columns;
        var top = row * (ItemHeight + VerticalSpacing);
        var bottom = top + ItemHeight;

        if (top < _verticalOffset)
        {
            SetVerticalOffset(top);
        }
        else if (bottom > _verticalOffset + _viewportHeight)
        {
            SetVerticalOffset(bottom - _viewportHeight);
        }
    }

    protected override void OnItemsChanged(
        object sender,
        ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);

        InvalidateMeasure();
        ScrollOwner?.InvalidateScrollInfo();
    }
}
