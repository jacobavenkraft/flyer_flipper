using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Primitives;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for a button's menu or other flyout.</summary>
public static class FlyoutOpening
{
    /// <summary>Runs just before the flyout is shown, to bring what it shows up to date.</summary>
    /// <remarks>Don't leave a menu empty until then: on a real window, a menu with no items doesn't open at all.</remarks>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
        AvaloniaProperty.RegisterAttached<PopupFlyoutBase, ICommand?>("Command", typeof(FlyoutOpening));

    static FlyoutOpening() => CommandProperty.Changed.AddClassHandler<PopupFlyoutBase, ICommand?>(OnCommandChanged);

    public static ICommand? GetCommand(PopupFlyoutBase flyout) => flyout.GetValue(CommandProperty);

    public static void SetCommand(PopupFlyoutBase flyout, ICommand? value) => flyout.SetValue(CommandProperty, value);

    private static void OnCommandChanged(PopupFlyoutBase flyout, AvaloniaPropertyChangedEventArgs<ICommand?> e)
    {
        flyout.Opening -= OnOpening;
        if (e.NewValue.GetValueOrDefault() is not null)
        {
            flyout.Opening += OnOpening;
        }
    }

    private static void OnOpening(object? sender, EventArgs e)
    {
        if (GetCommand((PopupFlyoutBase)sender!) is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}
