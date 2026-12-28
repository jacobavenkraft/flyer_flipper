using System.Collections.Concurrent;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>The original image going along with the pipeline, for the steps that need it (decision 36c, Slice 24b).</summary>
public class OriginalImageTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor Blue = new(24, 80, 208);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor Green = new(0, 160, 64);
    private static readonly RgbColor Black = new(0, 0, 0);
    private static readonly RgbColor White = new(255, 255, 255);

    // ---- Which steps are which ---------------------------------------------------------------------

    /// <summary>A new processor type has to be put on one of these lists: forgetting to say it moves pixels breaks the remap.</summary>
    [Fact]
    public void EveryBuiltInType_SaysWhetherItMovesPixels()
    {
        var movers = new List<string>();
        var others = new List<string>();
        foreach (var type in RegisteredProcessorTypes.Create())
        {
            using var instance = type.CreateInstance();
            (instance.Processor is IPixelMovingProcessor ? movers : others).Add(type.TypeId);
        }

        Assert.Equal(
            [ProcessorTypeIds.Flip, ProcessorTypeIds.Rotate, ProcessorTypeIds.Warp, ProcessorTypeIds.Resize,
             ProcessorTypeIds.GlitchBands, ProcessorTypeIds.BlockDisplacement],
            movers);
        Assert.Equal(
            [ProcessorTypeIds.ChannelMap, ProcessorTypeIds.Invert, ProcessorTypeIds.Grayscale, ProcessorTypeIds.Grain, ProcessorTypeIds.PaletteRemap],
            others);
    }

    // ---- The pipeline ------------------------------------------------------------------------------

    private class Recolor : IImageProcessor
    {
        public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
        {
            Assert.Null(input.Original); // only for those who ask
            return input with { Buffer = TestImages.Buffer(input.Buffer.Width, input.Buffer.Height) };
        }
    }

    private sealed class Mover : IPixelMovingProcessor
    {
        public ConcurrentQueue<ImageBuffer> Inputs { get; } = new();

        public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
        {
            Inputs.Enqueue(input.Buffer);
            Assert.NotEmpty(input.Metadata);
            return TestImages.Halve(input);
        }
    }

    private sealed class User(bool needsOriginal = true) : IOriginalImageProcessor
    {
        public (ImageBuffer Image, ImageBuffer? Original)? Seen { get; private set; }

        public bool NeedsOriginal => needsOriginal;

        public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
        {
            Seen = (input.Buffer, input.Original);
            return input with { Buffer = TestImages.Buffer(input.Buffer.Width, input.Buffer.Height) };
        }
    }

    private static ProcessedImage Input(ImageBuffer buffer)
        => ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));

    [Fact]
    public void UntilAStepChangesColours_TheOriginalIsTheImageItself_AndNothingRunsTwice()
    {
        var mover = new Mover();
        var user = new User();
        using var pipeline = new ImageProcessingPipeline([mover, user]);

        var output = pipeline.Process(Input(TestImages.Buffer(40, 20)));

        Assert.Single(mover.Inputs);
        Assert.Same(user.Seen!.Value.Image, user.Seen.Value.Original);
        Assert.Null(output.Original);
    }

    [Fact]
    public void AfterAColourChange_StepsThatMovePixelsAreAppliedToTheOriginalToo()
    {
        var mover = new Mover();
        var user = new User();
        var source = TestImages.Buffer(40, 20);
        using var pipeline = new ImageProcessingPipeline([new Recolor(), mover, user]);

        pipeline.Process(Input(source));

        Assert.Equal(2, mover.Inputs.Count);
        Assert.Same(source, mover.Inputs.Last());
        var (image, original) = user.Seen!.Value;
        Assert.NotSame(image, original);
        Assert.Equal((20, 10), (original!.Width, original.Height));
    }

    [Fact]
    public void NoExtraWork_AfterTheLastStepThatNeedsTheOriginal_OrWhenNoneDoes()
    {
        var after = new Mover();
        using var pipeline = new ImageProcessingPipeline([new User(), after]);
        pipeline.Process(Input(TestImages.Buffer(40, 20)));
        Assert.Single(after.Inputs);

        var before = new Mover();
        using var notNeeded = new ImageProcessingPipeline([new Recolor(), before, new User(needsOriginal: false)]);
        notNeeded.Process(Input(TestImages.Buffer(40, 20)));
        Assert.Single(before.Inputs);
    }

    // ---- Real steps --------------------------------------------------------------------------------

    /// <summary>An image of equal patches side by side, each as wide as the image is high.</summary>
    private static ProcessedImage Patches(params RgbColor[] colors)
    {
        const int Side = 8;
        var width = colors.Length * Side;
        var pixels = new byte[width * Side * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var color = colors[i / 4 % width / Side];
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (color.B, color.G, color.R, 255);
        }

        return Input(new ImageBuffer(pixels, width, Side, width * 4, ImagePixelFormat.Bgra8888Premultiplied));
    }

    private static RgbColor At(ImageBuffer buffer, int x, int y)
    {
        var p = buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4);
        return new RgbColor(p[2], p[1], p[0]);
    }

    private static RgbColor[] Middles(ImageBuffer buffer)
        => [.. Enumerable.Range(0, buffer.Width / 8).Select(i => At(buffer, (i * 8) + 4, 4))];

    private static void AssertNear(RgbColor[] expected, RgbColor[] actual, int within = 3)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var (e, a) = (expected[i], actual[i]);
            Assert.True(
                Math.Abs(e.R - a.R) <= within && Math.Abs(e.G - a.G) <= within && Math.Abs(e.B - a.B) <= within,
                $"Patch {i}: expected about {e}, got {a}.");
        }
    }

    /// <summary>The steps are registered types with default options, changed by <paramref name="options"/>.</summary>
    private static ImageBuffer Run(ProcessedImage input, params (string TypeId, object? Options)[] list)
    {
        using var steps = new PipelineSteps(RegisteredProcessorTypes.Create(), list.Select(l => l.TypeId));
        for (var i = 0; i < list.Length; i++)
        {
            steps.Steps[i].IsEnabled = true;
            switch (list[i].Options)
            {
                case PaletteRemapOptions o:
                    ((ProcessorSettings<PaletteRemapOptions>)steps.Steps[i].Instance!.Settings).Update(o);
                    break;
                case FlipOptions o:
                    ((ProcessorSettings<FlipOptions>)steps.Steps[i].Instance!.Settings).Update(o);
                    break;
                case ResizeOptions o:
                    ((ProcessorSettings<ResizeOptions>)steps.Steps[i].Instance!.Settings).Update(o);
                    break;
            }
        }

        using var pipeline = new ImageProcessingPipeline(steps, []);
        return pipeline.Process(input).Buffer;
    }

    private static (string, object?) Remap(PaletteMatching matching, params PaletteEntry[] colors)
        => (ProcessorTypeIds.PaletteRemap, new PaletteRemapOptions(colors, matchColorsIn: matching));

    private static readonly PaletteEntry[] RedToYellow = [new(Red, Yellow), new(Black), new(White)];

    [Fact]
    public void ThemeColoursAreFoundInTheOriginal_TheRestKeepsWhatEarlierStepsDid()
    {
        var input = Patches(Red, Green, Black, White);
        RgbColor grayGreen = Middles(Run(input, (ProcessorTypeIds.Grayscale, null)))[1];

        var output = Middles(Run(input, (ProcessorTypeIds.Grayscale, null), Remap(PaletteMatching.OriginalImage, RedToYellow)));

        AssertNear([Yellow, grayGreen, Black, White], output);
    }

    [Fact]
    public void ImageSoFar_LooksAtWhatEarlierStepsMadeOfIt()
    {
        var input = Patches(Red, Green, Black, White);
        var gray = Middles(Run(input, (ProcessorTypeIds.Grayscale, null)));

        var output = Middles(Run(input, (ProcessorTypeIds.Grayscale, null), Remap(PaletteMatching.ImageSoFar, RedToYellow)));

        AssertNear(gray, output); // no red left to find
    }

    [Fact]
    public void AKeptColour_KeepsWhatEarlierStepsDid()
    {
        var output = Middles(Run(
            Patches(Red, Green, Black, White), (ProcessorTypeIds.Invert, null), Remap(PaletteMatching.OriginalImage, RedToYellow)));

        AssertNear([Yellow, new RgbColor(255, 95, 191), White, Black], output);
    }

    [Fact]
    public void ShadesAndTintsGetTheOriginalsShading()
    {
        RgbColor darkRed = new(100, 8, 16), pink = new(228, 136, 144);
        var input = Patches(darkRed, pink, Red);

        var output = Middles(Run(input, (ProcessorTypeIds.Grayscale, null), Remap(PaletteMatching.OriginalImage, RedToYellow)));

        AssertNear(Middles(Run(input, Remap(PaletteMatching.OriginalImage, RedToYellow))), output);
    }

    [Fact]
    public void WhenEarlierStepsLeaveColoursAlone_BothSettingsGiveTheSame()
    {
        var input = Patches(Red, new RgbColor(150, 90, 40), Green, new RgbColor(90, 10, 20), new RgbColor(130, 130, 130));
        var flip = (ProcessorTypeIds.Flip, (object?)new FlipOptions(true, false));
        // Inverting twice makes new buffers with the same colours.
        var invert = (ProcessorTypeIds.Invert, (object?)null);

        var original = Run(input, flip, invert, invert, Remap(PaletteMatching.OriginalImage, RedToYellow));
        var soFar = Run(input, flip, invert, invert, Remap(PaletteMatching.ImageSoFar, RedToYellow));

        Assert.Equal(soFar.Pixels.ToArray(), original.Pixels.ToArray());
    }

    [Theory]
    [InlineData(ProcessorTypeIds.Flip)]
    [InlineData(ProcessorTypeIds.Rotate)]
    [InlineData(ProcessorTypeIds.Warp)]
    [InlineData(ProcessorTypeIds.Resize)]
    [InlineData(ProcessorTypeIds.GlitchBands)]
    [InlineData(ProcessorTypeIds.BlockDisplacement)]
    public void WhereverPixelsGo_TheOriginalLinesUp(string moverId)
    {
        object? options = moverId switch
        {
            ProcessorTypeIds.Flip => new FlipOptions(true, false),
            ProcessorTypeIds.Resize => new ResizeOptions(20, 20),
            _ => null,
        };
        var input = Patches(Red, Green, White, Red, Black);

        // Moving first, before any colour changes, needs no second run: that is what the other order has to match.
        var movedFirst = Run(input, (moverId, options), (ProcessorTypeIds.Invert, null), Remap(PaletteMatching.OriginalImage, RedToYellow));
        var movedAfter = Run(input, (ProcessorTypeIds.Invert, null), (moverId, options), Remap(PaletteMatching.OriginalImage, RedToYellow));

        Assert.Equal((movedFirst.Width, movedFirst.Height), (movedAfter.Width, movedAfter.Height));
        var (first, after) = (movedFirst.Pixels.ToArray(), movedAfter.Pixels.ToArray());
        Assert.Equal(first.Length, after.Length);
        Assert.All(first.Zip(after), pair => Assert.InRange(pair.First - pair.Second, -2, 2)); // rounding, where colours are blended
    }

    [Fact]
    public void TwoRemaps_BothFindTheirColoursInTheOriginal()
    {
        var output = Middles(Run(
            Patches(Red, Green, White),
            Remap(PaletteMatching.OriginalImage, new(Red, Blue), new(White)),
            Remap(PaletteMatching.OriginalImage, new(Blue, Yellow), new(Red), new(White, Yellow))));

        // The first one's blue isn't in the original, so the second leaves it alone.
        AssertNear([Blue, Green, Yellow], output);
    }

    [Fact]
    public void ABlendWithAKeptColour_DoesNotBringItsOldColourBack()
    {
        var output = Middles(Run(
            Patches(new RgbColor(228, 136, 144)), // half red, half white
            Remap(PaletteMatching.OriginalImage, new(Red, Blue), new(White)),
            Remap(PaletteMatching.OriginalImage, new(Red), new(White, Yellow))));

        AssertNear([new RgbColor(140, 148, 104)], output, within: 12); // half blue, half yellow
    }
}
