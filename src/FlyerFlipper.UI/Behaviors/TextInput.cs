using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for <see cref="TextBox"/>.</summary>
public static class TextInput
{
    /// <summary>
    /// Runs on Enter and when the box loses focus: the points where typed text is meant to take effect, rather than on
    /// every keystroke. The Text binding can stay an ordinary one, so the command sees the text as typed. It also runs
    /// when nothing was typed, so it should do nothing then.
    /// </summary>
    public static readonly AttachedProperty<ICommand?> CommitCommandProperty =
        AvaloniaProperty.RegisterAttached<TextBox, ICommand?>("CommitCommand", typeof(TextInput));

    static TextInput() => CommitCommandProperty.Changed.AddClassHandler<TextBox, ICommand?>(OnCommitCommandChanged);

    public static ICommand? GetCommitCommand(TextBox box) => box.GetValue(CommitCommandProperty);

    public static void SetCommitCommand(TextBox box, ICommand? value) => box.SetValue(CommitCommandProperty, value);

    private static void OnCommitCommandChanged(TextBox box, AvaloniaPropertyChangedEventArgs<ICommand?> e)
    {
        box.KeyDown -= OnKeyDown;
        box.LostFocus -= OnLostFocus;

        if (e.NewValue.GetValueOrDefault() is not null)
        {
            box.KeyDown += OnKeyDown;
            box.LostFocus += OnLostFocus;
        }
    }

    // Handled, like a KeyBinding, so that nothing further out reacts to the same Enter.
    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is { Key: Key.Enter, KeyModifiers: KeyModifiers.None } && Commit(sender))
        {
            e.Handled = true;
        }
    }

    private static void OnLostFocus(object? sender, RoutedEventArgs e) => Commit(sender);

    private static bool Commit(object? sender)
    {
        if (sender is not TextBox box || GetCommitCommand(box) is not { } command || !command.CanExecute(null))
        {
            return false;
        }

        command.Execute(null);
        return true;
    }
}
