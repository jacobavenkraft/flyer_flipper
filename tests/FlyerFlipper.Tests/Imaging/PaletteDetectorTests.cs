using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

/// <summary>Finding main colours, and the remap that adjusts to them (Slice 24c).</summary>
public class PaletteDetectorTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor DeepRed = new(120, 8, 16);
    private static readonly RgbColor LightRed = new(240, 70, 80);
    private static readonly RgbColor Orange = new(255, 128, 0);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor Green = new(0, 160, 64);
    private static readonly RgbColor Blue = new(24, 80, 208);
    private static readonly RgbColor Black = new(0, 0, 0);
    private static readonly RgbColor White = new(255, 255, 255);

    private readonly PaletteDetector _detector = new();

    private static RgbColor[] Sorted(IEnumerable<RgbColor> colors) => [.. colors.OrderBy(c => c.ToString(), StringComparer.Ordinal)];

    [Fact]
    public void FlatColours_AreFoundExactly()
    {
        var found = _detector.Detect(TestFlyer.Bands(300, 400, (Red, 0.5), (White, 0.25), (Black, 0.2), (Green, 0.05)));

        Assert.Equal(Sorted([Red, White, Black, Green]), Sorted(found));
        Assert.Equal(Red, found[0]);
    }

    [Fact]
    public void AGradientGivesOneColour()
    {
        // Red shaded nearly to black on top, tinted nearly to white below.
        var image = TestFlyer.Draw(200, 300, (_, y) => y < 0.5 ? TestFlyer.Mix(Red, Black, y * 1.7) : TestFlyer.Mix(Red, White, (y - 0.5) * 1.9));

        var colourful = _detector.Detect(image).Where(c => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) > 40);

        var one = Assert.Single(colourful);
        Assert.Equal([0], _detector.Match([Red], [one]));
    }

    [Fact]
    public void ABlendOfTwoColoursIsNotAThird()
    {
        var image = TestFlyer.Draw(200, 200, (x, _) => TestFlyer.Mix(Red, Yellow, Math.Clamp((x * 2) - 0.5, 0, 1)));

        Assert.Equal(Sorted([Red, Yellow]), Sorted(_detector.Detect(image)));
    }

    [Fact]
    public void AtMostSixColours_AndNoTinyOnes()
    {
        var many = _detector.Detect(TestFlyer.Bands(
            100, 100, (Red, 0.12), (Orange, 0.12), (Yellow, 0.12), (Green, 0.12), (Blue, 0.12), (new RgbColor(140, 40, 180), 0.12), (Black, 0.14), (White, 0.14)));
        Assert.Equal(6, many.Count);

        // A green corner of a quarter of a percent.
        var tiny = _detector.Detect(TestFlyer.Draw(400, 400, (x, y) => x < 0.05 && y < 0.05 ? Green : y < 0.5 ? Red : White));
        Assert.Equal(Sorted([Red, White]), Sorted(tiny));
    }

    [Fact]
    public void AThumbnailAndTheFullImage_GiveTheSameColours()
    {
        static RgbColor Flyer(double x, double y)
            => y < 0.5 ? TestFlyer.Mix(new RgbColor(225, 40, 50), new RgbColor(60, 2, 8), y * 2) : x > 0.7 ? Green : y > 0.9 ? new RgbColor(18, 18, 20) : White;

        var small = _detector.Detect(TestFlyer.Draw(192, 256, Flyer));
        var full = _detector.Detect(TestFlyer.Draw(1500, 2000, Flyer));

        Assert.Equal(full.Count, small.Count);
        Assert.All(full.Zip(small), p => Assert.True(
            Math.Abs(p.First.R - p.Second.R) <= 4 && Math.Abs(p.First.G - p.Second.G) <= 4 && Math.Abs(p.First.B - p.Second.B) <= 4,
            $"{p.First} and {p.Second}"));
    }

    [Fact]
    public void TransparentAreasDontCount_AndRowPaddingIsSkipped()
    {
        Assert.Empty(_detector.Detect(new ImageBuffer(new byte[400], 10, 10, 40, ImagePixelFormat.Bgra8888Premultiplied)));

        // One half-transparent red pixel, one transparent, and green padding.
        var padded = new ImageBuffer(new byte[] { 16, 8, 100, 128, 0, 0, 0, 0, 0, 255, 0, 255 }, 2, 1, 12, ImagePixelFormat.Bgra8888Premultiplied);
        var only = Assert.Single(_detector.Detect(padded));
        Assert.InRange(only.R, 198, 201);
    }

    [Fact]
    public void RedMatchesOtherReds_NeverOrangeOrGreen_AndGreysOnlyGreys()
    {
        Assert.Equal([0], _detector.Match([Red], [DeepRed]));
        Assert.Equal([0], _detector.Match([Red], [LightRed]));
        Assert.Equal([-1], _detector.Match([Red], [Orange]));
        Assert.Equal([-1], _detector.Match([Red], [Green]));
        Assert.Equal([-1], _detector.Match([Red], [Black]));
        Assert.Equal([1, 0], _detector.Match([Black, White], [new(240, 236, 228), new(18, 18, 20)]));
        Assert.Equal([-1], _detector.Match([Black], [White]));
    }

    [Fact]
    public void OneDetectedColourIsNotGivenOutTwice()
        => Assert.Equal([-1, 0], _detector.Match([DeepRed, Red], [new(205, 20, 30)]));

    // ---- The remap that adjusts per image ---------------------------------------------------------

    private static ProcessedImage Image(ImageBuffer buffer)
        => ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));

    private static ImageBuffer Remap(ImageBuffer image, PaletteSource source, params PaletteEntry[] colors)
    {
        using var processor = new PaletteRemapProcessor(
            new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions(colors, sourcePalette: source)), new PaletteDetector());
        return processor.Process(Image(image), CancellationToken.None).Buffer;
    }

    private static RgbColor At(ImageBuffer buffer, double y)
    {
        var p = buffer.Pixels.Span.Slice((int)(y * buffer.Height) * buffer.Stride, 4);
        return new RgbColor(p[2], p[1], p[0]);
    }

    private static void AssertNear(RgbColor expected, RgbColor actual)
        => Assert.True(
            Math.Abs(expected.R - actual.R) <= 3 && Math.Abs(expected.G - actual.G) <= 3 && Math.Abs(expected.B - actual.B) <= 3,
            $"Expected about {expected}, got {actual}.");

    [Fact]
    public void EveryFlyersOwnRed_BecomesExactlyTheNewColour()
    {
        foreach (var red in new[] { DeepRed, Red, LightRed })
        {
            var output = Remap(TestFlyer.Bands(60, 80, (red, 0.5), (White, 0.3), (Green, 0.2)), PaletteSource.AdjustPerImage, new(Red, Blue), new(White));

            AssertNear(Blue, At(output, 0.2));
            AssertNear(White, At(output, 0.6));
            AssertNear(Green, At(output, 0.9));
        }
    }

    [Fact]
    public void WithoutAMatch_TheListedColourIsUsed()
    {
        var image = TestFlyer.Draw(200, 200, (x, y) => x < 0.05 && y < 0.05 ? Red : Green); // too little red to detect

        var output = Remap(image, PaletteSource.AdjustPerImage, new PaletteEntry(Red, Blue));

        AssertNear(Blue, At(output, 0));
        AssertNear(Green, At(output, 0.5));
    }

    [Fact]
    public void WhenTheImageHasTheListedColours_BothSettingsGiveTheSame()
    {
        // Also shows that a map made for one image has everything that image needs.
        var image = TestFlyer.Draw(90, 90, (x, y) => y < 0.4 ? Red : y < 0.6 ? White : y < 0.7 ? Black : TestFlyer.Mix(Red, x < 0.5 ? White : Green, x));
        PaletteEntry[] colors = [new(Red, Yellow), new(White), new(Black)];

        Assert.Equal(
            Remap(image, PaletteSource.Fixed, colors).Pixels.ToArray(),
            Remap(image, PaletteSource.AdjustPerImage, colors).Pixels.ToArray());
    }

    [Fact]
    public void AdjustingLooksAtTheOriginal_WhenThatIsWhereColoursAreMatched()
    {
        var original = TestFlyer.Bands(40, 40, (DeepRed, 0.5), (White, 0.5));
        var gray = TestFlyer.Bands(40, 40, (new RgbColor(40, 40, 40), 0.5), (White, 0.5));
        using var processor = new PaletteRemapProcessor(
            new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions([new(Red, Blue)], sourcePalette: PaletteSource.AdjustPerImage)),
            new PaletteDetector());

        var output = processor.Process(Image(gray) with { Original = original }, CancellationToken.None).Buffer;

        AssertNear(Blue, At(output, 0.2));
        AssertNear(White, At(output, 0.8));
    }
}
