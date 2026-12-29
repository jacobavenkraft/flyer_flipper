using System.Diagnostics;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

/// <summary>Averaging the main colours of many images, and the remap that uses the ranges (Slice 24d).</summary>
public class PaletteAveragerTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor DeepRed = new(120, 8, 16);
    private static readonly RgbColor LightRed = new(240, 70, 80);
    private static readonly RgbColor Orange = new(255, 128, 0);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor Green = new(0, 160, 64);
    private static readonly RgbColor Black = new(0, 0, 0);
    private static readonly RgbColor White = new(255, 255, 255);

    private readonly PaletteAverager _averager = new();

    [Fact]
    public void TheSameColourEverywhere_ComesBackExactly()
    {
        var found = _averager.Average([[Red, White], [White, Red], [Red, White]]);

        Assert.Equal([Red, White], found.Select(f => f.Color).OrderBy(c => c.G));
        Assert.All(found, f => Assert.Equal((f.Color, f.Color, 0), (f.Range.Darkest, f.Range.Lightest, f.Range.SpreadPercent)));
    }

    [Fact]
    public void RedsBecomeOneColour_BetweenTheDeepestAndTheLightest()
    {
        var found = _averager.Average([[DeepRed, White], [Red, White], [LightRed, White, Black]]);

        Assert.Equal(3, found.Count);
        var red = Assert.Single(found, f => f.Color != White && f.Color != Black);
        Assert.Equal((DeepRed, LightRed), (red.Range.Darkest, red.Range.Lightest));
        Assert.InRange(red.Color.R, 150, 220);
        Assert.Equal([0], new PaletteDetector().Match([Red], [red.Color]));
    }

    [Fact]
    public void OrangeAndRedStayApart()
        => Assert.Equal(2, _averager.Average([[Red], [Orange], [Red], [Orange]]).Count);

    [Fact]
    public void AColourInFewerThanOneInTenImages_IsLeftOut()
    {
        IReadOnlyList<RgbColor>[] Folder(int images) => [[Red, Green], .. Enumerable.Repeat<IReadOnlyList<RgbColor>>([Red], images - 1)];

        Assert.Equal(2, _averager.Average(Folder(10)).Count);
        Assert.Equal(Red, Assert.Single(_averager.Average(Folder(11))).Color);
    }

    [Fact]
    public void AnImageWithTwoShades_CountsNoMoreThanOthers()
    {
        var once = _averager.Average([[DeepRed], [LightRed]]);
        var twice = _averager.Average([[DeepRed, DeepRed], [LightRed]]);

        Assert.Equal(once.Single().Color, twice.Single().Color);
    }

    [Fact]
    public void NoImages_OrNoColours_GiveNone()
    {
        Assert.Empty(_averager.Average([]));
        Assert.Empty(_averager.Average([[], []]));
    }

    [Fact]
    public void AtMostSix()
        => Assert.Equal(6, _averager.Average([[Red, Orange, Yellow, Green, Black, White, new(24, 80, 208), new(140, 40, 180)]]).Count);

    [Fact]
    public void ABigFolderOfVariedColours_IsQuick()
    {
        var random = new Random(1);
        RgbColor Any() => new((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
        IReadOnlyList<RgbColor>[] folder = [.. Enumerable.Range(0, 1000).Select(_ => (IReadOnlyList<RgbColor>)[Any(), Any(), Any(), Any(), Any(), Any()])];

        var watch = Stopwatch.StartNew();
        Assert.Equal(6, _averager.Average(folder).Count);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"Took {watch.Elapsed}.");
    }

    // ---- The remap ----------------------------------------------------------------------------------

    private static RgbColor Remap(RgbColor color, double tolerance, PaletteSource source, params PaletteEntry[] colors)
    {
        using var processor = new PaletteRemapProcessor(
            new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions(colors, tolerance, sourcePalette: source)), new PaletteDetector());
        var image = ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), TestFlyer.Bands(4, 4, (color, 1))));
        var p = processor.Process(image, CancellationToken.None).Buffer.Pixels.Span;
        return new RgbColor(p[2], p[1], p[0]);
    }

    private static void AssertNear(RgbColor expected, RgbColor actual, int within = 3)
        => Assert.True(
            Math.Abs(expected.R - actual.R) <= within && Math.Abs(expected.G - actual.G) <= within && Math.Abs(expected.B - actual.B) <= within,
            $"Expected about {expected}, got {actual}.");

    private static double HueOf(RgbColor c)
    {
        var lab = OkLab.FromColor(c);
        return Math.Atan2(lab.B, lab.A) * 180 / Math.PI;
    }

    [Fact]
    public void TheAverageBecomesTheNewColour_AndShadesBecomeShadesOfIt()
    {
        PaletteEntry[] colors = [new(Red, Yellow, range: new PaletteRange(DeepRed, LightRed)), new(White)];
        RgbColor Of(RgbColor c) => Remap(c, 5, PaletteSource.AverageOfImages, colors);

        AssertNear(Yellow, Of(Red));
        AssertNear(White, Of(White));
        AssertNear(Green, Of(Green));
        var (deep, light) = (Of(DeepRed), Of(LightRed));
        Assert.True(OkLab.FromColor(deep).L < OkLab.FromColor(Yellow).L - 0.1, $"{deep}");
        Assert.True(OkLab.FromColor(light).L > OkLab.FromColor(Yellow).L, $"{light}");
        Assert.All(new[] { deep, light }, c => Assert.InRange(HueOf(c) - HueOf(Yellow), -4, 4));
    }

    [Fact]
    public void EveryColourAScanFound_IsRemapped_EvenAtALowTolerance()
    {
        // Reds that lean towards pink and towards orange, off the line between the deepest and the lightest.
        RgbColor[] reds = [DeepRed, Red, LightRed, new(205, 20, 60), new(200, 50, 20), new(150, 30, 20)];
        var average = Assert.Single(new PaletteAverager().Average([.. reds.Select(r => (IReadOnlyList<RgbColor>)[r])]));
        Assert.True(average.Range.SpreadPercent > 1);

        foreach (var red in reds)
        {
            var output = Remap(red, 3, PaletteSource.AverageOfImages, new PaletteEntry(average.Color, Yellow, range: average.Range));
            Assert.InRange(HueOf(output) - HueOf(Yellow), -35, 35); // yellow is about 80 degrees from red
        }

        AssertNear(Orange, Remap(Orange, 3, PaletteSource.AverageOfImages, new PaletteEntry(average.Color, Yellow, range: average.Range)));
    }

    [Fact]
    public void BrightnessNeverGoesBackwardsAlongTheRange()
    {
        var entry = new PaletteEntry(Red, Yellow, range: new PaletteRange(DeepRed, LightRed));
        var last = 0.0;
        for (var i = 0; i <= 20; i++)
        {
            var red = i <= 10 ? TestFlyer.Mix(DeepRed, Red, i / 10.0) : TestFlyer.Mix(Red, LightRed, (i - 10) / 10.0);
            var lightness = OkLab.FromColor(Remap(red, 15, PaletteSource.AverageOfImages, entry)).L;
            Assert.True(lightness >= last - 0.01, $"{red}: {lightness} after {last}");
            last = lightness;
        }
    }

    [Fact]
    public void AKeptRange_IsLeftAlone_AndOtherModesIgnoreRanges()
    {
        var range = new PaletteRange(DeepRed, LightRed, 5);
        AssertNear(DeepRed, Remap(DeepRed, 15, PaletteSource.AverageOfImages, new(Red, range: range), new(Orange, Green)));

        Assert.Equal(
            Remap(DeepRed, 15, PaletteSource.Fixed, new PaletteEntry(Red, Yellow)),
            Remap(DeepRed, 15, PaletteSource.Fixed, new PaletteEntry(Red, Yellow, range: range)));
        Assert.Equal(
            Remap(DeepRed, 15, PaletteSource.Fixed, new PaletteEntry(Red, Yellow)),
            Remap(DeepRed, 15, PaletteSource.AverageOfImages, new PaletteEntry(Red, Yellow))); // not scanned yet
    }
}
