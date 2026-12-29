using System.Buffers;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// What a palette remap does to each colour: how far it moves, worked out once per set of options for a grid of
/// colours, and blended from the grid for each pixel.
/// </summary>
/// <remarks>
/// <para>
/// The theme is more than its listed colours: a flyer in red, black and white also holds dark reds, pinks and
/// greys, from shading and from smoothed edges. Those lie on the straight lines between the listed colours, so a
/// colour is compared with every such <b>line</b>, and moves by a mix of what the line's two ends move by. Lines
/// count for more the nearer and the shorter they are, and a listed colour itself for more than any line passing it.
/// </para>
/// <para>
/// Black and white always take part, so that a colour's shades and tints follow it even when it is listed alone.
/// Unlisted, they stay as they are; when something close to black or white is listed, they move with it. The line
/// from black through a colour goes on past it, to its brighter versions.
/// </para>
/// <para>
/// Lines and moves are in plain sRGB, where shading and smoothed edges really are straight lines; how <em>near</em>
/// a colour is to one is judged in <see cref="OkLab"/>, where distances match what the eye sees. The grid holds
/// changes, not colours, so a colour the theme doesn't touch comes back exactly as it was.
/// </para>
/// <para>
/// It also holds how far each colour <b>belongs</b> to what is remapped: 1 for a remapped colour and nearly all its
/// shades and tints, 0 for kept colours, greys and anything outside the tolerance. It is only used when the colours
/// are matched in the original image, to choose between that and what earlier steps made of the pixel.
/// </para>
/// <para>
/// A listed colour with a <see cref="PaletteRange"/> takes part as three: itself and its darkest and lightest shade,
/// which become a darker and a lighter version of the new colour. How far found colours strayed from the line through
/// the three is allowed on top of the tolerance.
/// </para>
/// </remarks>
internal sealed class PaletteMap : IDisposable
{
    /// <summary>Grid points per channel.</summary>
    private const int Size = 65;

    /// <summary>Squared distance under which lines count as equally near (about 0.01 apart), for smooth joins.</summary>
    private const double Softness = 0.0001;

    /// <summary>The same for a listed colour itself: much smaller, so that it wins over lines passing through it.</summary>
    private const double PointSoftness = 0.000005;

    /// <summary>Colours less colourful than this count as black, grey or white.</summary>
    private const double NeutralChroma = 0.05;

    /// <summary>How far the line from black goes on: up to twice as bright as the listed colour.</summary>
    private const double FurthestPast = 2;

    /// <summary>
    /// A shade or tint belongs wholly to what is remapped from this share of the remapped colour up, so that it gets the
    /// original's shading, not a mix with what earlier steps made of it.
    /// </summary>
    private const double WholeShade = 0.3;

    /// <summary>
    /// A blend with another colour that is kept only starts to belong from this share up. It holds as much of the kept
    /// colour, which earlier steps may have changed: going back to the original would bring its old colour back.
    /// </summary>
    private const double SomeOfABlend = 0.5;

    /// <summary>For each byte value, the grid point below it and how far it is towards the next.</summary>
    private static readonly (int Index, float Part)[] Steps = [.. Enumerable.Range(0, 256).Select(static value =>
    {
        var position = value * (Size - 1) / 255.0;
        var index = Math.Min((int)position, Size - 2);
        return (index, (float)(position - index));
    })];

    /// <summary>Red, green and blue changes, in byte steps, for each grid point, and how far it belongs (0 to 1).</summary>
    private readonly Vector4[] _changes;

    private readonly bool _isRented;

    private PaletteMap(Vector4[] changes, bool isRented = false) => (_changes, _isRented) = (changes, isRented);

    /// <summary>A theme colour and how far it moves, both in sRGB from 0 to 1.</summary>
    private readonly record struct Anchor(Rgb Color, Rgb Move)
    {
        public bool IsBlackItself { get; init; }

        public bool IsRemapped { get; init; }

        /// <summary>Which listed colour this is or is a shade of; below 0 for black and white themselves.</summary>
        public int Entry { get; init; }

        /// <summary>True for an end of a listed colour's range.</summary>
        public bool IsShade { get; init; }

        /// <summary>How far off the colours of the range can be and still count as on it.</summary>
        public double Spread { get; init; }

        public bool IsNeutral => Lab.Chroma < NeutralChroma;

        public OkLab Lab { get; init; } = Color.ToLab();
    }

    private readonly record struct Rgb(double R, double G, double B)
    {
        public Rgb(RgbColor color)
            : this(color.R / 255.0, color.G / 255.0, color.B / 255.0)
        {
        }

        public static Rgb operator +(Rgb x, Rgb y) => new(x.R + y.R, x.G + y.G, x.B + y.B);

        public static Rgb operator -(Rgb x, Rgb y) => new(x.R - y.R, x.G - y.G, x.B - y.B);

        public static Rgb operator *(Rgb x, double k) => new(x.R * k, x.G * k, x.B * k);

        public static double Dot(Rgb x, Rgb y) => (x.R * y.R) + (x.G * y.G) + (x.B * y.B);

        public OkLab ToLab() => OkLab.FromSrgb(R, G, B);
    }

    /// <summary>A map for every colour, to keep and use for any image.</summary>
    public static PaletteMap Create(PaletteRemapOptions options)
    {
        var changes = new Vector4[Size * Size * Size];
        Fill(changes, options, isNeeded: null);
        return new PaletteMap(changes);
    }

    /// <summary>
    /// A map for the colours of one image only, which is far less work for a small one. Its memory is reused after
    /// <see cref="Dispose"/>, so a folder's worth of images doesn't each leave megabytes for the garbage collector.
    /// </summary>
    public static PaletteMap CreateFor(ImageBuffer image, PaletteRemapOptions options)
    {
        const int Points = Size * Size * Size;
        var isNeeded = ArrayPool<bool>.Shared.Rent(Points);
        try
        {
            Array.Clear(isNeeded);
            MarkNeeded(image, isNeeded);
            var changes = ArrayPool<Vector4>.Shared.Rent(Points);
            Fill(changes, options, isNeeded);
            return new PaletteMap(changes, isRented: true);
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(isNeeded);
        }
    }

    public void Dispose()
    {
        if (_isRented)
        {
            ArrayPool<Vector4>.Shared.Return(_changes);
        }
    }

    /// <summary>Marks the eight grid points around each of the image's colours.</summary>
    private static void MarkNeeded(ImageBuffer image, bool[] isNeeded)
    {
        var pixels = image.Pixels.Span;
        var previous = -1;
        for (var y = 0; y < image.Height; y++)
        {
            var row = pixels.Slice(y * image.Stride, image.Width * 4);
            for (var x = 0; x < row.Length; x += 4)
            {
                var alpha = row[x + 3];
                if (alpha == 0)
                {
                    continue;
                }

                var corner = IndexOf(
                    Steps[Unscale(row[x + 2], alpha)].Index, Steps[Unscale(row[x + 1], alpha)].Index, Steps[Unscale(row[x], alpha)].Index);
                if (corner == previous)
                {
                    continue;
                }

                previous = corner;
                for (var i = 0; i < 8; i++)
                {
                    isNeeded[corner + ((i >> 2) * Size * Size) + (((i >> 1) & 1) * Size) + (i & 1)] = true;
                }
            }
        }
    }

    /// <summary>A premultiplied channel value without its alpha.</summary>
    public static byte Unscale(byte value, byte alpha)
        => alpha == 255 ? value : (byte)Math.Min(255, ((value * 255) + (alpha / 2)) / alpha);

    private static void Fill(Vector4[] changes, PaletteRemapOptions options, bool[]? isNeeded)
    {
        var anchors = CreateAnchors(options);
        Parallel.For(0, Size, r =>
        {
            for (var g = 0; g < Size; g++)
            {
                for (var b = 0; b < Size; b++)
                {
                    if (isNeeded is not null && !isNeeded[IndexOf(r, g, b)])
                    {
                        continue;
                    }

                    const double Last = Size - 1;
                    var color = new Rgb(r / Last, g / Last, b / Last);
                    var (result, belongs) = Remap(color, anchors, options);
                    var change = (result - color) * 255;
                    changes[IndexOf(r, g, b)] = new Vector4((float)change.R, (float)change.G, (float)change.B, (float)belongs);
                }
            }
        });
    }

    /// <summary>How far a colour moves in red (X), green (Y) and blue (Z), in byte steps, and how far it belongs to what is remapped (W, 0 to 1).</summary>
    public Vector4 ChangeOf(byte red, byte green, byte blue)
    {
        var (r, partR) = Steps[red];
        var (g, partG) = Steps[green];
        var (b, partB) = Steps[blue];

        // Between the eight grid points around the colour, one channel at a time.
        ref var from = ref MemoryMarshal.GetArrayDataReference(_changes);
        ref var corner = ref Unsafe.Add(ref from, IndexOf(r, g, b));
        var near = Between(ref corner, partG, partB);
        var far = Between(ref Unsafe.Add(ref corner, Size * Size), partG, partB);
        return near + ((far - near) * partR);

        static Vector4 Between(ref Vector4 at, float partG, float partB)
        {
            var next = Unsafe.Add(ref at, 1);
            var low = at + ((next - at) * partB);
            var up = Unsafe.Add(ref at, Size);
            var upNext = Unsafe.Add(ref at, Size + 1);
            var high = up + ((upNext - up) * partB);
            return low + ((high - low) * partG);
        }
    }

    private static int IndexOf(int r, int g, int b) => (((r * Size) + g) * Size) + b;

    private static Anchor[] CreateAnchors(PaletteRemapOptions options)
    {
        var useRanges = options.SourcePalette == PaletteSource.AverageOfImages;
        var anchors = options.Colors.SelectMany((entry, i) => AnchorsOf(entry, i, useRanges ? entry.Range : null)).ToList();

        // A flyer's "black" is often a very dark grey. Real black then has to move with it, not stay behind.
        var nearBlack = anchors.Where(static a => a.Lab is { L: < 0.3, Chroma: < NeutralChroma }).OrderBy(static a => a.Lab.L).FirstOrDefault();
        var nearWhite = anchors.Where(static a => a.Lab is { L: > 0.9, Chroma: < NeutralChroma }).OrderByDescending(static a => a.Lab.L).FirstOrDefault();
        anchors.Insert(0, new Anchor(new Rgb(0, 0, 0), nearBlack.Move) { Entry = -1, IsBlackItself = true, IsRemapped = nearBlack.IsRemapped });
        anchors.Add(new Anchor(new Rgb(1, 1, 1), nearWhite.Move) { Entry = -2, IsRemapped = nearWhite.IsRemapped });
        return [.. anchors];
    }

    private static IEnumerable<Anchor> AnchorsOf(PaletteEntry entry, int index, PaletteRange? range)
    {
        var source = new Rgb(entry.Source);
        var target = entry is { Keep: false, Target: { } picked } ? new Rgb(picked) : (Rgb?)null;
        var anchor = new Anchor(source, target is { } to ? to - source : default)
        {
            Entry = index,
            IsRemapped = entry.IsRemapped,
            Spread = range is null ? 0 : range.SpreadPercent / 100,
        };
        yield return anchor;
        if (range is null)
        {
            yield break;
        }

        foreach (var end in new[] { range.Darkest, range.Lightest })
        {
            if (end != entry.Source)
            {
                var color = new Rgb(end);
                yield return anchor with
                {
                    Color = color,
                    Lab = color.ToLab(),
                    Move = entry.IsRemapped ? ShadeOf(target!.Value.ToLab(), source.ToLab(), color.ToLab()) - color : default,
                    IsShade = true,
                };
            }
        }
    }

    /// <summary>The new colour made darker or lighter by as much as <paramref name="shade"/> is than the listed colour. Its hue stays.</summary>
    private static Rgb ShadeOf(OkLab target, OkLab source, OkLab shade)
    {
        OkLab result;
        if (shade.L < source.L)
        {
            var part = shade.L / source.L;
            result = new OkLab(target.L * part, target.A * part, target.B * part);
        }
        else
        {
            var towardsWhite = source.L < 1 ? Math.Min(1, (shade.L - source.L) / (1 - source.L)) : 0;
            result = new OkLab(target.L + ((1 - target.L) * towardsWhite), target.A * (1 - towardsWhite), target.B * (1 - towardsWhite));
        }

        var (r, g, b) = result.ToSrgb();
        return new Rgb(r, g, b);
    }

    private static (Rgb Result, double Belongs) Remap(Rgb color, Anchor[] anchors, PaletteRemapOptions options)
    {
        var lab = color.ToLab();
        var nearest = double.MaxValue;
        var total = 0.0;
        var move = default(Rgb);
        var belongs = 0.0;

        void Add(Rgb by, double belonging, double distance, double weight, double spread)
        {
            nearest = Math.Min(nearest, spread == 0 ? distance : Square(Math.Max(0, Math.Sqrt(distance) - spread)));
            total += weight;
            move += by * weight;
            belongs += belonging * weight;
        }

        for (var i = 0; i < anchors.Length; i++)
        {
            var from = anchors[i];
            var toPoint = OkLab.DistanceSquared(lab, from.Lab);
            Add(from.Move, from.IsRemapped ? 1 : 0, toPoint, 1 / ((toPoint + PointSoftness) * (toPoint + PointSoftness)), from.Spread);

            for (var j = i + 1; j < anchors.Length; j++)
            {
                var to = anchors[j];
                if (from.IsShade && to.IsShade)
                {
                    continue; // a range runs through its listed colour, and those have lines to each other
                }

                var line = to.Color - from.Color;
                var length = Rgb.Dot(line, line);
                if (length == 0)
                {
                    continue;
                }

                var end = from.IsBlackItself && !to.IsNeutral && !to.IsShade ? FurthestPast : 1;
                var along = Math.Clamp(Rgb.Dot(color - from.Color, line) / length, 0, end);
                var point = from.Color + (line * along);
                var distance = OkLab.DistanceSquared(lab, Clamp(point).ToLab());
                Add((from.Move * (1 - along)) + (to.Move * along), Belonging(from, to, along), distance,
                    1 / ((distance + Softness) * (distance + Softness) * (length + 0.01)), from.Entry == to.Entry ? from.Spread : 0);
            }
        }

        // Whole up to half the tolerance, then fading smoothly to nothing.
        var tolerance = options.TolerancePercent / 100.0;
        var fade = Math.Clamp((1 - (Math.Sqrt(nearest) / tolerance)) * 2, 0, 1);
        if (fade == 0)
        {
            return (color, 0);
        }

        var result = Clamp(color + (move * (1 / total)));
        if (options.Brightness == PaletteBrightness.KeepOriginal)
        {
            var (r, g, b) = (result.ToLab() with { L = lab.L }).ToSrgb();
            result = new Rgb(r, g, b);
        }

        fade = Smooth(fade);
        return (color + ((result - color) * fade), fade * (belongs / total));
    }

    /// <summary>How far a colour on the line between two others belongs to what is remapped, from 0 to 1.</summary>
    private static double Belonging(Anchor from, Anchor to, double along)
    {
        if (from.IsRemapped == to.IsRemapped)
        {
            return from.IsRemapped ? 1 : 0;
        }

        var (kept, share) = from.IsRemapped ? (to, 1 - along) : (from, along);
        return Smooth(Math.Clamp(kept.IsNeutral ? share / WholeShade : (share - SomeOfABlend) / (1 - SomeOfABlend), 0, 1));
    }

    private static double Square(double x) => x * x;

    private static double Smooth(double x) => x * x * (3 - (2 * x));

    private static Rgb Clamp(Rgb c) => new(Math.Clamp(c.R, 0, 1), Math.Clamp(c.G, 0, 1), Math.Clamp(c.B, 0, 1));
}
