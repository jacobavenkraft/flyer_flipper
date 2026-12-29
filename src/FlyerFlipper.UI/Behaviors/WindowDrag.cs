using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using FlyerFlipper.UI.Chrome;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for the title areas the app draws itself (decision 20).</summary>
public static class WindowDrag
{
    /// <summary>
    /// Makes a control act as its window's title bar: dragging it moves the window, and double-clicking it maximizes
    /// or restores a window that can be resized. Buttons inside it still work: they mark the press as handled.
    /// </summary>
    public static readonly AttachedProperty<bool> IsDragAreaProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsDragArea", typeof(WindowDrag));

    static WindowDrag() => IsDragAreaProperty.Changed.AddClassHandler<Control, bool>(OnIsDragAreaChanged);

    public static bool GetIsDragArea(Control control) => control.GetValue(IsDragAreaProperty);

    public static void SetIsDragArea(Control control, bool value) => control.SetValue(IsDragAreaProperty, value);

    private static void OnIsDragAreaChanged(Control control, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        control.PointerPressed -= OnPointerPressed;
        control.DoubleTapped -= OnDoubleTapped;

        if (e.NewValue.GetValueOrDefault())
        {
            control.PointerPressed += OnPointerPressed;
            control.DoubleTapped += OnDoubleTapped;
        }
    }

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control
            || TopLevel.GetTopLevel(control) is not Window window
            || !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Windows restores a maximized window under the pointer once the drag starts, because the main window keeps a
        // native frame (NativeWindowFrame). Elsewhere a maximized window stays put.
        if (WindowChromeRules.CanDrag(window.WindowState, osRestoresMaximized: OperatingSystem.IsWindows()))
        {
            window.BeginMoveDrag(e);
        }
    }

    private static void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control control && TopLevel.GetTopLevel(control) is Window { CanResize: true } window)
        {
            window.WindowState = WindowChromeRules.ToggleMaximized(window.WindowState);
            e.Handled = true;
        }
    }
}
