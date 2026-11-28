using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Core.Export;

public interface IImageEncoder
{
    /// <summary>Writes <paramref name="buffer"/> to <paramref name="destination"/> in the requested format.</summary>
    /// <exception cref="ImageEncodeException">The image could not be encoded.</exception>
    void Encode(ImageBuffer buffer, Stream destination, ImageEncodeOptions options);
}

/// <summary>Encoding failed for a reason that is not an I/O error.</summary>
public sealed class ImageEncodeException(string message) : Exception(message);
