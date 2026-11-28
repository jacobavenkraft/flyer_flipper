namespace FlyerFlipper.Core.Processors;

/// <summary>
/// Options for the warp processor: twist a circular region of the image around a point, as if it were
/// being drawn down a drain.
/// </summary>
/// <remarks>
/// Every measurement is a <b>percentage of the source image</b>, not a pixel count, because a folder
/// can hold images of different sizes and the same settings should mean the same thing to all of them.
/// A pixel radius that covers a small flyer barely dents a large one.
/// <para>
/// Each percentage is of a <em>half</em>-extent, so <b>100% reaches the edge</b>:
/// <see cref="HorizontalOffsetPercent"/> of 100 puts the centre of the twist at the right-hand edge,
/// <see cref="VerticalOffsetPercent"/> of 100 puts it at the top edge, and
/// <see cref="RadiusPercent"/> of 100 is the largest circle that fits the image.
/// </para>
/// <para>
/// Offsets follow the <em>mathematical</em> convention rather than the screen one: vertical is positive
/// <b>upwards</b>. The processor negates it when converting to pixel coordinates, where y grows
/// downwards.
/// </para>
/// <para>
/// Nothing here is capped for taste. The only rejections are values that are not numbers at all, and a
/// radius of zero or less. Settings that produce something unrecognisable are a legitimate result — the
/// point of these processors is playful effects, not tasteful ones.
/// </para>
/// </remarks>
public sealed record WarpOptions
{
    /// <summary>
    /// A practical span for the spinners. <b>Not</b> a validation rule — the options themselves accept any
    /// finite percentage; this only keeps the arrows from being useless.
    /// </summary>
    public const double SuggestedPercentRange = 500;

    public WarpOptions(
        bool enabled = false,
        double horizontalOffsetPercent = 0,
        double verticalOffsetPercent = 0,
        double radiusPercent = 100,
        int intensityDegrees = 180)
    {
        ThrowIfNotFinite(horizontalOffsetPercent, nameof(horizontalOffsetPercent));
        ThrowIfNotFinite(verticalOffsetPercent, nameof(verticalOffsetPercent));
        ThrowIfNotFinite(radiusPercent, nameof(radiusPercent));

        // A radius of zero or less is not a big swirl or a small one; it is not a circle at all.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(radiusPercent, 0);

        Enabled = enabled;
        HorizontalOffsetPercent = horizontalOffsetPercent;
        VerticalOffsetPercent = verticalOffsetPercent;
        RadiusPercent = radiusPercent;
        IntensityDegrees = intensityDegrees;
    }

    public bool Enabled { get; }

    /// <summary>Percent of half the image width, right of centre; negative is left. 100 is the right edge.</summary>
    public double HorizontalOffsetPercent { get; }

    /// <summary>Percent of half the image height, <b>above</b> centre; negative is below. 100 is the top edge.</summary>
    public double VerticalOffsetPercent { get; }

    /// <summary>Percent of half the image's shorter side. 100 is the largest circle that fits.</summary>
    public double RadiusPercent { get; }

    /// <summary>
    /// Degrees of twist at the centre of the swirl. Negative twists the other way.
    /// </summary>
    /// <remarks>
    /// <b>Deliberately unbounded</b> — any <see cref="int"/> is accepted. There is no technical limit:
    /// the angle is simply scaled by the falloff, and large angles are fine. Past a few turns the spiral
    /// winds tighter than the pixel grid can represent and the middle dissolves into noise, but that is
    /// a look someone may want, not an error to prevent.
    /// <para>
    /// Whole degrees: a swirl gains nothing from finer steps, and an integer cannot be NaN.
    /// </para>
    /// </remarks>
    public int IntensityDegrees { get; }

    /// <summary>True when this would actually change the image.</summary>
    public bool HasEffect => Enabled && IntensityDegrees != 0;

    /// <summary>
    /// Rejects only what is incoherent. A NaN or infinity would turn every sample coordinate into NaN
    /// and blank the image; any finite percentage, however extreme, is a legitimate thing to ask for.
    /// </summary>
    private static void ThrowIfNotFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Must be a finite percentage.");
        }
    }
}
