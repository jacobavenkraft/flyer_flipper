using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Processors;

/// <inheritdoc cref="IFolderPalette"/>
public sealed class FolderPalette : IFolderPalette, IDisposable
{
    /// <summary>Images read at once: as many as thumbnails are, which leaves the app responsive.</summary>
    private static readonly int Workers = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    private readonly IImageCatalog _catalog;
    private readonly IImagePaletteReaders _readers;
    private readonly IPaletteAverager _averager;

    public FolderPalette(IImageCatalog catalog, IImagePaletteReaders readers, IPaletteAverager averager)
    {
        _catalog = catalog;
        _readers = readers;
        _averager = averager;
        _catalog.ImagesChanged += OnImagesChanged;
    }

    public bool HasImages => _catalog.Images.Count > 0;

    public event EventHandler? ImagesChanged;

    public async Task<PaletteScan> ScanAsync(
        IProcessorSettings step, PaletteMatching matching, IProgress<PaletteScanProgress>? progress, CancellationToken cancellationToken)
    {
        var images = _catalog.Images;
        using var reader = _readers.Open(step, matching);
        return await Task.Run(() => Scan(images, reader, progress, cancellationToken), cancellationToken);
    }

    private PaletteScan Scan(
        IReadOnlyList<ImageReference> images, IImagePaletteReader reader, IProgress<PaletteScanProgress>? progress, CancellationToken cancellationToken)
    {
        // In the images' own order, whichever is done first, so that a scan always gives the same result.
        var palettes = new IReadOnlyList<RgbColor>?[images.Count];
        var done = 0;
        Parallel.For(0, images.Count, new ParallelOptions { MaxDegreeOfParallelism = Workers, CancellationToken = cancellationToken }, i =>
        {
            try
            {
                palettes[i] = reader.Read(images[i], cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Left null: counted below. The grid shows what is wrong with the image.
            }

            progress?.Report(new PaletteScanProgress(Interlocked.Increment(ref done), images.Count));
        });

        IReadOnlyList<RgbColor>[] read = [.. palettes.OfType<IReadOnlyList<RgbColor>>()];
        return new PaletteScan(_averager.Average(read), read.Length, images.Count - read.Length);
    }

    private void OnImagesChanged(object? sender, EventArgs e) => ImagesChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _catalog.ImagesChanged -= OnImagesChanged;
}
