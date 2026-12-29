using FlyerFlipper.Core.Pipeline;

namespace FlyerFlipper.Core.Processors;

/// <summary>The main colours of the image the user is looking at, for a palette step's settings (Slice 24c). Used on the UI thread.</summary>
public interface ICurrentImagePalette
{
    /// <summary>False while there is no image to look at.</summary>
    bool HasImage { get; }

    /// <summary>Raised when the current image, and so perhaps <see cref="HasImage"/>, changes.</summary>
    event EventHandler? ImageChanged;

    /// <summary>
    /// The main colours of the current image: as decoded, or as it reaches the step that <paramref name="step"/>
    /// belongs to. Works in the background.
    /// </summary>
    /// <exception cref="PaletteDetectionException">The image could not be read; the message can be shown.</exception>
    Task<IReadOnlyList<RgbColor>> DetectAsync(IProcessorSettings step, PaletteMatching matching, CancellationToken cancellationToken);
}

public sealed class PaletteDetectionException(string message, Exception innerException) : Exception(message, innerException);
