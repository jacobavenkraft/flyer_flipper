using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>Which way glitch bands run, and so which way they shift.</summary>
public enum BandOrientation
{
    /// <summary>Strips across the image, shifted left and right, like a bad video signal.</summary>
    Horizontal,

    /// <summary>Strips down the image, shifted up and down.</summary>
    Vertical,
}

/// <summary>
/// Options for the glitch bands processor: random strips of the image are shifted along their length, with
/// red and blue pulled apart from green.
/// </summary>
/// <remarks>
/// <b>Across</b> the bands is the image's height for horizontal bands and its width for vertical ones;
/// <b>along</b> them is the other side. Nothing here is capped for taste (decision 27). The only rejections
/// are values that are not numbers at all, and a coverage or band size smaller than nothing.
/// </remarks>
public sealed record GlitchBandsOptions
{
    /// <summary>
    /// A practical span for the shift and split spinners: at 100% a band is back where it started. <b>Not</b> a
    /// validation rule: the options accept any finite percentage.
    /// </summary>
    public const double SuggestedShiftRange = 100;

    public GlitchBandsOptions(
        double coveragePercent = 30,
        double bandSizePercent = 4,
        double shiftPercent = 10,
        double colorSplitPercent = 1,
        BandOrientation orientation = BandOrientation.Horizontal,
        int seed = 1)
    {
        ThrowIfNotFinite(coveragePercent, nameof(coveragePercent));
        ThrowIfNotFinite(bandSizePercent, nameof(bandSizePercent));
        ThrowIfNotFinite(shiftPercent, nameof(shiftPercent));
        ThrowIfNotFinite(colorSplitPercent, nameof(colorSplitPercent));
        ArgumentOutOfRangeException.ThrowIfNegative(coveragePercent);
        ArgumentOutOfRangeException.ThrowIfNegative(bandSizePercent);
        if (!Enum.IsDefined(orientation))
        {
            throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation.");
        }

        CoveragePercent = coveragePercent;
        BandSizePercent = bandSizePercent;
        ShiftPercent = shiftPercent;
        ColorSplitPercent = colorSplitPercent;
        Orientation = orientation;
        Seed = seed;
    }

    /// <summary>
    /// Roughly how much of the image is glitched: each band's chance of being picked. 100 or more picks them all.
    /// </summary>
    public double CoveragePercent { get; }

    /// <summary>
    /// The typical size of a band, as a percentage of the image across the bands. Actual bands vary from a
    /// quarter of this to one and three quarters. A band is never thinner than a pixel, so 0 is the finest.
    /// </summary>
    public double BandSizePercent { get; }

    /// <summary>
    /// The furthest a band can shift either way, as a percentage of the image along the bands. What leaves one
    /// side comes back on the other.
    /// </summary>
    public double ShiftPercent { get; }

    /// <summary>
    /// How far red and blue each move from green, in opposite directions, as a percentage of the image along the
    /// bands. The same in every glitched band. Negative swaps the two.
    /// </summary>
    public double ColorSplitPercent { get; }

    public BandOrientation Orientation { get; }

    /// <summary>
    /// Picks the pattern. The same number always gives the same image the same bands, which is what makes an
    /// exported file match its preview.
    /// </summary>
    public int Seed { get; }

    /// <summary>True when this could actually change the image.</summary>
    [JsonIgnore] // derived, so not saved
    public bool HasEffect => CoveragePercent > 0 && (ShiftPercent != 0 || ColorSplitPercent != 0);

    private static void ThrowIfNotFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Must be a finite percentage.");
        }
    }
}
