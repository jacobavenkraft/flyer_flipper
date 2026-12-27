namespace FlyerFlipper.Core.Layout;

/// <summary>
/// The size the user dragged the controls panel to, along the split, for each layout (decision 31e, amended by
/// Slice 21): its height in the vertical layout, its width in the horizontal one. NaN means its minimum, where
/// the panel follows its content. Shared by the window (which shows and changes it) and the settings
/// coordinator (which restores and saves it).
/// </summary>
public sealed class ControlsPanelSizes
{
    /// <summary>A saved size above this is taken as damaged, not as a very large panel.</summary>
    public const double MaxSize = 100_000;

    private double _vertical = double.NaN;
    private double _horizontal = double.NaN;

    /// <summary>Raised after either size changes.</summary>
    public event EventHandler? Changed;

    public double Vertical => _vertical;

    public double Horizontal => _horizontal;

    public double For(LayoutOrientation orientation) => orientation == LayoutOrientation.Vertical ? _vertical : _horizontal;

    /// <summary>
    /// Sets the size for <paramref name="orientation"/>. NaN, and anything unusable (not above zero, not finite, or
    /// past <see cref="MaxSize"/>), means the minimum. The layout still clamps a usable size to what fits.
    /// </summary>
    public void Set(LayoutOrientation orientation, double size)
    {
        var clean = Clean(size);
        ref var field = ref orientation == LayoutOrientation.Vertical ? ref _vertical : ref _horizontal;
        if (field.Equals(clean)) // NaN equals NaN here, unlike ==
        {
            return;
        }

        field = clean;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static double Clean(double size) => size is > 0 and <= MaxSize ? size : double.NaN;
}
