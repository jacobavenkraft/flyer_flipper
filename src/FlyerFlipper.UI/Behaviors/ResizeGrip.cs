using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for the resize border the app provides itself (decision 20).</summary>
public static class ResizeGrip
{
    /// <summary>
    /// Makes a control resize its window by this edge or corner when dragged, and gives it the matching cursor. The
    /// control needs a background, if only a transparent one, to take clicks. Null for no grip.
    /// </summary>
    public static readonly AttachedProperty<WindowEdge?> EdgeProperty =
        AvaloniaProperty.RegisterAttached<Control, WindowEdge?>("Edge", typeof(ResizeGrip));

    static ResizeGrip() => EdgeProperty.Changed.AddClassHandler<Control, WindowEdge?>(OnEdgeChanged);

    public static WindowEdge? GetEdge(Control control) => control.GetValue(EdgeProperty);

    public static void SetEdge(Control control, WindowEdge? value) => control.SetValue(EdgeProperty, value);

    private static void OnEdgeChanged(Control control, AvaloniaPropertyChangedEventArgs<WindowEdge?> e)
    {
        control.PointerPressed -= OnPointerPressed;

        if (e.NewValue.GetValueOrDefault() is { } edge)
        {
            control.PointerPressed += OnPointerPressed;
            control.Cursor = new Cursor(CursorFor(edge));
        }
        else
        {
            control.ClearValue(InputElement.CursorProperty);
        }
    }

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control control
            && GetEdge(control) is { } edge
            && TopLevel.GetTopLevel(control) is Window window
            && e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            window.BeginResizeDrag(edge, e);
        }
    }

    private static StandardCursorType CursorFor(WindowEdge edge) => edge switch
    {
        WindowEdge.NorthWest => StandardCursorType.TopLeftCorner,
        WindowEdge.North => StandardCursorType.TopSide,
        WindowEdge.NorthEast => StandardCursorType.TopRightCorner,
        WindowEdge.West => StandardCursorType.LeftSide,
        WindowEdge.East => StandardCursorType.RightSide,
        WindowEdge.SouthWest => StandardCursorType.BottomLeftCorner,
        WindowEdge.South => StandardCursorType.BottomSide,
        WindowEdge.SouthEast => StandardCursorType.BottomRightCorner,
        _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, null),
    };
}
