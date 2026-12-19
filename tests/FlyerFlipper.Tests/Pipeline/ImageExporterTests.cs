using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>
/// Decision 28g: one answer for existing files, failures that do not stop the batch, cancellation. Decision 33:
/// several images at once. Tests that check order run one image at a time; the parallel ones say how many.
/// </summary>
public class ImageExporterTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly TempDirectory _temp = new();
    private readonly RecordingWriter _writer = new();

    public void Dispose() => _temp.Dispose();

    private ExportItem Item(string name, string? problem = null)
        => new(new ImageReference(Path.Combine(_temp.Path, "src", name)), Path.Combine(_temp.Path, "out", name), ImageFileFormat.Png, name, problem);

    private ExportItem[] Items(params string[] names) => [.. names.Select(n => Item(n))];

    private Task<ExportSummary> ExportAsync(
        IReadOnlyList<ExportItem> items,
        ExistingFileAction existing = ExistingFileAction.Overwrite,
        IProgress<ExportProgress>? progress = null,
        CancellationToken ct = default,
        int parallel = 1)
    {
        var preferences = new ExportPreferences { Current = new ExportSettings { MaxParallelImages = parallel } };
        return new ImageExporter(_writer, preferences).ExportAsync(items, existing, 75, progress, ct);
    }

    [Fact]
    public async Task WritesEveryItem_InOrder_WithItsFormatAndTheQuality()
    {
        var summary = await ExportAsync([Item("a.png"), Item("b.png")]);

        Assert.Equal(["a.png", "b.png"], _writer.Written.Select(w => Path.GetFileName(w.Destination)));
        Assert.All(_writer.Written, w => Assert.Equal(new ImageEncodeOptions(ImageFileFormat.Png, 75), w.Options));
        Assert.Equal((2, 2, 0, false), (summary.Total, summary.Exported, summary.SkippedExisting, summary.Cancelled));
        Assert.Empty(summary.Failures);
    }

    [Fact]
    public async Task CreatesSubfolders()
    {
        var item = Item(Path.Combine("2024", "a.png"));

        await ExportAsync([item]);

        Assert.True(Directory.Exists(Path.GetDirectoryName(item.DestinationPath)));
    }

    [Fact]
    public async Task SkipExisting_LeavesThoseFilesAlone()
    {
        _temp.CreateFile(Path.Combine("out", "a.png"));

        var summary = await ExportAsync([Item("a.png"), Item("b.png")], ExistingFileAction.Skip);

        Assert.Equal(["b.png"], _writer.Written.Select(w => Path.GetFileName(w.Destination)));
        Assert.Equal((1, 1), (summary.Exported, summary.SkippedExisting));
    }

    [Fact]
    public async Task OverwriteAll_WritesOverThem()
    {
        _temp.CreateFile(Path.Combine("out", "a.png"));

        var summary = await ExportAsync([Item("a.png")], ExistingFileAction.Overwrite);

        Assert.Equal((1, 0), (summary.Exported, summary.SkippedExisting));
    }

    [Fact]
    public async Task AFailingImage_IsRecorded_AndTheRestCarryOn()
    {
        _writer.FailOn = ["b.png"];

        var summary = await ExportAsync([Item("a.png"), Item("b.png"), Item("c.png")]);

        Assert.Equal(2, summary.Exported);
        Assert.Equal([new ExportFailure("b.png", "Corrupt image 'b.png'.")], summary.Failures);
        Assert.False(summary.Cancelled);
    }

    [Fact]
    public async Task AnItemWithAProblem_IsAFailure_AndIsNotWritten()
    {
        var summary = await ExportAsync([Item("a.png", problem: "Clash.")]);

        Assert.Empty(_writer.Written);
        Assert.Equal([new ExportFailure("a.png", "Clash.")], summary.Failures);
    }

    [Fact]
    public async Task Cancelling_StopsAfterTheImageInProgress_AndReportsIt()
    {
        using var cts = new CancellationTokenSource();
        _writer.During = (name, _) =>
        {
            if (name == "b.png")
            {
                cts.Cancel(); // the user presses Cancel while b is being written
            }

            return Task.CompletedTask;
        };

        var summary = await ExportAsync([Item("a.png"), Item("b.png"), Item("c.png")], ct: cts.Token);

        Assert.True(summary.Cancelled);
        Assert.Equal(1, summary.Exported); // b was abandoned unwritten, c never started
        Assert.Equal(2, summary.NotAttempted);
        Assert.Empty(summary.Failures);
    }

    [Fact]
    public async Task ReportsProgress_BeforeEachImage_AndOnceAtTheEnd()
    {
        var reports = new List<ExportProgress>();

        await ExportAsync([Item("a.png"), Item("b.png")], progress: new SynchronousProgress(reports.Add));

        Assert.Equal([new ExportProgress(0, 2, "a.png"), new ExportProgress(1, 2, "b.png"), new ExportProgress(2, 2, null)], reports);
    }

    // ---- Several at once (decision 33) -------------------------------------------------------------

    [Fact]
    public async Task WorksOnTheSetNumberOfImagesAtOnce_AndNoMore()
    {
        var active = 0;
        var peak = 0;
        var threeStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _writer.During = async (_, _) =>
        {
            var now = Interlocked.Increment(ref active);
            InterlockedMax(ref peak, now);
            if (now == 3)
            {
                threeStarted.TrySetResult();
            }

            await threeStarted.Task.WaitAsync(Patience); // nobody finishes until three are in flight together
            await Task.Delay(10);
            Interlocked.Decrement(ref active);
        };

        var summary = await ExportAsync(Items("a", "b", "c", "d", "e", "f", "g"), parallel: 3);

        Assert.Equal(3, peak);
        Assert.Equal(7, summary.Exported);
        Assert.Equal(["a", "b", "c", "d", "e", "f", "g"], _writer.Written.Select(w => Path.GetFileName(w.Destination)).Order());
    }

    [Fact]
    public async Task Failures_AreListedInTheFoldersOrder_NotTheOrderTheyFinished()
    {
        _writer.FailOn = ["a", "c"];
        var cFailed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _writer.During = async (name, _) =>
        {
            if (name == "a")
            {
                await cFailed.Task.WaitAsync(Patience); // a fails only after c has
            }
        };
        _writer.After = name =>
        {
            if (name == "c")
            {
                cFailed.TrySetResult();
            }
        };

        var summary = await ExportAsync(Items("a", "b", "c"), parallel: 3);

        Assert.Equal(["a", "c"], summary.Failures.Select(f => f.DisplayName));
        Assert.Equal(1, summary.Exported);
    }

    [Fact]
    public async Task Cancelling_AbandonsEveryImageInProgress_AndStartsNoMore()
    {
        using var cts = new CancellationTokenSource();
        var started = 0;
        _writer.During = async (_, ct) =>
        {
            if (Interlocked.Increment(ref started) == 2)
            {
                cts.Cancel(); // both workers are mid-image
            }

            await Task.Delay(Timeout.Infinite, ct);
        };

        var summary = await ExportAsync(Items("a", "b", "c", "d"), ct: cts.Token, parallel: 2);

        Assert.True(summary.Cancelled);
        Assert.Equal((0, 4), (summary.Exported, summary.NotAttempted));
        Assert.Empty(_writer.Written);
        Assert.Equal(2, started);
    }

    [Fact]
    public async Task ProgressNamesEachImageAsItStarts_AndEndsWithTheTotal()
    {
        var reports = new List<ExportProgress>();

        await ExportAsync(Items("a", "b", "c", "d"), progress: new SynchronousProgress(r => { lock (reports) { reports.Add(r); } }), parallel: 3);

        Assert.Equal(["a", "b", "c", "d"], reports.Where(r => r.Current is not null).Select(r => r.Current!).Order());
        Assert.Equal(new ExportProgress(4, 4, null), reports[^1]);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        var seen = Volatile.Read(ref target);
        while (value > seen && Interlocked.CompareExchange(ref target, value, seen) is var previous && previous != seen)
        {
            seen = previous;
        }
    }

    /// <summary><see cref="Progress{T}"/> posts asynchronously; this reports in place, so the order is exact.</summary>
    private sealed class SynchronousProgress(Action<ExportProgress> report) : IProgress<ExportProgress>
    {
        public void Report(ExportProgress value) => report(value);
    }

    private sealed class RecordingWriter : IProcessedImageWriter
    {
        private readonly List<(string Destination, ImageEncodeOptions Options)> _written = [];

        public IReadOnlyList<(string Destination, ImageEncodeOptions Options)> Written
        {
            get
            {
                lock (_written)
                {
                    return [.. _written];
                }
            }
        }

        /// <summary>File names (with extension where the test's items have one) that fail to load.</summary>
        public string[] FailOn { get; set; } = [];

        /// <summary>Runs as the image is being written; it may wait, and may observe cancellation.</summary>
        public Func<string, CancellationToken, Task>? During { get; set; }

        /// <summary>Runs once the image has been written or has failed.</summary>
        public Action<string>? After { get; set; }

        public async Task WriteAsync(ImageReference source, string destinationPath, ImageEncodeOptions options, CancellationToken cancellationToken = default)
        {
            var name = Path.GetFileName(destinationPath);
            try
            {
                if (During is { } during)
                {
                    await during(name, cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (FailOn.Contains(name))
                {
                    throw new ImageLoadException($"Corrupt image '{name}'.");
                }

                lock (_written)
                {
                    _written.Add((destinationPath, options));
                }
            }
            finally
            {
                After?.Invoke(name);
            }
        }
    }
}
