using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// A colour in OKLab, where equal distances look about equally different: <paramref name="L"/> is lightness from
/// 0 (black) to 1 (white); <paramref name="A"/> and <paramref name="B"/> are the hue and strength, 0 for greys.
/// </summary>
internal readonly record struct OkLab(double L, double A, double B)
{
    /// <summary>Rounding allowance when asking whether sRGB can show a colour.</summary>
    private const double Slack = 1e-4;

    /// <summary>Linear light for sRGB values at even steps from 0 to 1: looking it up is far quicker than a power.</summary>
    private static readonly double[] Linear = [.. Enumerable.Range(0, 4098).Select(static i => ToLinearExactly(i / 4096.0))];

    public double Chroma => Math.Sqrt((A * A) + (B * B));

    public static OkLab FromColor(RgbColor c) => FromSrgb(c.R / 255.0, c.G / 255.0, c.B / 255.0);

    public static RgbColor ToColor(OkLab color)
    {
        var (r, g, b) = color.ToSrgb();
        return new RgbColor((byte)Math.Round(r * 255), (byte)Math.Round(g * 255), (byte)Math.Round(b * 255));
    }

    public static double Distance(OkLab x, OkLab y) => Math.Sqrt(DistanceSquared(x, y));

    public static double DistanceSquared(OkLab x, OkLab y)
    {
        var (l, a, b) = (x.L - y.L, x.A - y.A, x.B - y.B);
        return (l * l) + (a * a) + (b * b);
    }

    /// <summary>From sRGB values between 0 and 1.</summary>
    public static OkLab FromSrgb(double red, double green, double blue)
    {
        var (r, g, b) = (ToLinear(red), ToLinear(green), ToLinear(blue));
        var l = Math.Cbrt((0.4122214708 * r) + (0.5363325363 * g) + (0.0514459929 * b));
        var m = Math.Cbrt((0.2119034982 * r) + (0.6806995451 * g) + (0.1073969566 * b));
        var s = Math.Cbrt((0.0883024619 * r) + (0.2817188376 * g) + (0.6299787005 * b));
        return new OkLab(
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    /// <summary>
    /// To sRGB values between 0 and 1. A colour sRGB can't show is made less colourful until it can, which keeps
    /// its hue and brightness; simply cutting the values off would shift both.
    /// </summary>
    public (double Red, double Green, double Blue) ToSrgb()
    {
        var color = this with { L = Math.Clamp(L, 0, 1) };
        var linear = color.ToLinearRgb();
        if (!IsShowable(linear))
        {
            double shown = 0, tooStrong = 1;
            for (var i = 0; i < 12; i++)
            {
                var middle = (shown + tooStrong) / 2;
                if (IsShowable((color with { A = A * middle, B = B * middle }).ToLinearRgb()))
                {
                    shown = middle;
                }
                else
                {
                    tooStrong = middle;
                }
            }

            linear = (color with { A = A * shown, B = B * shown }).ToLinearRgb();
        }

        return (FromLinear(linear.R), FromLinear(linear.G), FromLinear(linear.B));
    }

    private (double R, double G, double B) ToLinearRgb()
    {
        var l = Cube(L + (0.3963377774 * A) + (0.2158037573 * B));
        var m = Cube(L - (0.1055613458 * A) - (0.0638541728 * B));
        var s = Cube(L - (0.0894841775 * A) - (1.2914855480 * B));
        return (
            (4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s),
            (-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s),
            (-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s));
    }

    private static bool IsShowable((double R, double G, double B) c)
        => c.R is >= -Slack and <= 1 + Slack && c.G is >= -Slack and <= 1 + Slack && c.B is >= -Slack and <= 1 + Slack;

    private static double Cube(double value) => value * value * value;

    private static double ToLinear(double value)
    {
        var position = value * 4096;
        var index = (int)position;
        return Linear[index] + ((Linear[index + 1] - Linear[index]) * (position - index));
    }

    private static double ToLinearExactly(double value)
        => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double FromLinear(double value)
    {
        value = Math.Clamp(value, 0, 1);
        return value <= 0.0031308 ? value * 12.92 : (1.055 * Math.Pow(value, 1 / 2.4)) - 0.055;
    }
}
