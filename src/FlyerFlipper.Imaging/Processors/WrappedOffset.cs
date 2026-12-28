namespace FlyerFlipper.Imaging.Processors;

/// <summary>Pixel offsets along a side of the image that wraps around, for the glitch processors.</summary>
internal static class WrappedOffset
{
    /// <summary>
    /// A share of the side, in pixels. Whole turns are dropped first, so that no share is too large to convert.
    /// </summary>
    public static int ToPixels(double share, int length) => (int)Math.Round(share % 1.0 * length);

    /// <summary>The position from 0 up to <paramref name="length"/> that <paramref name="value"/> wraps around to.</summary>
    public static int Wrap(int value, int length) => ((value % length) + length) % length;
}
