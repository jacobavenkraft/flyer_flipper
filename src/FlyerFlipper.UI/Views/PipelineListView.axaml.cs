using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class PipelineListView : UserControl
{
    public PipelineListView()
    {
        InitializeComponent();
        StepList.LostFocus += OnStepListLostFocus;
        StepList.DoubleTapped += OnStepListDoubleTapped;
    }

    /// <summary>
    /// Moving a step rebuilds the rows, which takes the focus away with the row that had it, and finishing a
    /// rename hides the edit box that had it. When focus left the list for nowhere (not because the user went
    /// elsewhere), it goes back to the selected row, so the list's keys keep working.
    /// </summary>
    private void OnStepListLostFocus(object? sender, RoutedEventArgs e)
        => Dispatcher.UIThread.Post(
            () =>
            {
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
                var lost = focused is null
                    || ReferenceEquals(focused, StepList)
                    || (focused is Visual visual && (!visual.IsAttachedToVisualTree() || !visual.IsEffectivelyVisible));
                if (lost)
                {
                    FocusSelectedRow();
                }
            },
            DispatcherPriority.Loaded);

    private void FocusSelectedRow() => StepList.ContainerFromIndex(StepList.SelectedIndex)?.Focus(NavigationMethod.Directional);

    /// <summary>A double-click on a row's name renames it (decision 32f); one on its checkbox only toggles.</summary>
    private void OnStepListDoubleTapped(object? sender, TappedEventArgs e)
    {
        var source = e.Source as Visual;
        if (source?.FindAncestorOfType<CheckBox>(includeSelf: true) is not null
            || source?.FindAncestorOfType<TextBox>(includeSelf: true) is not null
            || source?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is null)
        {
            return;
        }

        if (DataContext is PipelineListViewModel list && list.RenameSelectedCommand.CanExecute(null))
        {
            list.RenameSelectedCommand.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>The edit box takes the focus, with its text selected, when it appears.</summary>
    private void OnRenameBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && e.NewValue is true && sender is TextBox box)
        {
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
    /// Enter (or Tab) keeps the typed name and Escape drops it; either way the focus goes back to the row.
    /// The keys the list (or the window) would act on stay with the edit box, so Delete, the arrows and the
    /// Ctrl shortcuts edit the name instead of removing, moving or duplicating the step.
    /// </summary>
    /// <remarks>
    /// A key that types a character must NOT be marked handled: on Windows a handled key-down drops the
    /// character that follows it, so nothing could be typed. Space is the exception, since the list would also
    /// take it as "toggle the step": it is handled here and its space put into the name directly.
    /// </remarks>
    private void OnRenameBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: PipelineStepItem item } box)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter or Key.Tab:
                item.CommitRename();
                FocusSelectedRow();
                e.Handled = true;
                break;
            case Key.Escape:
                item.CancelRename();
                FocusSelectedRow();
                e.Handled = true;
                break;
            case Key.Space when e.KeyModifiers == KeyModifiers.None || e.KeyModifiers == KeyModifiers.Shift:
                box.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Text = " " });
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

    /// <summary>Clicking away from the edit box keeps the typed name, as in a file manager.</summary>
    private void OnRenameBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox { DataContext: PipelineStepItem item })
        {
            item.CommitRename();
        }
    }
}
