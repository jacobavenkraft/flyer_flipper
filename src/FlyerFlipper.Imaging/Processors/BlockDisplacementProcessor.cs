using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using static FlyerFlipper.Imaging.Processors.WrappedOffset;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>Fills random rectangles of the image with a piece of it from somewhere else.</summary>
/// <remarks>
/// Blocks always copy from the input, never from each other, and the piece they copy stays where it was, so
/// nothing leaves a hole. Whole pixels are copied, alpha included. Where blocks overlap, the later one shows.
/// </remarks>
public sealed class BlockDisplacementProcessor : IConfigurableImageProcessor, IPixelMovingProcessor, IDisposable
{
    /// <summary>
    /// Blocks covering the image this many times over leave practically nothing uncovered (about one pixel in
    /// 500 million), so more would only take longer. Keeps an enormous coverage from running forever.
    /// </summary>
    private const double MostTimesOver = 20;

    private readonly ProcessorSettings<BlockDisplacementOptions> _settings;
    private BlockDisplacementOptions _lastSeen;

    public BlockDisplacementProcessor(ProcessorSettings<BlockDisplacementOptions> settings)
    {
        _settings = settings;
        _lastSeen = settings.Current;
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.BlockDisplacement;

    public event EventHandler? SettingsChanged;

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.BlockDisplacementOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.BlockDisplacementOptions);

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
    {
        var options = _settings.Current;
        if (!options.HasEffect)
        {
            return input;
        }

        var buffer = input.Buffer;
        if (buffer.Format != ImagePixelFormat.Bgra8888Premultiplied)
        {
            throw new NotSupportedException($"Unsupported pixel format {buffer.Format}.");
        }

        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

        // Everything is worked out as a share of the image, so a thumbnail gets the same blocks as the full
        // picture (until they are smaller than its pixels).
        var noise = SeededNoise.For(options.Seed, input);
        var width = options.BlockWidthPercent / 100.0;
        var height = options.BlockHeightPercent / 100.0;
        var distance = options.DistancePercent / 100.0;
        var count = CountBlocks(options.CoveragePercent / 100.0, width, height, buffer);

        for (var index = 0L; index < count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Each block depends only on its own number, so raising the coverage adds blocks and keeps the others.
            var shape = noise.Bits((int)index, 0);
            var place = noise.Bits((int)index, 1);
            var (left, right) = Place(width, shape, (uint)place, buffer.Width);
            var (top, bottom) = Place(height, shape >> 16, (uint)(place >> 32), buffer.Height);
            if (left == right || top == bottom)
            {
                continue;
            }

            var fromX = Wrap(left - ToPixels(SeededNoise.ToSigned(shape >> 32) * distance, buffer.Width), buffer.Width);
            var fromY = top - ToPixels(SeededNoise.ToSigned(shape >> 48) * distance, buffer.Height);

            // The part before the copied piece reaches the right-hand edge, and the part that wraps around.
            var bytes = (right - left) * 4;
            var beforeEdge = Math.Min(bytes, (buffer.Width - fromX) * 4);
            for (var y = top; y < bottom; y++)
            {
                var from = source.Slice(Wrap(fromY + y - top, buffer.Height) * buffer.Stride, buffer.Width * 4);
                var to = pixels.Slice((y * buffer.Stride) + (left * 4), bytes);
                from.Slice(fromX * 4, beforeEdge).CopyTo(to);
                from[..(bytes - beforeEdge)].CopyTo(to[beforeEdge..]);
            }
        }

        return input with { Buffer = new ImageBuffer(memory, buffer.Width, buffer.Height, buffer.Stride, buffer.Format) };
    }

    /// <summary>
    /// How many blocks add up to the coverage. Blocks can hang over the image's edges (see <see cref="Place"/>),
    /// so they are spread over an area one block wider and taller than the image.
    /// </summary>
    private static long CountBlocks(double coverage, double width, double height, ImageBuffer buffer)
    {
        var across = 1.0 + (1.0 / Math.Max(width, 1.0 / buffer.Width));
        var down = 1.0 + (1.0 / Math.Max(height, 1.0 / buffer.Height));
        return Math.Max(1, (long)Math.Round(Math.Min(coverage, MostTimesOver) * across * down));
    }

    /// <summary>
    /// Where a block lies along one side of the image, in pixels. It can start anywhere from just off the near
    /// edge to the far one, so that the edges are as likely to be covered as the middle.
    /// </summary>
    private static (int Start, int End) Place(double typicalShare, ulong sizeBits, uint placeBits, int length)
    {
        var size = Math.Max(1.0, typicalShare * length * (1.0 + (0.75 * SeededNoise.ToSigned(sizeBits))));
        var end = placeBits / 4294967296.0 * (length + size);
        return (ToEdge(end - size, length), ToEdge(end, length));
    }

    private static int ToEdge(double position, int length) => (int)Math.Clamp(Math.Floor(position + 0.5), 0, length);

    private void OnSettingsChanged(object? sender, BlockDisplacementOptions e)
    {
        // Changing, say, the seed while nothing is displaced changes no output.
        var affectsOutput = _lastSeen.HasEffect || e.HasEffect;
        _lastSeen = e;
        if (affectsOutput)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
