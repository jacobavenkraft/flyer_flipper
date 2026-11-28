using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

/// <summary>Every format is checked by reading it back with the app's own loader.</summary>
public class SkiaImageEncoderTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly SkiaImageEncoder _encoder = new();
    private readonly SkiaImageLoader _loader = new();

    public void Dispose() => _temp.Dispose();

    /// <summary>Premultiplied BGRA from straight (B, G, R, A) values, with optional row padding.</summary>
    private static ImageBuffer Buffer(int width, int height, Func<int, int, (byte B, byte G, byte R, byte A)> pixel, int padding = 0)
    {
        var stride = (width * 4) + padding;
        var bytes = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (b, g, r, a) = pixel(x, y);
                var o = (y * stride) + (x * 4);
                bytes[o] = (byte)(((b * a) + 127) / 255);
                bytes[o + 1] = (byte)(((g * a) + 127) / 255);
                bytes[o + 2] = (byte)(((r * a) + 127) / 255);
                bytes[o + 3] = a;
            }
        }

        return new ImageBuffer(bytes, width, height, stride, ImagePixelFormat.Bgra8888Premultiplied);
    }

    /// <summary>A distinct opaque colour per pixel, so a swapped row, column or channel shows.</summary>
    private static ImageBuffer Distinct(int width, int height, int padding = 0)
        => Buffer(width, height, (x, y) => ((byte)(x * 40), (byte)(y * 60), (byte)(200 - (x * 10) - y), 255), padding);

    private byte[] EncodeBytes(ImageBuffer buffer, ImageFileFormat format, int quality = ImageEncodeOptions.DefaultQuality)
    {
        using var stream = new MemoryStream();
        _encoder.Encode(buffer, stream, new ImageEncodeOptions(format, quality));
        return stream.ToArray();
    }

    private ImageBuffer RoundTrip(ImageBuffer buffer, ImageFileFormat format, int quality = ImageEncodeOptions.DefaultQuality)
    {
        var path = _temp.CreateFile("out" + ImageFileFormats.Extension(format), EncodeBytes(buffer, format, quality));
        return _loader.Load(new ImageReference(path)).Buffer;
    }

    private static (byte B, byte G, byte R, byte A) PixelAt(ImageBuffer buffer, int x, int y)
    {
        var span = buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4);
        return (span[0], span[1], span[2], span[3]);
    }

    private static void AssertSamePixels(ImageBuffer expected, ImageBuffer actual, int tolerance)
    {
        Assert.Equal(expected.Width, actual.Width);
        Assert.Equal(expected.Height, actual.Height);
        for (var y = 0; y < expected.Height; y++)
        {
            for (var x = 0; x < expected.Width; x++)
            {
                var e = PixelAt(expected, x, y);
                var a = PixelAt(actual, x, y);
                Assert.True(
                    Math.Abs(e.B - a.B) <= tolerance && Math.Abs(e.G - a.G) <= tolerance
                        && Math.Abs(e.R - a.R) <= tolerance && Math.Abs(e.A - a.A) <= tolerance,
                    $"pixel ({x},{y}): expected {e}, got {a}");
            }
        }
    }

    [Theory]
    [InlineData(ImageFileFormat.Png)]
    [InlineData(ImageFileFormat.Bmp)]
    public void LosslessFormats_RoundTripExactly(ImageFileFormat format)
    {
        // Width 3: a 24-bit BMP row is 9 bytes, padded to 12, so row padding is exercised.
        var original = Distinct(3, 2);

        AssertSamePixels(original, RoundTrip(original, format), tolerance: 0);
    }

    [Theory]
    [InlineData(ImageFileFormat.Png)]
    [InlineData(ImageFileFormat.Bmp)]
    [InlineData(ImageFileFormat.Jpeg)]
    [InlineData(ImageFileFormat.Webp)]
    public void BufferRowPadding_IsNotWrittenAsPixels(ImageFileFormat format)
    {
        var padded = Distinct(5, 4, padding: 12);
        var decoded = RoundTrip(padded, format, quality: 100);

        Assert.Equal(5, decoded.Width);
        Assert.Equal(4, decoded.Height);
    }

    [Theory]
    [InlineData(ImageFileFormat.Jpeg)]
    [InlineData(ImageFileFormat.Webp)]
    public void LossyFormats_KeepSizeAndColour(ImageFileFormat format)
    {
        // A flat colour: lossy codecs are judged on the colour, not on per-pixel detail.
        var original = Buffer(16, 16, (_, _) => (40, 120, 220, 255));

        AssertSamePixels(original, RoundTrip(original, format), tolerance: 8);
    }

    [Fact]
    public void Quality_ChangesTheJpegFile()
    {
        var original = Distinct(32, 32);

        Assert.True(EncodeBytes(original, ImageFileFormat.Jpeg, quality: 10).Length
            < EncodeBytes(original, ImageFileFormat.Jpeg, quality: 100).Length);
    }

    [Fact]
    public void Bmp_OpaqueImage_IsPlain24Bit()
    {
        var bytes = EncodeBytes(Distinct(3, 2), ImageFileFormat.Bmp);

        Assert.Equal((byte)'B', bytes[0]);
        Assert.Equal((byte)'M', bytes[1]);
        Assert.Equal(bytes.Length, BitConverter.ToInt32(bytes, 2));
        Assert.Equal(54, BitConverter.ToInt32(bytes, 10));  // pixel offset: 14 + 40
        Assert.Equal(40, BitConverter.ToInt32(bytes, 14));  // BITMAPINFOHEADER
        Assert.Equal(24, BitConverter.ToInt16(bytes, 28));  // bits per pixel
        Assert.Equal(0, BitConverter.ToInt32(bytes, 30));   // BI_RGB
        Assert.Equal(54 + (12 * 2), bytes.Length);          // 9-byte rows padded to 12
    }

    [Fact]
    public void Bmp_TransparentImage_Is32BitWithAnAlphaMask()
    {
        var bytes = EncodeBytes(Buffer(2, 2, (x, _) => (10, 20, 30, (byte)(x == 0 ? 255 : 128))), ImageFileFormat.Bmp);

        Assert.Equal(122, BitConverter.ToInt32(bytes, 10));      // 14 + 108
        Assert.Equal(108, BitConverter.ToInt32(bytes, 14));      // BITMAPV4HEADER
        Assert.Equal(32, BitConverter.ToInt16(bytes, 28));
        Assert.Equal(3, BitConverter.ToInt32(bytes, 30));        // BI_BITFIELDS
        Assert.Equal(unchecked((int)0xFF000000), BitConverter.ToInt32(bytes, 66)); // alpha mask
    }

    [Fact]
    public void Bmp_TransparentImage_RoundTripsItsAlpha()
    {
        // Partial alpha, including fully transparent and a dark semi-transparent pixel, where
        // un-premultiplying and re-premultiplying is most likely to drift.
        var original = Buffer(4, 2, (x, y) =>
        {
            var alpha = (byte)(new[] { 255, 200, 64, 0 }[x]);
            return y == 0 ? ((byte)30, (byte)140, (byte)250, alpha) : ((byte)3, (byte)7, (byte)11, alpha);
        });

        AssertSamePixels(original, RoundTrip(original, ImageFileFormat.Bmp), tolerance: 1);
    }

    [Fact]
    public void Bmp_RowsAreStoredBottomUp()
    {
        // One red row over one blue row: the first stored row must be the blue (bottom) one.
        var bytes = EncodeBytes(Buffer(1, 2, (_, y) => y == 0 ? ((byte)0, (byte)0, (byte)255, (byte)255) : ((byte)255, (byte)0, (byte)0, (byte)255)), ImageFileFormat.Bmp);

        Assert.Equal(new byte[] { 255, 0, 0 }, bytes[54..57]);   // blue, as B,G,R
        Assert.Equal(new byte[] { 0, 0, 255 }, bytes[58..61]);   // red, after 1 byte of padding
    }
}
