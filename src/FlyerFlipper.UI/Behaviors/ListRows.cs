using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for the rows of a <see cref="ListBox"/>.</summary>
public static class ListRows
{
    /// <summary>
    /// Runs on a double-click on a row, which the first click has selected. Not on a button, check box or text box in the
    /// row, where a double-click is that control's own.
    /// </summary>
    public static readonly AttachedProperty<ICommand?> DoubleClickCommandProperty =
        AvaloniaProperty.RegisterAttached<ListBox, ICommand?>("DoubleClickCommand", typeof(ListRows));

    /// <summary>
    /// Keeps the list's keys working when the focused row, or a control in it, goes away: for example when the rows are
    /// rebuilt after a move. When the focus leaves the list for nowhere, rather than for another control, the selected
    /// row takes it.
    /// </summary>
    public static readonly AttachedProperty<bool> KeepFocusProperty =
        AvaloniaProperty.RegisterAttached<ListBox, bool>("KeepFocus", typeof(ListRows));

    static ListRows()
    {
        DoubleClickCommandProperty.Changed.AddClassHandler<ListBox, ICommand?>(OnDoubleClickCommandChanged);
        KeepFocusProperty.Changed.AddClassHandler<ListBox, bool>(OnKeepFocusChanged);
    }

    public static ICommand? GetDoubleClickCommand(ListBox list) => list.GetValue(DoubleClickCommandProperty);

    public static void SetDoubleClickCommand(ListBox list, ICommand? value) => list.SetValue(DoubleClickCommandProperty, value);

    public static bool GetKeepFocus(ListBox list) => list.GetValue(KeepFocusProperty);

    public static void SetKeepFocus(ListBox list, bool value) => list.SetValue(KeepFocusProperty, value);

    private static void OnDoubleClickCommandChanged(ListBox list, AvaloniaPropertyChangedEventArgs<ICommand?> e)
    {
        list.DoubleTapped -= OnDoubleTapped;
        if (e.NewValue.GetValueOrDefault() is not null)
        {
            list.DoubleTapped += OnDoubleTapped;
        }
    }

    private static void OnKeepFocusChanged(ListBox list, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        list.LostFocus -= OnLostFocus;
        if (e.NewValue.GetValueOrDefault())
        {
            list.LostFocus += OnLostFocus;
        }
    }

    private static void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        var source = e.Source as Visual;
        if (source?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is null
            || source.FindAncestorOfType<Button>(includeSelf: true) is not null // a check box is one too
            || source.FindAncestorOfType<TextBox>(includeSelf: true) is not null)
        {
            return;
        }

        if (GetDoubleClickCommand((ListBox)sender!) is { } command && command.CanExecute(null))
        {
            command.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>Posted, as only then is it known where the focus went.</summary>
    private static void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        var list = (ListBox)sender!;
        Dispatcher.UIThread.Post(
            () =>
            {
                var focused = TopLevel.GetTopLevel(list)?.FocusManager?.GetFocusedElement();
                var lost = focused is null
                    || ReferenceEquals(focused, list)
                    || (focused is Visual visual && (!visual.IsAttachedToVisualTree() || !visual.IsEffectivelyVisible));
                if (lost)
                {
                    list.ContainerFromIndex(list.SelectedIndex)?.Focus(NavigationMethod.Directional);
                }
            },
            DispatcherPriority.Loaded);
    }
}
