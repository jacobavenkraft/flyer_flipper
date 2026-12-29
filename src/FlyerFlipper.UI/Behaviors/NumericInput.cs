using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for <see cref="NumericUpDown"/>.</summary>
public static class NumericInput
{
    /// <summary>
    /// Commits the value on Enter and after a spin (buttons or arrow keys). <see cref="NumericUpDown"/> updates
    /// its Value on every keystroke, so for values to commit only on Enter, focus loss or a spin (decision 15b),
    /// use this together with <c>UpdateSourceTrigger=LostFocus</c> on the Value binding.
    /// </summary>
    public static readonly AttachedProperty<bool> CommitOnEnterOrSpinProperty =
        AvaloniaProperty.RegisterAttached<NumericUpDown, bool>("CommitOnEnterOrSpin", typeof(NumericInput));

    static NumericInput()
        => CommitOnEnterOrSpinProperty.Changed.AddClassHandler<NumericUpDown, bool>(OnCommitOnEnterOrSpinChanged);

    public static bool GetCommitOnEnterOrSpin(NumericUpDown input) => input.GetValue(CommitOnEnterOrSpinProperty);

    public static void SetCommitOnEnterOrSpin(NumericUpDown input, bool value)
        => input.SetValue(CommitOnEnterOrSpinProperty, value);

    private static void OnCommitOnEnterOrSpinChanged(NumericUpDown input, AvaloniaPropertyChangedEventArgs<bool> e)
    {
        input.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        input.Spinned -= OnSpinned;

        if (e.NewValue.GetValueOrDefault())
        {
            input.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
            input.Spinned += OnSpinned;
        }
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is NumericUpDown input)
        {
            Commit(input);
        }
    }

    // Spinned is raised before the value is stepped; commit once the step has been applied.
    private static void OnSpinned(object? sender, SpinEventArgs e)
    {
        if (sender is NumericUpDown input)
        {
            Dispatcher.UIThread.Post(() => Commit(input));
        }
    }

    private static void Commit(NumericUpDown input)
        => BindingOperations.GetBindingExpressionBase(input, NumericUpDown.ValueProperty)?.UpdateSource();
}
