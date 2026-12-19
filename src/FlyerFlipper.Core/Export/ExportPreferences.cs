namespace FlyerFlipper.Core.Export;

/// <summary>
/// The saved export choices (decision 28g): where Export All and Save As last wrote, and the format and
/// quality that both use. A plain snapshot for the settings file.
/// </summary>
/// <remarks>
/// Positional on purpose: the source-generated (AOT) serializer sets init-only properties to default(T)
/// when the file leaves them out, losing their initializers, but it honours constructor parameter defaults.
/// </remarks>
/// <param name="OutputFolder">The folder Export All last wrote to.</param>
/// <param name="Format">The format to write; null means each image keeps its source's format.</param>
/// <param name="Quality">JPEG and WebP quality, 0–100.</param>
/// <param name="SaveFolder">The folder Save As last wrote to; its dialog opens there next time.</param>
/// <param name="MaxParallelImages">
/// Images Export All works on at once, set by editing the file only (<see cref="ExportParallelism"/>); null: the default.
/// </param>
public sealed record ExportSettings(
    string? OutputFolder = null,
    ImageFileFormat? Format = null,
    int Quality = ImageEncodeOptions.DefaultQuality,
    string? SaveFolder = null,
    int? MaxParallelImages = null);

/// <summary>The live export choices, shared by Save As, Export All and settings persistence.</summary>
public sealed class ExportPreferences
{
    private ExportSettings _current = new();

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    public event EventHandler? Changed;

    public ExportSettings Current
    {
        get => _current;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            var sanitized = Sanitize(value);
            if (sanitized == _current)
            {
                return;
            }

            _current = sanitized;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The format to write <paramref name="sourcePath"/> in: the chosen one, else the source's own, else PNG.</summary>
    public ImageFileFormat FormatFor(string sourcePath)
        => _current.Format ?? (ImageFileFormats.TryFromPath(sourcePath, out var own) ? own : ImageFileFormat.Png);

    /// <summary>Settings read from disk may hold anything; out-of-range values fall back to the defaults.</summary>
    private static ExportSettings Sanitize(ExportSettings value) => value with
    {
        OutputFolder = string.IsNullOrWhiteSpace(value.OutputFolder) ? null : value.OutputFolder,
        SaveFolder = string.IsNullOrWhiteSpace(value.SaveFolder) ? null : value.SaveFolder,
        Format = value.Format is { } format && !Enum.IsDefined(format) ? null : value.Format,
        Quality = value.Quality is < 0 or > 100 ? ImageEncodeOptions.DefaultQuality : value.Quality,
        MaxParallelImages = value.MaxParallelImages is > 0 ? value.MaxParallelImages : null,
    };
}
