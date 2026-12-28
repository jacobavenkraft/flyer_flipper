using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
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
/// </remarks>
internal sealed class PaletteMap
{
    /// <summary>Grid points per channel.</summary>
    private const int Size = 65;

    /// <summary>Squared distance under which lines count as equally near (about 0.01 apart), for smooth joins.</summary>
    private const double Softness = 0.0001;

    /// <summary>The same for a listed colour itself: much smaller, so that it wins over lines passing through it.</summary>
    private const double PointSoftness = 0.000005;

    /// <summary>How far the line from black goes on: up to twice as bright as the listed colour.</summary>
    private const double FurthestPast = 2;

    /// <summary>For each byte value, the grid point below it and how far it is towards the next.</summary>
    private static readonly (int Index, float Part)[] Steps = [.. Enumerable.Range(0, 256).Select(static value =>
    {
        var position = value * (Size - 1) / 255.0;
        var index = Math.Min((int)position, Size - 2);
        return (index, (float)(position - index));
    })];

    /// <summary>Red, green and blue changes, in byte steps, for each grid point (the fourth value is unused).</summary>
    private readonly Vector4[] _changes;

    private PaletteMap(Vector4[] changes) => _changes = changes;

    /// <summary>A theme colour and how far it moves, both in sRGB from 0 to 1.</summary>
    private readonly record struct Anchor(Rgb Color, Rgb Move)
    {
        public bool IsBlackItself { get; init; }

        public OkLab Lab { get; } = Color.ToLab();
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

    public static PaletteMap Create(PaletteRemapOptions options)
    {
        var anchors = CreateAnchors(options);
        var changes = new Vector4[Size * Size * Size];
        Parallel.For(0, Size, r =>
        {
            for (var g = 0; g < Size; g++)
            {
                for (var b = 0; b < Size; b++)
                {
                    const double Last = Size - 1;
                    var color = new Rgb(r / Last, g / Last, b / Last);
                    var change = (Remap(color, anchors, options) - color) * 255;
                    changes[IndexOf(r, g, b)] = new Vector4((float)change.R, (float)change.G, (float)change.B, 0);
                }
            }
        });

        return new PaletteMap(changes);
    }

    /// <summary>How far a colour moves in red (X), green (Y) and blue (Z), in byte steps.</summary>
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
        var anchors = options.Colors.Select(static entry =>
        {
            var source = new Rgb(entry.Source);
            return new Anchor(source, entry is { Keep: false, Target: { } target } ? new Rgb(target) - source : default);
        }).ToList();

        // A flyer's "black" is often a very dark grey. Real black then has to move with it, not stay behind.
        var nearBlack = anchors.Where(static a => a.Lab is { L: < 0.3, Chroma: < 0.05 }).OrderBy(static a => a.Lab.L).FirstOrDefault();
        var nearWhite = anchors.Where(static a => a.Lab is { L: > 0.9, Chroma: < 0.05 }).OrderByDescending(static a => a.Lab.L).FirstOrDefault();
        anchors.Insert(0, new Anchor(new Rgb(0, 0, 0), nearBlack.Move) { IsBlackItself = true });
        anchors.Add(new Anchor(new Rgb(1, 1, 1), nearWhite.Move));
        return [.. anchors];
    }

    private static Rgb Remap(Rgb color, Anchor[] anchors, PaletteRemapOptions options)
    {
        var lab = color.ToLab();
        var nearest = double.MaxValue;
        var total = 0.0;
        var move = default(Rgb);

        void Add(Rgb by, double distance, double weight)
        {
            nearest = Math.Min(nearest, distance);
            total += weight;
            move += by * weight;
        }

        for (var i = 0; i < anchors.Length; i++)
        {
            var from = anchors[i];
            var toPoint = DistanceSquared(lab, from.Lab);
            Add(from.Move, toPoint, 1 / ((toPoint + PointSoftness) * (toPoint + PointSoftness)));

            for (var j = i + 1; j < anchors.Length; j++)
            {
                var to = anchors[j];
                var line = to.Color - from.Color;
                var length = Rgb.Dot(line, line);
                if (length == 0)
                {
                    continue;
                }

                var end = from.IsBlackItself && to.Lab.Chroma >= 0.05 ? FurthestPast : 1;
                var along = Math.Clamp(Rgb.Dot(color - from.Color, line) / length, 0, end);
                var point = from.Color + (line * along);
                var distance = DistanceSquared(lab, Clamp(point).ToLab());
                Add((from.Move * (1 - along)) + (to.Move * along), distance,
                    1 / ((distance + Softness) * (distance + Softness) * (length + 0.01)));
            }
        }

        // Whole up to half the tolerance, then fading smoothly to nothing.
        var tolerance = options.TolerancePercent / 100.0;
        var fade = Math.Clamp((1 - (Math.Sqrt(nearest) / tolerance)) * 2, 0, 1);
        if (fade == 0)
        {
            return color;
        }

        var result = Clamp(color + (move * (1 / total)));
        if (options.Brightness == PaletteBrightness.KeepOriginal)
        {
            var (r, g, b) = (result.ToLab() with { L = lab.L }).ToSrgb();
            result = new Rgb(r, g, b);
        }

        return color + ((result - color) * (fade * fade * (3 - (2 * fade))));
    }

    private static Rgb Clamp(Rgb c) => new(Math.Clamp(c.R, 0, 1), Math.Clamp(c.G, 0, 1), Math.Clamp(c.B, 0, 1));

    private static double DistanceSquared(OkLab x, OkLab y)
    {
        var (l, a, b) = (x.L - y.L, x.A - y.A, x.B - y.B);
        return (l * l) + (a * a) + (b * b);
    }
}
