using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// File → Save Image As… (decision 28f): writes the current image (the one shown in single view, or the selected thumbnail in the grid), fully processed, to a
/// file the user picks. Also owns the short-lived status message shown over the viewport.
/// </summary>
public sealed partial class SaveImageViewModel : ObservableObject, IStatusMessages, IDisposable
{
    /// <summary>How long a "Saved" message stays up. Errors stay until the next save.</summary>
    public static readonly TimeSpan SuccessMessageDuration = TimeSpan.FromSeconds(4);

    private readonly IViewportModeService _viewport;
    private readonly IProcessedImageWriter _writer;
    private readonly ISaveFilePicker _picker;
    private readonly IChoiceDialog _choices;
    private readonly ExportPreferences _preferences;
    private readonly TimeProvider _timeProvider;

    /// <summary>Bumped for every new message, so a stale auto-hide does not clear a newer one.</summary>
    private int _messageVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string? _statusMessage;

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    private bool _isSaving;

    public SaveImageViewModel(
        IViewportModeService viewport,
        IProcessedImageWriter writer,
        ISaveFilePicker picker,
        IChoiceDialog choices,
        ExportPreferences preferences,
        TimeProvider timeProvider)
    {
        _viewport = viewport;
        _writer = writer;
        _picker = picker;
        _choices = choices;
        _preferences = preferences;
        _timeProvider = timeProvider;
        _viewport.CurrentImageChanged += OnViewportChanged;
    }

    public bool HasStatus => StatusMessage is not null;

    /// <summary>
    /// The folder the next dialog opens in (decision 28f, amended 2026-11-29): where Save As last wrote,
    /// remembered across restarts; before the first save, the Export All folder; else the image's own
    /// folder. A remembered folder that has since gone is skipped.
    /// </summary>
    internal string? NextStartFolder(ImageReference source)
    {
        var saved = _preferences.Current;
        return new[] { saved.SaveFolder, saved.OutputFolder }.FirstOrDefault(Directory.Exists)
            ?? Path.GetDirectoryName(source.FullPath);
    }

    // AsyncRelayCommand disallows concurrent runs, so CanExecute is also false while a save is under way.
    [RelayCommand(CanExecute = nameof(CanSaveImageAs))]
    private async Task SaveImageAsAsync()
    {
        // Captured now: the user may move to another image while the dialog or the save is in progress.
        if (_viewport.CurrentImage is not { } source)
        {
            return;
        }

        // The export format when one is chosen, else the source's own (decision 28c/g). A source in its own
        // format keeps its name (".jpeg" stays ".jpeg"); a source we could not write falls back to PNG.
        var defaultFormat = _preferences.FormatFor(source.FullPath);
        var suggestedName = ImageFileFormats.TryFromPath(source.FullPath, out var sourceFormat) && sourceFormat == defaultFormat
            ? source.FileName
            : Path.GetFileNameWithoutExtension(source.FullPath) + ImageFileFormats.Extension(defaultFormat);

        if (await PickTargetAsync(new SaveFileRequest(suggestedName, NextStartFolder(source), defaultFormat)) is not { } target)
        {
            return;
        }

        var (destination, format) = (target.Path, target.Format);

        IsSaving = true;
        ShowMessage($"Saving {Path.GetFileName(destination)}…", isError: false, autoHide: false);
        try
        {
            await _writer.WriteAsync(source, destination, new ImageEncodeOptions(format, _preferences.Current.Quality));
            _preferences.Current = _preferences.Current with { SaveFolder = Path.GetDirectoryName(destination) };
            ShowMessage($"Saved {Path.GetFileName(destination)}", isError: false, autoHide: true);
        }
        catch (Exception ex) when (ex is ImageLoadException or ImageEncodeException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowError($"Could not save {Path.GetFileName(destination)}: {ex.Message}");
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>
    /// Asks where to save until the answer is a file that is free or that the user agrees to replace.
    /// Returns null when the user cancels the dialog, or after reporting an unusable answer.
    /// </summary>
    /// <remarks>
    /// The dialog's own overwrite prompt is off: it asks about the name the dialog returns, which is not
    /// always the name we save under (decision 28f). So the app always asks itself, about the final name.
    /// Answering "No" goes back to the dialog, as the native prompt does, opened on that final name, its
    /// folder and its type, so cancelling the dialog is still the only way to abandon the save.
    /// </remarks>
    private async Task<SaveTarget?> PickTargetAsync(SaveFileRequest request)
    {
        while (true)
        {
            var answer = await _picker.PickSaveFileAsync(request);
            if (answer is null || string.IsNullOrWhiteSpace(answer.Path))
            {
                return null;
            }

            if (SaveFileNameRules.Resolve(answer.Path, answer.SelectedFormat, request.SuggestedFileName, out var error) is not { } target)
            {
                ShowError(error!);
                return null;
            }

            if (!File.Exists(target.Path) || await ConfirmReplaceAsync(target.Path))
            {
                return target;
            }

            request = new SaveFileRequest(Path.GetFileName(target.Path), Path.GetDirectoryName(target.Path), target.Format);
        }
    }

    private async Task<bool> ConfirmReplaceAsync(string path)
    {
        const int replace = 0;
        const int no = 1;
        var choice = await _choices.ShowAsync(new ChoiceRequest(
            "Replace file?",
            $"{Path.GetFileName(path)} already exists in {Path.GetDirectoryName(path)}. Replace it?",
            ["Replace", "No"],
            CancelIndex: no));
        return choice == replace;
    }

    private bool CanSaveImageAs() => _viewport.CurrentImage is not null;

    [RelayCommand]
    private void DismissStatus()
    {
        _messageVersion++;
        StatusMessage = null;
        IsError = false;
    }

    public void ShowError(string message) => ShowMessage(message, isError: true, autoHide: false);

    private void ShowMessage(string message, bool isError, bool autoHide)
    {
        var version = ++_messageVersion;
        StatusMessage = message;
        IsError = isError;
        if (autoHide)
        {
            _ = HideAfterDelayAsync(version);
        }
    }

    private async Task HideAfterDelayAsync(int version)
    {
        // Resumes on the captured (UI) context, where the properties must be set.
        await Task.Delay(SuccessMessageDuration, _timeProvider);
        if (version == _messageVersion)
        {
            StatusMessage = null;
            IsError = false;
        }
    }

    private void OnViewportChanged(object? sender, EventArgs e) => SaveImageAsCommand.NotifyCanExecuteChanged();

    public void Dispose()
    {
        _viewport.CurrentImageChanged -= OnViewportChanged;
    }
}
