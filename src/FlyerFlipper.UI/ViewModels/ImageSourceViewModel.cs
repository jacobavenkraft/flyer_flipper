using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// The image-folder panel: the folder path, and the source options under it (decision 29) — subfolders,
/// formats and a name wildcard. Option changes apply at once by re-loading the loaded folder.
/// </summary>
public sealed partial class ImageSourceViewModel : ObservableObject
{
    private readonly IImageCatalog _catalog;
    private readonly IFolderPicker _folderPicker;

    private CancellationTokenSource? _loadCts;

    /// <summary>The options in force: what the last load used, and what the next one uses.</summary>
    private SourceSettings _applied = new SourceSettings().Normalized();

    /// <summary>Set while <see cref="ApplySettings"/> copies options into the controls, so nothing reloads.</summary>
    private bool _applying;

    [ObservableProperty]
    private string _folderPath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Supports JPG, PNG, BMP and WebP.";

    [ObservableProperty]
    private bool _hasError;

    /// <summary>Applies as soon as it is toggled.</summary>
    [ObservableProperty]
    private bool _includeSubfolders;

    /// <summary>The Names box text. Applies on Enter or when the box loses focus (<see cref="CommitOptionsCommand"/>).</summary>
    [ObservableProperty]
    private string _nameWildcard = ImageSourceQuery.DefaultNameWildcard;

    /// <summary>Whether the Formats drop-down is open. Closing it applies the checked formats.</summary>
    [ObservableProperty]
    private bool _isFormatsDropDownOpen;

    public ImageSourceViewModel(IImageCatalog catalog, IFolderPicker folderPicker)
    {
        _catalog = catalog;
        _folderPicker = folderPicker;

        FormatOptions = ImageFileFormats.All
            .Select(f => new SourceFormatOptionViewModel(f, SourceFormats.ShortName(f)) { IsChecked = true })
            .ToArray();
        foreach (var option in FormatOptions)
        {
            option.PropertyChanged += OnFormatOptionChanged;
        }
    }

    /// <summary>Raised when the options in force change, by the user or by <see cref="ApplySettings"/>.</summary>
    public event EventHandler? SettingsChanged;

    /// <summary>The checked list inside the Formats drop-down.</summary>
    public IReadOnlyList<SourceFormatOptionViewModel> FormatOptions { get; }

    /// <summary>The drop-down's closed text: the checked formats comma-separated, or "None".</summary>
    public string FormatsText => SourceFormats.DisplayText(CheckedFormats());

    /// <summary>The options in force.</summary>
    public SourceSettings Settings => _applied;

    /// <summary>
    /// Puts saved options into the controls without loading anything (startup, before the folder loads).
    /// </summary>
    public void ApplySettings(SourceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var normalized = settings.Normalized();

        _applying = true;
        try
        {
            IncludeSubfolders = normalized.IncludeSubfolders;
            NameWildcard = normalized.NameWildcard;
            foreach (var option in FormatOptions)
            {
                option.IsChecked = normalized.SelectedFormats.Contains(option.Format);
            }
        }
        finally
        {
            _applying = false;
        }

        if (normalized != _applied)
        {
            _applied = normalized;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Chooses a folder through the platform's picker, then loads it. Cancelling changes nothing —
    /// in particular it does not clear the path already in the box.
    /// </summary>
    [RelayCommand]
    private async Task BrowseAsync()
    {
        var picked = await _folderPicker.PickFolderAsync(NormalizePath(FolderPath));
        if (string.IsNullOrWhiteSpace(picked))
        {
            return;
        }

        FolderPath = picked;
        await LoadFolderAsync();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadFolderAsync()
    {
        var path = NormalizePath(FolderPath);
        if (path.Length == 0)
        {
            SetStatus("Enter a folder path.", isError: true);
            return;
        }

        // A Names edit not yet committed (no Enter, focus still in the box) counts for this load.
        TakeOptionsFromControls();
        await LoadAsync(path);
    }

    /// <summary>
    /// Takes the options from the controls and, if they changed and a folder is loaded, re-loads that folder
    /// (decision 29d) — the loaded one, not whatever has since been typed in the path box.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CommitOptionsAsync()
    {
        if (!TakeOptionsFromControls() || _catalog.Query is not { } loaded)
        {
            return;
        }

        await LoadAsync(loaded.RootPath);
    }

    partial void OnIncludeSubfoldersChanged(bool value) => CommitFromControl();

    partial void OnIsFormatsDropDownOpenChanged(bool value)
    {
        if (!value)
        {
            CommitFromControl();
        }
    }

    private void OnFormatOptionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SourceFormatOptionViewModel.IsChecked))
        {
            OnPropertyChanged(nameof(FormatsText));
        }
    }

    private void CommitFromControl()
    {
        if (!_applying)
        {
            _ = CommitOptionsAsync();
        }
    }

    /// <summary>Makes the controls' options the ones in force. Returns whether they differ from before.</summary>
    private bool TakeOptionsFromControls()
    {
        var options = new SourceSettings(IncludeSubfolders, CheckedFormats(), NameWildcard).Normalized();

        // Show "*" for a cleared box, and the trimmed text, so the box says what is applied.
        if (NameWildcard != options.NameWildcard)
        {
            _applying = true;
            try
            {
                NameWildcard = options.NameWildcard;
            }
            finally
            {
                _applying = false;
            }
        }

        if (options == _applied)
        {
            return false;
        }

        _applied = options;
        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private ImageFileFormat[] CheckedFormats()
        => FormatOptions.Where(o => o.IsChecked).Select(o => o.Format).ToArray();

    private async Task LoadAsync(string path)
    {
        _loadCts?.Cancel();
        using var cts = new CancellationTokenSource();
        _loadCts = cts;

        try
        {
            SetStatus("Loading…", isError: false);
            var options = _applied;
            await _catalog.LoadAsync(options.ToQuery(path), cts.Token);

            var count = _catalog.Images.Count;
            SetStatus(CountText(count, options), isError: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Superseded by a newer load; it owns the status message.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            SetStatus(ex.Message, isError: true);
        }
        finally
        {
            if (_loadCts == cts)
            {
                _loadCts = null;
            }
        }
    }

    private static string CountText(int count, SourceSettings options) => count switch
    {
        0 when options.SelectedFormats.Count == 0 => "No images: no formats are selected.",
        1 => "1 image",
        _ => $"{count} images",
    };

    /// <summary>Trims whitespace and the quotes Explorer's "Copy as path" adds.</summary>
    internal static string NormalizePath(string? path)
        => (path ?? string.Empty).Trim().Trim('"').Trim();

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        HasError = isError;
    }
}

/// <summary>One format in the Formats drop-down's checked list.</summary>
public sealed partial class SourceFormatOptionViewModel(ImageFileFormat format, string label) : ObservableObject
{
    [ObservableProperty]
    private bool _isChecked;

    public ImageFileFormat Format { get; } = format;

    public string Label { get; } = label;
}
