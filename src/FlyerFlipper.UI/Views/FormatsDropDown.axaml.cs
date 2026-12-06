using Avalonia;
using Avalonia.Controls;

namespace FlyerFlipper.UI.Views;

/// <summary>The multi-select Formats drop-down of the image-folder panel (decision 29b).</summary>
public partial class FormatsDropDown : UserControl
{
    /// <summary>Defines the <see cref="PreferredWidth"/> property.</summary>
    public static readonly StyledProperty<double> PreferredWidthProperty =
        AvaloniaProperty.Register<FormatsDropDown, double>(nameof(PreferredWidth));

    static FormatsDropDown()
    {
        AffectsMeasure<FormatsDropDown>(PreferredWidthProperty);
    }

    public FormatsDropDown()
    {
        InitializeComponent();
    }

    /// <summary>
    /// The width to take when there is room. Unlike <c>MinWidth</c>, which layout enforces even past the
    /// space on offer, the box gives way when offered less, as in the narrow horizontal-layout panel, and
    /// its text then trims with an ellipsis. It never goes below what <c>MinWidth</c> sets.
    /// </summary>
    public double PreferredWidth
    {
        get => GetValue(PreferredWidthProperty);
        set => SetValue(PreferredWidthProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        var width = Math.Max(desired.Width, PreferredWidth);
        if (!double.IsInfinity(availableSize.Width))
        {
            width = Math.Min(width, availableSize.Width);
        }

        return new Size(width, desired.Height);
    }
}
