using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Store;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// Thumbnail grid. Thumbnails come from <see cref="IImageStore{TImage}"/>; this view model mirrors the store's
/// slots and the viewport's selection, groups the items into rows for the virtualized view, and tells the
/// store which thumbnails are on screen (decision 30).
/// </summary>
public sealed partial class ThumbnailGridViewModel : ObservableObject, IDisposable
{
    /// <summary>A cell's size including its margin: 180x200 plus 6 on every side (see ThumbnailGridView.axaml).</summary>
    public const double CellWidth = 192;

    /// <inheritdoc cref="CellWidth"/>
    public const double CellHeight = 212;

    /// <summary>The margin around the whole grid (ThumbnailGridView.axaml).</summary>
    public const double GridMargin = 8;

    private readonly IImageStore<Bitmap> _store;
    private readonly ILayoutModeService _layoutMode;
    private readonly IViewportModeService _viewport;

    private ThumbnailItemViewModel? _currentItem;
    private Size _viewportSize;
    private Vector _offset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<ThumbnailItemViewModel> _items = [];

    [ObservableProperty]
    private IReadOnlyList<ThumbnailRowViewModel> _rows = [];

    [ObservableProperty]
    private string _emptyMessage = "Enter a folder path to see its images.";

    /// <summary>The direction cells run within a row: across in the vertical layout, down in the horizontal one.</summary>
    [ObservableProperty]
    private Orientation _itemsFlow;

    /// <summary>The direction rows are stacked: the scrolling direction, across <see cref="ItemsFlow"/>.</summary>
    [ObservableProperty]
    private Orientation _rowsFlow;

    [ObservableProperty]
    private ScrollBarVisibility _horizontalScrollBarVisibility;

    [ObservableProperty]
    private ScrollBarVisibility _verticalScrollBarVisibility;

    public ThumbnailGridViewModel(
        IImageStore<Bitmap> store,
        ILayoutModeService layoutMode,
        IViewportModeService viewport)
    {
        _store = store;
        _layoutMode = layoutMode;
        _viewport = viewport;

        ApplyOrientation(layoutMode.Orientation);
        _layoutMode.OrientationChanged += OnOrientationChanged;
        _store.ImagesReset += OnStoreImagesReset;
        _store.ThumbnailChanged += OnStoreThumbnailChanged;
        _viewport.CurrentImageChanged += OnCurrentImageChanged;
        _viewport.ModeChanged += OnViewportModeChanged;
    }

    public bool IsEmpty => Items.Count == 0;

    /// <summary>How many cells each row holds, from the viewport size; at least one.</summary>
    public int ItemsPerRow { get; private set; } = 1;

    /// <summary>The on-screen items last reported to the store (inclusive); (-1, -1) when none.</summary>
    public (int First, int Last) VisibleRange { get; private set; } = (-1, -1);

    /// <summary>
    /// Asks the view to scroll the item at the given index into view (raised when returning to the grid).
    /// </summary>
    public event EventHandler<int>? ScrollIntoViewRequested;

    /// <summary>
    /// Asks the view to set the scroll offset along the scrolling direction, after rows were regrouped, so
    /// the item that was first on screen stays first.
    /// </summary>
    public event EventHandler<double>? ScrollOffsetRequested;

    /// <summary>The row that holds the item at <paramref name="index"/>.</summary>
    public int RowOf(int index) => index / ItemsPerRow;

    /// <summary>
    /// The view reports its scroll viewport here (size and offset) whenever either changes. Regroups the rows
    /// when a different number fits, and tells the store which thumbnails are on screen.
    /// </summary>
    public void UpdateViewport(Size viewportSize, Vector offset)
    {
        _viewportSize = viewportSize;
        _offset = offset;
        if (viewportSize.Width <= 0 || viewportSize.Height <= 0)
        {
            return; // not laid out (e.g. hidden while in single view): keep the last range
        }

        var perRow = FitPerRow();
        if (perRow != ItemsPerRow)
        {
            var anchor = VisibleRange.First;
            ItemsPerRow = perRow;
            RebuildRows();
            if (anchor > 0)
            {
                // Keep the item that was first on screen first; the view applies this after its next layout.
                var across = GridMargin + (RowOf(anchor) * RowExtent);
                _offset = IsVertical ? new Vector(_offset.X, across) : new Vector(across, _offset.Y);
                ScrollOffsetRequested?.Invoke(this, across);
            }
        }

        ReportVisibleRange();
    }

    private bool IsVertical => _layoutMode.Orientation == LayoutOrientation.Vertical;

    /// <summary>A row's thickness in the scrolling direction.</summary>
    private double RowExtent => IsVertical ? CellHeight : CellWidth;

    private int FitPerRow()
    {
        var along = (IsVertical ? _viewportSize.Width : _viewportSize.Height) - (2 * GridMargin);
        var cell = IsVertical ? CellWidth : CellHeight;
        return Math.Max(1, (int)Math.Floor(along / cell));
    }

    private void ReportVisibleRange()
    {
        var count = Items.Count;
        if (count == 0 || _viewportSize.Width <= 0 || _viewportSize.Height <= 0)
        {
            SetVisibleRange(-1, -1);
            return;
        }

        var start = (IsVertical ? _offset.Y : _offset.X) - GridMargin;
        var length = IsVertical ? _viewportSize.Height : _viewportSize.Width;
        var rows = (count + ItemsPerRow - 1) / ItemsPerRow;
        var firstRow = Math.Clamp((int)Math.Floor(Math.Max(0, start) / RowExtent), 0, rows - 1);
        var lastRow = Math.Clamp((int)Math.Floor(Math.Max(0, start + length - 1) / RowExtent), firstRow, rows - 1);
        SetVisibleRange(firstRow * ItemsPerRow, Math.Min(count - 1, ((lastRow + 1) * ItemsPerRow) - 1));
    }

    private void SetVisibleRange(int first, int last)
    {
        if (VisibleRange == (first, last))
        {
            return;
        }

        VisibleRange = (first, last);
        _store.SetVisibleRange(first, last);
    }

    private void RebuildRows()
    {
        var items = Items;
        var rows = new List<ThumbnailRowViewModel>((items.Count + ItemsPerRow - 1) / ItemsPerRow);
        for (var start = 0; start < items.Count; start += ItemsPerRow)
        {
            var length = Math.Min(ItemsPerRow, items.Count - start);
            var cells = new ThumbnailItemViewModel[length];
            for (var i = 0; i < length; i++)
            {
                cells[i] = items[start + i];
            }

            rows.Add(new ThumbnailRowViewModel(rows.Count, cells, ItemsFlow));
        }

        Rows = rows;
    }

    /// <summary>
    /// Moves the selection for a key pressed in the grid (decision 34), then asks the view to bring it into view.
    /// Arrows act the way they point on screen: along a row is across in the vertical layout and down in the
    /// horizontal one. Pages move by the rows that fit on screen. With nothing selected, any move but
    /// <see cref="GridMove.Last"/> picks the first image on screen. False when there is nothing to move through.
    /// </summary>
    public bool MoveSelection(GridMove move)
    {
        var count = Math.Min(Items.Count, _viewport.ImageCount);
        if (count == 0 || _viewport.Mode != ViewportMode.Grid)
        {
            return false;
        }

        var current = _viewport.CurrentIndex;
        var target = current < 0 || current >= count
            ? move switch
            {
                GridMove.First => 0,
                GridMove.Last => count - 1,
                _ => Math.Clamp(VisibleRange.First, 0, count - 1),
            }
            : Target(move, current, count);

        if (target != current)
        {
            _viewport.Select(target);
        }

        ScrollIntoViewRequested?.Invoke(this, target); // also brings back a selection scrolled off screen
        return true;
    }

    private int Target(GridMove move, int current, int count)
    {
        var perRow = Math.Max(1, ItemsPerRow);
        var page = RowsPerPage * perRow;
        var (alongBack, alongForward) = IsVertical ? (GridMove.Left, GridMove.Right) : (GridMove.Up, GridMove.Down);

        if (move == alongBack)
        {
            return Math.Max(0, current - 1);
        }

        if (move == alongForward)
        {
            return Math.Min(count - 1, current + 1);
        }

        return move switch
        {
            GridMove.First => 0,
            GridMove.Last => count - 1,
            GridMove.PageBack => Math.Max(0, current - page),
            GridMove.PageForward => Math.Min(count - 1, current + page),

            // What is left is across the rows: back to the row before, or on to the next one. The last row may be
            // short: moving on from a column it does not reach lands on its last image.
            GridMove.Up or GridMove.Left => current - perRow >= 0 ? current - perRow : current,
            _ => current + perRow < count ? current + perRow : (RowOf(count - 1) > RowOf(current) ? count - 1 : current),
        };
    }

    /// <summary>Whole rows that fit on screen in the scrolling direction; at least one.</summary>
    internal int RowsPerPage => Math.Max(1, (int)Math.Floor((IsVertical ? _viewportSize.Height : _viewportSize.Width) / RowExtent));

    /// <summary>Opens the selected image in single view (Enter in the grid, decision 34); false when none is selected.</summary>
    public bool OpenSelected()
    {
        var current = _viewport.CurrentIndex;
        if (_viewport.Mode != ViewportMode.Grid || current < 0 || current >= _viewport.ImageCount)
        {
            return false;
        }

        _viewport.ShowSingle(current);
        return true;
    }

    [RelayCommand]
    private void SelectImage(ThumbnailItemViewModel? item)
    {
        if (item is not null && item.Index < _viewport.ImageCount)
        {
            _viewport.Select(item.Index);
        }
    }

    [RelayCommand]
    private void OpenImage(ThumbnailItemViewModel? item)
    {
        if (item is not null && item.Index < _viewport.ImageCount)
        {
            _viewport.ShowSingle(item.Index);
        }
    }

    // The store raises this before disposing the previous folder's thumbnails, so the old items
    // (which reference them) are dropped first.
    private void OnStoreImagesReset(object? sender, EventArgs e)
    {
        var items = new List<ThumbnailItemViewModel>(_store.Images.Count);
        for (var i = 0; i < _store.Images.Count; i++)
        {
            var item = new ThumbnailItemViewModel(_store.Images[i], i);
            item.Apply(_store.GetThumbnail(i));
            items.Add(item);
        }

        _currentItem = null;
        Items = items;
        RebuildRows();
        EmptyMessage = "No images found in this folder.";
        UpdateCurrentItem();

        // The store forgot the old range with the old folder; tell it the new one (the view resets its scroll).
        VisibleRange = (-1, -1);
        _offset = default;
        ReportVisibleRange();
    }

    private void OnStoreThumbnailChanged(object? sender, int index)
    {
        if ((uint)index < (uint)Items.Count)
        {
            Items[index].Apply(_store.GetThumbnail(index));
        }
    }

    private void OnViewportModeChanged(object? sender, ViewportMode mode)
    {
        if (mode == ViewportMode.Grid && _viewport.CurrentIndex >= 0)
        {
            ScrollIntoViewRequested?.Invoke(this, _viewport.CurrentIndex);
        }
    }

    private void OnCurrentImageChanged(object? sender, EventArgs e) => UpdateCurrentItem();

    // Converges regardless of whether the store or viewport handler runs first on a folder change.
    private void UpdateCurrentItem()
    {
        var index = _viewport.CurrentIndex;
        var item = index >= 0 && index < Items.Count ? Items[index] : null;
        if (ReferenceEquals(item, _currentItem))
        {
            return;
        }

        if (_currentItem is not null)
        {
            _currentItem.IsCurrent = false;
        }

        _currentItem = item;
        if (item is not null)
        {
            item.IsCurrent = true;
        }
    }

    private void OnOrientationChanged(object? sender, LayoutOrientation e)
    {
        var anchor = VisibleRange.First;
        ApplyOrientation(e);

        // Rows become columns: regroup for the new direction (the view reports its new size next).
        ItemsPerRow = 0;
        if (anchor > 0)
        {
            VisibleRange = (anchor, anchor);
        }

        UpdateViewport(_viewportSize, default);
        if (ItemsPerRow == 0)
        {
            // Not laid out yet: regroup anyway so the rows run the new way; the first layout sizes them.
            ItemsPerRow = 1;
            RebuildRows();
        }
    }

    private void ApplyOrientation(LayoutOrientation orientation)
    {
        if (orientation == LayoutOrientation.Vertical)
        {
            // Wide viewport: fill rows left-to-right, scroll down.
            ItemsFlow = Orientation.Horizontal;
            RowsFlow = Orientation.Vertical;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
        else
        {
            // Tall viewport: fill columns top-to-bottom, scroll right.
            ItemsFlow = Orientation.Vertical;
            RowsFlow = Orientation.Horizontal;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
    }

    public void Dispose()
    {
        _layoutMode.OrientationChanged -= OnOrientationChanged;
        _store.ImagesReset -= OnStoreImagesReset;
        _store.ThumbnailChanged -= OnStoreThumbnailChanged;
        _viewport.CurrentImageChanged -= OnCurrentImageChanged;
        _viewport.ModeChanged -= OnViewportModeChanged;
    }
}
