using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

public class BlockDisplacementProcessorTests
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

    /// <summary>Blue is the column and green the row, so a pixel says where it came from (up to 256 of each).</summary>
    private static byte[] Position(int x, int y) => [(byte)x, (byte)y, 0, 255];

    private static ImageBuffer Run(BlockDisplacementOptions options, ProcessedImage input)
    {
        using var processor = new BlockDisplacementProcessor(new ProcessorSettings<BlockDisplacementOptions>(options));
        return processor.Process(input, CancellationToken.None).Buffer;
    }

    private static byte[] At(ImageBuffer buffer, int x, int y)
        => buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4).ToArray();

    private static IEnumerable<byte[]> Pixels(ImageBuffer buffer)
        => from y in Enumerable.Range(0, buffer.Height) from x in Enumerable.Range(0, buffer.Width) select At(buffer, x, y);

    /// <summary>How far each pixel's contents came, the short way around, for a <see cref="Position"/> image.</summary>
    private static (int X, int Y)[] Moves(ImageBuffer buffer)
    {
        return
        [
            .. from y in Enumerable.Range(0, buffer.Height)
               from x in Enumerable.Range(0, buffer.Width)
               let p = At(buffer, x, y)
               select (Short(x - p[0], buffer.Width), Short(y - p[1], buffer.Height)),
        ];

        static int Short(int move, int length)
        {
            var wrapped = ((move % length) + length) % length;
            return wrapped > length / 2 ? wrapped - length : wrapped;
        }
    }

    private static double ShareMoved(ImageBuffer buffer) => Moves(buffer).Count(m => m != (0, 0)) / (double)(buffer.Width * buffer.Height);

    [Fact]
    public void WithNothingToDo_PassesThroughSameInstance()
    {
        var input = Image(8, 8, Position);
        foreach (var options in new[] { new BlockDisplacementOptions(coveragePercent: 0), new BlockDisplacementOptions(distancePercent: 0) })
        {
            using var processor = new BlockDisplacementProcessor(new ProcessorSettings<BlockDisplacementOptions>(options));
            Assert.Same(input, processor.Process(input, CancellationToken.None));
        }
    }

    [Fact]
    public void ThePatternDependsOnlyOnTheSeedAndTheFileName()
    {
        // Preview and export are separate renders, so this is what makes the saved file match the screen.
        var original = Run(new BlockDisplacementOptions(seed: 42), Image(100, 100, Position)).Pixels.ToArray();

        Assert.Equal(original, Run(new BlockDisplacementOptions(seed: 42), Image(100, 100, Position)).Pixels.ToArray());
        Assert.NotEqual(original, Run(new BlockDisplacementOptions(seed: 43), Image(100, 100, Position)).Pixels.ToArray());
        Assert.NotEqual(original, Run(new BlockDisplacementOptions(seed: 42), Image(100, 100, Position, "other.png")).Pixels.ToArray());
    }

    [Fact]
    public void ThePatternIsFixedForever()
    {
        // Pinned: a change to how blocks are picked would silently change saved presets.
        var output = Run(new BlockDisplacementOptions(100, 30, 30, 40, seed: 1), Image(8, 4, Position));

        Assert.Equal("11 21 31 41 40 20 50 60 01 30 21 31 41 51", string.Join(" ", Pixels(output).Take(14).Select(p => $"{p[0]}{p[1]}")));
    }

    [Theory]
    [InlineData(20, 0.15, 0.22)]
    [InlineData(100, 0.58, 0.68)]
    [InlineData(300, 0.92, 0.97)]
    public void TheCoverageIsTheBlocksTotalArea_SoOverlapsHideLess(double coverage, double least, double most)
        => Assert.InRange(ShareMoved(Run(new BlockDisplacementOptions(coverage, 3, 3, 40), Image(250, 250, Position))), least, most);

    [Fact]
    public void TheEdgesAreCoveredLikeTheMiddle()
    {
        var output = Run(new BlockDisplacementOptions(100, 3, 3, 40), Image(250, 250, Position));
        var edge = Enumerable.Range(0, 250).SelectMany(i => new[] { (i, 0), (i, 249), (0, i), (249, i) })
            .Count(p => !At(output, p.Item1, p.Item2).SequenceEqual(Position(p.Item1, p.Item2)));

        Assert.InRange(edge / 1000.0, 0.45, 0.8);
    }

    [Fact]
    public void ContentsComeFromWithinTheDistance_AndWrapAround()
    {
        var output = Run(new BlockDisplacementOptions(300, 4, 4, 10), Image(250, 200, Position));
        var moves = Moves(output);

        // 10% of 250 columns and of 200 rows.
        Assert.InRange(moves.Max(m => m.X), 22, 25);
        Assert.InRange(moves.Min(m => m.X), -25, -22);
        Assert.InRange(moves.Max(m => m.Y), 17, 20);
        Assert.InRange(moves.Min(m => m.Y), -20, -17);

        // The left edge shows some of the right-hand side.
        Assert.Contains(Enumerable.Range(0, 200), y => At(output, 0, y)[0] > 200);
    }

    [Fact]
    public void ABlockIsAnIntactPieceOfTheImage_WithinItsSizeRange()
    {
        // So little coverage that there is only one block: 20% of 200 by 10% of 200, give or take three quarters.
        for (var seed = 0; seed < 40; seed++)
        {
            var moves = Moves(Run(new BlockDisplacementOptions(0.001, 20, 10, 30, seed), Image(200, 200, Position)));
            var moved = Enumerable.Range(0, moves.Length).Where(i => moves[i] != (0, 0)).ToArray();
            if (moved.Length == 0)
            {
                continue; // it landed off the edge, or hardly moved
            }

            var width = moved.Max(i => i % 200) - moved.Min(i => i % 200) + 1;
            var height = moved.Max(i => i / 200) - moved.Min(i => i / 200) + 1;
            Assert.Equal(width * height, moved.Length);
            Assert.Single(moved.Select(i => moves[i]).Distinct());
            Assert.True(width <= 71 && height <= 36, $"{width} x {height}");
        }
    }

    [Fact]
    public void RaisingTheCoverage_KeepsTheBlocksAlreadyThere()
    {
        // Later blocks can cover earlier ones, but never put the original image back.
        var some = Moves(Run(new BlockDisplacementOptions(20, 10, 10, 30), Image(100, 100, Position)));
        var more = Moves(Run(new BlockDisplacementOptions(40, 10, 10, 30), Image(100, 100, Position)));

        var kept = Enumerable.Range(0, some.Length).Where(i => some[i] != (0, 0)).ToArray();
        Assert.True(kept.Count(i => more[i] != (0, 0)) > kept.Length * 0.95);
        Assert.True(kept.Count(i => more[i] == some[i]) > kept.Length * 0.6);
    }

    [Fact]
    public void AThumbnailGetsTheSameBlocksAsTheFullImage()
    {
        var options = new BlockDisplacementOptions(50, 20, 20, 30);
        var full = Run(options, Image(800, 800, (x, y) => Position(x / 4, y / 4)));
        var small = Run(options, Image(200, 200, Position));

        // Pixel by pixel the contents match, give or take rounding at the blocks' edges.
        var different = Enumerable.Range(0, 200 * 200).Count(i =>
        {
            var (a, b) = (At(small, i % 200, i / 200), At(full, (i % 200 * 4) + 2, (i / 200 * 4) + 2));
            return Off(a[0], b[0]) > 1 || Off(a[1], b[1]) > 1;
        });

        Assert.InRange(different, 0, 200 * 200 * 3 / 100);

        static int Off(int a, int b) => Math.Min(Math.Abs(a - b), 200 - Math.Abs(a - b));
    }

    [Fact]
    public void WholePixelsAreCopied_TransparencyIncluded()
    {
        static byte[] Square(int x, int y) => x is >= 10 and < 30 && y is >= 10 and < 30 ? [90, 60, 30, 100] : [0, 0, 0, 0];

        var pixels = Pixels(Run(new BlockDisplacementOptions(200, 10, 10, 40), Image(40, 40, Square))).ToArray();

        Assert.All(pixels, p => Assert.True(p.SequenceEqual(Square(0, 0)) || p.SequenceEqual(Square(10, 10))));
        Assert.NotEqual(Pixels(Image(40, 40, Square).Buffer), pixels);
    }

    [Fact]
    public void RowPaddingIsRespected_AndTheInputIsNotTouched()
    {
        var options = new BlockDisplacementOptions(100, 20, 20, 60);
        var input = Image(50, 40, Position, padding: 12);
        var before = input.Buffer.Pixels.ToArray();

        var padded = Run(options, input);

        Assert.Equal(before, input.Buffer.Pixels.ToArray());
        Assert.Equal(Pixels(Run(options, Image(50, 40, Position))), Pixels(padded));
    }

    [Theory]
    [InlineData(1e300, 1e300, 1e300, 1e300)]
    [InlineData(1e300, 0, 0, 1e-300)]
    [InlineData(1e-300, 1e-300, 1e300, 1e300)]
    public void ExtremeValuesAreHarmless(double coverage, double width, double height, double distance)
    {
        var options = new BlockDisplacementOptions(coverage, width, height, distance);

        Assert.All(Pixels(Run(options, Image(10, 7, Position))), p => Assert.True(p[0] < 10 && p[1] < 7 && p[3] == 255));
        Assert.Equal(Position(0, 0), At(Run(options, Image(1, 1, Position)), 0, 0));
    }

    [Fact]
    public void Cancellation_IsObserved()
    {
        using var processor = new BlockDisplacementProcessor(new ProcessorSettings<BlockDisplacementOptions>(new BlockDisplacementOptions()));

        Assert.Throws<OperationCanceledException>(
            () => processor.Process(Image(4, 4, Position), new CancellationToken(canceled: true)));
    }

    [Fact]
    public void SettingsChanged_IsRaisedOnlyWhenTheOutputChanges()
    {
        var settings = new ProcessorSettings<BlockDisplacementOptions>(new BlockDisplacementOptions(coveragePercent: 0));
        using var processor = new BlockDisplacementProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(new BlockDisplacementOptions(coveragePercent: 0, seed: 9));
        Assert.Equal(0, raised);
        settings.Update(new BlockDisplacementOptions(coveragePercent: 10, seed: 9));
        settings.Update(new BlockDisplacementOptions(coveragePercent: 0, seed: 9));
        Assert.Equal(2, raised);
    }
}
