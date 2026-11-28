using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

public class WarpProcessorTests
{
    /// <summary>An image whose pixel at (x, y) is B=x, G=y — so a pixel still says where it came from.</summary>
    private static ProcessedImage Ramp(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var i = ((y * width) + x) * 4;
                pixels[i] = (byte)x;
                pixels[i + 1] = (byte)y;
                pixels[i + 2] = 128;
                pixels[i + 3] = 255;
            }
        }

        var buffer = new ImageBuffer(pixels, width, height, width * 4, ImagePixelFormat.Bgra8888Premultiplied);
        return ProcessedImage.FromSource(new SourceImage(new ImageReference(TestPaths.File("flyers", "gig.png")), buffer));
    }

    private static (byte B, byte G, byte R, byte A) At(ImageBuffer buffer, int x, int y)
    {
        var p = buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4);
        return (p[0], p[1], p[2], p[3]);
    }

    /// <summary>Offsets and radius are percentages of a half-extent: 100 reaches the edge.</summary>
    private static WarpProcessor Warp(
        bool enabled, double dxPercent = 0, double dyPercent = 0, double radiusPercent = 100, int degrees = 180)
        => new(new ProcessorSettings<WarpOptions>(
            new WarpOptions(enabled, dxPercent, dyPercent, radiusPercent, degrees)));

    [Fact]
    public void Disabled_PassesThroughSameInstance()
    {
        using var processor = Warp(enabled: false);
        var input = Ramp(21, 21);

        Assert.Same(input, processor.Process(input, CancellationToken.None));
    }

    [Fact]
    public void ZeroIntensity_PassesThroughSameInstance()
    {
        using var processor = Warp(enabled: true, degrees: 0);
        var input = Ramp(21, 21);

        Assert.Same(input, processor.Process(input, CancellationToken.None));
    }

    [Fact]
    public void KeepsTheImageSize()
    {
        using var processor = Warp(enabled: true);

        var output = processor.Process(Ramp(21, 15), CancellationToken.None).Buffer;

        Assert.Equal((21, 15), (output.Width, output.Height));
    }

    [Fact]
    public void TheCentreOfTheSwirlIsUnmoved()
    {
        // Rotating a zero-length offset leaves it at zero, whatever the angle.
        using var processor = Warp(enabled: true, degrees: 200);
        var input = Ramp(21, 21);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        Assert.Equal(At(input.Buffer, 10, 10), At(output, 10, 10));
    }

    [Fact]
    public void PixelsOutsideTheCircleAreUntouched()
    {
        // The circle is the largest that fits, so the corners of a square image lie outside it.
        using var processor = Warp(enabled: true, degrees: 300);
        var input = Ramp(21, 21);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        Assert.Equal(At(input.Buffer, 0, 0), At(output, 0, 0));
        Assert.Equal(At(input.Buffer, 20, 0), At(output, 20, 0));
        Assert.Equal(At(input.Buffer, 0, 20), At(output, 0, 20));
        Assert.Equal(At(input.Buffer, 20, 20), At(output, 20, 20));
    }

    [Fact]
    public void SomethingInsideTheCircleActuallyMoves()
    {
        using var processor = Warp(enabled: true, degrees: 180);
        var input = Ramp(21, 21);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        // A half turn at the centre: a pixel one step out must have come from the far side.
        Assert.NotEqual(At(input.Buffer, 11, 10), At(output, 11, 10));
    }

    [Theory]
    [InlineData(0, 50, 10, 5)]    // up    : +50% of the half-height is 5px above the middle of a 21px image
    [InlineData(0, -50, 10, 15)]  // down
    [InlineData(50, 0, 15, 10)]   // right
    [InlineData(-50, 0, 5, 10)]   // left
    [InlineData(0, 100, 10, 0)]   // 100% reaches the top edge exactly
    [InlineData(100, 0, 20, 10)]  // 100% reaches the right edge exactly
    public void OffsetsFollowTheStatedConvention(double dx, double dy, int expectedX, int expectedY)
    {
        // The unmoved pixel marks where the centre of the swirl ended up. Vertical is positive UPWARDS,
        // which is the opposite of the pixel row order — the easiest thing to get backwards.
        using var processor = Warp(enabled: true, dxPercent: dx, dyPercent: dy, degrees: 200);
        var input = Ramp(21, 21);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        Assert.Equal(At(input.Buffer, expectedX, expectedY), At(output, expectedX, expectedY));
    }

    /// <summary>The set of pixels the warp actually altered.</summary>
    private static HashSet<(int X, int Y)> ChangedPixels(ImageBuffer before, ImageBuffer after)
    {
        var changed = new HashSet<(int, int)>();
        for (var y = 0; y < before.Height; y++)
        {
            for (var x = 0; x < before.Width; x++)
            {
                if (At(before, x, y) != At(after, x, y))
                {
                    changed.Add((x, y));
                }
            }
        }

        return changed;
    }

    [Fact]
    public void RadiusControlsHowFarTheSwirlReaches()
    {
        var input = Ramp(41, 41);
        using var small = Warp(enabled: true, radiusPercent: 40, degrees: 360);
        using var large = Warp(enabled: true, radiusPercent: 100, degrees: 360);

        var near = ChangedPixels(input.Buffer, small.Process(input, CancellationToken.None).Buffer);
        var far = ChangedPixels(input.Buffer, large.Process(input, CancellationToken.None).Buffer);

        Assert.True(near.Count < far.Count, $"a smaller radius must touch fewer pixels ({near.Count} vs {far.Count})");
    }

    [Fact]
    public void IntensityDoesNotChangeHowFarTheSwirlReaches()
    {
        // The reported behaviour, now the specified one: winding the twist up makes the spiral tighter
        // within the same circle. Radius is what moves the boundary.
        var input = Ramp(41, 41);
        using var gentle = Warp(enabled: true, radiusPercent: 70, degrees: 360);
        using var fierce = Warp(enabled: true, radiusPercent: 70, degrees: 1080);

        var a = gentle.Process(input, CancellationToken.None).Buffer;
        var b = fierce.Process(input, CancellationToken.None).Buffer;

        // Everything beyond the circle is untouched by both, whatever the intensity. The radius is
        // min(width, height) / 2 scaled by the percentage — 20.5, not 20, for a 41px image.
        var radius = 41 / 2.0 * 0.7;
        for (var y = 0; y < 41; y++)
        {
            for (var x = 0; x < 41; x++)
            {
                var distance = Math.Sqrt(Math.Pow(x - 20, 2) + Math.Pow(y - 20, 2));
                if (distance > radius)
                {
                    Assert.Equal(At(input.Buffer, x, y), At(a, x, y));
                    Assert.Equal(At(input.Buffer, x, y), At(b, x, y));
                }
            }
        }

        // But inside it, the two look different.
        Assert.NotEqual(At(a, 24, 20), At(b, 24, 20));
    }

    [Fact]
    public void TheSameSettingsCoverTheSameProportionOfDifferentlySizedImages()
    {
        // The reason the settings are percentages: a folder holds images of different sizes.
        using var processor = Warp(enabled: true, radiusPercent: 50, degrees: 360);
        var smallImage = Ramp(21, 21);
        var largeImage = Ramp(41, 41);

        var smallChanged = ChangedPixels(smallImage.Buffer, processor.Process(smallImage, CancellationToken.None).Buffer);
        var largeChanged = ChangedPixels(largeImage.Buffer, processor.Process(largeImage, CancellationToken.None).Buffer);

        var smallShare = smallChanged.Count / (21.0 * 21.0);
        var largeShare = largeChanged.Count / (41.0 * 41.0);

        Assert.InRange(largeShare, smallShare - 0.05, smallShare + 0.05);
    }

    [Theory]
    [InlineData(10_000)]
    [InlineData(1_000_000)]
    [InlineData(int.MaxValue)]
    public void AnExtremeTwistStillProducesAValidImage(int degrees)
    {
        // There is no cap on the twist, so the arithmetic has to hold up at any angle: no NaN sample
        // coordinates, and every pixel still a valid premultiplied one.
        using var processor = Warp(enabled: true, degrees: degrees);
        var input = Ramp(21, 21);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        Assert.Equal((21, 21), (output.Width, output.Height));
        var span = output.Pixels.ToArray();
        for (var i = 0; i < span.Length; i += 4)
        {
            var alpha = span[i + 3];
            Assert.Equal(255, alpha);
            Assert.True(span[i] <= alpha && span[i + 1] <= alpha && span[i + 2] <= alpha);
        }
    }

    [Fact]
    public void OppositeIntensitiesTwistOppositeWays()
    {
        using var clockwise = Warp(enabled: true, degrees: 120);
        using var anticlockwise = Warp(enabled: true, degrees: -120);
        var input = Ramp(21, 21);

        var a = clockwise.Process(input, CancellationToken.None).Buffer;
        var b = anticlockwise.Process(input, CancellationToken.None).Buffer;

        // Mirrored about the centre row: what one puts above, the other puts below.
        Assert.NotEqual(At(a, 13, 10), At(b, 13, 10));
        Assert.Equal(At(a, 13, 10).B, At(b, 13, 10).B);
    }

    [Fact]
    public void FullyTransparentImage_StaysTransparent()
    {
        // Bilinear sampling of premultiplied pixels must not invent colour where there is no alpha.
        var pixels = new byte[21 * 21 * 4];
        var input = ProcessedImage.FromSource(new SourceImage(
            new ImageReference(TestPaths.File("flyers", "gig.png")),
            new ImageBuffer(pixels, 21, 21, 21 * 4, ImagePixelFormat.Bgra8888Premultiplied)));
        using var processor = Warp(enabled: true, degrees: 200);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        Assert.All(output.Pixels.ToArray(), b => Assert.Equal(0, b));
    }

    [Fact]
    public void NoColourChannelEverExceedsItsAlpha()
    {
        // The invariant that keeps a premultiplied buffer valid through interpolation.
        var pixels = new byte[21 * 21 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 40;
            pixels[i + 1] = 20;
            pixels[i + 2] = 10;
            pixels[i + 3] = 40;
        }

        var input = ProcessedImage.FromSource(new SourceImage(
            new ImageReference(TestPaths.File("flyers", "gig.png")),
            new ImageBuffer(pixels, 21, 21, 21 * 4, ImagePixelFormat.Bgra8888Premultiplied)));
        using var processor = Warp(enabled: true, degrees: 270);

        var output = processor.Process(input, CancellationToken.None).Buffer;

        var span = output.Pixels.ToArray();
        for (var i = 0; i < span.Length; i += 4)
        {
            var alpha = span[i + 3];
            Assert.True(span[i] <= alpha && span[i + 1] <= alpha && span[i + 2] <= alpha);
        }
    }

    [Fact]
    public void SinglePixelImage_IsLeftAlone()
    {
        // Radius would be 0; there is nothing to twist and no divide-by-zero allowed.
        using var processor = Warp(enabled: true, degrees: 200);
        var input = Ramp(1, 1);

        Assert.Same(input, processor.Process(input, CancellationToken.None));
    }

    [Fact]
    public void KeepsSourceMetadata()
    {
        using var processor = Warp(enabled: true);

        var output = processor.Process(Ramp(21, 21), CancellationToken.None);

        Assert.Equal("gig.png", output.Metadata[ImageMetadataKeys.SourceFileName]);
    }
}
