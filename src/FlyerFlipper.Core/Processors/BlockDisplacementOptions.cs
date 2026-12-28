using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>
/// Options for the block displacement processor: random rectangles of the image show a piece of it from
/// somewhere else, like a corrupted video file.
/// </summary>
/// <remarks>
/// Nothing here is capped for taste (decision 27). The only rejections are values that are not numbers at
/// all, or that are smaller than nothing.
/// </remarks>
public sealed record BlockDisplacementOptions
{
    /// <summary>
    /// A practical span for the coverage spinner. <b>Not</b> a validation rule: the options accept any finite
    /// percentage from 0 up.
    /// </summary>
    public const double SuggestedCoverageRange = 500;

    public BlockDisplacementOptions(
        double coveragePercent = 20,
        double blockWidthPercent = 12,
        double blockHeightPercent = 6,
        double distancePercent = 15,
        int seed = 1)
    {
        ThrowIfNotAnAmount(coveragePercent, nameof(coveragePercent));
        ThrowIfNotAnAmount(blockWidthPercent, nameof(blockWidthPercent));
        ThrowIfNotAnAmount(blockHeightPercent, nameof(blockHeightPercent));
        ThrowIfNotAnAmount(distancePercent, nameof(distancePercent));

        CoveragePercent = coveragePercent;
        BlockWidthPercent = blockWidthPercent;
        BlockHeightPercent = blockHeightPercent;
        DistancePercent = distancePercent;
        Seed = seed;
    }

    /// <summary>
    /// The blocks' total area, as a percentage of the image. Blocks can overlap, so they hide less than this:
    /// about 18% of the image at 20, 63% at 100 and 95% at 300. Anything above 0 gives at least one block.
    /// </summary>
    public double CoveragePercent { get; }

    /// <summary>
    /// The typical width of a block, as a percentage of the image's width. Actual blocks vary from a quarter of
    /// this to one and three quarters. A block is never smaller than a pixel, so 0 is the finest.
    /// </summary>
    public double BlockWidthPercent { get; }

    /// <summary>The typical height of a block, as a percentage of the image's height; varies like the width.</summary>
    public double BlockHeightPercent { get; }

    /// <summary>
    /// The furthest a block's contents can come from, as a percentage of the image's width sideways and of its
    /// height up or down. The image wraps around at its edges.
    /// </summary>
    public double DistancePercent { get; }

    /// <summary>
    /// Picks the pattern. The same number always gives the same image the same blocks, which is what makes an
    /// exported file match its preview.
    /// </summary>
    public int Seed { get; }

    /// <summary>True when this could actually change the image.</summary>
    [JsonIgnore] // derived, so not saved
    public bool HasEffect => CoveragePercent > 0 && DistancePercent > 0;

    private static void ThrowIfNotAnAmount(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Must be a finite percentage, 0 or more.");
        }
    }
}
