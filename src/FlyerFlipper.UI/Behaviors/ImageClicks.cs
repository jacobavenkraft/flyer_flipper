using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for choosing images with the mouse; <see cref="ImageKeys"/> is the keyboard's part.</summary>
public static class ImageClicks
{
    /// <summary>
    /// Clicking a thumbnail inside the control selects it in this view model, and double-clicking opens it. One pair of
    /// handlers serves every thumbnail, rather than some on each cell.
    /// </summary>
    public static readonly AttachedProperty<ThumbnailGridViewModel?> GridProperty =
        AvaloniaProperty.RegisterAttached<Control, ThumbnailGridViewModel?>("Grid", typeof(ImageClicks));

    static ImageClicks() => GridProperty.Changed.AddClassHandler<Control, ThumbnailGridViewModel?>(OnGridChanged);

    public static ThumbnailGridViewModel? GetGrid(Control control) => control.GetValue(GridProperty);

    public static void SetGrid(Control control, ThumbnailGridViewModel? value) => control.SetValue(GridProperty, value);

    private static void OnGridChanged(Control control, AvaloniaPropertyChangedEventArgs<ThumbnailGridViewModel?> e)
    {
        control.Tapped -= OnTapped;
        control.DoubleTapped -= OnDoubleTapped;

        if (e.NewValue.GetValueOrDefault() is not null)
        {
            control.Tapped += OnTapped;
            control.DoubleTapped += OnDoubleTapped;
        }
    }

    private static void OnTapped(object? sender, TappedEventArgs e)
    {
        if (ClickedItem(e) is { } item)
        {
            GetGrid((Control)sender!)?.SelectImageCommand.Execute(item);
            e.Handled = true;
        }
    }

    private static void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ClickedItem(e) is { } item)
        {
            GetGrid((Control)sender!)?.OpenImageCommand.Execute(item);
            e.Handled = true;
        }
    }

    /// <summary>Null between the thumbnails, where the data context is the row's or the grid's.</summary>
    private static ThumbnailItemViewModel? ClickedItem(TappedEventArgs e)
        => (e.Source as StyledElement)?.DataContext as ThumbnailItemViewModel;
}
