using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for giving a view, or a control in a dialog, the focus.</summary>
public static class ViewFocus
{
    /// <summary>
    /// Focuses the view each time this becomes true, and when the view loads if it already is. Bound to whether the view
    /// is shown, so that its keys work at once.
    /// </summary>
    public static readonly AttachedProperty<bool> WhenProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("When", typeof(ViewFocus));

    static ViewFocus() => WhenProperty.Changed.AddClassHandler<Control, bool>(OnWhenChanged);

    public static bool GetWhen(Control control) => control.GetValue(WhenProperty);

    public static void SetWhen(Control control, bool value) => control.SetValue(WhenProperty, value);

    private static void OnWhenChanged(Control control, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        control.Loaded -= OnLoaded;
        if (e.NewValue.GetValueOrDefault())
        {
            control.Loaded += OnLoaded;
            FocusSoon(control);
        }
    }

    private static void OnLoaded(object? sender, RoutedEventArgs e) => FocusSoon((Control)sender!);

    /// <summary>Posted, as a hidden control can't take the focus and the view may not be visible yet.</summary>
    private static void FocusSoon(Control control)
        => Dispatcher.UIThread.Post(() =>
        {
            if (TopLevel.GetTopLevel(control) is Window window)
            {
                WindowActivity.RunWhenActive(window, () => FocusIfShown(control));
            }
        });

    private static void FocusIfShown(Control control)
    {
        if (GetWhen(control) && control.IsEffectivelyVisible)
        {
            control.Focus();
        }
    }
}
