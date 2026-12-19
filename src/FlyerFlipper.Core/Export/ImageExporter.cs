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
/// <param name="Current">The image just started, or null once the export has stopped.</param>
public sealed record ExportProgress(int Completed, int Total, string? Current);

public sealed record ExportFailure(string DisplayName, string Message);

/// <summary>How an export ended.</summary>
public sealed record ExportSummary(int Total, int Exported, int SkippedExisting, IReadOnlyList<ExportFailure> Failures, bool Cancelled)
{
    /// <summary>Images never reached, or abandoned in progress, because the export was cancelled.</summary>
    public int NotAttempted => Total - Exported - SkippedExisting - Failures.Count;
}

public interface IImageExporter
{
    /// <summary>
    /// Writes <paramref name="items"/>, several at once (decision 33a), starting them in list order. A failing image
    /// is recorded and the rest carry on (decision 28g); failures are listed in list order, not finishing order.
    /// Cancelling starts nothing new and abandons the images in progress, which are left unwritten (decision 33d);
    /// it does not throw, and the summary says so.
    /// </summary>
    /// <remarks>Progress is reported as each image starts (its name, with the count finished so far) and once at the end.</remarks>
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
    private readonly ExportPreferences _preferences;

    public ImageExporter(IProcessedImageWriter writer, ExportPreferences preferences)
    {
        _writer = writer;
        _preferences = preferences;
    }

    public async Task<ExportSummary> ExportAsync(
        IReadOnlyList<ExportItem> items,
        ExistingFileAction existing,
        int quality,
        IProgress<ExportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        // One slot per item, filled when it finishes; null means never attempted, or abandoned on cancel.
        var outcomes = new Outcome?[items.Count];
        var next = -1;
        var finished = 0;

        async Task WorkAsync()
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var index = Interlocked.Increment(ref next);
                if (index >= items.Count)
                {
                    return;
                }

                var item = items[index];
                progress?.Report(new ExportProgress(Volatile.Read(ref finished), items.Count, item.DisplayName));

                if (await ExportOneAsync(item, existing, quality, cancellationToken).ConfigureAwait(false) is not { } outcome)
                {
                    return; // cancelled while in progress: left unwritten
                }

                outcomes[index] = outcome;
                Interlocked.Increment(ref finished);
            }
        }

        // Each worker runs on the pool, so even skipped files (no write at all) are checked off the UI thread.
        var workers = Math.Min(ExportParallelism.From(_preferences.Current.MaxParallelImages), items.Count);
        await Task.WhenAll(Enumerable.Range(0, workers).Select(_ => Task.Run(WorkAsync, CancellationToken.None))).ConfigureAwait(false);

        var failures = new List<ExportFailure>();
        var exported = 0;
        var skipped = 0;
        var notAttempted = 0;
        foreach (var outcome in outcomes)
        {
            switch (outcome)
            {
                case null:
                    notAttempted++;
                    break;
                case { Failure: { } failure }:
                    failures.Add(failure);
                    break;
                case { Skipped: true }:
                    skipped++;
                    break;
                default:
                    exported++;
                    break;
            }
        }

        var summary = new ExportSummary(items.Count, exported, skipped, failures, Cancelled: notAttempted > 0);
        progress?.Report(new ExportProgress(items.Count - summary.NotAttempted, items.Count, null));
        return summary;
    }

    /// <summary>Writes one item; null when cancelled while it was in progress.</summary>
    private async Task<Outcome?> ExportOneAsync(ExportItem item, ExistingFileAction existing, int quality, CancellationToken cancellationToken)
    {
        if (item.Problem is { } problem)
        {
            return new Outcome(Failure: new ExportFailure(item.DisplayName, problem));
        }

        if (existing == ExistingFileAction.Skip && File.Exists(item.DestinationPath))
        {
            return new Outcome(Skipped: true);
        }

        try
        {
            if (Path.GetDirectoryName(item.DestinationPath) is { } folder)
            {
                Directory.CreateDirectory(folder); // subfolders of a recursive export; safe when two images race
            }

            await _writer.WriteAsync(item.Source, item.DestinationPath, new ImageEncodeOptions(item.Format, quality), cancellationToken)
                .ConfigureAwait(false);
            return new Outcome();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex) when (ex is ImageLoadException or ImageEncodeException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new Outcome(Failure: new ExportFailure(item.DisplayName, ex.Message));
        }
    }

    /// <summary>How one item ended: written (the default), skipped as existing, or failed.</summary>
    private sealed record Outcome(bool Skipped = false, ExportFailure? Failure = null);
}
