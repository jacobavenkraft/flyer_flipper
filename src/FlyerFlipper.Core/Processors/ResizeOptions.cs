
namespace FlyerFlipper.Core.Processors;

/// <summary>How the resize processor arrives at the new size (decision 37).</summary>
public enum ResizeMode
{
    /// <summary>Shrink to fit inside the width and height, keeping proportions. Smaller images are left alone.</summary>
    Fit,

    /// <summary>Shrink or enlarge until the image touches the width or the height, keeping proportions.</summary>
    FitAllowEnlarging,

    /// <summary>Exactly the width and height, distorting the image when its proportions differ.</summary>
    Stretch,

    /// <summary>Exactly the width and height without distortion: what hangs over is cropped equally from both sides.</summary>
    FillAndCrop,

    /// <summary>A percentage of each image's own size.</summary>
    Percentage,
}

/// <summary>
/// Options for the resize processor. The width and height are limits in the fit modes and the exact size in
/// <see cref="ResizeMode.Stretch"/> and <see cref="ResizeMode.FillAndCrop"/>; the percentage is used only by
/// <see cref="ResizeMode.Percentage"/>. Values the mode doesn't use are kept, so switching back restores them.
/// </summary>
/// <remarks>The names <c>maxWidth</c> and <c>maxHeight</c> are in saved settings and presets, so they stay.</remarks>
public sealed record ResizeOptions
{
    public const int MinDimension = 1;

    public const int MaxDimension = 20_000;

    public const int MinPercent = 1;

    public const int MaxPercent = 1_000;

    public ResizeOptions(int maxWidth = 800, int maxHeight = 800, ResizeMode mode = ResizeMode.Fit, int percent = 50)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxWidth, MinDimension);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxWidth, MaxDimension);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxHeight, MinDimension);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxHeight, MaxDimension);
        ArgumentOutOfRangeException.ThrowIfLessThan(percent, MinPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, MaxPercent);
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not a resize mode.");
        }

        MaxWidth = maxWidth;
        MaxHeight = maxHeight;
        Mode = mode;
        Percent = percent;
    }

    public int MaxWidth { get; }

    public int MaxHeight { get; }

    public ResizeMode Mode { get; }

    public int Percent { get; }

}
