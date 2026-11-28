using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using SkiaSharp;

namespace FlyerFlipper.Imaging;

/// <summary>
/// PNG, JPEG and WebP through SkiaSharp's encoders; BMP through <see cref="BmpEncoder"/>, since SkiaSharp
/// has none (decision 28c).
/// </summary>
public sealed class SkiaImageEncoder : IImageEncoder
{
    public void Encode(ImageBuffer buffer, Stream destination, ImageEncodeOptions options)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Format == ImageFileFormat.Bmp)
        {
            BmpEncoder.Encode(buffer, destination);
            return;
        }

        var format = options.Format switch
        {
            ImageFileFormat.Jpeg => SKEncodedImageFormat.Jpeg,
            ImageFileFormat.Png => SKEncodedImageFormat.Png,
            ImageFileFormat.Webp => SKEncodedImageFormat.Webp,
            _ => throw new ArgumentOutOfRangeException(nameof(options), options.Format, null),
        };

        using var bitmap = SkiaImageBuffers.WrapPinned(buffer, out var pin);
        using (pin)
        using (var stream = new SKManagedWStream(destination))
        {
            // JPEG has no alpha; Skia ignores it, so transparent (premultiplied-zero) pixels come out black.
            if (!bitmap.Encode(stream, format, options.Quality))
            {
                throw new ImageEncodeException($"Could not encode the image as {ImageFileFormats.DisplayName(options.Format)}.");
            }
        }
    }
}
