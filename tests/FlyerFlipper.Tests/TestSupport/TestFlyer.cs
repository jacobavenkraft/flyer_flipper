using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>Made-up flyers: horizontal bands of colour, each covering a share of the height.</summary>
internal static class TestFlyer
{
    public static ImageBuffer Bands(int width, int height, params (RgbColor Color, double Share)[] bands)
        => Draw(width, height, (_, y) =>
        {
            foreach (var (color, share) in bands)
            {
                if (y < share)
                {
                    return color;
                }

                y -= share;
            }

            return bands[^1].Color;
        });

    /// <summary>Opaque; <paramref name="colorAt"/> gets positions from 0 up to 1.</summary>
    public static ImageBuffer Draw(int width, int height, Func<double, double, RgbColor> colorAt)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            var c = colorAt((double)(i % width) / width, (i / width) / (double)height);
            (pixels[i * 4], pixels[(i * 4) + 1], pixels[(i * 4) + 2], pixels[(i * 4) + 3]) = (c.B, c.G, c.R, 255);
        }

        return new ImageBuffer(pixels, width, height, width * 4, ImagePixelFormat.Bgra8888Premultiplied);
    }

    public static RgbColor Mix(RgbColor from, RgbColor to, double share)
    {
        return new RgbColor(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B));

        byte Channel(byte a, byte b) => (byte)Math.Round(a + ((b - a) * share));
    }
}
