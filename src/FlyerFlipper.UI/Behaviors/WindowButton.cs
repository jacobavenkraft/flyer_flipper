using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FlyerFlipper.UI.Chrome;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>What a title bar button does to its window.</summary>
public enum WindowButtonAction
{
    Minimize,

    /// <summary>Maximizes the window, or restores it down. Does nothing to a window that can't be resized.</summary>
    ToggleMaximized,

    Close,
}

/// <summary>Attached properties for the title bar buttons the app draws itself (decision 20).</summary>
public static class WindowButton
{
    /// <summary>Makes a button do this to the window it is in when clicked. Null for nothing.</summary>
    public static readonly AttachedProperty<WindowButtonAction?> ActionProperty =
        AvaloniaProperty.RegisterAttached<Button, WindowButtonAction?>("Action", typeof(WindowButton));

    static WindowButton() => ActionProperty.Changed.AddClassHandler<Button, WindowButtonAction?>(OnActionChanged);

    public static WindowButtonAction? GetAction(Button button) => button.GetValue(ActionProperty);

    public static void SetAction(Button button, WindowButtonAction? value) => button.SetValue(ActionProperty, value);

    private static void OnActionChanged(Button button, AvaloniaPropertyChangedEventArgs<WindowButtonAction?> e)
    {
        button.Click -= OnClick;
        if (e.NewValue.GetValueOrDefault() is not null)
        {
            button.Click += OnClick;
        }
    }

    private static void OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || TopLevel.GetTopLevel(button) is not Window window)
        {
            return;
        }

        switch (GetAction(button))
        {
            case WindowButtonAction.Minimize:
                window.WindowState = WindowState.Minimized;
                break;
            case WindowButtonAction.ToggleMaximized when window.CanResize:
                window.WindowState = WindowChromeRules.ToggleMaximized(window.WindowState);
                break;
            case WindowButtonAction.Close:
                window.Close();
                break;
        }
    }
}
