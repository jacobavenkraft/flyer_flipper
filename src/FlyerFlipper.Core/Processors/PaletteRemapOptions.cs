using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Processors;

/// <summary>How a remapped colour gets its brightness (decision 36d).</summary>
public enum PaletteBrightness
{
    /// <summary>As bright as the new colour, with the original's shading relative to it: red can become a bright yellow.</summary>
    MatchNewColor,

    /// <summary>As bright as it was: only hue and strength of colour change.</summary>
    KeepOriginal,
}

/// <summary>Which version of the image decides what belongs to the theme (decision 36c).</summary>
public enum PaletteMatching
{
    /// <summary>
    /// The image before any step changed its colours. Theme colours get their new ones with the original's shading;
    /// everything else keeps what the steps before this one made of it.
    /// </summary>
    OriginalImage,

    /// <summary>The image as it reaches this step.</summary>
    ImageSoFar,
}

/// <summary>What the listed colours mean for each image (decision 36b).</summary>
public enum PaletteSource
{
    /// <summary>Exactly the colours listed.</summary>
    Fixed,

    /// <summary>
    /// In each image, the main colour closest to the listed one: "red" is deep red in one flyer and light red in the
    /// next. A listed colour an image has no match for is used as it is.
    /// </summary>
    AdjustPerImage,

    /// <summary>
    /// The listed colours are averages of all images, each with the <see cref="PaletteEntry.Range"/> of shades found when the
    /// images were scanned. The average becomes the new colour, darker and lighter shades become darker and lighter versions
    /// of it. Every image is treated the same.
    /// </summary>
    AverageOfImages,
}

/// <summary>One theme colour of the image and what it becomes.</summary>
public sealed record PaletteEntry
{
    public PaletteEntry(RgbColor source, RgbColor? target = null, bool keep = false, PaletteRange? range = null)
    {
        Source = source;
        Target = target;
        Keep = keep || target is null;
        Range = range;
    }

    [JsonRequired]
    public RgbColor Source { get; init; }

    /// <summary>The new colour, remembered but not used while <see cref="Keep"/> is on. Null if none was picked.</summary>
    public RgbColor? Target { get; }

    /// <summary>
    /// True to leave this colour as it is, which also protects it from its neighbours. Always true without a new colour.
    /// </summary>
    public bool Keep { get; }

    /// <summary>The shades found by a scan, or null. Only used with <see cref="PaletteSource.AverageOfImages"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PaletteRange? Range { get; }

    /// <summary>True when this colour is given a different one.</summary>
    [JsonIgnore] // derived, so not saved
    public bool IsRemapped => !Keep && Target != Source;
}

/// <summary>
/// Options for the palette remap processor: re-theme an image by giving its main colours new ones, keeping the
/// shading (decision 36).
/// </summary>
public sealed record PaletteRemapOptions
{
    /// <summary>What a new step starts with: the red, black and white flyer, with its red made blue.</summary>
    public static IReadOnlyList<PaletteEntry> DefaultColors { get; } = Array.AsReadOnly<PaletteEntry>(
    [
        new(new RgbColor(200, 16, 32), new RgbColor(24, 80, 208)),
        new(new RgbColor(0, 0, 0)),
        new(new RgbColor(255, 255, 255)),
    ]);

    public PaletteRemapOptions(
        IReadOnlyList<PaletteEntry>? colors = null,
        double tolerancePercent = 15,
        PaletteBrightness brightness = PaletteBrightness.MatchNewColor,
        PaletteMatching matchColorsIn = PaletteMatching.OriginalImage,
        PaletteSource sourcePalette = PaletteSource.Fixed)
    {
        if (!double.IsFinite(tolerancePercent) || tolerancePercent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tolerancePercent), tolerancePercent, "Must be a finite percentage, 0 or more.");
        }

        if (!Enum.IsDefined(brightness))
        {
            throw new ArgumentOutOfRangeException(nameof(brightness), brightness, "Unknown brightness setting.");
        }

        if (!Enum.IsDefined(matchColorsIn))
        {
            throw new ArgumentOutOfRangeException(nameof(matchColorsIn), matchColorsIn, "Unknown matching setting.");
        }

        if (!Enum.IsDefined(sourcePalette))
        {
            throw new ArgumentOutOfRangeException(nameof(sourcePalette), sourcePalette, "Unknown source palette setting.");
        }

        if (colors is not null && colors.Any(static c => c is null))
        {
            throw new ArgumentException("A colour is missing.", nameof(colors));
        }

        Colors = colors is null ? DefaultColors : Array.AsReadOnly(colors.ToArray());
        TolerancePercent = tolerancePercent;
        Brightness = brightness;
        MatchColorsIn = matchColorsIn;
        SourcePalette = sourcePalette;
    }

    /// <summary>The theme colours, in the order the user listed them; the order changes nothing. Can be empty.</summary>
    public IReadOnlyList<PaletteEntry> Colors { get; }

    /// <summary>
    /// How different a colour can be from the theme, its shades and its blends, and still be remapped, as a
    /// percentage of the difference between black and white. The change fades out over the outer half; anything
    /// further off stays as it is. At 0 nothing is remapped.
    /// </summary>
    public double TolerancePercent { get; }

    public PaletteBrightness Brightness { get; }

    public PaletteMatching MatchColorsIn { get; }

    public PaletteSource SourcePalette { get; }

    /// <summary>True when this could actually change the image.</summary>
    [JsonIgnore] // derived, so not saved
    public bool HasEffect => TolerancePercent > 0 && Colors.Any(static c => c.IsRemapped);

    /// <summary>
    /// These options without the new colours and ranges that are not used, so that two sets with the same result are equal.
    /// </summary>
    public PaletteRemapOptions WithoutUnusedColors()
        => WithColors([.. Colors.Select(c => new PaletteEntry(
            c.Source, c.IsRemapped ? c.Target : null, range: SourcePalette == PaletteSource.AverageOfImages ? c.Range : null))]);

    /// <summary>The same settings for another list of colours.</summary>
    public PaletteRemapOptions WithColors(IReadOnlyList<PaletteEntry> colors)
        => new(colors, TolerancePercent, Brightness, MatchColorsIn, SourcePalette);

    // A record compares its list by reference; settings need to know whether the colours really changed.
    public bool Equals(PaletteRemapOptions? other)
        => other is not null
            && TolerancePercent.Equals(other.TolerancePercent)
            && Brightness == other.Brightness
            && MatchColorsIn == other.MatchColorsIn
            && SourcePalette == other.SourcePalette
            && Colors.SequenceEqual(other.Colors);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(TolerancePercent);
        hash.Add(Brightness);
        hash.Add(MatchColorsIn);
        hash.Add(SourcePalette);
        foreach (var color in Colors)
        {
            hash.Add(color);
        }

        return hash.ToHashCode();
    }
}
