using FlyerFlipper.Core.Pipeline;

namespace FlyerFlipper.Core.Processors;

/// <summary>What a scan found. <paramref name="Scanned"/> images were read, <paramref name="Failed"/> could not be.</summary>
public sealed record PaletteScan(IReadOnlyList<AverageColor> Colors, int Scanned, int Failed);

/// <summary>How many of the images a scan is done with.</summary>
public readonly record struct PaletteScanProgress(int Done, int Total);

/// <summary>The theme colours of all loaded images, for a palette step's settings (Slice 24d). Used on the UI thread.</summary>
public interface IFolderPalette
{
    /// <summary>False while no images are loaded.</summary>
    bool HasImages { get; }

    /// <summary>Raised when other images are loaded.</summary>
    event EventHandler? ImagesChanged;

    /// <summary>
    /// Looks at every image loaded now, as decoded or as it reaches the step that <paramref name="step"/> belongs to.
    /// Works in the background. Images that can't be read are counted, not reported as an error.
    /// </summary>
    Task<PaletteScan> ScanAsync(
        IProcessorSettings step, PaletteMatching matching, IProgress<PaletteScanProgress>? progress, CancellationToken cancellationToken);
}
