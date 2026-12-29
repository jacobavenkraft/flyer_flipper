using System.Buffers;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>Finds an image's main colours by taking the most prominent one, setting aside all it accounts for, and repeating.</summary>
/// <remarks>
/// It works on a small averaged copy of a fixed size, so a thumbnail and the full picture give practically the same
/// colours, and noise evens out. A colour accounts for its shades and tints (its mixes with black and white, which is
/// also how <see cref="PaletteMap"/> sees them), and two colours for the blends between them.
/// </remarks>
public sealed class PaletteDetector : IPaletteDetector
{
    private const int MostColors = 6;

    /// <summary>Longest side of the copy that is looked at.</summary>
    private const int SampleEdge = 128;

    /// <summary>The share of the image a colour (with what looks nearly the same) must cover to count.</summary>
    private const double SmallestShare = 0.01;

    /// <summary>Colours less colourful than this count as black, grey or white. As in <see cref="PaletteMap"/>.</summary>
    private const double NeutralChroma = 0.05;

    /// <summary>How far apart (in OKLab) two colours can be and still add to each other's prominence.</summary>
    private const double Nearby = 0.06;

    /// <summary>How far a colour can be from a mix of found colours and still be accounted for by it.</summary>
    private const double SameColor = 0.06;

    /// <summary>The same for the brightness of blacks, greys and whites.</summary>
    private const double SameBrightness = 0.12;

    /// <summary>How far a hue can be from the listed colour's: red matches deep and light reds, not orange.</summary>
    private const double MostHueDifference = 20 * Math.PI / 180;

    /// <summary>How far the brightness of a black, grey or white can be from the listed one's.</summary>
    private const double MostBrightnessDifference = 0.25;

    private readonly record struct Bin(double R, double G, double B, OkLab Lab, double Weight)
    {
        public bool IsNeutral => Lab.Chroma < NeutralChroma;
    }

    public IReadOnlyList<RgbColor> Detect(ImageBuffer image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Format != ImagePixelFormat.Bgra8888Premultiplied)
        {
            throw new NotSupportedException($"Unsupported pixel format {image.Format}.");
        }

        var (width, height) = ThumbnailSizing.Fit(image.Width, image.Height, SampleEdge);
        var rented = ArrayPool<int>.Shared.Rent(width * height);
        try
        {
            var samples = rented.AsSpan(0, Sample(image, width, height, rented));
            return samples.IsEmpty ? [] : FindMainColors(samples);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rented);
        }
    }

    public IReadOnlyList<int> Match(IReadOnlyList<RgbColor> listed, IReadOnlyList<RgbColor> detected)
    {
        ArgumentNullException.ThrowIfNull(listed);
        ArgumentNullException.ThrowIfNull(detected);

        var pairs = new List<(double Distance, int Listed, int Detected)>();
        for (var i = 0; i < listed.Count; i++)
        {
            for (var j = 0; j < detected.Count; j++)
            {
                var (a, b) = (ToLab(listed[i]), ToLab(detected[j]));
                if (CanStandFor(a, b))
                {
                    pairs.Add((Distance(a, b), i, j));
                }
            }
        }

        // The closest pairs first, so that two listed reds don't both end up as the image's only red.
        var matches = Enumerable.Repeat(-1, listed.Count).ToArray();
        var taken = new bool[detected.Count];
        foreach (var (_, i, j) in pairs.OrderBy(static p => p.Distance))
        {
            if (matches[i] < 0 && !taken[j])
            {
                matches[i] = j;
                taken[j] = true;
            }
        }

        return matches;
    }

    private static bool CanStandFor(OkLab listed, OkLab detected)
    {
        var isNeutral = listed.Chroma < NeutralChroma;
        if (isNeutral != detected.Chroma < NeutralChroma)
        {
            return false;
        }

        return isNeutral
            ? Math.Abs(listed.L - detected.L) <= MostBrightnessDifference
            : Math.Abs(Math.IEEERemainder(Hue(listed) - Hue(detected), 2 * Math.PI)) <= MostHueDifference;

        static double Hue(OkLab c) => Math.Atan2(c.B, c.A);
    }

    /// <summary>Averages the image down to the given size, as 0xRRGGBB values. Mostly transparent spots are left out.</summary>
    /// <returns>How many values were written.</returns>
    private static int Sample(ImageBuffer image, int width, int height, int[] samples)
    {
        var pixels = image.Pixels.Span;
        Span<long> sums = stackalloc long[width * 4]; // at most SampleEdge wide
        var count = 0;
        for (var y = 0; y < height; y++)
        {
            sums.Clear();
            var top = (int)((long)y * image.Height / height);
            var bottom = (int)((long)(y + 1) * image.Height / height);
            for (var row = top; row < bottom; row++)
            {
                var line = pixels.Slice(row * image.Stride, image.Width * 4);
                for (var x = 0; x < width; x++)
                {
                    var left = (int)((long)x * image.Width / width) * 4;
                    var right = (int)((long)(x + 1) * image.Width / width) * 4;
                    long blue = 0, green = 0, red = 0, alpha = 0;
                    for (var i = left; i < right; i += 4)
                    {
                        blue += line[i];
                        green += line[i + 1];
                        red += line[i + 2];
                        alpha += line[i + 3];
                    }

                    sums[x * 4] += blue;
                    sums[(x * 4) + 1] += green;
                    sums[(x * 4) + 2] += red;
                    sums[(x * 4) + 3] += alpha;
                }
            }

            for (var x = 0; x < width; x++)
            {
                var left = (int)((long)x * image.Width / width);
                var right = (int)((long)(x + 1) * image.Width / width);
                var alpha = sums[(x * 4) + 3];
                if (alpha * 2 < (long)(right - left) * (bottom - top) * 255)
                {
                    continue;
                }

                samples[count++] = (Channel(sums[(x * 4) + 2], alpha) << 16) | (Channel(sums[(x * 4) + 1], alpha) << 8) | Channel(sums[x * 4], alpha);
            }
        }

        return count;

        static int Channel(long sum, long alpha) => (int)Math.Min(255, ((sum * 255) + (alpha / 2)) / alpha);
    }

    private static List<RgbColor> FindMainColors(ReadOnlySpan<int> samples)
    {
        var bins = ToBins(samples);
        var accountedFor = new bool[bins.Length];
        var found = new List<Bin>();
        var colors = new List<RgbColor>();
        while (found.Count < MostColors && MostProminent(bins, accountedFor, samples.Length * SmallestShare) is { } peak)
        {
            var color = ExactColor(samples, bins[peak].Lab);
            colors.Add(color);
            var (r, g, b) = (color.R / 255.0, color.G / 255.0, color.B / 255.0);
            found.Add(new Bin(r, g, b, OkLab.FromSrgb(r, g, b), 0));
            accountedFor[peak] = true; // whatever rounding makes of it, so that this ends
            for (var i = 0; i < bins.Length; i++)
            {
                accountedFor[i] = accountedFor[i] || IsAccountedFor(bins[i], found);
            }
        }

        return colors;
    }

    /// <summary>Groups the samples into 16 steps per channel, each group with its average colour.</summary>
    private static Bin[] ToBins(ReadOnlySpan<int> samples)
    {
        var groups = new Dictionary<int, (long R, long G, long B, int Count)>();
        foreach (var sample in samples)
        {
            var key = (sample >> 4) & 0x0F0F0F;
            var (r, g, b, n) = groups.GetValueOrDefault(key);
            groups[key] = (r + (sample >> 16), g + ((sample >> 8) & 0xFF), b + (sample & 0xFF), n + 1);
        }

        return [.. groups.OrderBy(static p => p.Key).Select(static p =>
        {
            var scale = 1 / (255.0 * p.Value.Count);
            var (r, g, b) = (p.Value.R * scale, p.Value.G * scale, p.Value.B * scale);
            return new Bin(r, g, b, OkLab.FromSrgb(r, g, b), p.Value.Count);
        })];
    }

    /// <summary>
    /// The bin with the most around it that isn't accounted for yet, or null when none has enough. Strong colours, and
    /// real black and white, count for more than muted ones and greys: a gradient should give its vivid end.
    /// </summary>
    private static int? MostProminent(Bin[] bins, bool[] accountedFor, double smallest)
    {
        int? best = null;
        var bestScore = 0.0;
        for (var i = 0; i < bins.Length; i++)
        {
            if (accountedFor[i])
            {
                continue;
            }

            var weight = 0.0;
            for (var j = 0; j < bins.Length; j++)
            {
                if (!accountedFor[j])
                {
                    var distance = DistanceSquared(bins[i].Lab, bins[j].Lab) / (Nearby * Nearby);
                    weight += distance < 1 ? bins[j].Weight * (1 - distance) : 0;
                }
            }

            var lab = bins[i].Lab;
            var score = weight * (bins[i].IsNeutral ? 0.5 + (Math.Abs(lab.L - 0.5) * 2) : Math.Min(1.5, 0.5 + (lab.Chroma * 5)));
            if (weight >= smallest && score > bestScore)
            {
                (best, bestScore) = (i, score);
            }
        }

        return best;
    }

    /// <summary>The commonest exact colour around a peak if there is a clear one (a flat area), otherwise the average.</summary>
    private static RgbColor ExactColor(ReadOnlySpan<int> samples, OkLab peak)
    {
        const double Close = Nearby / 2;
        var rented = ArrayPool<int>.Shared.Rent(samples.Length);
        try
        {
            var count = 0;
            long red = 0, green = 0, blue = 0;
            foreach (var sample in samples)
            {
                if (DistanceSquared(ToLab(ToColor(sample)), peak) <= Close * Close)
                {
                    rented[count++] = sample;
                    red += sample >> 16;
                    green += (sample >> 8) & 0xFF;
                    blue += sample & 0xFF;
                }
            }

            if (count == 0)
            {
                var (r, g, b) = peak.ToSrgb();
                return new RgbColor((byte)Math.Round(r * 255), (byte)Math.Round(g * 255), (byte)Math.Round(b * 255));
            }

            var near = rented.AsSpan(0, count);
            near.Sort();
            int commonest = near[0], most = 0, run = 0;
            for (var i = 0; i < near.Length; i++)
            {
                run = i > 0 && near[i] == near[i - 1] ? run + 1 : 1;
                if (run > most)
                {
                    (commonest, most) = (near[i], run);
                }
            }

            return most * 4 >= count
                ? ToColor(commonest)
                : new RgbColor((byte)((red + (count / 2)) / count), (byte)((green + (count / 2)) / count), (byte)((blue + (count / 2)) / count));
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rented);
        }
    }

    private static bool IsAccountedFor(Bin bin, List<Bin> found)
    {
        if (bin.IsNeutral)
        {
            // Like a found one, or a grey between two of them.
            var neutrals = found.Where(static f => f.IsNeutral).Select(static f => f.Lab.L).ToArray();
            return neutrals.Any(l => Math.Abs(l - bin.Lab.L) <= SameBrightness)
                || (neutrals.Any(l => l < bin.Lab.L) && neutrals.Any(l => l > bin.Lab.L));
        }

        for (var i = 0; i < found.Count; i++)
        {
            if (!found[i].IsNeutral && IsShadeOrTint(bin, found[i]))
            {
                return true;
            }

            for (var j = i + 1; j < found.Count; j++)
            {
                if (!(found[i].IsNeutral && found[j].IsNeutral) && IsBlend(bin, found[i], found[j]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether a colour is about some amount of <paramref name="of"/> plus some amount of white.</summary>
    private static bool IsShadeOrTint(Bin bin, Bin of)
    {
        // The closest such mix, by least squares.
        var cc = (of.R * of.R) + (of.G * of.G) + (of.B * of.B);
        var cw = of.R + of.G + of.B;
        var bc = (bin.R * of.R) + (bin.G * of.G) + (bin.B * of.B);
        var bw = bin.R + bin.G + bin.B;
        var determinant = (cc * 3) - (cw * cw); // not 0: the colour isn't grey
        var amount = Math.Clamp(((bc * 3) - (bw * cw)) / determinant, 0, 2);
        var white = Math.Clamp((bw - (amount * cw)) / 3, 0, 1);
        return IsClose(bin, (of.R * amount) + white, (of.G * amount) + white, (of.B * amount) + white);
    }

    private static bool IsBlend(Bin bin, Bin from, Bin to)
    {
        var (r, g, b) = (to.R - from.R, to.G - from.G, to.B - from.B);
        var length = (r * r) + (g * g) + (b * b);
        if (length == 0)
        {
            return false;
        }

        var along = Math.Clamp((((bin.R - from.R) * r) + ((bin.G - from.G) * g) + ((bin.B - from.B) * b)) / length, 0, 1);
        return IsClose(bin, from.R + (r * along), from.G + (g * along), from.B + (b * along));
    }

    private static bool IsClose(Bin bin, double r, double g, double b)
        => DistanceSquared(bin.Lab, OkLab.FromSrgb(Math.Clamp(r, 0, 1), Math.Clamp(g, 0, 1), Math.Clamp(b, 0, 1))) <= SameColor * SameColor;

    private static RgbColor ToColor(int sample) => new((byte)(sample >> 16), (byte)(sample >> 8), (byte)sample);

    private static OkLab ToLab(RgbColor c) => OkLab.FromSrgb(c.R / 255.0, c.G / 255.0, c.B / 255.0);

    private static double Distance(OkLab x, OkLab y) => Math.Sqrt(DistanceSquared(x, y));

    private static double DistanceSquared(OkLab x, OkLab y)
    {
        var (l, a, b) = (x.L - y.L, x.A - y.A, x.B - y.B);
        return (l * l) + (a * a) + (b * b);
    }
}
