using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for where the focus goes when a window's menu bar closes.</summary>
public static class MenuFocus
{
    /// <summary>
    /// Gives the focus back to the control that had it before the menu bar took it. Without this it stays on the menu bar,
    /// where the arrow keys open the menu again.
    /// </summary>
    public static readonly AttachedProperty<bool> ReturnsOnCloseProperty =
        AvaloniaProperty.RegisterAttached<Window, bool>("ReturnsOnClose", typeof(MenuFocus));

    /// <summary>The last control outside the menu bar to get the focus.</summary>
    private static readonly AttachedProperty<WeakReference<Control>?> LastFocusProperty =
        AvaloniaProperty.RegisterAttached<Window, WeakReference<Control>?>("LastFocus", typeof(MenuFocus));

    static MenuFocus() => ReturnsOnCloseProperty.Changed.AddClassHandler<Window, bool>(OnReturnsOnCloseChanged);

    public static bool GetReturnsOnClose(Window window) => window.GetValue(ReturnsOnCloseProperty);

    public static void SetReturnsOnClose(Window window, bool value) => window.SetValue(ReturnsOnCloseProperty, value);

    private static void OnReturnsOnCloseChanged(Window window, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        window.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
        window.RemoveHandler(MenuBase.ClosedEvent, OnMenuClosed);

        if (e.NewValue.GetValueOrDefault())
        {
            window.AddHandler(InputElement.GotFocusEvent, OnGotFocus, handledEventsToo: true);
            window.AddHandler(MenuBase.ClosedEvent, OnMenuClosed);
        }
    }

    private static void OnGotFocus(object? sender, GotFocusEventArgs e)
    {
        if (sender is Window window && e.Source is Control control && !IsInMenuBar(control))
        {
            window.SetValue(LastFocusProperty, new WeakReference<Control>(control));
        }
    }

    private static void OnMenuClosed(object? sender, RoutedEventArgs e)
    {
        if (sender is not Window window || e.Source is not Menu)
        {
            return;
        }

        // The chosen command may have opened a dialog, which must keep the focus until it closes.
        WindowActivity.RunWhenActive(window, () => ReturnFocus(window));
    }

    private static void ReturnFocus(Window window)
    {
        if (!IsInMenuBar(window.FocusManager?.GetFocusedElement()))
        {
            return;
        }

        if (window.GetValue(LastFocusProperty) is not { } last || !last.TryGetTarget(out var control)
            || !control.IsEffectivelyVisible || TopLevel.GetTopLevel(control) is null || !control.Focus())
        {
            window.FocusManager?.ClearFocus();
        }
    }

    private static bool IsInMenuBar(object? element) => (element as ILogical)?.FindLogicalAncestorOfType<Menu>(includeSelf: true) is not null;
}
