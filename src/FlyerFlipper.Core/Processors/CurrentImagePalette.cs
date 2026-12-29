using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.Core.Processors;

/// <inheritdoc cref="ICurrentImagePalette"/>
public sealed class CurrentImagePalette : ICurrentImagePalette, IDisposable
{
    /// <summary>The image is read at a reduced size where its format allows: main colours don't need more.</summary>
    private const int MinimumLongEdge = 512;

    private readonly IViewportModeService _viewport;
    private readonly IImageLoader _loader;
    private readonly PipelineSteps _steps;
    private readonly IPaletteDetector _detector;

    public CurrentImagePalette(IViewportModeService viewport, IImageLoader loader, PipelineSteps steps, IPaletteDetector detector)
    {
        _viewport = viewport;
        _loader = loader;
        _steps = steps;
        _detector = detector;
        _viewport.CurrentImageChanged += OnCurrentImageChanged;
    }

    public bool HasImage => _viewport.CurrentImage is not null;

    public event EventHandler? ImageChanged;

    public async Task<IReadOnlyList<RgbColor>> DetectAsync(IProcessorSettings step, PaletteMatching matching, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (_viewport.CurrentImage is not { } reference)
        {
            return [];
        }

        // Read here, on the UI thread, where the list of steps lives.
        IImageProcessor[] before = matching == PaletteMatching.ImageSoFar
            ? [.. _steps.Steps.TakeWhile(s => !ReferenceEquals(s.Instance?.Settings, step)).Where(static s => s.Runs).Select(static s => s.Instance!.Processor)]
            : [];

        try
        {
            return await Task.Run(
                () =>
                {
                    using var pixels = PixelMemory.BeginScope();
                    var image = ProcessedImage.FromSource(_loader.LoadAtLeast(reference, MinimumLongEdge, cancellationToken));
                    return _detector.Detect(ImageProcessingPipeline.Run(before, image, cancellationToken).Buffer);
                },
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new PaletteDetectionException(ImageLoadErrors.Describe(reference, ex), ex);
        }
    }

    private void OnCurrentImageChanged(object? sender, EventArgs e) => ImageChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _viewport.CurrentImageChanged -= OnCurrentImageChanged;
}
