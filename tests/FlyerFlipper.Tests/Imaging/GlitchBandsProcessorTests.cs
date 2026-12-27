using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

public class GlitchBandsProcessorTests
{
    /// <summary>An image made pixel by pixel (premultiplied BGRA), with spare bytes per row set to 7.</summary>
    private static ProcessedImage Image(
        int width, int height, Func<int, int, byte[]> pixel, string name = "gig.png", int padding = 0)
    {
        var stride = (width * 4) + padding;
        var pixels = new byte[stride * height];
        Array.Fill(pixels, (byte)7);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                pixel(x, y).CopyTo(pixels, (y * stride) + (x * 4));
            }
        }

        var buffer = new ImageBuffer(pixels, width, height, stride, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", name)), buffer));
    }

    /// <summary>Opaque, with every column and every row different (up to 200 of each).</summary>
    private static byte[] Distinct(int x, int y) => [(byte)x, (byte)(x + 50), (byte)((x + y) % 251), 255];

    /// <summary>All three colours give the column, so a pixel says where each of its colours came from.</summary>
    private static byte[] Column(int x, int y) => [(byte)x, (byte)x, (byte)x, 255];

    private static ImageBuffer Run(GlitchBandsOptions options, ProcessedImage input)
    {
        using var processor = new GlitchBandsProcessor(new ProcessorSettings<GlitchBandsOptions>(options));
        return processor.Process(input, CancellationToken.None).Buffer;
    }

    private static byte[] At(ImageBuffer buffer, int x, int y)
        => buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4).ToArray();

    private static IEnumerable<byte[]> Pixels(ImageBuffer buffer)
        => from y in Enumerable.Range(0, buffer.Height) from x in Enumerable.Range(0, buffer.Width) select At(buffer, x, y);

    [Fact]
    public void WithNothingToDo_PassesThroughSameInstance()
    {
        var input = Image(8, 8, Distinct);
        foreach (var options in new[] { new GlitchBandsOptions(coveragePercent: 0), new GlitchBandsOptions(shiftPercent: 0, colorSplitPercent: 0) })
        {
            using var processor = new GlitchBandsProcessor(new ProcessorSettings<GlitchBandsOptions>(options));
            Assert.Same(input, processor.Process(input, CancellationToken.None));
        }
    }

    [Fact]
    public void ThePatternDependsOnlyOnTheSeedAndTheFileName()
    {
        // Preview and export are separate renders, so this is what makes the saved file match the screen.
        var original = Run(new GlitchBandsOptions(seed: 42), Image(100, 100, Distinct)).Pixels.ToArray();

        Assert.Equal(original, Run(new GlitchBandsOptions(seed: 42), Image(100, 100, Distinct)).Pixels.ToArray());
        Assert.NotEqual(original, Run(new GlitchBandsOptions(seed: 43), Image(100, 100, Distinct)).Pixels.ToArray());
        Assert.NotEqual(original, Run(new GlitchBandsOptions(seed: 42), Image(100, 100, Distinct, "other.png")).Pixels.ToArray());
    }

    [Fact]
    public void ThePatternIsFixedForever()
    {
        // Pinned: a change to how bands are picked would silently re-glitch saved presets.
        var output = Run(new GlitchBandsOptions(50, 10, 40, 0, seed: 1), Image(100, 40, Column));

        Assert.Equal("92,0,0,0,77,77,0,62,62,62,62,62,30,0,0,0", string.Join(",", Enumerable.Range(0, 16).Select(y => At(output, 0, y)[1])));
    }

    [Fact]
    public void AShiftedRowWrapsAround_AndMovesNoFurtherThanTheShift()
    {
        var output = Run(new GlitchBandsOptions(100, 0, 20, 0), Image(100, 200, Column));

        var shifts = new List<int>();
        for (var y = 0; y < 200; y++)
        {
            var first = At(output, 0, y)[0];
            Assert.Equal(Enumerable.Range(0, 100).Select(x => (byte)((first + x) % 100)), Enumerable.Range(0, 100).Select(x => At(output, x, y)[0]));
            shifts.Add(first > 50 ? 100 - first : -first);
        }

        Assert.InRange(shifts.Max(), 17, 20);
        Assert.InRange(shifts.Min(), -20, -17);
    }

    [Fact]
    public void TheColourSplit_MovesRedAndBlueOppositeWays_AndLeavesGreen()
    {
        // Every band, no shift: the whole image split evenly.
        var output = Run(new GlitchBandsOptions(100, 10, 0, 5), Image(100, 30, Column));

        for (var x = 0; x < 100; x++)
        {
            Assert.Equal(new[] { (byte)((x + 5) % 100), (byte)x, (byte)((x + 95) % 100), (byte)255 }, At(output, x, 17));
        }
    }

    [Fact]
    public void OnlyTheGlitchedBandsChange_AndTheyCoverAboutTheCoverage()
    {
        var output = Run(new GlitchBandsOptions(30, 0, 0, 5), Image(20, 5000, Column));

        var changed = Enumerable.Range(0, 5000).Count(y => At(output, 10, y)[0] != 10);

        Assert.InRange(changed, 1300, 1700);
    }

    [Fact]
    public void BandsVaryAroundTheBandSize()
    {
        // 5% of 1000 rows: 50, so from 12.5 to 87.5. Each band has its own shift.
        var output = Run(new GlitchBandsOptions(100, 5, 50, 0), Image(200, 1000, Column));
        var edges = Enumerable.Range(1, 999).Where(y => At(output, 0, y)[0] != At(output, 0, y - 1)[0]).Prepend(0).ToArray();
        var sizes = edges.Zip(edges.Skip(1), (a, b) => b - a).ToArray();

        Assert.InRange(sizes.Length, 14, 28);
        Assert.True(sizes.Distinct().Count() > 5);
        Assert.All(sizes, s => Assert.True(s >= 12));
    }

    [Fact]
    public void AThumbnailGetsTheSameBandsAsTheFullImage()
    {
        var options = new GlitchBandsOptions(40, 5, 20, 0);
        var full = Run(options, Image(200, 1600, Column));
        var small = Run(options, Image(200, 200, Column));

        // Row by row the shift matches, except where rounding puts a band's edge a row either way.
        var different = Enumerable.Range(0, 200).Count(y => At(small, 0, y)[0] != At(full, 0, (y * 8) + 4)[0]);

        Assert.InRange(different, 0, 5);
    }

    [Fact]
    public void Vertical_IsHorizontalTurnedOnItsSide()
    {
        var across = Run(new GlitchBandsOptions(50, 6, 30, 3), Image(120, 90, Distinct));
        var down = Run(
            new GlitchBandsOptions(50, 6, 30, 3, BandOrientation.Vertical), Image(90, 120, (x, y) => Distinct(y, x)));

        for (var y = 0; y < 90; y++)
        {
            for (var x = 0; x < 120; x++)
            {
                Assert.Equal(At(across, x, y), At(down, y, x));
            }
        }
    }

    [Theory]
    [InlineData(BandOrientation.Horizontal)]
    [InlineData(BandOrientation.Vertical)]
    public void AcrossTransparency_FringesShow_AndPixelsStayValidPremultiplied(BandOrientation orientation)
    {
        // A half-transparent grey square on nothing.
        static byte[] Square(int x, int y) => x is >= 10 and < 30 && y is >= 10 and < 30 ? [90, 90, 90, 100] : [0, 0, 0, 0];

        var pixels = Pixels(Run(new GlitchBandsOptions(100, 10, 0, 5, orientation), Image(40, 40, Square))).ToArray();

        Assert.All(pixels, p => Assert.True(p[0] <= p[3] && p[1] <= p[3] && p[2] <= p[3] && p[3] is 0 or 100));
        Assert.Contains(pixels, p => p.SequenceEqual(new byte[] { 0, 0, 90, 100 }));
        Assert.Contains(pixels, p => p.SequenceEqual(new byte[] { 90, 0, 0, 100 }));
    }

    [Theory]
    [InlineData(BandOrientation.Horizontal)]
    [InlineData(BandOrientation.Vertical)]
    public void RowPaddingIsRespected_AndTheInputIsNotTouched(BandOrientation orientation)
    {
        var options = new GlitchBandsOptions(60, 10, 30, 5, orientation);
        var input = Image(50, 40, Distinct, padding: 12);
        var before = input.Buffer.Pixels.ToArray();

        var padded = Run(options, input);

        Assert.Equal(before, input.Buffer.Pixels.ToArray());
        Assert.Equal(Pixels(Run(options, Image(50, 40, Distinct))), Pixels(padded));
    }

    [Theory]
    [InlineData(1e300, 1e300, 1e300, 1e300)]
    [InlineData(100, 0, -1e300, -1e300)]
    [InlineData(100, 1e-300, 1e-300, 1e-300)]
    public void ExtremeValuesAreHarmless(double coverage, double size, double shift, double split)
    {
        foreach (var orientation in new[] { BandOrientation.Horizontal, BandOrientation.Vertical })
        {
            var options = new GlitchBandsOptions(coverage, size, shift, split, orientation);
            Assert.All(Pixels(Run(options, Image(10, 7, Distinct))), p => Assert.Equal(255, p[3]));
            Assert.Equal(Distinct(0, 0), At(Run(options, Image(1, 1, Distinct)), 0, 0));
        }
    }

    [Theory]
    [InlineData(BandOrientation.Horizontal)]
    [InlineData(BandOrientation.Vertical)]
    public void Cancellation_IsObserved(BandOrientation orientation)
    {
        using var processor = new GlitchBandsProcessor(
            new ProcessorSettings<GlitchBandsOptions>(new GlitchBandsOptions(100, orientation: orientation)));

        Assert.Throws<OperationCanceledException>(
            () => processor.Process(Image(4, 4, Distinct), new CancellationToken(canceled: true)));
    }

    [Fact]
    public void SettingsChanged_IsRaisedOnlyWhenTheOutputChanges()
    {
        var settings = new ProcessorSettings<GlitchBandsOptions>(new GlitchBandsOptions(coveragePercent: 0));
        using var processor = new GlitchBandsProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(new GlitchBandsOptions(coveragePercent: 0, seed: 9));
        Assert.Equal(0, raised);
        settings.Update(new GlitchBandsOptions(coveragePercent: 10, seed: 9));
        settings.Update(new GlitchBandsOptions(coveragePercent: 0, seed: 9));
        Assert.Equal(2, raised);
    }
}
