using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class ThumbnailGridView : UserControl
{
    // Matches Avalonia's own per-notch step for non-logical scrolling.
    private const double WheelStep = 50;

    private ThumbnailGridViewModel? _viewModel;

    public ThumbnailGridView()
    {
        InitializeComponent();
        Scroller.AddHandler(PointerWheelChangedEvent, OnScrollerPointerWheelChanged, RoutingStrategies.Tunnel);
        Scroller.ScrollChanged += (_, _) => ReportViewport(); // offset, extent and viewport size alike
        Thumbnails.Tapped += OnThumbnailsTapped;

        // Clicking in the grid takes focus from wherever it was (say the folder box, whose text input would keep
        // the arrow keys), so the grid's keys work next (decision 34). No focus rectangle: that is for Tab only.
        Focusable = true;
        Scroller.AddHandler(PointerPressedEvent, (_, _) => Focus(), RoutingStrategies.Tunnel, handledEventsToo: true);
        Thumbnails.DoubleTapped += OnThumbnailsDoubleTapped;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.ScrollIntoViewRequested -= OnScrollIntoViewRequested;
            _viewModel.ScrollOffsetRequested -= OnScrollOffsetRequested;
        }

        _viewModel = DataContext as ThumbnailGridViewModel;
        if (_viewModel is not null)
        {
            _viewModel.ScrollIntoViewRequested += OnScrollIntoViewRequested;
            _viewModel.ScrollOffsetRequested += OnScrollOffsetRequested;
            ReportViewport();
        }

        base.OnDataContextChanged(e);
    }

    /// <summary>The view model works out the rows and the visible thumbnails from the scroll viewport.</summary>
    private void ReportViewport() => _viewModel?.UpdateViewport(Scroller.Viewport, Scroller.Offset);

    private void OnScrollOffsetRequested(object? sender, double offset)
    {
        // The rows were just regrouped: apply once they have been laid out, so the extent allows it.
        Dispatcher.UIThread.Post(
            () => Scroller.Offset = Scroller.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled
                ? new Vector(offset, Scroller.Offset.Y)
                : new Vector(Scroller.Offset.X, offset),
            DispatcherPriority.Background);
    }

    private void OnThumbnailsTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as StyledElement)?.DataContext is ThumbnailItemViewModel item)
        {
            _viewModel?.SelectImageCommand.Execute(item);
            e.Handled = true;
        }
    }

    private void OnThumbnailsDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as StyledElement)?.DataContext is ThumbnailItemViewModel item)
        {
            _viewModel?.OpenImageCommand.Execute(item);
            e.Handled = true;
        }
    }

    private void OnScrollIntoViewRequested(object? sender, int index)
    {
        // The grid is being made visible again; wait until it has been laid out. Rows are virtualized, so
        // first bring the item's row into existence and view, then the item itself.
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_viewModel is null)
                {
                    return;
                }

                var row = _viewModel.RowOf(index);
                Thumbnails.ScrollIntoView(row);
                var cells = Thumbnails.ContainerFromIndex(row) as ThumbnailRowPanel;
                var column = index - (row * _viewModel.ItemsPerRow);
                if (cells is not null && column >= 0 && column < cells.Children.Count)
                {
                    cells.Children[column].BringIntoView();
                }
            },
            DispatcherPriority.Background);
    }

    /// <summary>
    /// Avalonia only scrolls horizontally on Shift+wheel. When the grid is horizontal-only, map a
    /// plain vertical wheel onto horizontal scrolling so mouse users can move through it.
    /// </summary>
    private void OnScrollerPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (Scroller.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled
            || e.Delta.X != 0
            || e.Delta.Y == 0)
        {
            return;
        }

        var maxX = Math.Max(0, Scroller.Extent.Width - Scroller.Viewport.Width);
        var x = Math.Clamp(Scroller.Offset.X - (e.Delta.Y * WheelStep), 0, maxX);
        Scroller.Offset = new Vector(x, Scroller.Offset.Y);
        e.Handled = true;
    }
}
