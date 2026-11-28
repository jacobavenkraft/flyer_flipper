namespace FlyerFlipper.Core.Export;

/// <summary>A file format processed images can be saved in — the same set the app reads (decision 28c).</summary>
public enum ImageFileFormat
{
    Jpeg,
    Png,
    Bmp,
    Webp,
}

/// <summary>Extension and naming rules for <see cref="ImageFileFormat"/>.</summary>
public static class ImageFileFormats
{
    public static IReadOnlyList<ImageFileFormat> All { get; } =
        [ImageFileFormat.Jpeg, ImageFileFormat.Png, ImageFileFormat.Bmp, ImageFileFormat.Webp];

    /// <summary>The extension written for <paramref name="format"/>, with its leading dot.</summary>
    public static string Extension(ImageFileFormat format) => format switch
    {
        ImageFileFormat.Jpeg => ".jpg",
        ImageFileFormat.Png => ".png",
        ImageFileFormat.Bmp => ".bmp",
        ImageFileFormat.Webp => ".webp",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };

    /// <summary>Every extension recognised as <paramref name="format"/>, preferred first, with leading dots.</summary>
    public static IReadOnlyList<string> Extensions(ImageFileFormat format) => format switch
    {
        ImageFileFormat.Jpeg => [".jpg", ".jpeg"],
        _ => [Extension(format)],
    };

    public static string DisplayName(ImageFileFormat format) => format switch
    {
        ImageFileFormat.Jpeg => "JPEG image",
        ImageFileFormat.Png => "PNG image",
        ImageFileFormat.Bmp => "BMP image",
        ImageFileFormat.Webp => "WebP image",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };

    /// <summary>Whether <see cref="ImageEncodeOptions.Quality"/> has any effect for <paramref name="format"/>.</summary>
    public static bool UsesQuality(ImageFileFormat format) => format is ImageFileFormat.Jpeg or ImageFileFormat.Webp;

    /// <summary>The format implied by <paramref name="path"/>'s extension (case-insensitive).</summary>
    public static bool TryFromPath(string? path, out ImageFileFormat format)
    {
        var extension = Path.GetExtension(path);
        foreach (var candidate in All)
        {
            foreach (var known in Extensions(candidate))
            {
                if (string.Equals(extension, known, StringComparison.OrdinalIgnoreCase))
                {
                    format = candidate;
                    return true;
                }
            }
        }

        format = default;
        return false;
    }
}
