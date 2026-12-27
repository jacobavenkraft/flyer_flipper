using System.ComponentModel;
using System.Diagnostics;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Store;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Settings;

/// <summary>
/// Restores saved settings at startup and saves them shortly after anything changes (PLAN.md decision 16).
/// Lives on the UI thread. Startup is two-phase: <see cref="LoadAndApplyStartupState"/> before the window is
/// shown, then <see cref="RestoreImagesAsync"/> once it is open.
/// </summary>
public sealed class SettingsCoordinator : IDisposable
{
    /// <summary>How long after the last change the settings are written.</summary>
    public static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly ISettingsStore _store;
    private readonly IImageCatalog _catalog;
    private readonly ILayoutModeService _layout;
    private readonly IViewportModeService _viewport;
    private readonly PipelineSteps _steps;
    private readonly PipelinePresets _presets;
    private readonly ImageSourceViewModel _imageSource;
    private readonly PipelineListViewModel _pipelineList;
    private readonly IWindowPlacementSource _windowPlacement;
    private readonly ExportPreferences _export;
    private readonly ControlsPanelSizes _panelSizes;
    private readonly ThemePreference _theme;
    private readonly TimeProvider _timeProvider;

    private AppSettings _loaded = new();
    private bool _started;
    private bool _restoring = true;
    private bool _dirty;
    private CancellationTokenSource? _pendingSave;

    public SettingsCoordinator(
        ISettingsStore store,
        IImageCatalog catalog,
        ILayoutModeService layout,
        IViewportModeService viewport,
        PipelineSteps steps,
        PipelinePresets presets,
        ImageSourceViewModel imageSource,
        PipelineListViewModel pipelineList,
        IWindowPlacementSource windowPlacement,
        ExportPreferences export,
        ControlsPanelSizes panelSizes,
        ThemePreference theme,
        TimeProvider timeProvider)
    {
        _store = store;
        _catalog = catalog;
        _layout = layout;
        _viewport = viewport;
        _steps = steps;
        _presets = presets;
        _imageSource = imageSource;
        _pipelineList = pipelineList;
        _windowPlacement = windowPlacement;
        _export = export;
        _panelSizes = panelSizes;
        _theme = theme;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Phase 1 (before the window is shown): loads the settings file and applies everything that doesn't need
    /// images — layout, scaling mode, the pipeline, the selected step — then starts watching for changes.
    /// Returns the loaded settings so the caller can restore the window placement.
    /// </summary>
    public AppSettings LoadAndApplyStartupState()
    {
        if (_started)
        {
            throw new InvalidOperationException("Startup state was already applied.");
        }

        _started = true;
        _loaded = _store.Load();

        if (Enum.IsDefined(_loaded.Orientation))
        {
            _layout.SetOrientation(_loaded.Orientation);
        }

        if (Enum.IsDefined(_loaded.ScaleMode))
        {
            _viewport.SetScaleMode(_loaded.ScaleMode);
        }

        _theme.Set(_loaded.Theme); // a damaged value means System

        // Each step gets its own options; the coordinator never interprets them. A file written before
        // version 2 has no step list, only one entry per processor (decision 32h).
        if (_loaded.Pipeline is { } pipeline)
        {
            _steps.Load(pipeline);
        }
        else
        {
            _steps.LoadLegacy(_loaded.Processors);
        }

        // After the steps, so the edited mark compares the restored steps with the preset's file.
        _presets.Restore(_loaded.Preset);

        _export.Current = _loaded.Export ?? new ExportSettings();
        _imageSource.ApplySettings(_loaded.Source ?? new SourceSettings());
        _panelSizes.Set(LayoutOrientation.Vertical, _loaded.ControlsPanel?.Vertical ?? double.NaN);
        _panelSizes.Set(LayoutOrientation.Horizontal, _loaded.ControlsPanel?.Horizontal ?? double.NaN);

        if (_loaded.ActiveStepId is { } stepId)
        {
            _pipelineList.SelectStep(stepId);
        }
        else if (_loaded.ActiveProcessorTab is { } tab)
        {
            _pipelineList.SelectByName(tab);
        }

        Subscribe();
        return _loaded;
    }

    /// <summary>
    /// Phase 2 (window open): reloads the last folder, reselects the viewed image by file name (first image if it
    /// is gone), and returns to single view if that's where the user left off. Saving resumes afterwards.
    /// </summary>
    public async Task RestoreImagesAsync()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_loaded.LastFolder))
            {
                _imageSource.FolderPath = _loaded.LastFolder;

                // A missing folder shows the usual error in the folder panel and leaves the grid empty.
                await _imageSource.LoadFolderCommand.ExecuteAsync(null);

                if (_catalog.Query is not null && _catalog.Images.Count > 0)
                {
                    _viewport.Select(IndexOfImage(_loaded.ViewedImagePath, _loaded.ViewedImageFileName) ?? 0);
                    if (_loaded.ViewportMode == ViewportMode.Single)
                    {
                        _viewport.ShowSingle();
                    }
                }
            }
        }
        finally
        {
            _restoring = false;
            if (_dirty)
            {
                ScheduleSave();
            }
        }
    }

    /// <summary>Writes any pending changes immediately (call on exit).</summary>
    public void Flush()
    {
        _pendingSave?.Cancel();
        _pendingSave = null;
        if (_dirty)
        {
            SaveNow();
        }
    }

    /// <summary>The settings as they would be saved right now.</summary>
    public AppSettings Capture()
    {
        // Until a folder has loaded this session (e.g. the saved one is missing), keep the saved image state
        // so it can still be restored once the folder is back.
        var noFolderLoaded = _catalog.Query is null;

        return new AppSettings
        {
            LastFolder = _catalog.Query?.RootPath ?? _loaded.LastFolder,
            Orientation = _layout.Orientation,
            ViewportMode = noFolderLoaded ? _loaded.ViewportMode : _viewport.Mode,
            ViewedImagePath = noFolderLoaded
                ? _loaded.ViewedImagePath ?? _loaded.ViewedImageFileName
                : _viewport.CurrentImage?.DisplayName,
            ScaleMode = _viewport.ScaleMode,
            Theme = _theme.Theme,
            ActiveStepId = _pipelineList.SelectedStepId,
            Window = _windowPlacement.Current ?? _loaded.Window,
            ControlsPanel = PanelSizesToSave(),
            // The parallel count is always written with the value in effect, so it is there to find (decision 33a).
            Export = _export.Current with { MaxParallelImages = ExportParallelism.From(_export.Current.MaxParallelImages) },
            Source = _imageSource.Settings,
            Pipeline = _steps.Capture(),
            Preset = _presets.CurrentName,
            Thumbnails = ThumbnailsInEffect(),
        };
    }

    /// <summary>
    /// The controls panel's dragged sizes (Slice 21), rounded to whole pixels; null while both are at their minimum,
    /// so the section is only in the file once the panel has been resized.
    /// </summary>
    private ControlsPanelSettings? PanelSizesToSave()
    {
        static double? Saved(double size) => double.IsNaN(size) ? null : Math.Round(size);

        var vertical = Saved(_panelSizes.Vertical);
        var horizontal = Saved(_panelSizes.Horizontal);
        return vertical is null && horizontal is null ? null : new ControlsPanelSettings { Vertical = vertical, Horizontal = horizontal };
    }

    /// <summary>
    /// The thumbnail settings in effect (the file's, or the defaults), always written so the section is there to find
    /// when editing the file by hand. It has no option in the app, so it only changes when the file does.
    /// </summary>
    private ThumbnailSettings ThumbnailsInEffect()
        => new() { CacheMegabytes = (int)(ImageStoreOptions.From(_loaded.Thumbnails).ThumbnailCacheBytes / (1024 * 1024)) };

    /// <summary>
    /// The saved image's index: found by its path relative to the folder (decision 29g), or, for a file written
    /// before Slice 15, by its file name.
    /// </summary>
    private int? IndexOfImage(string? relativePath, string? legacyFileName)
    {
        if (relativePath is not null)
        {
            return IndexWhere(image => string.Equals(image.DisplayName, relativePath, StringComparison.OrdinalIgnoreCase));
        }

        return legacyFileName is null
            ? null
            : IndexWhere(image => string.Equals(image.FileName, legacyFileName, StringComparison.OrdinalIgnoreCase));
    }

    private int? IndexWhere(Func<ImageReference, bool> match)
    {
        for (var i = 0; i < _catalog.Images.Count; i++)
        {
            if (match(_catalog.Images[i]))
            {
                return i;
            }
        }

        return null;
    }

    private void Subscribe()
    {
        _catalog.ImagesChanged += OnChanged;
        _layout.OrientationChanged += OnOrientationChanged;
        _viewport.ModeChanged += OnViewportModeChanged;
        _viewport.CurrentImageChanged += OnChanged;
        _viewport.ScaleModeChanged += OnScaleModeChanged;
        _windowPlacement.Changed += OnChanged;
        _export.Changed += OnChanged;
        _panelSizes.Changed += OnChanged;
        _theme.Changed += OnChanged;
        _imageSource.SettingsChanged += OnChanged;
        _pipelineList.PropertyChanged += OnPipelineListPropertyChanged;
        _steps.Changed += OnChanged;
        _presets.CurrentChanged += OnChanged;
    }

    private void OnChanged(object? sender, EventArgs e) => ScheduleSave();

    private void OnOrientationChanged(object? sender, LayoutOrientation e) => ScheduleSave();

    private void OnViewportModeChanged(object? sender, ViewportMode e) => ScheduleSave();

    private void OnScaleModeChanged(object? sender, ViewportScaleMode e) => ScheduleSave();

    private void OnPipelineListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PipelineListViewModel.SelectedStepId))
        {
            ScheduleSave();
        }
    }

    /// <summary>Debounces saves: each change restarts the <see cref="SaveDelay"/> countdown.</summary>
    private void ScheduleSave()
    {
        _dirty = true;
        if (_restoring)
        {
            return; // restore's own changes; saved once restore completes
        }

        _pendingSave?.Cancel();
        var cts = new CancellationTokenSource();
        _pendingSave = cts;
        _ = SaveAfterDelayAsync(cts);
    }

    private async Task SaveAfterDelayAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(SaveDelay, _timeProvider, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            cts.Dispose();
        }

        if (_pendingSave == cts)
        {
            _pendingSave = null;
            SaveNow();
        }
    }

    private void SaveNow()
    {
        _dirty = false;
        try
        {
            _store.Save(Capture());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not fatal: the next change (or exit) tries again.
            _dirty = true;
            Trace.WriteLine($"Saving settings failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _pendingSave?.Cancel();
        if (!_started)
        {
            return;
        }

        _catalog.ImagesChanged -= OnChanged;
        _layout.OrientationChanged -= OnOrientationChanged;
        _viewport.ModeChanged -= OnViewportModeChanged;
        _viewport.CurrentImageChanged -= OnChanged;
        _viewport.ScaleModeChanged -= OnScaleModeChanged;
        _windowPlacement.Changed -= OnChanged;
        _export.Changed -= OnChanged;
        _panelSizes.Changed -= OnChanged;
        _theme.Changed -= OnChanged;
        _imageSource.SettingsChanged -= OnChanged;
        _pipelineList.PropertyChanged -= OnPipelineListPropertyChanged;
        _steps.Changed -= OnChanged;
        _presets.CurrentChanged -= OnChanged;
    }
}
