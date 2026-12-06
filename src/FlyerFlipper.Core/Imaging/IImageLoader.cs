using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Imaging;

public interface IImageLoader
{
    /// <summary>
    /// Decodes <paramref name="reference"/> into memory. CPU- and IO-bound; call off the UI thread.
    /// </summary>
    /// <exception cref="ImageLoadException">The file could not be decoded.</exception>
    /// <exception cref="IOException">The file could not be read.</exception>
    SourceImage Load(ImageReference reference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Decodes <paramref name="reference"/> at a reduced size when the format allows it, for thumbnails
    /// (decision 30d). It returns the smallest decode the codec offers whose longer edge is still at least
    /// <paramref name="minimumLongEdge"/>. The result is full size when the image is already that small or
    /// the format cannot scale while decoding (PNG, BMP). CPU- and IO-bound; call off the UI thread.
    /// </summary>
    /// <exception cref="ImageLoadException">The file could not be decoded.</exception>
    /// <exception cref="IOException">The file could not be read.</exception>
    SourceImage LoadAtLeast(ImageReference reference, int minimumLongEdge, CancellationToken cancellationToken = default);
}
