using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using SkiaSharp;

namespace FlyerFlipper.Imaging;

/// <summary>
/// Decodes JPG, PNG, BMP and WebP via SkiaSharp's built-in codecs and applies EXIF orientation.
/// </summary>
public sealed class SkiaImageLoader : IImageLoader
{
    /// <summary>
    /// Scales tried for a reduced decode, besides the exact one asked for. JPEG decodes at eighths
    /// (libjpeg-turbo's DCT scaling); WebP at any scale; PNG and BMP only at full size.
    /// </summary>
    private static readonly float[] CandidateScales = [0.125f, 0.25f, 0.375f, 0.5f, 0.625f, 0.75f, 0.875f];

    public SourceImage Load(ImageReference reference, CancellationToken cancellationToken = default)
        => Decode(reference, minimumLongEdge: null, cancellationToken);

    public SourceImage LoadAtLeast(ImageReference reference, int minimumLongEdge, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumLongEdge);
        return Decode(reference, minimumLongEdge, cancellationToken);
    }

    private static SourceImage Decode(ImageReference reference, int? minimumLongEdge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        cancellationToken.ThrowIfCancellationRequested();

        using var stream = File.OpenRead(reference.FullPath);
        using var codec = SKCodec.Create(stream, out var createResult)
            ?? throw new ImageLoadException($"Unsupported or corrupt image '{reference.FileName}' ({createResult}).");

        var size = minimumLongEdge is { } edge ? ReducedSize(codec, edge) : codec.Info.Size;
        var info = SkiaImageBuffers.CreateInfo(size.Width, size.Height);

        // Decoded straight into the buffer (decision 30g): no intermediate bitmap to copy out of.
        var decoded = SkiaImageBuffers.Allocate(info.Width, info.Height);
        SKCodecResult result;
        unsafe
        {
            using var pin = decoded.Pixels.Pin();
            result = codec.GetPixels(info, (nint)pin.Pointer, decoded.Stride, SKCodecOptions.Default);
        }

        // IncompleteInput still yields a usable (partially filled) image, as in browsers/viewers.
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            throw new ImageLoadException($"Failed to decode '{reference.FileName}' ({result}).");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (codec.EncodedOrigin is SKEncodedOrigin.TopLeft)
        {
            return new SourceImage(reference, decoded);
        }

        using var wrapped = SkiaImageBuffers.WrapPinned(decoded, out var wrappedPin);
        using (wrappedPin)
        {
            using var oriented = SkiaOrientation.Apply(wrapped, codec.EncodedOrigin)!;
            return new SourceImage(reference, SkiaImageBuffers.ToImageBuffer(oriented));
        }
    }

    /// <summary>
    /// The smallest size the codec can decode to directly whose longer edge is still at least
    /// <paramref name="minimumLongEdge"/>; the full size when nothing smaller qualifies.
    /// Orientation only swaps the edges, so the longer edge is the same before and after it.
    /// </summary>
    internal static SKSizeI ReducedSize(SKCodec codec, int minimumLongEdge)
    {
        var full = codec.Info.Size;
        var longEdge = Math.Max(full.Width, full.Height);
        if (longEdge <= minimumLongEdge)
        {
            return full;
        }

        var best = full;
        foreach (var scale in CandidateScales.Prepend((float)minimumLongEdge / longEdge))
        {
            var size = codec.GetScaledDimensions(scale);
            if (Math.Max(size.Width, size.Height) >= minimumLongEdge
                && (long)size.Width * size.Height < (long)best.Width * best.Height)
            {
                best = size;
            }
        }

        return best;
    }
}
