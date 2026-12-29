using Avalonia;
using Avalonia.Controls;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for closing a dialog from its view model.</summary>
public static class DialogClose
{
    /// <summary>
    /// The view model that decides about closing the window: the window closes when it asks, and stays open when it
    /// refuses. Usually bound to the window's own DataContext, <c>{Binding}</c>.
    /// </summary>
    public static readonly AttachedProperty<IClosableDialog?> DialogProperty =
        AvaloniaProperty.RegisterAttached<Window, IClosableDialog?>("Dialog", typeof(DialogClose));

    private static readonly AttachedProperty<Link?> LinkProperty =
        AvaloniaProperty.RegisterAttached<Window, Link?>("Link", typeof(DialogClose));

    static DialogClose() => DialogProperty.Changed.AddClassHandler<Window, IClosableDialog?>(OnDialogChanged);

    public static IClosableDialog? GetDialog(Window window) => window.GetValue(DialogProperty);

    public static void SetDialog(Window window, IClosableDialog? value) => window.SetValue(DialogProperty, value);

    private static void OnDialogChanged(Window window, AvaloniaPropertyChangedEventArgs<IClosableDialog?> e)
    {
        window.GetValue(LinkProperty)?.Detach();
        window.SetValue(LinkProperty, e.NewValue.GetValueOrDefault() is { } dialog ? new Link(window, dialog) : null);
    }

    /// <summary>Joins one window to one view model until the window has closed.</summary>
    private sealed class Link
    {
        private readonly Window _window;
        private readonly IClosableDialog _dialog;

        public Link(Window window, IClosableDialog dialog)
        {
            _window = window;
            _dialog = dialog;
            dialog.CloseRequested += OnCloseRequested;
            window.Closing += OnClosing;
            window.Closed += OnClosed;
        }

        public void Detach()
        {
            _dialog.CloseRequested -= OnCloseRequested;
            _window.Closing -= OnClosing;
            _window.Closed -= OnClosed;
        }

        private void OnCloseRequested(object? sender, EventArgs e) => _window.Close();

        // Also raised for Alt+F4 and when the OS closes the window.
        private void OnClosing(object? sender, WindowClosingEventArgs e)
        {
            if (!_dialog.TryClose())
            {
                e.Cancel = true;
            }
        }

        private void OnClosed(object? sender, EventArgs e) => Detach();
    }
}
