namespace FlyerFlipper.Core.Processors;

/// <summary>A theme colour of a whole folder: the average, and the range of shades it was found in.</summary>
public sealed record AverageColor(RgbColor Color, PaletteRange Range);

/// <summary>Works out what the main colours of many images have in common (Slice 24d).</summary>
public interface IPaletteAverager
{
    /// <summary>
    /// The theme colours, the one found in most images first. Each image counts equally; a colour found in fewer than one
    /// in ten images is left out. Thread-safe.
    /// </summary>
    /// <param name="palettes">The main colours of each image.</param>
    IReadOnlyList<AverageColor> Average(IReadOnlyList<IReadOnlyList<RgbColor>> palettes);
}
