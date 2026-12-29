using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Processors;

/// <summary>Finds the main colours of images as one palette step sees them.</summary>
public interface IImagePaletteReaders
{
    /// <summary>
    /// A reader for the step that <paramref name="step"/> belongs to: it looks at images as decoded, or as they reach that
    /// step. The steps above it are copied now, so later changes to them don't matter. Call on the UI thread.
    /// </summary>
    IImagePaletteReader Open(IProcessorSettings step, PaletteMatching matching);
}

/// <summary>Reads any number of images, also several at once. Dispose when all are done.</summary>
public interface IImagePaletteReader : IDisposable
{
    IReadOnlyList<RgbColor> Read(ImageReference image, CancellationToken cancellationToken);
}
