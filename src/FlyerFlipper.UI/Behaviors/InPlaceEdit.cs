using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>
/// Attached properties for a <see cref="TextBox"/> that is shown in place of a name while it is edited, as when renaming
/// a file in a file manager. Bind its IsVisible to whether the name is being edited; both commands should end that.
/// </summary>
public static class InPlaceEdit
{
    /// <summary>
    /// Keeps the typed text: runs on Enter, Tab and when the box loses focus. Setting it also makes the box take the
    /// focus, with its text selected, each time it appears, and keep the keys that the list around it would act on.
    /// </summary>
    /// <remarks>It also runs as the box loses focus after either command, so it should do nothing once editing has ended.</remarks>
    public static readonly AttachedProperty<ICommand?> CommitCommandProperty =
        AvaloniaProperty.RegisterAttached<TextBox, ICommand?>("CommitCommand", typeof(InPlaceEdit));

    /// <summary>Drops the typed text: runs on Escape. Needs <see cref="CommitCommandProperty"/> to be set too.</summary>
    public static readonly AttachedProperty<ICommand?> CancelCommandProperty =
        AvaloniaProperty.RegisterAttached<TextBox, ICommand?>("CancelCommand", typeof(InPlaceEdit));

    static InPlaceEdit() => CommitCommandProperty.Changed.AddClassHandler<TextBox, ICommand?>(OnCommitCommandChanged);

    public static ICommand? GetCommitCommand(TextBox box) => box.GetValue(CommitCommandProperty);

    public static void SetCommitCommand(TextBox box, ICommand? value) => box.SetValue(CommitCommandProperty, value);

    public static ICommand? GetCancelCommand(TextBox box) => box.GetValue(CancelCommandProperty);

    public static void SetCancelCommand(TextBox box, ICommand? value) => box.SetValue(CancelCommandProperty, value);

    private static void OnCommitCommandChanged(TextBox box, AvaloniaPropertyChangedEventArgs<ICommand?> e)
    {
        box.PropertyChanged -= OnPropertyChanged;
        box.KeyDown -= OnKeyDown;
        box.LostFocus -= OnLostFocus;

        if (e.NewValue.GetValueOrDefault() is not null)
        {
            box.PropertyChanged += OnPropertyChanged;
            box.KeyDown += OnKeyDown;
            box.LostFocus += OnLostFocus;
        }
    }

    private static void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty && e.NewValue is true && sender is TextBox box)
        {
            // Posted, as the box can't take the focus until it has been laid out.
            Dispatcher.UIThread.Post(
                () =>
                {
                    box.Focus();
                    box.SelectAll();
                },
                DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// The keys the list (or the window) would act on stay with the box, so Delete, the arrows and the Ctrl shortcuts
    /// edit the text instead of, say, removing the row.
    /// </summary>
    /// <remarks>
    /// A key that types a character must NOT be marked handled: on Windows a handled key-down drops the character that
    /// follows it, so nothing could be typed. Space is the exception, since a list would also act on it: it is handled
    /// here and its space put into the text directly.
    /// </remarks>
    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var box = (TextBox)sender!;
        switch (e.Key)
        {
            case Key.Enter or Key.Tab:
                Finish(box, GetCommitCommand(box));
                e.Handled = true;
                break;
            case Key.Escape:
                Finish(box, GetCancelCommand(box));
                e.Handled = true;
                break;
            case Key.Space when e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift:
                box.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = " " });
                e.Handled = true;
                break;
            default:
                // Ctrl without Alt never types (Ctrl+Alt is AltGr on many keyboards, which does).
                var ctrlShortcut = e.KeyModifiers.HasFlag(KeyModifiers.Control) && !e.KeyModifiers.HasFlag(KeyModifiers.Alt);
                e.Handled |= ctrlShortcut || IsNonTypingKey(e.Key);
                break;
        }
    }

    private static bool IsNonTypingKey(Key key)
        => key is Key.Space or Key.Delete or Key.Back or Key.Up or Key.Down or Key.PageUp or Key.PageDown
            or Key.Left or Key.Right or Key.Home or Key.End or Key.Insert
            or (>= Key.F1 and <= Key.F24);

    /// <summary>Clicking away keeps the text, as in a file manager.</summary>
    private static void OnLostFocus(object? sender, RoutedEventArgs e) => Run(GetCommitCommand((TextBox)sender!));

    /// <summary>Ends the editing and gives the focus to what the box is in, such as its row in a list.</summary>
    private static void Finish(TextBox box, ICommand? command)
    {
        Run(command);
        box.GetVisualAncestors().OfType<InputElement>().FirstOrDefault(a => a.Focusable)?.Focus(NavigationMethod.Directional);
    }

    private static void Run(ICommand? command)
    {
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }
}
