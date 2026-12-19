using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>Slice 14b: File → Export All Images… and its dialog (decision 28g).</summary>
public class ExportUiTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private string OutputFolder => _temp.Path;

    private static async Task<AppHarness> LoadedAsync(int imageCount = 3)
    {
        var app = new AppHarness();
        await app.LoadFolderAsync(imageCount);
        return app;
    }

    private static ExportViewModel Dialog(AppHarness app, IImageExporter? exporter = null)
        => new(app.Catalog, app.Export, exporter ?? new ImageExporter(app.Writer, app.Export), app.FolderPicker, app.Choices);

    private string Output(int index) => Path.Combine(OutputFolder, $"image{index:D2}.png");

    private static async Task ExportAsync(ExportViewModel dialog)
    {
        await dialog.ExportCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task FileMenu_OffersExportAll_OnlyOnceImagesAreLoaded()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        var file = window.GetLogicalDescendants().OfType<MenuItem>().Single(m => (m.Header as string) == "_File");
        var item = file.Items.OfType<MenuItem>().Single(m => (m.Header as string) == "_Export All Images…");
        Assert.Equal("Ctrl+Shift+E", item.InputGesture?.ToString());

        // Opened first: items in a closed menu do not re-read CanExecute (see SaveImageUiTests).
        file.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.False(item.IsEffectivelyEnabled);
        file.Close();

        await app.LoadFolderAsync(2);
        file.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.True(item.IsEffectivelyEnabled);
        file.Close();

        // In the grid as well as in single view, unlike Save As.
        window.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.Control | RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, app.ExportDialog.Calls);
    }

    [AvaloniaFact]
    public async Task TheDialog_StartsFromTheSavedChoices()
    {
        using var app = await LoadedAsync();
        app.Export.Current = new ExportSettings { OutputFolder = OutputFolder, Format = ImageFileFormat.Bmp, Quality = 70 };

        var dialog = Dialog(app);

        Assert.Equal(OutputFolder, dialog.OutputFolder);
        Assert.Equal(ImageFileFormat.Bmp, dialog.SelectedFormat.Format);
        Assert.Equal(70, dialog.Quality);
        Assert.Equal($"3 images from {AppHarness.Folder}", dialog.SourceDescription);
        Assert.Equal(["Same as source", "JPEG image", "PNG image", "BMP image", "WebP image"], dialog.FormatOptions.Select(o => o.Label));
    }

    [AvaloniaFact]
    public async Task Quality_AppliesOnlyToFormatsThatUseIt()
    {
        using var app = await LoadedAsync();
        var dialog = Dialog(app);

        Assert.True(dialog.QualityApplies); // same as source: the folder may hold JPEGs
        dialog.SelectedFormat = dialog.FormatOptions.Single(o => o.Format == ImageFileFormat.Png);
        Assert.False(dialog.QualityApplies);
        dialog.SelectedFormat = dialog.FormatOptions.Single(o => o.Format == ImageFileFormat.Webp);
        Assert.True(dialog.QualityApplies);
    }

    [AvaloniaFact]
    public async Task Browse_FillsInTheFolder_AndCancellingLeavesIt()
    {
        using var app = await LoadedAsync();
        var dialog = Dialog(app);

        app.FolderPicker.NextPickedFolder = OutputFolder;
        await dialog.BrowseCommand.ExecuteAsync(null);
        Assert.Equal(OutputFolder, dialog.OutputFolder);

        app.FolderPicker.NextPickedFolder = null;
        await dialog.BrowseCommand.ExecuteAsync(null);
        Assert.Equal(OutputFolder, dialog.OutputFolder);
        Assert.Equal(OutputFolder, app.FolderPicker.LastStartIn);
    }

    [AvaloniaFact]
    public async Task Export_WritesEveryImage_ShowsTheSummary_AndRemembersTheChoices()
    {
        using var app = await LoadedAsync();
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;
        dialog.Quality = 55;

        await ExportAsync(dialog);

        Assert.All(Enumerable.Range(0, 3), i => Assert.True(File.Exists(Output(i))));
        Assert.True(dialog.IsFinished);
        Assert.Equal($"Exported 3 of 3 to {OutputFolder}.", dialog.SummaryText);
        Assert.False(dialog.HasFailures);
        Assert.Equal(new ExportSettings { OutputFolder = OutputFolder, Format = null, Quality = 55 }, app.Export.Current);
        Assert.Empty(app.Choices.Requests); // nothing existed, so nothing to ask
    }

    [AvaloniaFact]
    public async Task AFormatOverride_ChangesTheExtensions()
    {
        using var app = await LoadedAsync(1);
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;
        dialog.SelectedFormat = dialog.FormatOptions.Single(o => o.Format == ImageFileFormat.Jpeg);

        await ExportAsync(dialog);

        Assert.True(File.Exists(Path.Combine(OutputFolder, "image00.jpg")));
    }

    [AvaloniaFact]
    public async Task TheImageFolder_IsRefused_AndNothingIsAsked()
    {
        using var app = await LoadedAsync();
        var dialog = Dialog(app);
        dialog.OutputFolder = AppHarness.Folder;

        await ExportAsync(dialog);

        Assert.True(dialog.IsOptions);
        Assert.StartsWith("That is the image folder.", dialog.ErrorMessage);
        Assert.Empty(app.Choices.Requests);
    }

    [AvaloniaFact]
    public async Task ExistingFiles_AreAskedAboutOnce_AndSkipLeavesThem()
    {
        using var app = await LoadedAsync();
        File.WriteAllBytes(Output(1), [1, 2, 3]);
        app.Choices.NextAnswer = "Skip existing";
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;

        await ExportAsync(dialog);

        var request = Assert.Single(app.Choices.Requests);
        Assert.Equal(["Overwrite all", "Skip existing", "Cancel"], request.Choices);
        Assert.Equal($"1 of the 3 files already exist in {OutputFolder}.", request.Message);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(Output(1)));
        Assert.Contains("Skipped 1 that already existed.", dialog.SummaryText);
    }

    [AvaloniaFact]
    public async Task ExistingFiles_OverwriteAll_ReplacesThem()
    {
        using var app = await LoadedAsync();
        File.WriteAllBytes(Output(1), [1, 2, 3]);
        app.Choices.NextAnswer = "Overwrite all";
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;

        await ExportAsync(dialog);

        Assert.NotEqual([1, 2, 3], File.ReadAllBytes(Output(1)));
        Assert.Equal($"Exported 3 of 3 to {OutputFolder}.", dialog.SummaryText);
    }

    [AvaloniaFact]
    public async Task ExistingFiles_Cancel_GoesBackToTheOptions_WritingNothing()
    {
        using var app = await LoadedAsync();
        File.WriteAllBytes(Output(1), [1, 2, 3]);
        app.Choices.NextAnswer = "Cancel";
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;

        await ExportAsync(dialog);

        Assert.True(dialog.IsOptions);
        Assert.False(File.Exists(Output(0)));
        Assert.True(dialog.ExportCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task AMissingFolder_YesCreatesIt_AndExports()
    {
        using var app = await LoadedAsync();
        app.Choices.NextAnswer = "Yes";
        var folder = Path.Combine(OutputFolder, "new", "exports");
        var dialog = Dialog(app);
        dialog.OutputFolder = folder;

        await ExportAsync(dialog);

        var request = Assert.Single(app.Choices.Requests);
        Assert.Equal("Create folder?", request.Title);
        Assert.Equal($"The folder \"{folder}\" does not exist. Do you want to create it before exporting?", request.Message);
        Assert.Equal(["Yes", "No"], request.Choices);
        Assert.True(File.Exists(Path.Combine(folder, "image00.png")));
        Assert.True(dialog.IsFinished);
        Assert.Equal(folder, app.Export.Current.OutputFolder);
    }

    [AvaloniaFact]
    public async Task AMissingFolder_NoGoesBackToTheOptions_CreatingNothing()
    {
        using var app = await LoadedAsync();
        app.Choices.NextAnswer = "No";
        var folder = Path.Combine(OutputFolder, "new");
        var dialog = Dialog(app);
        dialog.OutputFolder = folder;

        await ExportAsync(dialog);

        Assert.True(dialog.IsOptions);
        Assert.False(Directory.Exists(folder));
        Assert.Null(app.Export.Current.OutputFolder); // not remembered: nothing was exported there
        Assert.True(dialog.ExportCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task AFailingImage_IsListed_AndTheOthersAreExported()
    {
        using var app = await LoadedAsync();
        app.Loader.Failing[Path.Combine(AppHarness.Folder, "image01.png")] = true;
        var dialog = Dialog(app);
        dialog.OutputFolder = OutputFolder;

        await ExportAsync(dialog);

        Assert.True(File.Exists(Output(0)));
        Assert.True(File.Exists(Output(2)));
        Assert.Equal($"Exported 2 of 3 to {OutputFolder}.{Environment.NewLine}1 could not be exported:", dialog.SummaryText);
        Assert.Equal(["image01.png: Corrupt image 'image01.png'."], dialog.Failures);
        Assert.True(dialog.HasFailures);
    }

    [AvaloniaFact]
    public async Task WhileRunning_CancelStopsTheExport_AndTheSummarySaysSo()
    {
        using var app = await LoadedAsync();
        var exporter = new BlockingExporter();
        var dialog = Dialog(app, exporter);
        dialog.OutputFolder = OutputFolder;

        var running = dialog.ExportCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(dialog.IsRunning);
        Assert.False(dialog.BrowseCommand.CanExecute(null));

        var closeRequests = 0;
        dialog.CloseRequested += (_, _) => closeRequests++;
        dialog.CancelCommand.Execute(null);

        Assert.True(exporter.Token.IsCancellationRequested);
        Assert.True(dialog.IsCancelling);
        Assert.Equal("Cancelling…", dialog.ProgressText);
        Assert.Equal(0, closeRequests); // cancelling the export does not close the dialog

        exporter.Finish(new ExportSummary(3, 1, 0, [], Cancelled: true));
        await running;

        Assert.True(dialog.IsFinished);
        Assert.Equal($"Cancelled. Exported 1 of 3 to {OutputFolder}.{Environment.NewLine}2 not exported.", dialog.SummaryText);
    }

    [AvaloniaFact]
    public async Task Cancel_OnTheOptionsOrSummaryPage_ClosesTheDialog()
    {
        using var app = await LoadedAsync();
        var dialog = Dialog(app);
        var closeRequests = 0;
        dialog.CloseRequested += (_, _) => closeRequests++;

        dialog.CancelCommand.Execute(null);

        Assert.Equal(1, closeRequests);
        Assert.False(dialog.RequestCancel()); // nothing running
    }

    [AvaloniaFact]
    public async Task TheWindow_ShowsTheOptions_AndEscapeClosesIt()
    {
        using var app = await LoadedAsync();
        var owner = app.ShowWindow();
        var window = new ExportDialogWindow(Dialog(app));
        var closed = window.ShowDialog(owner);
        Dispatcher.UIThread.RunJobs();

        Assert.True(window.FindControl<StackPanel>("OptionsPage")!.IsVisible);
        Assert.False(window.FindControl<StackPanel>("ProgressPage")!.IsVisible);
        Assert.False(window.FindControl<StackPanel>("SummaryPage")!.IsVisible);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        await closed;
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task TheWindow_RefusesToCloseWhileExporting_AndCancelsInstead()
    {
        using var app = await LoadedAsync();
        var owner = app.ShowWindow();
        var exporter = new BlockingExporter();
        var dialog = Dialog(app, exporter);
        dialog.OutputFolder = OutputFolder;
        var window = new ExportDialogWindow(dialog);
        _ = window.ShowDialog(owner);
        Dispatcher.UIThread.RunJobs();

        var running = dialog.ExportCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.FindControl<StackPanel>("ProgressPage")!.IsVisible);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.True(window.IsVisible);
        Assert.True(exporter.Token.IsCancellationRequested);

        exporter.Finish(new ExportSummary(3, 0, 0, [], Cancelled: true));
        await running;
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.FindControl<StackPanel>("SummaryPage")!.IsVisible);

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task SaveAs_SuggestsTheExportFormat()
    {
        using var app = await LoadedAsync(1);
        app.Viewport.ShowSingle(0);
        app.Export.Current = new ExportSettings { Format = ImageFileFormat.Webp, Quality = 40 };
        app.SaveFilePicker.NextPath = null; // cancel: only the request matters here

        await app.SaveImage.SaveImageAsCommand.ExecuteAsync(null);

        Assert.Equal("image00.webp", app.SaveFilePicker.LastRequest!.SuggestedFileName);
        Assert.Equal(ImageFileFormat.Webp, app.SaveFilePicker.LastRequest.DefaultFormat);
    }

    /// <summary>An export that runs until the test finishes it, so the running state can be inspected.</summary>
    private sealed class BlockingExporter : IImageExporter
    {
        private readonly TaskCompletionSource<ExportSummary> _result = new();

        public CancellationToken Token { get; private set; }

        public void Finish(ExportSummary summary) => _result.SetResult(summary);

        public Task<ExportSummary> ExportAsync(
            IReadOnlyList<ExportItem> items,
            ExistingFileAction existing,
            int quality,
            IProgress<ExportProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Token = cancellationToken;
            return _result.Task;
        }
    }
}
