using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.Core.Processors;

/// <inheritdoc cref="ICurrentImagePalette"/>
public sealed class CurrentImagePalette : ICurrentImagePalette, IDisposable
{
    private readonly IViewportModeService _viewport;
    private readonly IImagePaletteReaders _readers;

    public CurrentImagePalette(IViewportModeService viewport, IImagePaletteReaders readers)
    {
        _viewport = viewport;
        _readers = readers;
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

        using var reader = _readers.Open(step, matching);
        try
        {
            return await Task.Run(() => reader.Read(reference, cancellationToken), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new PaletteDetectionException(ImageLoadErrors.Describe(reference, ex), ex);
        }
    }

    private void OnCurrentImageChanged(object? sender, EventArgs e) => ImageChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _viewport.CurrentImageChanged -= OnCurrentImageChanged;
}
