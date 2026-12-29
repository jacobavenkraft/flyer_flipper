using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

public class PaletteRemapProcessorTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor Blue = new(24, 80, 208);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor Black = new(0, 0, 0);
    private static readonly RgbColor White = new(255, 255, 255);
    private static readonly RgbColor Navy = new(16, 32, 96);

    /// <summary>One row of (premultiplied) pixels.</summary>
    private static ProcessedImage Row(params byte[][] bgra)
        => Wrap(new ImageBuffer(bgra.SelectMany(p => p).ToArray(), bgra.Length, 1, bgra.Length * 4, ImagePixelFormat.Bgra8888Premultiplied));

    private static ProcessedImage Wrap(ImageBuffer buffer)
        => ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));

    private static byte[] Pixel(RgbColor c) => [c.B, c.G, c.R, 255];

    private static ImageBuffer Run(PaletteRemapOptions options, ProcessedImage input)
    {
        using var processor = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(options), new PaletteDetector());
        return processor.Process(input, CancellationToken.None).Buffer;
    }

    private static RgbColor Remap(PaletteRemapOptions options, RgbColor color)
    {
        var p = Run(options, Row(Pixel(color))).Pixels.Span;
        Assert.Equal(255, p[3]);
        return new RgbColor(p[2], p[1], p[0]);
    }

    private static void AssertNear(RgbColor expected, RgbColor actual, int within = 3)
        => Assert.True(
            Math.Abs(expected.R - actual.R) <= within && Math.Abs(expected.G - actual.G) <= within && Math.Abs(expected.B - actual.B) <= within,
            $"Expected about {expected}, got {actual}.");

    private static PaletteRemapOptions Only(RgbColor source, RgbColor? target, double tolerance = 15, PaletteBrightness brightness = default)
        => new([new PaletteEntry(source, target)], tolerance, brightness);

    [Fact]
    public void WithNothingToDo_PassesThroughSameInstance()
    {
        var input = Row(Pixel(Red));
        foreach (var options in new[] { new PaletteRemapOptions([]), Only(Red, null), Only(Red, Red), Only(Red, Blue, tolerance: 0) })
        {
            using var processor = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(options), new PaletteDetector());
            Assert.Same(input, processor.Process(input, CancellationToken.None));
        }
    }

    [Fact]
    public void EveryListedColour_BecomesItsNewColour()
    {
        var options = new PaletteRemapOptions([new(Red, Yellow), new(Black, Navy), new(White, new RgbColor(255, 240, 208))]);

        AssertNear(Yellow, Remap(options, Red));
        AssertNear(Navy, Remap(options, Black));
        AssertNear(new RgbColor(255, 240, 208), Remap(options, White));
    }

    [Fact]
    public void SeveralColoursCanShareANewOne()
    {
        var orange = new RgbColor(240, 130, 20);
        var options = new PaletteRemapOptions([new(Red, Blue), new(orange, Blue)]);

        AssertNear(Blue, Remap(options, Red));
        AssertNear(Blue, Remap(options, orange));
    }

    [Theory]
    [InlineData(0.75)]
    [InlineData(0.5)]
    [InlineData(0.25)]
    public void ShadesAndTintsFollow_EvenWhenBlackAndWhiteAreNotListed(double strength)
    {
        var options = Only(Red, Blue);

        // Darker red, and red blended into white as at a smoothed edge, become the same shade and blend of blue.
        AssertNear(Mix(Black, Blue, strength), Remap(options, Mix(Black, Red, strength)), within: 6);
        AssertNear(Mix(White, Blue, strength), Remap(options, Mix(White, Red, strength)), within: 6);
    }

    [Fact]
    public void ARedBrighterThanTheListedOne_FollowsToo()
    {
        var brighter = Remap(Only(Red, Blue), new RgbColor(255, 0, 0));

        Assert.True(brighter.B > Blue.B && brighter.B - brighter.R > 150, $"{brighter} is not a bright blue.");
    }

    [Theory]
    [InlineData(20, 150, 70)] // the green logo on a red, black and white flyer
    [InlineData(0, 90, 40)]
    [InlineData(30, 60, 200)]
    [InlineData(255, 200, 0)]
    public void ColoursOutsideTheTheme_AreExactlyUnchanged(byte r, byte g, byte b)
        => Assert.Equal(new RgbColor(r, g, b), Remap(new PaletteRemapOptions([new(Red, Blue), new(Black), new(White)]), new RgbColor(r, g, b)));

    [Fact]
    public void KeptColours_AndGreys_StayAsTheyAre()
    {
        var options = new PaletteRemapOptions();

        Assert.Equal(Black, Remap(options, Black));
        Assert.Equal(White, Remap(options, White));
        AssertNear(new RgbColor(128, 128, 128), Remap(options, new RgbColor(128, 128, 128)), within: 1);
    }

    [Fact]
    public void AHighToleranceReachesOtherColours_UnlessTheyAreListedAsKept()
    {
        var green = new RgbColor(20, 150, 70);

        Assert.NotEqual(green, Remap(Only(Red, Blue, tolerance: 60), green));
        AssertNear(green, Remap(new PaletteRemapOptions([new(Red, Blue), new(green)], 60), green), within: 2);
    }

    [Fact]
    public void RealBlackMovesWithAListedNearBlack()
    {
        var options = Only(new RgbColor(20, 20, 20), Navy);

        AssertNear(Navy, Remap(options, new RgbColor(20, 20, 20)));
        var black = Remap(options, Black);
        Assert.True(black.B > 60, $"Black became {black}, which is not a dark navy.");
    }

    [Fact]
    public void SwappingBlackAndWhite_InvertsTheGreys()
        => AssertNear(new RgbColor(191, 191, 191), Remap(new PaletteRemapOptions([new(Black, White), new(White, Black)]), new RgbColor(64, 64, 64)), within: 6);

    [Fact]
    public void KeepingTheBrightness_ChangesOnlyTheHue()
    {
        var matched = Remap(Only(Red, Yellow), Red);
        var kept = Remap(Only(Red, Yellow, brightness: PaletteBrightness.KeepOriginal), Red);

        AssertNear(Yellow, matched);
        // As dark as the red was: an olive.
        Assert.True(kept.R < 150 && Math.Abs(kept.R - kept.G) < 40 && kept.B < 40, $"{kept} is not a dark yellow.");
        Assert.InRange(Luma(kept), Luma(Red), Luma(Red) + 60);

        static double Luma(RgbColor c) => (0.2126 * c.R) + (0.7152 * c.G) + (0.0722 * c.B);
    }

    [Fact]
    public void TheOrderOfTheListChangesNothing()
    {
        PaletteEntry[] colors = [new(Red, Yellow), new(Black, Navy), new(new RgbColor(20, 150, 70), Red)];
        var input = Row([.. Enumerable.Range(0, 200).Select(i => Pixel(new RgbColor((byte)(i * 37), (byte)(i * 11), (byte)(i * 5))))]);

        var forwards = Run(new PaletteRemapOptions(colors), input).Pixels.ToArray();
        var backwards = Run(new PaletteRemapOptions([.. colors.Reverse()]), input).Pixels.ToArray();

        Assert.All(forwards.Zip(backwards), p => Assert.InRange(p.First - p.Second, -1, 1));
    }

    [Fact]
    public void TransparencyIsKept_AndPixelsStayValidPremultiplied()
    {
        // The listed red at half strength, premultiplied; then nothing at all.
        var output = Run(Only(Red, Blue), Row([16, 8, 100, 128], [0, 0, 0, 0])).Pixels.ToArray();

        Assert.Equal(128, output[3]);
        AssertNear(new RgbColor(12, 40, 104), new RgbColor(output[2], output[1], output[0]), within: 4);
        Assert.Equal(new byte[4], output[4..]);

        var many = Run(new PaletteRemapOptions([new(Red, Yellow), new(Black, White)], 100),
            Row([.. Enumerable.Range(0, 256).Select(a => new[] { (byte)(a / 3), (byte)0, (byte)a, (byte)a })])).Pixels.ToArray();
        for (var i = 0; i < many.Length; i += 4)
        {
            Assert.True(many[i] <= many[i + 3] && many[i + 1] <= many[i + 3] && many[i + 2] <= many[i + 3]);
        }
    }

    [Fact]
    public void RowPaddingIsRespected_AndTheInputIsNotTouched()
    {
        byte[] pixels = [.. Pixel(Red), 7, 7, 7, 7, .. Pixel(White), 7, 7, 7, 7];
        var input = Wrap(new ImageBuffer(pixels, 1, 2, 8, ImagePixelFormat.Bgra8888Premultiplied));
        var before = pixels.ToArray();

        var output = Run(Only(Red, Blue), input).Pixels.ToArray();

        Assert.Equal(before, input.Buffer.Pixels.ToArray());
        AssertNear(Blue, new RgbColor(output[2], output[1], output[0]));
        Assert.Equal(Pixel(White), output[8..12]);
        Assert.Equal(new byte[] { 7, 7, 7, 7 }, output[4..8]);
    }

    [Fact]
    public void ChangedSettings_AreUsedForTheNextImage()
    {
        var settings = new ProcessorSettings<PaletteRemapOptions>(Only(Red, Blue));
        using var processor = new PaletteRemapProcessor(settings, new PaletteDetector());
        processor.Process(Row(Pixel(Red)), CancellationToken.None);

        settings.Update(Only(Red, Yellow));

        var p = processor.Process(Row(Pixel(Red)), CancellationToken.None).Buffer.Pixels.ToArray();
        AssertNear(Yellow, new RgbColor(p[2], p[1], p[0]));
    }

    [Fact]
    public void ExtremeSettingsAreHarmless()
    {
        AssertNear(Blue, Remap(Only(Red, Blue, tolerance: 1e300), Red));
        Remap(Only(Red, Blue, tolerance: 1e-300), Red);
        // The same colour listed twice, with different new colours: something in between.
        Remap(new PaletteRemapOptions([new(Red, Blue), new(Red, Yellow)]), Red);
        Remap(new PaletteRemapOptions([new(Black, White), new(White, White), new(Black, Black)]), Red);
    }

    [Fact]
    public void AnOriginalOfAnotherSize_IsNotUsed()
    {
        var input = Row(Pixel(Red), Pixel(White)) with { Original = Row(Pixel(White)).Buffer };

        var p = Run(Only(Red, Blue), input).Pixels.ToArray();

        AssertNear(Blue, new RgbColor(p[2], p[1], p[0]));
    }

    [Fact]
    public void MatchingInTheOriginal_KeepsTheImagesTransparency_AndRowPadding()
    {
        // Red in the original, green by now, half transparent; the original's rows are padded and the image's are not.
        var original = new ImageBuffer(
            new byte[] { 16, 8, 100, 128, 9, 9, 9, 9, 32, 16, 200, 255 }, 1, 2, 8, ImagePixelFormat.Bgra8888Premultiplied);
        var image = new ImageBuffer(new byte[] { 0, 60, 0, 128, 0, 0, 0, 0 }, 1, 2, 4, ImagePixelFormat.Bgra8888Premultiplied);

        var p = Run(Only(Red, Blue), Wrap(image) with { Original = original }).Pixels.ToArray();

        Assert.Equal(128, p[3]);
        AssertNear(new RgbColor(12, 40, 104), new RgbColor(p[2], p[1], p[0]));
        Assert.Equal(new byte[4], p[4..]);
    }

    [Fact]
    public void Cancellation_IsObserved()
    {
        using var processor = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions()), new PaletteDetector());

        Assert.Throws<OperationCanceledException>(
            () => processor.Process(Row(Pixel(Red)), new CancellationToken(canceled: true)));
    }

    [Fact]
    public void SettingsChanged_IsRaisedOnlyWhenTheOutputChanges()
    {
        var settings = new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions([]));
        using var processor = new PaletteRemapProcessor(settings, new PaletteDetector());
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(Only(Red, null));
        Assert.Equal(0, raised);
        settings.Update(Only(Red, Blue));
        settings.Update(Only(Red, Blue)); // equal, though another list
        Assert.Equal(1, raised);
        settings.Update(new PaletteRemapOptions([new(Red, Blue), new(Navy)]));
        Assert.Equal(2, raised);
        settings.Update(new PaletteRemapOptions([new(Red, Blue), new(Navy, Yellow, keep: true)])); // not used
        Assert.Equal(2, raised);
        settings.Update(new PaletteRemapOptions([new(Red, Blue, keep: true), new(Navy, Yellow, keep: true)]));
        Assert.Equal(3, raised);
        settings.Update(new PaletteRemapOptions([], 40)); // nothing is remapped, before or after
        Assert.Equal(3, raised);
    }

    [Fact]
    public void AKeptColour_IsLeftAlone_WhateverNewColourItRemembers()
    {
        var kept = new PaletteRemapOptions([new(Red, Blue), new(Navy, Yellow, keep: true)]);
        var plain = new PaletteRemapOptions([new(Red, Blue), new(Navy)]);

        AssertNear(Navy, Remap(kept, Navy));
        AssertNear(Blue, Remap(kept, Red));
        Assert.NotEqual(plain, kept);
        Assert.Equal(plain, kept.WithoutUnusedColors()); // so the map is not made again
        var input = Row(Pixel(Red));
        Assert.Same(input.Buffer, Run(new PaletteRemapOptions([new(Red, Blue, keep: true)]), input));
    }

    private static RgbColor Mix(RgbColor from, RgbColor to, double share)
    {
        return new RgbColor(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B));

        byte Channel(byte a, byte b) => (byte)Math.Round(a + ((b - a) * share));
    }
}
