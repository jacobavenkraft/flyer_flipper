using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// The value flowing through the <see cref="IImageProcessingPipeline"/>: pixels plus string metadata.
/// Deliberately made of plain, ABI-friendly parts (no Avalonia or SkiaSharp types) so it can cross the
/// future native-plugin boundary.
/// </summary>
public sealed record ProcessedImage
{
    public ProcessedImage(ImageBuffer buffer, IReadOnlyDictionary<string, string> metadata)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(metadata);
        Buffer = buffer;
        Metadata = metadata;
    }

    public ImageBuffer Buffer { get; init; }

    public IReadOnlyDictionary<string, string> Metadata { get; init; }

    /// <summary>
    /// The image as decoded, with only the steps so far that move pixels applied to it, so that it lines up with
    /// <see cref="Buffer"/>. The same buffer while no step has changed any colours. Only set for a processor that asks
    /// for it (<see cref="IOriginalImageProcessor"/>); null otherwise.
    /// </summary>
    public ImageBuffer? Original { get; init; }

    /// <summary>
    /// Set when this run is only for a preview (a thumbnail, or finding colours) with this longest edge, null when the
    /// result is the real one. The image may have been decoded smaller than it is, so a step that sets a size gives the
    /// right proportions rather than the real size, and doesn't enlarge past this.
    /// </summary>
    public int? PreviewEdge { get; init; }

    /// <summary>
    /// Starts a pipeline run from a decoded image, recording where it came from. <paramref name="previewEdge"/> is
    /// <see cref="PreviewEdge"/>.
    /// </summary>
    public static ProcessedImage FromSource(SourceImage source, int? previewEdge = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new ProcessedImage(
            source.Buffer,
            new Dictionary<string, string>
            {
                [ImageMetadataKeys.SourcePath] = source.Reference.FullPath,
                [ImageMetadataKeys.SourceFileName] = source.Reference.FileName,
            })
        {
            PreviewEdge = previewEdge,
        };
    }

    /// <summary>Returns a copy with <paramref name="key"/> set to <paramref name="value"/>.</summary>
    public ProcessedImage WithMetadata(string key, string value)
    {
        var metadata = new Dictionary<string, string>(Metadata) { [key] = value };
        return this with { Metadata = metadata };
    }
}
