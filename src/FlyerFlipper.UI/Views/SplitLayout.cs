using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace FlyerFlipper.UI.Views;

/// <summary>
/// A pane and the content beside it, with a splitter between them that the user drags to resize the pane
/// (decision 31). <see cref="Orientation.Vertical"/> stacks the pane above the content; horizontal puts it
/// on the left.
/// </summary>
/// <remarks>
/// The pane never goes below its minimum: <see cref="PaneMinimum"/> when set, otherwise the pane's own
/// natural size along the split (worked out at its current width, so it follows content that wraps). It
/// otherwise takes <see cref="PaneExtent"/>, leaving the content at least <see cref="ContentMinimum"/>
/// where there is room; the pane's minimum wins where there is not.
/// </remarks>
public sealed class SplitLayout : Control
{
    /// <summary>How thick the splitter is.</summary>
    public const double SplitterThickness = 6;

    public static readonly StyledProperty<Control?> PaneProperty =
        AvaloniaProperty.Register<SplitLayout, Control?>(nameof(Pane));

    public static readonly StyledProperty<Control?> ContentProperty =
        AvaloniaProperty.Register<SplitLayout, Control?>(nameof(Content));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<SplitLayout, Orientation>(nameof(Orientation), Orientation.Vertical);

    public static readonly StyledProperty<double> PaneMinimumProperty =
        AvaloniaProperty.Register<SplitLayout, double>(nameof(PaneMinimum), double.NaN);

    public static readonly StyledProperty<double> PaneExtentProperty =
        AvaloniaProperty.Register<SplitLayout, double>(nameof(PaneExtent), double.NaN, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> ContentMinimumProperty =
        AvaloniaProperty.Register<SplitLayout, double>(nameof(ContentMinimum), 150);

    private readonly Thumb _splitter;
    private double _minimum;
    private double _maximum = double.PositiveInfinity;
    private double _paneSize;

    static SplitLayout()
    {
        AffectsMeasure<SplitLayout>(OrientationProperty, PaneMinimumProperty, PaneExtentProperty, ContentMinimumProperty);
    }

    public SplitLayout()
    {
        _splitter = new Thumb
        {
            Name = "Splitter",
            Focusable = false,
            Template = new FuncControlTemplate<Thumb>((_, _) => new Border { Background = Brushes.Transparent }),
        };
        _splitter.DragDelta += OnSplitterDragged;
        VisualChildren.Add(_splitter);
        LogicalChildren.Add(_splitter);
        UpdateCursor();
    }

    /// <summary>The resizable pane: above the content, or to its left.</summary>
    public Control? Pane
    {
        get => GetValue(PaneProperty);
        set => SetValue(PaneProperty, value);
    }

    /// <summary>What fills the rest of the space.</summary>
    public Control? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>The smallest the pane can be along the split; NaN means its natural size.</summary>
    public double PaneMinimum
    {
        get => GetValue(PaneMinimumProperty);
        set => SetValue(PaneMinimumProperty, value);
    }

    /// <summary>
    /// The size the user dragged the pane to along the split; NaN means its minimum. Dragging the splitter
    /// back to the minimum sets NaN again, so the pane follows its content once more.
    /// </summary>
    public double PaneExtent
    {
        get => GetValue(PaneExtentProperty);
        set => SetValue(PaneExtentProperty, value);
    }

    /// <summary>How much room the pane leaves the content, where there is enough for both.</summary>
    public double ContentMinimum
    {
        get => GetValue(ContentMinimumProperty);
        set => SetValue(ContentMinimumProperty, value);
    }

    /// <summary>The splitter, for tests.</summary>
    internal Thumb Splitter => _splitter;

    private bool IsVertical => Orientation == Orientation.Vertical;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PaneProperty || change.Property == ContentProperty)
        {
            if (change.OldValue is Control old)
            {
                LogicalChildren.Remove(old);
                VisualChildren.Remove(old);
            }

            if (change.NewValue is Control added)
            {
                LogicalChildren.Add(added);
                VisualChildren.Add(added);
            }

            InvalidateMeasure();
        }
        else if (change.Property == OrientationProperty)
        {
            UpdateCursor();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var space = Along(availableSize);
        var cross = Across(availableSize);

        // Sized by its content, the pane is only ever measured unconstrained along the split. Layout re-measures
        // a control with the constraint it last had, so a finite one would hide the content growing, say selecting a
        // step with taller settings, and the pane would not grow with it.
        if (double.IsNaN(PaneMinimum))
        {
            Pane?.Measure(Make(double.PositiveInfinity, cross));
            _minimum = Pane is null ? 0 : Along(Pane.DesiredSize);
        }
        else
        {
            _minimum = PaneMinimum;
        }

        var size = PaneSize(space);
        if (!double.IsNaN(PaneMinimum))
        {
            Pane?.Measure(Make(size, cross));
        }

        _splitter.Measure(Make(SplitterThickness, cross));
        Content?.Measure(Make(Math.Max(0, space - size - SplitterThickness), cross));

        var paneDesired = Pane?.DesiredSize ?? default;
        var contentDesired = Content?.DesiredSize ?? default;
        return Make(
            size + SplitterThickness + Along(contentDesired),
            Math.Max(Across(paneDesired), Across(contentDesired)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var space = Along(finalSize);
        var cross = Across(finalSize);
        _paneSize = PaneSize(space);

        Pane?.Arrange(Slot(0, _paneSize, cross));
        _splitter.Arrange(Slot(_paneSize, SplitterThickness, cross));
        var contentStart = _paneSize + SplitterThickness;
        Content?.Arrange(Slot(contentStart, Math.Max(0, space - contentStart), cross));
        return finalSize;
    }

    /// <summary>The pane's size along the split in <paramref name="space"/>, setting the largest it may be.</summary>
    private double PaneSize(double space)
    {
        _maximum = double.IsInfinity(space)
            ? double.PositiveInfinity
            : Math.Max(_minimum, space - SplitterThickness - ContentMinimum);
        var wanted = double.IsNaN(PaneExtent) ? _minimum : PaneExtent;
        return Math.Clamp(wanted, _minimum, _maximum);
    }

    private void OnSplitterDragged(object? sender, VectorEventArgs e)
    {
        // The thumb moves with the pane, so each delta is measured from where the splitter now is.
        var size = Math.Clamp(_paneSize + (IsVertical ? e.Vector.Y : e.Vector.X), _minimum, _maximum);
        PaneExtent = size <= _minimum ? double.NaN : size;
        e.Handled = true;
    }

    private void UpdateCursor()
        => _splitter.Cursor = new Cursor(IsVertical ? StandardCursorType.SizeNorthSouth : StandardCursorType.SizeWestEast);

    private double Along(Size size) => IsVertical ? size.Height : size.Width;

    private double Across(Size size) => IsVertical ? size.Width : size.Height;

    private Size Make(double along, double across) => IsVertical ? new Size(across, along) : new Size(along, across);

    private Rect Slot(double start, double length, double across)
        => IsVertical ? new Rect(0, start, across, length) : new Rect(start, 0, length, across);
}
