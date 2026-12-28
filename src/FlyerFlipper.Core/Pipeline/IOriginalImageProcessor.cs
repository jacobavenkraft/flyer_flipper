namespace FlyerFlipper.Core.Pipeline;

/// <summary>A processor that can look at the original image as well as at what the steps before it made of it.</summary>
public interface IOriginalImageProcessor : IImageProcessor
{
    /// <summary>
    /// True when, with its current settings, it wants <see cref="ProcessedImage.Original"/>. Read from background
    /// threads, for every image. The pipeline only does the extra work of keeping the original when this is true.
    /// </summary>
    bool NeedsOriginal { get; }
}
