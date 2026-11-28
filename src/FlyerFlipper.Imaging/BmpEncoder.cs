using System.Buffers.Binary;
using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Imaging;

/// <summary>
/// Writes Windows BMP files. SkiaSharp decodes BMP but has no BMP encoder, and the format is simple
/// enough to write directly (decision 28c).
/// </summary>
/// <remarks>
/// Opaque images are written as plain 24-bit BMPs, the form every reader understands. Images with any
/// transparency are written as 32-bit with a <c>BITMAPV4HEADER</c> declaring an alpha mask, since a
/// classic 32-bit BMP has no alpha by definition. Either way rows are stored bottom-up, as a positive
/// height requires, and colours are un-premultiplied: BMP stores straight alpha.
/// </remarks>
internal static class BmpEncoder
{
    private const int FileHeaderSize = 14;
    private const int InfoHeaderSize = 40;
    private const int V4HeaderSize = 108;
    private const int PixelsPerMetre = 2835; // 72 dpi, the conventional "no particular resolution".
    private const uint BiRgb = 0;
    private const uint BiBitfields = 3;
    private const uint LcsSrgb = 0x73524742; // 'sRGB'

    public static void Encode(ImageBuffer buffer, Stream destination)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(destination);
        if (buffer.Format != ImagePixelFormat.Bgra8888Premultiplied)
        {
            throw new NotSupportedException($"Unsupported pixel format {buffer.Format}.");
        }

        var pixels = buffer.Pixels.Span;
        var opaque = IsOpaque(pixels, buffer);
        var bytesPerPixel = opaque ? 3 : 4;
        var rowSize = ((buffer.Width * bytesPerPixel) + 3) & ~3;
        var imageSize = (long)rowSize * buffer.Height;
        var headerSize = FileHeaderSize + (opaque ? InfoHeaderSize : V4HeaderSize);
        var fileSize = headerSize + imageSize;
        if (fileSize > uint.MaxValue)
        {
            throw new NotSupportedException($"A {buffer.Width}x{buffer.Height} image is too large for a BMP file.");
        }

        var header = new byte[headerSize];
        WriteHeader(header, buffer, opaque, (uint)fileSize, (uint)imageSize);
        destination.Write(header);

        var row = new byte[rowSize];
        for (var y = buffer.Height - 1; y >= 0; y--)
        {
            var source = pixels.Slice(y * buffer.Stride, buffer.Width * 4);
            for (var x = 0; x < buffer.Width; x++)
            {
                var p = source.Slice(x * 4, 4);
                var o = x * bytesPerPixel;
                if (opaque)
                {
                    row[o] = p[0];
                    row[o + 1] = p[1];
                    row[o + 2] = p[2];
                }
                else
                {
                    var a = p[3];
                    row[o] = Unpremultiply(p[0], a);
                    row[o + 1] = Unpremultiply(p[1], a);
                    row[o + 2] = Unpremultiply(p[2], a);
                    row[o + 3] = a;
                }
            }

            destination.Write(row);
        }
    }

    private static bool IsOpaque(ReadOnlySpan<byte> pixels, ImageBuffer buffer)
    {
        for (var y = 0; y < buffer.Height; y++)
        {
            var row = pixels.Slice(y * buffer.Stride, buffer.Width * 4);
            for (var i = 3; i < row.Length; i += 4)
            {
                if (row[i] != 255)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Rounded, and clamped because a malformed buffer could hold a channel above its alpha.</summary>
    private static byte Unpremultiply(byte value, byte alpha)
        => alpha == 0 ? (byte)0 : (byte)Math.Min(255, ((value * 255) + (alpha / 2)) / alpha);

    private static void WriteHeader(Span<byte> h, ImageBuffer buffer, bool opaque, uint fileSize, uint imageSize)
    {
        // BITMAPFILEHEADER
        h[0] = (byte)'B';
        h[1] = (byte)'M';
        BinaryPrimitives.WriteUInt32LittleEndian(h[2..], fileSize);
        BinaryPrimitives.WriteUInt32LittleEndian(h[10..], (uint)h.Length); // pixel data offset

        // BITMAPINFOHEADER (the first 40 bytes of a V4 header too)
        var info = h[FileHeaderSize..];
        BinaryPrimitives.WriteUInt32LittleEndian(info, (uint)info.Length);
        BinaryPrimitives.WriteInt32LittleEndian(info[4..], buffer.Width);
        BinaryPrimitives.WriteInt32LittleEndian(info[8..], buffer.Height); // positive = bottom-up rows
        BinaryPrimitives.WriteUInt16LittleEndian(info[12..], 1); // planes
        BinaryPrimitives.WriteUInt16LittleEndian(info[14..], (ushort)(opaque ? 24 : 32));
        BinaryPrimitives.WriteUInt32LittleEndian(info[16..], opaque ? BiRgb : BiBitfields);
        BinaryPrimitives.WriteUInt32LittleEndian(info[20..], imageSize);
        BinaryPrimitives.WriteInt32LittleEndian(info[24..], PixelsPerMetre);
        BinaryPrimitives.WriteInt32LittleEndian(info[28..], PixelsPerMetre);
        // Colours used / important: zero, meaning "all".

        if (!opaque)
        {
            // BITMAPV4HEADER additions: channel masks for B,G,R,A byte order, and an sRGB colour space.
            BinaryPrimitives.WriteUInt32LittleEndian(info[40..], 0x00FF0000); // red
            BinaryPrimitives.WriteUInt32LittleEndian(info[44..], 0x0000FF00); // green
            BinaryPrimitives.WriteUInt32LittleEndian(info[48..], 0x000000FF); // blue
            BinaryPrimitives.WriteUInt32LittleEndian(info[52..], 0xFF000000); // alpha
            BinaryPrimitives.WriteUInt32LittleEndian(info[56..], LcsSrgb);
            // Endpoints and gamma: unused for sRGB, left zero.
        }
    }
}
