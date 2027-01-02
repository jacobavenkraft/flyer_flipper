using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties that join the thumbnail grid's scrolling to its view model.</summary>
public static class ThumbnailScroll
{
    /// <summary>
    /// The view model that is told what is on screen, and that asks for an image or an offset to be scrolled to. Set on the
    /// scroll viewer whose content is the <see cref="ThumbnailRowsControl"/>.
    /// </summary>
    public static readonly AttachedProperty<ThumbnailGridViewModel?> GridProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, ThumbnailGridViewModel?>("Grid", typeof(ThumbnailScroll));

    private static readonly AttachedProperty<Link?> LinkProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, Link?>("Link", typeof(ThumbnailScroll));

    static ThumbnailScroll() => GridProperty.Changed.AddClassHandler<ScrollViewer, ThumbnailGridViewModel?>(OnGridChanged);

    public static ThumbnailGridViewModel? GetGrid(ScrollViewer scroller) => scroller.GetValue(GridProperty);

    public static void SetGrid(ScrollViewer scroller, ThumbnailGridViewModel? value) => scroller.SetValue(GridProperty, value);

    private static void OnGridChanged(ScrollViewer scroller, AvaloniaPropertyChangedEventArgs<ThumbnailGridViewModel?> e)
    {
        scroller.GetValue(LinkProperty)?.Detach();
        scroller.SetValue(LinkProperty, e.NewValue.GetValueOrDefault() is { } grid ? new Link(scroller, grid) : null);
    }

    /// <summary>Joins one scroll viewer to one view model until another takes its place.</summary>
    private sealed class Link
    {
        private readonly ScrollViewer _scroller;
        private readonly ThumbnailGridViewModel _grid;

        public Link(ScrollViewer scroller, ThumbnailGridViewModel grid)
        {
            _scroller = scroller;
            _grid = grid;
            scroller.ScrollChanged += OnScrollChanged;
            grid.ScrollIntoViewRequested += OnScrollIntoViewRequested;
            grid.ScrollOffsetRequested += OnScrollOffsetRequested;
            ReportViewport();
        }

        public void Detach()
        {
            _scroller.ScrollChanged -= OnScrollChanged;
            _grid.ScrollIntoViewRequested -= OnScrollIntoViewRequested;
            _grid.ScrollOffsetRequested -= OnScrollOffsetRequested;
        }

        // Raised for the offset, the extent and the viewport size alike.
        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => ReportViewport();

        /// <summary>The view model works out the rows and the visible thumbnails from the scroll viewport.</summary>
        private void ReportViewport() => _grid.UpdateViewport(_scroller.Viewport, _scroller.Offset);

        // The rows were just regrouped: apply once they have been laid out, so the extent allows it.
        private void OnScrollOffsetRequested(object? sender, double offset)
            => Dispatcher.UIThread.Post(
                () => _scroller.Offset = _scroller.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled
                    ? new Vector(offset, _scroller.Offset.Y)
                    : new Vector(_scroller.Offset.X, offset),
                DispatcherPriority.Background);

        // The grid may be about to be shown again: wait until it has been laid out.
        private void OnScrollIntoViewRequested(object? sender, int index)
            => Dispatcher.UIThread.Post(() => ScrollIntoView(index), DispatcherPriority.Background);

        /// <summary>Rows are virtualized, so this first brings the image's row into existence and view, then the image itself.</summary>
        private void ScrollIntoView(int index)
        {
            if (_scroller.Content is not ThumbnailRowsControl rows)
            {
                return;
            }

            var row = _grid.RowOf(index);
            rows.ScrollIntoView(row);
            var column = index - (row * _grid.ItemsPerRow);
            if (rows.ContainerFromIndex(row) is ThumbnailRowPanel cells && column >= 0 && column < cells.Children.Count)
            {
                cells.Children[column].BringIntoView();
            }
        }
    }
}
