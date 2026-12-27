using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>
/// Options for the grain processor: random variation added to every pixel, from light film grain up to
/// full static.
/// </summary>
/// <remarks>
/// Nothing here is capped for taste (decision 27). The only rejections are values that are not numbers at
/// all, and a grain smaller than nothing.
/// </remarks>
public sealed record GrainOptions
{
    /// <summary>
    /// A practical span for the amount spinner. <b>Not</b> a validation rule: the options accept any finite
    /// percentage.
    /// </summary>
    public const double SuggestedAmountRange = 500;

    public GrainOptions(double amountPercent = 20, double sizePercent = 0, bool isColored = false, int seed = 1)
    {
        ThrowIfNotFinite(amountPercent, nameof(amountPercent));
        ThrowIfNotFinite(sizePercent, nameof(sizePercent));
        ArgumentOutOfRangeException.ThrowIfNegative(sizePercent);

        AmountPercent = amountPercent;
        SizePercent = sizePercent;
        IsColored = isColored;
        Seed = seed;
    }

    /// <summary>
    /// The most a pixel can move, as a percentage of the full black-to-white range. Past 100 more and more
    /// pixels end up fully black or white. Negative swaps the light grains and the dark ones.
    /// </summary>
    public double AmountPercent { get; }

    /// <summary>
    /// The width of one grain, as a percentage of the image's shorter side, so it looks the same on images of
    /// different sizes. A grain is never smaller than a pixel, so 0 is the finest: every pixel on its own.
    /// </summary>
    public double SizePercent { get; }

    /// <summary>True to vary red, green and blue separately; false to lighten or darken them together.</summary>
    public bool IsColored { get; }

    /// <summary>
    /// Picks the pattern. The same number always gives the same image the same grain, which is what makes an
    /// exported file match its preview. Any number is as good as another.
    /// </summary>
    public int Seed { get; }

    /// <summary>True when this would actually change the image.</summary>
    [JsonIgnore] // derived, so not saved
    public bool HasEffect => AmountPercent != 0;

    private static void ThrowIfNotFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Must be a finite percentage.");
        }
    }
}
