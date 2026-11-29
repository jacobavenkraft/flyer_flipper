using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>Decision 28g: one answer for existing files, failures that do not stop the batch, cancellation.</summary>
public class ImageExporterTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly RecordingWriter _writer = new();

    public void Dispose() => _temp.Dispose();

    private ExportItem Item(string name, string? problem = null)
        => new(new ImageReference(Path.Combine(_temp.Path, "src", name)), Path.Combine(_temp.Path, "out", name), ImageFileFormat.Png, name, problem);

    private Task<ExportSummary> ExportAsync(
        IReadOnlyList<ExportItem> items,
        ExistingFileAction existing = ExistingFileAction.Overwrite,
        IProgress<ExportProgress>? progress = null,
        CancellationToken ct = default)
        => new ImageExporter(_writer).ExportAsync(items, existing, 75, progress, ct);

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
        _writer.FailOn = "b.png";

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
        _writer.OnWrite = name =>
        {
            if (name == "b.png")
            {
                cts.Cancel(); // the user presses Cancel while b is being written
            }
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

    /// <summary><see cref="Progress{T}"/> posts asynchronously; this reports in place, so the order is exact.</summary>
    private sealed class SynchronousProgress(Action<ExportProgress> report) : IProgress<ExportProgress>
    {
        public void Report(ExportProgress value) => report(value);
    }

    private sealed class RecordingWriter : IProcessedImageWriter
    {
        public List<(string Destination, ImageEncodeOptions Options)> Written { get; } = [];

        public string? FailOn { get; set; }

        public Action<string>? OnWrite { get; set; }

        public Task WriteAsync(ImageReference source, string destinationPath, ImageEncodeOptions options, CancellationToken cancellationToken = default)
        {
            var name = Path.GetFileName(destinationPath);
            OnWrite?.Invoke(name);
            cancellationToken.ThrowIfCancellationRequested();
            if (name == FailOn)
            {
                throw new ImageLoadException($"Corrupt image '{name}'.");
            }

            Written.Add((destinationPath, options));
            return Task.CompletedTask;
        }
    }
}
