using System.Diagnostics;
using Avalonia;
using Avalonia.Layout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Application;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    /// <summary>The side panel's narrowest width, fixed so long folder paths don't widen it.</summary>
    public const double HorizontalControlsMinimumWidth = 300;

    private readonly ILayoutModeService _layoutMode;
    private readonly IViewportModeService _viewport;
    private readonly IApplicationShutdown _shutdown;
    private readonly IExportDialog _exportDialog;

    // The size the user dragged the controls panel to, kept for each orientation (decision 31) and saved between
    // runs (Slice 21). NaN: its minimum.
    private readonly ControlsPanelSizes _panelSizes;
    private readonly ThemePreference _theme;
    private LayoutOrientation _orientation;

    /// <summary>Vertical stacks the controls above the images; horizontal puts them on the left.</summary>
    [ObservableProperty]
    private Orientation _controlsOrientation;

    [ObservableProperty]
    private Thickness _controlsBorderThickness;

    /// <summary>The controls panel's smallest size along the split; NaN means its natural height.</summary>
    [ObservableProperty]
    private double _controlsMinimum;

    /// <summary>The size the user dragged the controls panel to along the split; NaN means its minimum.</summary>
    [ObservableProperty]
    private double _controlsExtent = double.NaN;

    public MainWindowViewModel(
        ILayoutModeService layoutMode,
        IViewportModeService viewport,
        IApplicationShutdown shutdown,
        ImageSourceViewModel imageSource,
        ThumbnailGridViewModel thumbnailGrid,
        SingleImageViewModel singleImage,
        PipelineListViewModel pipelineList,
        SaveImageViewModel saveImage,
        PresetsViewModel presets,
        IExportDialog exportDialog,
        ControlsPanelSizes panelSizes,
        ThemePreference theme)
    {
        _layoutMode = layoutMode;
        _panelSizes = panelSizes;
        _theme = theme;
        _viewport = viewport;
        _shutdown = shutdown;
        _exportDialog = exportDialog;
        ImageSource = imageSource;
        ThumbnailGrid = thumbnailGrid;
        SingleImage = singleImage;
        PipelineList = pipelineList;
        SaveImage = saveImage;
        Presets = presets;
        ApplyOrientation(layoutMode.Orientation);
        _layoutMode.OrientationChanged += OnOrientationChanged;
        _viewport.ModeChanged += OnViewportModeChanged;
        _viewport.CurrentImageChanged += OnCurrentImageChanged;
        _viewport.ScaleModeChanged += OnScaleModeChanged;
        _panelSizes.Changed += OnPanelSizesChanged;
        _theme.Changed += OnThemeChanged;
    }

    public ImageSourceViewModel ImageSource { get; }

    public ThumbnailGridViewModel ThumbnailGrid { get; }

    public SingleImageViewModel SingleImage { get; }

    public PipelineListViewModel PipelineList { get; }

    public SaveImageViewModel SaveImage { get; }

    /// <summary>The Presets button on the steps' heading (decision 32i).</summary>
    public PresetsViewModel Presets { get; }

    public bool IsGridMode => _viewport.Mode == ViewportMode.Grid;

    public bool IsSingleMode => _viewport.Mode == ViewportMode.Single;

    public bool IsScaleFitToWindow => _viewport.ScaleMode == ViewportScaleMode.FitToWindow;

    public bool IsScaleFitWithoutEnlarging => _viewport.ScaleMode == ViewportScaleMode.FitWithoutEnlarging;

    public bool IsScaleStretchToFill => _viewport.ScaleMode == ViewportScaleMode.StretchToFill;

    public bool IsScaleActualSize => _viewport.ScaleMode == ViewportScaleMode.ActualSize;

    public bool IsThemeSystem => _theme.Theme == AppTheme.System;

    public bool IsThemeLight => _theme.Theme == AppTheme.Light;

    public bool IsThemeDark => _theme.Theme == AppTheme.Dark;

    /// <summary>View ▸ Theme (Slice 22).</summary>
    [RelayCommand]
    private void SetTheme(AppTheme theme) => _theme.Set(theme);

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsThemeSystem));
        OnPropertyChanged(nameof(IsThemeLight));
        OnPropertyChanged(nameof(IsThemeDark));
    }

    [RelayCommand]
    private void SetScaleMode(ViewportScaleMode scaleMode) => _viewport.SetScaleMode(scaleMode);

    private void OnScaleModeChanged(object? sender, ViewportScaleMode e)
    {
        OnPropertyChanged(nameof(IsScaleFitToWindow));
        OnPropertyChanged(nameof(IsScaleFitWithoutEnlarging));
        OnPropertyChanged(nameof(IsScaleStretchToFill));
        OnPropertyChanged(nameof(IsScaleActualSize));
    }

    [RelayCommand]
    private void ToggleOrientation() => _layoutMode.Toggle();

    [RelayCommand(CanExecute = nameof(CanToggleViewportMode))]
    private void ToggleViewportMode() => _viewport.ToggleMode();

    private bool CanToggleViewportMode() => IsSingleMode || _viewport.ImageCount > 0;

    /// <summary>File → Export All… (decision 28g): every image in the loaded folder, through the modal dialog.</summary>
    [RelayCommand(CanExecute = nameof(CanExportAll))]
    private Task ExportAllAsync() => _exportDialog.ShowAsync();

    private bool CanExportAll() => _viewport.ImageCount > 0;

    [RelayCommand]
    private void Exit() => _shutdown.Shutdown();

    [RelayCommand]
    private void About() => Trace.WriteLine("Flyer Flipper — MVP Slice 5");

    private void OnOrientationChanged(object? sender, LayoutOrientation e) => ApplyOrientation(e);

    private void OnViewportModeChanged(object? sender, ViewportMode e)
    {
        OnPropertyChanged(nameof(IsGridMode));
        OnPropertyChanged(nameof(IsSingleMode));
        ToggleViewportModeCommand.NotifyCanExecuteChanged();
    }

    private void OnCurrentImageChanged(object? sender, EventArgs e)
    {
        ToggleViewportModeCommand.NotifyCanExecuteChanged();
        ExportAllCommand.NotifyCanExecuteChanged();
    }

    private void ApplyOrientation(LayoutOrientation orientation)
    {
        _orientation = orientation;
        if (orientation == LayoutOrientation.Vertical)
        {
            ControlsOrientation = Orientation.Vertical;
            ControlsBorderThickness = new Thickness(0, 0, 0, 1);
            ControlsMinimum = double.NaN;
        }
        else
        {
            ControlsOrientation = Orientation.Horizontal;
            ControlsBorderThickness = new Thickness(0, 0, 1, 0);
            ControlsMinimum = HorizontalControlsMinimumWidth;
        }

        ControlsExtent = _panelSizes.For(orientation);
    }

    // Dragging sets ControlsExtent through the binding; keep it for this orientation (and for saving).
    partial void OnControlsExtentChanged(double value) => _panelSizes.Set(_orientation, value);

    // The settings restored a size: show it if it is for the current orientation. A change that came from the drag
    // above sets the value it already has, which changes nothing.
    private void OnPanelSizesChanged(object? sender, EventArgs e) => ControlsExtent = _panelSizes.For(_orientation);

    public void Dispose()
    {
        _layoutMode.OrientationChanged -= OnOrientationChanged;
        _viewport.ModeChanged -= OnViewportModeChanged;
        _viewport.CurrentImageChanged -= OnCurrentImageChanged;
        _viewport.ScaleModeChanged -= OnScaleModeChanged;
        _panelSizes.Changed -= OnPanelSizesChanged;
        _theme.Changed -= OnThemeChanged;
    }
}
