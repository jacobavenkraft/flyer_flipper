using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for dragging the rows of a <see cref="ListBox"/> to reorder them (decision 32e).</summary>
/// <remarks>
/// Done with pointer capture, not the platform's drag and drop: a row only moves within its list, and this behaves the
/// same on every platform. The rows stay put while dragging; the dragged one is dimmed and a line can show where it would
/// land. Escape, or letting go outside the list, cancels.
/// </remarks>
public static class ListReorder
{
    /// <summary>How far (px) the pointer moves with the button down before a press becomes a drag, not a click.</summary>
    public const double DragThreshold = 4;

    /// <summary>
    /// Lets the rows be dragged, and runs once for each drop that changes the order, with a <see cref="RowMove"/>. The
    /// behavior doesn't move the row itself. While the command can't run, no drag starts.
    /// </summary>
    public static readonly AttachedProperty<ICommand?> MoveCommandProperty =
        AvaloniaProperty.RegisterAttached<ListBox, ICommand?>("MoveCommand", typeof(ListReorder));

    /// <summary>
    /// The line to show where the row would land. Optional. It should start out hidden, have a height, and be in a
    /// <see cref="Canvas"/> over the list that takes no clicks.
    /// </summary>
    public static readonly AttachedProperty<Control?> DropMarkerProperty =
        AvaloniaProperty.RegisterAttached<ListBox, Control?>("DropMarker", typeof(ListReorder));

    private static readonly AttachedProperty<RowDrag?> DragProperty =
        AvaloniaProperty.RegisterAttached<ListBox, RowDrag?>("Drag", typeof(ListReorder));

    static ListReorder() => MoveCommandProperty.Changed.AddClassHandler<ListBox, ICommand?>(OnMoveCommandChanged);

    public static ICommand? GetMoveCommand(ListBox list) => list.GetValue(MoveCommandProperty);

    public static void SetMoveCommand(ListBox list, ICommand? value) => list.SetValue(MoveCommandProperty, value);

    public static Control? GetDropMarker(ListBox list) => list.GetValue(DropMarkerProperty);

    public static void SetDropMarker(ListBox list, Control? value) => list.SetValue(DropMarkerProperty, value);

    /// <summary>True while a row is being dragged (for tests).</summary>
    internal static bool IsDragging(ListBox list) => list.GetValue(DragProperty)?.IsDragging == true;

    /// <summary>The gap the dragged row would drop into, or null (for tests).</summary>
    internal static int? DropGap(ListBox list) => list.GetValue(DragProperty)?.DropGap;

    private static void OnMoveCommandChanged(ListBox list, AvaloniaPropertyChangedEventArgs<ICommand?> e)
    {
        var drag = list.GetValue(DragProperty);
        if (e.NewValue.GetValueOrDefault() is null)
        {
            drag?.Detach();
            list.ClearValue(DragProperty);
        }
        else if (drag is null)
        {
            list.SetValue(DragProperty, new RowDrag(list));
        }
    }

    /// <summary>One list's drag: what a press, the moves after it and the release need to share.</summary>
    private sealed class RowDrag
    {
        private readonly ListBox _list;

        /// <summary>The row pressed on, until the button is released or the drag ends.</summary>
        private ListBoxItem? _row;
        private object? _item;
        private int _index;
        private Point _pressPoint;
        private IPointer? _pointer;

        public RowDrag(ListBox list)
        {
            _list = list;

            // Handled events too: the row handles the press (to select itself) before it reaches the list.
            list.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            list.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            list.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            list.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            list.PointerCaptureLost += OnPointerCaptureLost; // raised on the list only, as it has the capture while dragging
        }

        public bool IsDragging { get; private set; }

        /// <summary>While dragging: the gap the row would drop into (0 = above the first row, n = below the last), or null.</summary>
        public int? DropGap { get; private set; }

        public void Detach()
        {
            End();
            _list.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            _list.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            _list.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            _list.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            _list.PointerCaptureLost -= OnPointerCaptureLost;
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            End();
            var source = e.Source as Visual;
            if (!e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed
                || source?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { } row
                || source.FindAncestorOfType<Button>(includeSelf: true) is not null // a check box is one too
                || source.FindAncestorOfType<TextBox>(includeSelf: true) is not null)
            {
                return;
            }

            var index = _list.IndexFromContainer(row);
            if (index < 0 || GetMoveCommand(_list)?.CanExecute(new RowMove(index, index)) != true)
            {
                return;
            }

            _row = row;
            _index = index;
            _item = _list.Items[index];
            _pressPoint = e.GetPosition(_list);
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_row is null)
            {
                return;
            }

            if (!IsRowStillThere())
            {
                End();
                return;
            }

            var point = e.GetPosition(_list);
            if (!IsDragging)
            {
                if (Math.Abs(point.X - _pressPoint.X) < DragThreshold && Math.Abs(point.Y - _pressPoint.Y) < DragThreshold)
                {
                    return;
                }

                IsDragging = true;
                _pointer = e.Pointer;
                e.Pointer.Capture(_list);
                _row.Opacity = 0.5;
            }

            ShowDropGap(GapAt(point));
            e.Handled = true;
        }

        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!IsDragging)
            {
                _row = null;
                _item = null;
                return;
            }

            var (from, gap) = (_index, IsRowStillThere() ? GapAt(e.GetPosition(_list)) : null);
            End();
            e.Handled = true;

            // Dropping into the gap just above or below the row itself leaves it where it is.
            if (gap is { } g && g != from && g != from + 1)
            {
                var move = new RowMove(from, g > from ? g - 1 : g);
                if (GetMoveCommand(_list) is { } command && command.CanExecute(move))
                {
                    command.Execute(move);
                }
            }
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (IsDragging && e.Key == Key.Escape)
            {
                End();
                e.Handled = true;
            }
        }

        private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => End();

        /// <summary>
        /// False once the rows have changed under the drag, as when a key removes or moves the row: dropping would then
        /// move whichever row has its old place.
        /// </summary>
        private bool IsRowStillThere() => _index < _list.ItemCount && ReferenceEquals(_list.Items[_index], _item);

        /// <summary>Stops any drag, leaving the list as it was: the row's dimming, the line and the capture go.</summary>
        private void End()
        {
            var row = _row;
            var pointer = _pointer;
            var wasDragging = IsDragging;
            _row = null;
            _item = null;
            _pointer = null;
            IsDragging = false;
            ShowDropGap(null);

            if (wasDragging)
            {
                row?.ClearValue(Visual.OpacityProperty);
                if (ReferenceEquals(pointer?.Captured, _list))
                {
                    pointer.Capture(null); // raises PointerCaptureLost, which comes back here with nothing left to do
                }
            }
        }

        /// <summary>
        /// The gap the pointer is over: the number of rows whose middle is above it. Null outside the list, which
        /// cancels the drop.
        /// </summary>
        private int? GapAt(Point point)
        {
            if (point.X < 0 || point.Y < 0 || point.X > _list.Bounds.Width || point.Y > _list.Bounds.Height)
            {
                return null;
            }

            var gap = 0;
            for (var i = 0; i < _list.ItemCount; i++)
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
            => _list.ContainerFromIndex(index) is { } row && row.TranslatePoint(default, _list) is { } top
                ? (top.Y, top.Y + row.Bounds.Height)
                : null;

        /// <summary>Shows the line at <paramref name="gap"/>, or hides it (no gap, or the row's own place).</summary>
        private void ShowDropGap(int? gap)
        {
            DropGap = IsDragging && gap is { } g && g != _index && g != _index + 1 ? gap : null;
            if (GetDropMarker(_list) is not { } marker)
            {
                return;
            }

            if (DropGap is not { } shown || marker.GetVisualParent() is not { } layer)
            {
                marker.IsVisible = false;
                return;
            }

            var above = shown > 0 ? RowSpan(shown - 1) : null;
            var below = shown < _list.ItemCount ? RowSpan(shown) : null;
            var y = (above, below) switch
            {
                ({ } a, { } b) => (a.Bottom + b.Top) / 2,
                ({ } a, null) => a.Bottom,
                (null, { } b) => b.Top,
                _ => 0,
            };

            var origin = _list.TranslatePoint(new Point(0, y), layer) ?? new Point(0, y);
            Canvas.SetLeft(marker, origin.X);
            Canvas.SetTop(marker, origin.Y - (marker.Height / 2));
            marker.Width = _list.Bounds.Width;
            marker.IsVisible = true;
        }
    }
}
