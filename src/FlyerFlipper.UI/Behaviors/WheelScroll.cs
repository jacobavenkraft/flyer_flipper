using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for scrolling with the mouse wheel.</summary>
public static class WheelScroll
{
    // Matches Avalonia's own per-notch step for non-logical scrolling.
    private const double Step = 50;

    /// <summary>
    /// While the scroll viewer only scrolls sideways (its vertical scroll bar is disabled), the plain wheel scrolls it.
    /// Avalonia needs Shift for that.
    /// </summary>
    public static readonly AttachedProperty<bool> SidewaysProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("Sideways", typeof(WheelScroll));

    static WheelScroll() => SidewaysProperty.Changed.AddClassHandler<ScrollViewer, bool>(OnSidewaysChanged);

    public static bool GetSideways(ScrollViewer scroller) => scroller.GetValue(SidewaysProperty);

    public static void SetSideways(ScrollViewer scroller, bool value) => scroller.SetValue(SidewaysProperty, value);

    private static void OnSidewaysChanged(ScrollViewer scroller, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        scroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
        if (e.NewValue.GetValueOrDefault())
        {
            scroller.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
        }
    }

    private static void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (sender is not ScrollViewer { VerticalScrollBarVisibility: ScrollBarVisibility.Disabled } scroller
            || e.Delta.X != 0
            || e.Delta.Y == 0)
        {
            return;
        }

        var maxX = Math.Max(0, scroller.Extent.Width - scroller.Viewport.Width);
        var x = Math.Clamp(scroller.Offset.X - (e.Delta.Y * Step), 0, maxX);
        scroller.Offset = new Vector(x, scroller.Offset.Y);
        e.Handled = true;
    }
}
