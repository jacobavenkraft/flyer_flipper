namespace FlyerFlipper.Core.Export;

/// <summary>How a processed image is encoded to a file.</summary>
public sealed record ImageEncodeOptions
{
    public const int DefaultQuality = 90;

    public ImageEncodeOptions(ImageFileFormat format, int quality = DefaultQuality)
    {
        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format), format, null);
        }

        // 0–100 is the whole scale, not a taste limit (decision 27): outside it is not a quality at all.
        ArgumentOutOfRangeException.ThrowIfNegative(quality);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quality, 100);

        Format = format;
        Quality = quality;
    }

    public ImageFileFormat Format { get; }

    /// <summary>0–100 for the lossy formats (JPEG, WebP); ignored by PNG and BMP.</summary>
    public int Quality { get; }
}
