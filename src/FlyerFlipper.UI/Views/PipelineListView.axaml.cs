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
    /// <summary>How far (px) the pointer moves with the button down before a press becomes a drag, not a click.</summary>
    public const double DragThreshold = 4;

    /// <summary>The row pressed on, until the button is released or the drag ends.</summary>
    private ListBoxItem? _pressedRow;
    private int _pressedIndex;
    private Point _pressPoint;
    private IPointer? _dragPointer;
    private bool _dragging;

    /// <summary>While dragging: the gap the row would drop into (0 = above the first row, n = below the last), or null.</summary>
    private int? _dropGap;

    public PipelineListView()
    {
        InitializeComponent();
        StepList.LostFocus += OnStepListLostFocus;
        StepList.DoubleTapped += OnStepListDoubleTapped;

        // Handled events too: the row handles the press (to select itself) before it reaches the list.
        StepList.AddHandler(PointerPressedEvent, OnStepListPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        StepList.AddHandler(PointerMovedEvent, OnStepListPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
        StepList.AddHandler(PointerReleasedEvent, OnStepListPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        StepList.AddHandler(PointerCaptureLostEvent, (_, _) => EndDrag(), RoutingStrategies.Bubble, handledEventsToo: true);
        StepList.AddHandler(KeyDownEvent, OnStepListKeyDownDuringDrag, RoutingStrategies.Tunnel);
    }

    /// <summary>True while a row is being dragged.</summary>
    internal bool IsDragging => _dragging;

    // ---- Drag and drop (decision 32e, Slice 18f) -------------------------------------------------
    //
    // Done here with pointer capture, not the platform's drag and drop: the row only moves within this list, and
    // this behaves the same on every platform. The rows stay put while dragging; the dragged one is dimmed and a
    // line shows where it would land. Only the drop changes the list (one move, so the images reprocess once).
    // Escape, or letting go outside the list, cancels.

    private void OnStepListPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        EndDrag();
        var source = e.Source as Visual;
        if (!e.GetCurrentPoint(StepList).Properties.IsLeftButtonPressed
            || DataContext is not PipelineListViewModel { IsRenaming: false }
            || source?.FindAncestorOfType<CheckBox>(includeSelf: true) is not null
            || source?.FindAncestorOfType<TextBox>(includeSelf: true) is not null
            || source?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { } row)
        {
            return;
        }

        _pressedRow = row;
        _pressedIndex = StepList.IndexFromContainer(row);
        _pressPoint = e.GetPosition(StepList);
    }

    private void OnStepListPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressedRow is null)
        {
            return;
        }

        var point = e.GetPosition(StepList);
        if (!_dragging)
        {
            if (Math.Abs(point.X - _pressPoint.X) < DragThreshold && Math.Abs(point.Y - _pressPoint.Y) < DragThreshold)
            {
                return;
            }

            _dragging = true;
            _dragPointer = e.Pointer;
            e.Pointer.Capture(StepList);
            _pressedRow.Opacity = 0.5;
        }

        ShowDropGap(GapAt(point));
        e.Handled = true;
    }

    private void OnStepListPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging)
        {
            _pressedRow = null;
            return;
        }

        var (from, gap) = (_pressedIndex, GapAt(e.GetPosition(StepList)));
        EndDrag();
        e.Handled = true;

        // Dropping into the gap just above or below the row itself leaves it where it is.
        if (gap is { } g && g != from && g != from + 1 && DataContext is PipelineListViewModel list)
        {
            list.MoveRow(from, g > from ? g - 1 : g);
        }
    }

    private void OnStepListKeyDownDuringDrag(object? sender, KeyEventArgs e)
    {
        if (_dragging && e.Key == Key.Escape)
        {
            EndDrag();
            e.Handled = true;
        }
    }

    /// <summary>Stops any drag, leaving the list as it was: the row's dimming, the line and the capture go.</summary>
    private void EndDrag()
    {
        var row = _pressedRow;
        var pointer = _dragPointer;
        var wasDragging = _dragging;
        _pressedRow = null;
        _dragPointer = null;
        _dragging = false;
        ShowDropGap(null);
        if (row is not null)
        {
            row.Opacity = 1;
        }

        if (wasDragging && pointer?.Captured is not null)
        {
            pointer.Capture(null); // raises PointerCaptureLost, which comes back here with nothing left to do
        }
    }

    /// <summary>
    /// The gap the pointer is over: the number of rows whose middle is above it. Null outside the list, which
    /// cancels the drop.
    /// </summary>
    private int? GapAt(Point point)
    {
        if (point.X < 0 || point.Y < 0 || point.X > StepList.Bounds.Width || point.Y > StepList.Bounds.Height)
        {
            return null;
        }

        var gap = 0;
        for (var i = 0; i < StepList.ItemCount; i++)
        {
            if (RowSpan(i) is not { } span || point.Y < (span.Top + span.Bottom) / 2)
            {
                break;
            }

            gap = i + 1;
        }

        return gap;
    }

    /// <summary>Where row <paramref name="index"/> is, in the list's coordinates; null if it has no container.</summary>
    private (double Top, double Bottom)? RowSpan(int index)
        => StepList.ContainerFromIndex(index) is { } row && row.TranslatePoint(default, StepList) is { } top
            ? (top.Y, top.Y + row.Bounds.Height)
            : null;

    /// <summary>Shows the line at <paramref name="gap"/>, or hides it (no gap, or the row's own place).</summary>
    private void ShowDropGap(int? gap)
    {
        _dropGap = _dragging && gap is { } g && g != _pressedIndex && g != _pressedIndex + 1 ? gap : null;
        if (_dropGap is not { } shown)
        {
            DropMarker.IsVisible = false;
            return;
        }

        var above = shown > 0 ? RowSpan(shown - 1) : null;
        var below = shown < StepList.ItemCount ? RowSpan(shown) : null;
        var y = (above, below) switch
        {
            ({ } a, { } b) => (a.Bottom + b.Top) / 2,
            ({ } a, null) => a.Bottom,
            (null, { } b) => b.Top,
            _ => 0,
        };

        var origin = StepList.TranslatePoint(new Point(0, y), DropMarkerLayer) ?? new Point(0, y);
        Canvas.SetLeft(DropMarker, origin.X);
        Canvas.SetTop(DropMarker, origin.Y - (DropMarker.Height / 2));
        DropMarker.Width = StepList.Bounds.Width;
        DropMarker.IsVisible = true;
    }

    /// <summary>The gap the dragged row would drop into, or null (for tests).</summary>
    internal int? DropGap => _dropGap;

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
