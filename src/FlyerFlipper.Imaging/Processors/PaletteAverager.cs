using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// Groups colours that can stand for each other (<see cref="ColorKind"/>), starting each time with the
/// colour that has company in the most images.
/// </summary>
public sealed class PaletteAverager : IPaletteAverager
{
    private const int MostColors = 6;

    /// <summary>A colour counts when at least one in this many images has it.</summary>
    private const int OneIn = 10;

    private readonly record struct Found(int Image, RgbColor Color, OkLab Lab, ColorKind Kind)
    {
        public static Found From(int image, RgbColor color)
        {
            var lab = OkLab.FromColor(color);
            return new Found(image, color, lab, new ColorKind(lab));
        }
    }

    public IReadOnlyList<AverageColor> Average(IReadOnlyList<IReadOnlyList<RgbColor>> palettes)
    {
        ArgumentNullException.ThrowIfNull(palettes);
        var left = palettes.SelectMany(static (palette, image) => palette.Select(c => Found.From(image, c))).ToList();
        var averages = new List<AverageColor>();
        while (averages.Count < MostColors && left.Count > 0)
        {
            var group = LargestGroup(left, palettes.Count);
            if (ImagesIn(group) * OneIn < palettes.Count)
            {
                break; // the others are in no more images than this one
            }

            averages.Add(Describe(group));
            var taken = group.ToHashSet();
            left.RemoveAll(taken.Contains);
        }

        return averages;
    }

    private static List<Found> LargestGroup(List<Found> left, int imageCount)
    {
        // Nearly equal colours have the same company, so one of them is enough: this keeps big folders quick.
        var seeds = left.DistinctBy(static f => (f.Color.R >> 4, f.Color.G >> 4, f.Color.B >> 4)).ToArray();
        var most = 0;
        var closest = double.MaxValue;
        var seed = seeds[0];
        var countedFor = new int[imageCount]; // the last candidate (from 1) each image was counted for
        for (var i = 0; i < seeds.Length; i++)
        {
            var candidate = seeds[i];
            var (images, size, apart) = (0, 0, 0.0);
            foreach (var found in left)
            {
                if (!candidate.Kind.CanStandFor(found.Kind))
                {
                    continue;
                }

                size++;
                apart += OkLab.Distance(found.Lab, candidate.Lab);
                if (countedFor[found.Image] != i + 1)
                {
                    countedFor[found.Image] = i + 1;
                    images++;
                }
            }

            apart /= size;
            if (images > most || (images == most && apart < closest))
            {
                (most, closest, seed) = (images, apart, candidate);
            }
        }

        // Once more around the middle, so that a seed near one end doesn't miss the other end.
        var first = GroupAround(seed.Lab, left);
        var centred = GroupAround(Middle(first), left);
        return ImagesIn(centred) >= ImagesIn(first) ? centred : first;
    }

    private static List<Found> GroupAround(OkLab center, List<Found> left)
    {
        var kind = new ColorKind(center);
        return left.FindAll(f => kind.CanStandFor(f.Kind));
    }

    private static int ImagesIn(List<Found> group) => group.Select(static f => f.Image).Distinct().Count();

    /// <summary>The average, where an image with two shades of the colour counts no more than others.</summary>
    private static OkLab Middle(List<Found> group)
    {
        var images = group.GroupBy(static f => f.Image).Select(static g => Mean([.. g.Select(static f => f.Lab)]));
        return Mean([.. images]);

        static OkLab Mean(OkLab[] c) => new(c.Average(static x => x.L), c.Average(static x => x.A), c.Average(static x => x.B));
    }

    private static AverageColor Describe(List<Found> group)
    {
        var center = OkLab.ToColor(Middle(group));
        var darkest = group.MinBy(static f => f.Lab.L).Color;
        var lightest = group.MaxBy(static f => f.Lab.L).Color;
        var spread = group.Max(f => Math.Min(DistanceToLine(f, center, darkest), DistanceToLine(f, center, lightest)));
        return new AverageColor(center, new PaletteRange(darkest, lightest, Math.Ceiling(spread * 1000) / 10));
    }

    /// <summary>To a straight line in sRGB, judged in OKLab, as <see cref="PaletteMap"/> does.</summary>
    private static double DistanceToLine(Found found, RgbColor from, RgbColor to)
    {
        var (r, g, b) = (to.R - from.R, to.G - from.G, to.B - from.B);
        double length = (r * r) + (g * g) + (b * b);
        var along = length == 0
            ? 0
            : Math.Clamp((((found.Color.R - from.R) * r) + ((found.Color.G - from.G) * g) + ((found.Color.B - from.B) * b)) / length, 0, 1);
        return OkLab.Distance(found.Lab, OkLab.FromSrgb((from.R + (r * along)) / 255, (from.G + (g * along)) / 255, (from.B + (b * along)) / 255));
    }
}
