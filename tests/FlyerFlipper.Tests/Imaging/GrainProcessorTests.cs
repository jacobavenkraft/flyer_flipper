using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

public class GrainProcessorTests
{
    /// <summary>An evenly coloured (premultiplied) image, with <paramref name="padding"/> spare bytes per row, set to 7.</summary>
    private static ProcessedImage Flat(
        int width, int height, byte value = 128, byte alpha = 255, string name = "gig.png", int padding = 0)
    {
        var stride = (width * 4) + padding;
        var pixels = new byte[stride * height];
        Array.Fill(pixels, (byte)7);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var pixel = pixels.AsSpan((y * stride) + (x * 4), 4);
                pixel.Fill(value);
                pixel[3] = alpha;
            }
        }

        var buffer = new ImageBuffer(pixels, width, height, stride, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", name)), buffer));
    }

    private static ImageBuffer Run(GrainOptions options, ProcessedImage input)
    {
        using var processor = new GrainProcessor(new ProcessorSettings<GrainOptions>(options));
        return processor.Process(input, CancellationToken.None).Buffer;
    }

    private static byte[] At(ImageBuffer buffer, int x, int y)
        => buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4).ToArray();

    private static IEnumerable<byte[]> Pixels(ImageBuffer buffer)
        => from y in Enumerable.Range(0, buffer.Height) from x in Enumerable.Range(0, buffer.Width) select At(buffer, x, y);

    [Fact]
    public void ZeroAmount_PassesThroughSameInstance()
    {
        using var processor = new GrainProcessor(new ProcessorSettings<GrainOptions>(new GrainOptions(amountPercent: 0)));
        var input = Flat(8, 8);

        Assert.Same(input, processor.Process(input, CancellationToken.None));
    }

    [Fact]
    public void TheSameSeedGivesAnImageTheSameGrain_EvenFromAnotherProcessor()
    {
        // Preview and export are separate renders, so this is what makes the saved file match the screen.
        var options = new GrainOptions(seed: 42);

        Assert.Equal(Run(options, Flat(40, 30)).Pixels.ToArray(), Run(options, Flat(40, 30)).Pixels.ToArray());
    }

    [Fact]
    public void ThePatternIsFixedForever()
    {
        // Pinned values: a per-process hash, or a change to the generator, would silently re-grain saved presets.
        var output = Run(new GrainOptions(amountPercent: 100, isColored: true, seed: 1), Flat(4, 1));

        Assert.Equal("0000B4FF048EFFFF000DFFFF00FF6AFF", Convert.ToHexString(output.Pixels.Span));
    }

    [Fact]
    public void AnotherSeed_OrAnotherFile_GivesAnotherPattern()
    {
        var original = Run(new GrainOptions(seed: 1), Flat(40, 30)).Pixels.ToArray();

        Assert.NotEqual(original, Run(new GrainOptions(seed: 2), Flat(40, 30)).Pixels.ToArray());
        Assert.NotEqual(original, Run(new GrainOptions(seed: 1), Flat(40, 30, name: "other.png")).Pixels.ToArray());
    }

    [Fact]
    public void TheAmountLimitsHowFarAPixelMoves_AndTheGrainIsBalanced()
    {
        var values = Pixels(Run(new GrainOptions(amountPercent: 20), Flat(100, 100))).Select(p => (int)p[0]).ToArray();

        // 20% of 255 is 51 either way.
        Assert.InRange(values.Min(), 128 - 51, 128 - 45);
        Assert.InRange(values.Max(), 128 + 45, 128 + 51);
        Assert.InRange(values.Average(), 126, 130);
    }

    [Fact]
    public void PlainGrainKeepsGreysGrey_ColouredGrainDoesNot()
    {
        Assert.All(Pixels(Run(new GrainOptions(), Flat(20, 20))), p => Assert.True(p[0] == p[1] && p[1] == p[2]));
        Assert.Contains(Pixels(Run(new GrainOptions(isColored: true), Flat(20, 20))), p => p[0] != p[1] && p[1] != p[2]);
    }

    [Theory]
    [InlineData(200, 100, 10, 10)]  // 10% of the shorter side
    [InlineData(100, 200, 10, 10)]
    [InlineData(400, 200, 10, 20)]  // twice the image, twice the grain
    [InlineData(200, 100, 0, 1)]    // never less than a pixel
    [InlineData(200, 100, 0.01, 1)]
    public void TheSizeIsAPercentageOfTheShorterSide(int width, int height, double size, int expectedPixels)
    {
        var output = Run(new GrainOptions(amountPercent: 100, sizePercent: size, isColored: true), Flat(width, height));

        // Every pixel matches the top-left one of its grain, and the neighbouring grains differ.
        for (var y = 0; y < height; y += 3)
        {
            for (var x = 0; x < width; x += 3)
            {
                Assert.Equal(At(output, x / expectedPixels * expectedPixels, y / expectedPixels * expectedPixels), At(output, x, y));
            }
        }

        Assert.NotEqual(At(output, 0, 0), At(output, expectedPixels, 0));
        Assert.NotEqual(At(output, 0, 0), At(output, 0, expectedPixels));
    }

    [Fact]
    public void TransparencyIsKept_AndPixelsStayValidPremultiplied()
    {
        var half = Pixels(Run(new GrainOptions(amountPercent: 300, isColored: true), Flat(30, 30, value: 60, alpha: 100))).ToArray();
        Assert.All(half, p => Assert.True(p[3] == 100 && p[0] <= 100 && p[1] <= 100 && p[2] <= 100));

        var clear = Pixels(Run(new GrainOptions(amountPercent: 300), Flat(10, 10, value: 0, alpha: 0)));
        Assert.All(clear, p => Assert.Equal(new byte[4], p));
    }

    [Fact]
    public void RowPaddingIsRespected_AndTheInputIsNotTouched()
    {
        var input = Flat(10, 6, padding: 12);
        var before = input.Buffer.Pixels.ToArray();

        var padded = Run(new GrainOptions(), input);

        Assert.Equal(before, input.Buffer.Pixels.ToArray());
        Assert.Equal(Pixels(Run(new GrainOptions(), Flat(10, 6))), Pixels(padded));
    }

    [Theory]
    [InlineData(1e300)]
    [InlineData(-1e300)]
    public void ExtremeAmountsAreHarmless(double amount)
        => Assert.All(Pixels(Run(new GrainOptions(amount), Flat(10, 10))), p => Assert.Equal(255, p[3]));

    [Fact]
    public void Cancellation_IsObserved()
    {
        using var processor = new GrainProcessor(new ProcessorSettings<GrainOptions>(new GrainOptions()));

        Assert.Throws<OperationCanceledException>(() => processor.Process(Flat(4, 4), new CancellationToken(canceled: true)));
    }

    [Fact]
    public void SettingsChanged_IsRaisedOnlyWhenTheOutputChanges()
    {
        var settings = new ProcessorSettings<GrainOptions>(new GrainOptions(amountPercent: 0));
        using var processor = new GrainProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(new GrainOptions(amountPercent: 0, seed: 9));
        Assert.Equal(0, raised);
        settings.Update(new GrainOptions(amountPercent: 10, seed: 9));
        settings.Update(new GrainOptions(amountPercent: 0, seed: 9));
        Assert.Equal(2, raised);
    }
}
