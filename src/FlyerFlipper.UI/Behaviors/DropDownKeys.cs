using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties that give a home-made drop-down the keys a <see cref="ComboBox"/> has.</summary>
public static class DropDownKeys
{
    /// <summary>
    /// The popup with the drop-down's list. Set on an element around both the popup and the button that opens it. While
    /// the popup is open, Up and Down move the focus through its controls, and Escape closes it and focuses the button.
    /// </summary>
    /// <remarks>Opening leaves the focus on the button, so the first Down goes to the first control and the first Up to the last.</remarks>
    public static readonly AttachedProperty<Popup?> PopupProperty =
        AvaloniaProperty.RegisterAttached<Control, Popup?>("Popup", typeof(DropDownKeys));

    static DropDownKeys() => PopupProperty.Changed.AddClassHandler<Control, Popup?>(OnPopupChanged);

    public static Popup? GetPopup(Control control) => control.GetValue(PopupProperty);

    public static void SetPopup(Control control, Popup? value) => control.SetValue(PopupProperty, value);

    /// <summary>The popup of the home-made drop-down that the source is in, be it in its button or its open list.</summary>
    internal static Popup? FindPopup(object? source)
        => (source as ILogical)?.GetSelfAndLogicalAncestors().OfType<Control>().Select(GetPopup).FirstOrDefault(p => p is not null);

    private static void OnPopupChanged(Control control, AvaloniaPropertyChangedEventArgs<Popup?> e)
    {
        control.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);

        if (e.NewValue.GetValueOrDefault() is not null)
        {
            // Keys pressed in the popup get here too: they bubble on from the popup to its logical parents.
            control.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
        }
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || sender is not Control control || GetPopup(control) is not { IsOpen: true } popup)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                MoveFocus(popup, forward: true);
                break;
            case Key.Up:
                MoveFocus(popup, forward: false);
                break;
            case Key.Escape:
                // Before closing: the closing popup would focus the button itself, without its focus ring.
                popup.PlacementTarget?.Focus(NavigationMethod.Directional);
                popup.SetCurrentValue(Popup.IsOpenProperty, false);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <summary>Stays put at either end, as a combo box does.</summary>
    private static void MoveFocus(Popup popup, bool forward)
    {
        var items = popup.Child?.GetVisualDescendants().OfType<InputElement>()
            .Where(c => c is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true })
            .ToList();
        if (items is not { Count: > 0 })
        {
            return;
        }

        var current = items.FindIndex(c => c.IsKeyboardFocusWithin);
        var next = (current, forward) switch
        {
            (-1, true) => 0,
            (-1, false) => items.Count - 1,
            (_, true) => Math.Min(current + 1, items.Count - 1),
            (_, false) => Math.Max(current - 1, 0),
        };
        items[next].Focus(NavigationMethod.Directional);
    }
}
