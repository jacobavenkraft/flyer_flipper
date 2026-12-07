using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.Imaging;
using FlyerFlipper.Tests.TestSupport;
using SkiaSharp;

namespace FlyerFlipper.Tests.Pipeline;

public class ProcessedImageWriterTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly SkiaImageLoader _loader = new();
    private readonly ProcessorSettings<InvertOptions> _invert = new(new InvertOptions(Enabled: true));

    public void Dispose() => _temp.Dispose();

    private ImageReference CreateSource(string name = "source.png")
    {
        using var bitmap = SkiaTestImages.CreateDistinct3x2();
        return new ImageReference(_temp.CreateFile(name, SkiaTestImages.Encode(bitmap, SKEncodedImageFormat.Png)));
    }

    private ProcessedImageWriter Writer(IImageEncoder? encoder = null)
        => new(_loader, new ImageProcessingPipeline([new InvertProcessor(_invert)]), encoder ?? new SkiaImageEncoder());

    private static (byte B, byte G, byte R, byte A) PixelAt(ImageBuffer buffer, int x, int y)
    {
        var span = buffer.Pixels.Span.Slice((y * buffer.Stride) + (x * 4), 4);
        return (span[0], span[1], span[2], span[3]);
    }

    private string[] StrayFiles() => Directory.GetFiles(_temp.Path, "*.tmp");

    [Fact]
    public async Task WritesThePipelineOutput_NotTheSource()
    {
        var source = CreateSource();
        var destination = Path.Combine(_temp.Path, "out.png");

        await Writer().WriteAsync(source, destination, new ImageEncodeOptions(ImageFileFormat.Png));

        var saved = _loader.Load(new ImageReference(destination)).Buffer;
        Assert.Equal((3, 2), (saved.Width, saved.Height));
        Assert.Equal(((byte)255, (byte)255, (byte)0, (byte)255), PixelAt(saved, 0, 0)); // red, inverted: cyan
        Assert.Empty(StrayFiles());
    }

    [Fact]
    public async Task ReplacesAnExistingFile()
    {
        var source = CreateSource();
        var destination = _temp.CreateFile("out.bmp", [1, 2, 3]);

        await Writer().WriteAsync(source, destination, new ImageEncodeOptions(ImageFileFormat.Bmp));

        Assert.Equal(3, _loader.Load(new ImageReference(destination)).Buffer.Width);
    }

    [Fact]
    public async Task CanSaveOverItsOwnSource()
    {
        // The source is fully decoded before anything is written (decision 28e).
        var source = CreateSource();

        await Writer().WriteAsync(source, source.FullPath, new ImageEncodeOptions(ImageFileFormat.Png));

        Assert.Equal(((byte)255, (byte)255, (byte)0, (byte)255), PixelAt(_loader.Load(source).Buffer, 0, 0));
    }

    [Fact]
    public async Task AnEncoderFailure_LeavesTheExistingFileAndNoTemporaryFile()
    {
        var source = CreateSource();
        var destination = _temp.CreateFile("out.png", [1, 2, 3]);

        await Assert.ThrowsAsync<ImageEncodeException>(
            () => Writer(new HalfWritingEncoder()).WriteAsync(source, destination, new ImageEncodeOptions(ImageFileFormat.Png)));

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(destination));
        Assert.Empty(StrayFiles());
    }

    [Fact]
    public async Task ASourceThatCannotBeDecoded_WritesNothing()
    {
        var source = new ImageReference(_temp.CreateFile("broken.png", [0, 1, 2, 3]));
        var destination = Path.Combine(_temp.Path, "out.png");

        await Assert.ThrowsAsync<ImageLoadException>(
            () => Writer().WriteAsync(source, destination, new ImageEncodeOptions(ImageFileFormat.Png)));

        Assert.False(File.Exists(destination));
        Assert.Empty(StrayFiles());
    }

    [Fact]
    public async Task Cancellation_WritesNothing()
    {
        var source = CreateSource();
        var destination = Path.Combine(_temp.Path, "out.png");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Writer().WriteAsync(source, destination, new ImageEncodeOptions(ImageFileFormat.Png), cts.Token));

        Assert.False(File.Exists(destination));
    }

    [Fact]
    public async Task ThePixels_ComeFromAScope_AndAreFreedOnceWritten()
    {
        // Full-size buffers on the managed heap set off a gen2 collection about once per exported image
        // (decision 30j).
        var source = CreateSource();
        var encoder = new RecordingEncoder();

        await Writer(encoder).WriteAsync(source, Path.Combine(_temp.Path, "out.png"), new ImageEncodeOptions(ImageFileFormat.Png));

        Assert.True(encoder.InScope);
        Assert.Throws<ObjectDisposedException>(() => encoder.Pixels.Span.Length);
    }

    /// <summary>Writes a few bytes and then fails, as a full disk might.</summary>
    private sealed class HalfWritingEncoder : IImageEncoder
    {
        public void Encode(ImageBuffer buffer, Stream destination, ImageEncodeOptions options)
        {
            destination.Write([9, 9, 9, 9]);
            throw new ImageEncodeException("Simulated failure.");
        }
    }

    /// <summary>Encodes for real, noting the buffer it was given and whether a pixel scope was open.</summary>
    private sealed class RecordingEncoder : IImageEncoder
    {
        public ReadOnlyMemory<byte> Pixels { get; private set; }

        public bool InScope { get; private set; }

        public void Encode(ImageBuffer buffer, Stream destination, ImageEncodeOptions options)
        {
            Pixels = buffer.Pixels;
            InScope = PixelMemory.InScope;
            new SkiaImageEncoder().Encode(buffer, destination, options);
        }
    }
}
