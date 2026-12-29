using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>A choice in the Export dialog's format list; a null format keeps each source's own.</summary>
public sealed record ExportFormatOption(ImageFileFormat? Format, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Which page of the Export dialog is showing.</summary>
public enum ExportStage
{
    Options,
    Running,
    Finished,
}

/// <summary>
/// The Export All dialog (decision 28g): choose a folder, format and quality; confirm existing files
/// once; watch progress, with Cancel; read the summary. One instance per dialog.
/// </summary>
/// <remarks>
/// The dialog is modal, so the processor settings cannot change while an export is running and every
/// image goes through the same pipeline.
/// </remarks>
public sealed partial class ExportViewModel : ObservableObject, IClosableDialog
{
    private readonly IImageCatalog _catalog;
    private readonly ExportPreferences _preferences;
    private readonly IImageExporter _exporter;
    private readonly IFolderPicker _folderPicker;
    private readonly IChoiceDialog _choices;

    private CancellationTokenSource? _running;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private string _outputFolder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QualityApplies))]
    private ExportFormatOption _selectedFormat;

    [ObservableProperty]
    private int _quality;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOptions), nameof(IsRunning), nameof(IsFinished))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand), nameof(BrowseCommand))]
    private ExportStage _stage = ExportStage.Options;

    [ObservableProperty]
    private int _progressValue;

    [ObservableProperty]
    private int _progressMaximum = 1;

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private bool _isCancelling;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    public ExportViewModel(
        IImageCatalog catalog,
        ExportPreferences preferences,
        IImageExporter exporter,
        IFolderPicker folderPicker,
        IChoiceDialog choices)
    {
        _catalog = catalog;
        _preferences = preferences;
        _exporter = exporter;
        _folderPicker = folderPicker;
        _choices = choices;

        FormatOptions =
        [
            new ExportFormatOption(null, "Same as source"),
            .. ImageFileFormats.All.Select(f => new ExportFormatOption(f, ImageFileFormats.DisplayName(f))),
        ];

        var saved = preferences.Current;
        _outputFolder = saved.OutputFolder ?? string.Empty;
        _selectedFormat = FormatOptions.FirstOrDefault(o => o.Format == saved.Format) ?? FormatOptions[0];
        _quality = saved.Quality;

        var count = catalog.Images.Count;
        SourceDescription = $"{count} {(count == 1 ? "image" : "images")} from {catalog.Query?.RootPath}";
    }

    /// <inheritdoc/>
    public event EventHandler? CloseRequested;

    public IReadOnlyList<ExportFormatOption> FormatOptions { get; }

    /// <summary>"40 images from D:\flyers".</summary>
    public string SourceDescription { get; }

    /// <summary>Quality only means something for JPEG and WebP; "same as source" may include either.</summary>
    public bool QualityApplies => SelectedFormat.Format is not { } format || ImageFileFormats.UsesQuality(format);

    public bool HasError => ErrorMessage is not null;

    public bool IsOptions => Stage == ExportStage.Options;

    public bool IsRunning => Stage == ExportStage.Running;

    public bool IsFinished => Stage == ExportStage.Finished;

    /// <summary>The images that failed, each with its reason, for the summary page.</summary>
    public ObservableCollection<string> Failures { get; } = [];

    public bool HasFailures => Failures.Count > 0;

    /// <summary>The finished export, for tests.</summary>
    internal ExportSummary? Summary { get; private set; }

    [RelayCommand(CanExecute = nameof(CanEditOptions))]
    private async Task BrowseAsync()
    {
        var picked = await _folderPicker.PickFolderAsync(
            string.IsNullOrWhiteSpace(OutputFolder) ? null : OutputFolder.Trim(), "Choose a folder to export to");
        if (!string.IsNullOrWhiteSpace(picked))
        {
            OutputFolder = picked;
            ErrorMessage = null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        ErrorMessage = null;
        if (_catalog.Query is not { } query)
        {
            ErrorMessage = "There are no images to export.";
            return;
        }

        if (ExportPlanner.Plan(_catalog.Images, query, OutputFolder, SelectedFormat.Format, out var error) is not { } items)
        {
            ErrorMessage = error;
            return;
        }

        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(OutputFolder.Trim()));

        // A typed folder may not exist yet (decision 28g, amended 2026-11-29): offer to create it.
        if (!Directory.Exists(folder) && !await CreateFolderAsync(folder))
        {
            return; // back to the options
        }

        // Remembered as soon as they are used, so a cancelled export still keeps them.
        _preferences.Current = _preferences.Current with { OutputFolder = folder, Format = SelectedFormat.Format, Quality = Quality };

        var existing = ExistingFileAction.Overwrite;
        var existingCount = items.Count(i => i.Problem is null && File.Exists(i.DestinationPath));
        if (existingCount > 0)
        {
            if (await AskAboutExistingAsync(existingCount, items.Count, folder) is not { } answer)
            {
                return; // back to the options
            }

            existing = answer;
        }

        using var cts = new CancellationTokenSource();
        _running = cts;
        ProgressMaximum = items.Count;
        ProgressValue = 0;
        ProgressText = "Starting…";
        Stage = ExportStage.Running;

        try
        {
            // Progress<T> posts back to this (UI) context.
            var progress = new Progress<ExportProgress>(p =>
            {
                ProgressValue = p.Completed;
                if (p.Current is { } current && !IsCancelling)
                {
                    ProgressText = $"Exporting {p.Completed + 1} of {p.Total}: {current}";
                }
            });

            var summary = await _exporter.ExportAsync(items, existing, Quality, progress, cts.Token);
            ShowSummary(summary, folder);
        }
        finally
        {
            _running = null;
            IsCancelling = false;
        }
    }

    private bool CanEditOptions() => Stage == ExportStage.Options;

    private bool CanExport() => Stage == ExportStage.Options && !string.IsNullOrWhiteSpace(OutputFolder);

    /// <summary>Asks to create the missing <paramref name="folder"/>; false when declined or it failed.</summary>
    private async Task<bool> CreateFolderAsync(string folder)
    {
        const int yes = 0;
        const int no = 1;
        var choice = await _choices.ShowAsync(new ChoiceRequest(
            "Create folder?",
            $"The folder \"{folder}\" does not exist. Do you want to create it before exporting?",
            ["Yes", "No"],
            CancelIndex: no));
        if (choice != yes)
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(folder);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ErrorMessage = $"Could not create the folder: {ex.Message}";
            return false;
        }
    }

    private async Task<ExistingFileAction?> AskAboutExistingAsync(int existingCount, int total, string folder)
    {
        const int overwrite = 0;
        const int skip = 1;
        const int cancel = 2;
        var message = existingCount == total
            ? $"All {total} files already exist in {folder}."
            : $"{existingCount} of the {total} files already exist in {folder}.";
        var choice = await _choices.ShowAsync(new ChoiceRequest(
            "Files already exist",
            message,
            ["Overwrite all", "Skip existing", "Cancel"],
            CancelIndex: cancel));
        return choice switch
        {
            overwrite => ExistingFileAction.Overwrite,
            skip => ExistingFileAction.Skip,
            _ => null,
        };
    }

    private void ShowSummary(ExportSummary summary, string folder)
    {
        Summary = summary;

        var lines = new List<string>
        {
            summary.Cancelled
                ? $"Cancelled. Exported {summary.Exported} of {summary.Total} to {folder}."
                : $"Exported {summary.Exported} of {summary.Total} to {folder}.",
        };

        if (summary.SkippedExisting > 0)
        {
            lines.Add($"Skipped {summary.SkippedExisting} that already existed.");
        }

        if (summary.Cancelled && summary.NotAttempted > 0)
        {
            lines.Add($"{summary.NotAttempted} not exported.");
        }

        if (summary.Failures.Count > 0)
        {
            lines.Add($"{summary.Failures.Count} could not be exported:");
        }

        SummaryText = string.Join(Environment.NewLine, lines);
        Failures.Clear();
        foreach (var failure in summary.Failures)
        {
            Failures.Add($"{failure.DisplayName}: {failure.Message}");
        }

        OnPropertyChanged(nameof(HasFailures));

        Stage = ExportStage.Finished;
    }

    /// <summary>Closes the dialog from the options or summary page; stops the export while it runs.</summary>
    [RelayCommand]
    private void Cancel()
    {
        if (Stage == ExportStage.Running)
        {
            RequestCancel();
            return;
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>While exporting (Alt+F4, or the OS closing the window), stops the export first; the summary follows.</summary>
    public bool TryClose() => !RequestCancel();

    /// <summary>
    /// Asks a running export to stop after the image in progress. Returns false when nothing is running.
    /// </summary>
    public bool RequestCancel()
    {
        if (_running is not { } running)
        {
            return false;
        }

        if (!IsCancelling)
        {
            IsCancelling = true;
            ProgressText = "Cancelling…";
            running.Cancel();
        }

        return true;
    }
}
