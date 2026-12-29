using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>
/// The shades of one theme colour found across a folder (decision 36b): from the darkest over the listed colour to the
/// lightest, and what lies close to that.
/// </summary>
public sealed record PaletteRange
{
    public PaletteRange(RgbColor darkest, RgbColor lightest, double spreadPercent = 0)
    {
        if (!double.IsFinite(spreadPercent) || spreadPercent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spreadPercent), spreadPercent, "Must be a finite percentage, 0 or more.");
        }

        Darkest = darkest;
        Lightest = lightest;
        SpreadPercent = spreadPercent;
    }

    [JsonRequired]
    public RgbColor Darkest { get; init; }

    [JsonRequired]
    public RgbColor Lightest { get; init; }

    /// <summary>How far the found colours lie from the line through the three, at most. Measured as the tolerance is.</summary>
    public double SpreadPercent { get; }
}
