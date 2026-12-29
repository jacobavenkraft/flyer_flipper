using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

/// <summary>The resize step's modes (decision 37).</summary>
public class ResizeModesTests
{
    [Theory]
    [InlineData(ResizeMode.Fit, 400, 300, 800, 800, 400, 300)]
    [InlineData(ResizeMode.Fit, 1600, 1200, 800, 800, 800, 600)]
    [InlineData(ResizeMode.FitAllowEnlarging, 400, 300, 800, 800, 800, 600)]
    [InlineData(ResizeMode.FitAllowEnlarging, 300, 400, 800, 800, 600, 800)]
    [InlineData(ResizeMode.FitAllowEnlarging, 1600, 1200, 800, 800, 800, 600)]
    [InlineData(ResizeMode.FitAllowEnlarging, 1000, 1, 100, 100, 100, 1)]
    [InlineData(ResizeMode.Stretch, 400, 300, 200, 500, 200, 500)]
    [InlineData(ResizeMode.FillAndCrop, 400, 300, 200, 500, 200, 500)]
    public void Size_FollowsTheMode(ResizeMode mode, int width, int height, int boxWidth, int boxHeight, int newWidth, int newHeight)
    {
        var plan = ResizePlan.For(new ResizeOptions(boxWidth, boxHeight, mode), width, height);

        Assert.Equal((newWidth, newHeight), (plan.Width, plan.Height));
    }

    [Theory]
    [InlineData(50, 401, 301, 200, 150)]
    [InlineData(100, 400, 300, 400, 300)]
    [InlineData(200, 400, 300, 800, 600)]
    [InlineData(1, 10, 10, 1, 1)]
    [InlineData(1000, 4000, 2000, 20_000, 10_000)] // held to the largest size, in proportion
    public void Percentage_ScalesTheImagesOwnSize(int percent, int width, int height, int newWidth, int newHeight)
    {
        var plan = ResizePlan.For(new ResizeOptions(5, 5, ResizeMode.Percentage, percent), width, height);

        Assert.Equal((newWidth, newHeight), (plan.Width, plan.Height));
    }

    [Theory]
    [InlineData(400, 200, 100, 100, 100, 0, 200, 200)] // sides cut off
    [InlineData(200, 400, 100, 100, 0, 100, 200, 200)] // top and bottom cut off
    [InlineData(400, 200, 1000, 500, 0, 0, 400, 200)]  // same proportions: nothing cut off
    public void FillAndCrop_UsesTheMiddle(int width, int height, int boxWidth, int boxHeight, int x, int y, int cropWidth, int cropHeight)
    {
        var plan = ResizePlan.For(new ResizeOptions(boxWidth, boxHeight, ResizeMode.FillAndCrop), width, height);

        Assert.Equal(new ResizePlan(x, y, cropWidth, cropHeight, boxWidth, boxHeight), plan);
    }

    [Theory]
    [InlineData(ResizeMode.Stretch, 256, 128)]
    [InlineData(ResizeMode.FillAndCrop, 256, 128)]
    [InlineData(ResizeMode.FitAllowEnlarging, 256, 192)]
    [InlineData(ResizeMode.Percentage, 300, 225)] // no change in proportions, and the real size isn't known
    public void Preview_KeepsTheProportions_WithoutTheFullSize(ResizeMode mode, int newWidth, int newHeight)
    {
        var height = mode == ResizeMode.FitAllowEnlarging ? 20_000 : 10_000;
        var plan = ResizePlan.For(new ResizeOptions(20_000, height, mode, 500), 300, 225, previewEdge: 256);

        Assert.Equal((newWidth, newHeight), (plan.Width, plan.Height));
    }

    [Fact]
    public void Processor_StretchesEverything_AndCropsOnlyWhenAsked()
    {
        // Red, green, green, blue columns.
        var input = Columns([0, 0, 255], [0, 255, 0], [0, 255, 0], [255, 0, 0]);

        var stretched = Run(input, new ResizeOptions(80, 80, ResizeMode.Stretch));
        var cropped = Run(input, new ResizeOptions(80, 80, ResizeMode.FillAndCrop));

        Assert.Equal((80, 80), (stretched.Width, stretched.Height));
        Assert.Equal([0, 0, 255, 255], PixelAt(stretched, 5, 40));
        Assert.Equal([255, 0, 0, 255], PixelAt(stretched, 75, 40));
        Assert.Equal((80, 80), (cropped.Width, cropped.Height));
        Assert.Equal([0, 255, 0, 255], PixelAt(cropped, 5, 40));
        Assert.Equal([0, 255, 0, 255], PixelAt(cropped, 75, 40));
    }

    [Fact]
    public void Processor_CropsWithoutScaling_WhenOneSideAlreadyFits()
    {
        var output = Run(Columns([0, 0, 255], [0, 255, 0], [0, 255, 0], [255, 0, 0]), new ResizeOptions(80, 80, ResizeMode.FillAndCrop));

        Assert.All(Enumerable.Range(0, 80), x => Assert.Equal([0, 255, 0, 255], PixelAt(output, x, 0)));
    }

    /// <summary>160 x 80, in four columns of 40.</summary>
    private static ProcessedImage Columns(params byte[][] bgr)
    {
        var pixels = new byte[160 * 80 * 4];
        for (var i = 0; i < 160 * 80; i++)
        {
            bgr[i % 160 / 40].CopyTo(pixels, i * 4);
            pixels[(i * 4) + 3] = 255;
        }

        var buffer = new ImageBuffer(pixels, 160, 80, 160 * 4, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));
    }

    private static ImageBuffer Run(ProcessedImage input, ResizeOptions options)
    {
        using var processor = new ResizeProcessor(new ProcessorSettings<ResizeOptions>(options));
        return processor.Process(input, CancellationToken.None).Buffer;
    }

    private static byte[] PixelAt(ImageBuffer buffer, int x, int y)
        => buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4).ToArray();
}
