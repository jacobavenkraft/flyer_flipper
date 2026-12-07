using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Export;

public interface IProcessedImageWriter
{
    /// <summary>
    /// Decodes <paramref name="source"/> at full resolution, runs it through the current pipeline and writes
    /// the result to <paramref name="destinationPath"/>, replacing any file already there. Runs off the
    /// calling thread. On failure or cancellation the destination is left as it was (decision 28e).
    /// </summary>
    /// <exception cref="ImageLoadException">The source could not be decoded.</exception>
    /// <exception cref="ImageEncodeException">The result could not be encoded.</exception>
    /// <exception cref="IOException">A file could not be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The destination is not writable.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task WriteAsync(ImageReference source, string destinationPath, ImageEncodeOptions options, CancellationToken cancellationToken = default);
}

/// <summary>
/// Produces saved files from the same load-then-process path the store uses (decision 28b), never from a
/// display bitmap.
/// </summary>
public sealed class ProcessedImageWriter : IProcessedImageWriter
{
    private readonly IImageLoader _loader;
    private readonly IImageProcessingPipeline _pipeline;
    private readonly IImageEncoder _encoder;

    public ProcessedImageWriter(IImageLoader loader, IImageProcessingPipeline pipeline, IImageEncoder encoder)
    {
        _loader = loader;
        _pipeline = pipeline;
        _encoder = encoder;
    }

    public Task WriteAsync(ImageReference source, string destinationPath, ImageEncodeOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        ArgumentNullException.ThrowIfNull(options);

        return Task.Run(() => Write(source, Path.GetFullPath(destinationPath), options, cancellationToken), cancellationToken);
    }

    private void Write(ImageReference source, string destinationPath, ImageEncodeOptions options, CancellationToken cancellationToken)
    {
        // Full-size pixels come from native memory, freed when this image is written, not from the
        // large object heap (decision 30j). The buffers are only used inside this method.
        using var pixels = PixelMemory.BeginScope();

        // Fully decoded before anything is written, so saving over the source file itself is safe.
        var decoded = _loader.Load(source, cancellationToken);
        var processed = _pipeline.Process(ProcessedImage.FromSource(decoded), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        // Same folder as the target, so the final move is a rename on the same volume, not a copy.
        var folder = Path.GetDirectoryName(destinationPath)
            ?? throw new IOException($"'{destinationPath}' has no containing folder.");
        var temporaryPath = Path.Combine(folder, $".{Path.GetFileName(destinationPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                _encoder.Encode(processed.Buffer, stream, options);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, destinationPath, overwrite: true);
        }
        catch
        {
            TryDelete(temporaryPath);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: the original error is the one worth reporting.
        }
    }
}
