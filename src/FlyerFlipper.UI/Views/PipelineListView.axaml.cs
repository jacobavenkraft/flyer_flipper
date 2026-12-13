using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FlyerFlipper.UI.Views;

public partial class PipelineListView : UserControl
{
    public PipelineListView()
    {
        InitializeComponent();
        StepList.LostFocus += OnStepListLostFocus;
    }

    /// <summary>
    /// Moving a step rebuilds the rows, which takes the focus away with the row that had it. When focus left
    /// the list for nowhere (not because the user went elsewhere), it goes back to the selected row, so
    /// Ctrl+Up/Down can be pressed again and again.
    /// </summary>
    private void OnStepListLostFocus(object? sender, RoutedEventArgs e)
        => Dispatcher.UIThread.Post(
            () =>
            {
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
                var lost = focused is null
                    || ReferenceEquals(focused, StepList)
                    || (focused is Visual visual && !visual.IsAttachedToVisualTree());
                if (lost && StepList.ContainerFromIndex(StepList.SelectedIndex) is { } row)
                {
                    row.Focus(NavigationMethod.Directional);
                }
            },
            DispatcherPriority.Loaded);
}
