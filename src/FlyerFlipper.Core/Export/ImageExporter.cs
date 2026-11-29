using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Core.Export;

/// <summary>What to do with outputs that already exist, as answered once before the export starts.</summary>
public enum ExistingFileAction
{
    Overwrite,
    Skip,
}

/// <param name="Completed">Images finished so far, whatever their outcome.</param>
/// <param name="Total">Images in the export.</param>
/// <param name="Current">The image being written now, or null once the export has stopped.</param>
public sealed record ExportProgress(int Completed, int Total, string? Current);

public sealed record ExportFailure(string DisplayName, string Message);

/// <summary>How an export ended.</summary>
public sealed record ExportSummary(int Total, int Exported, int SkippedExisting, IReadOnlyList<ExportFailure> Failures, bool Cancelled)
{
    /// <summary>Images never reached because the export was cancelled.</summary>
    public int NotAttempted => Total - Exported - SkippedExisting - Failures.Count;
}

public interface IImageExporter
{
    /// <summary>
    /// Writes <paramref name="items"/> one after another. A failing image is recorded and the rest carry on
    /// (decision 28g). Cancelling stops after the image in progress, which is left unwritten; it does not
    /// throw, and the summary says so.
    /// </summary>
    Task<ExportSummary> ExportAsync(
        IReadOnlyList<ExportItem> items,
        ExistingFileAction existing,
        int quality,
        IProgress<ExportProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class ImageExporter : IImageExporter
{
    private readonly IProcessedImageWriter _writer;

    public ImageExporter(IProcessedImageWriter writer) => _writer = writer;

    public async Task<ExportSummary> ExportAsync(
        IReadOnlyList<ExportItem> items,
        ExistingFileAction existing,
        int quality,
        IProgress<ExportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        var exported = 0;
        var skipped = 0;
        var failures = new List<ExportFailure>();
        var cancelled = false;

        for (var i = 0; i < items.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }

            var item = items[i];
            progress?.Report(new ExportProgress(i, items.Count, item.DisplayName));

            if (item.Problem is { } problem)
            {
                failures.Add(new ExportFailure(item.DisplayName, problem));
                continue;
            }

            if (existing == ExistingFileAction.Skip && File.Exists(item.DestinationPath))
            {
                skipped++;
                continue;
            }

            try
            {
                if (Path.GetDirectoryName(item.DestinationPath) is { } folder)
                {
                    Directory.CreateDirectory(folder); // subfolders of a recursive export
                }

                await _writer.WriteAsync(item.Source, item.DestinationPath, new ImageEncodeOptions(item.Format, quality), cancellationToken)
                    .ConfigureAwait(false);
                exported++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }
            catch (Exception ex) when (ex is ImageLoadException or ImageEncodeException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                failures.Add(new ExportFailure(item.DisplayName, ex.Message));
            }
        }

        var summary = new ExportSummary(items.Count, exported, skipped, failures, cancelled);
        progress?.Report(new ExportProgress(items.Count - summary.NotAttempted, items.Count, null));
        return summary;
    }
}
