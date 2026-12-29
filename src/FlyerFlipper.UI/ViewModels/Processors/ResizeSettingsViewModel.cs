using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

/// <summary>An entry in the resize step's mode list.</summary>
public sealed record ResizeModeOption(ResizeMode Mode, string Label, string Hint);

public sealed partial class ResizeSettingsViewModel : ObservableObject, IDisposable
{
    private static readonly ResizeModeOption[] ModeOptions =
    [
        new(ResizeMode.Fit, "Fit, never enlarge", "Keeps proportions; smaller images are left unchanged."),
        new(ResizeMode.FitAllowEnlarging, "Fit, enlarge if needed", "Keeps proportions; smaller images are enlarged to fit."),
        new(ResizeMode.Stretch, "Stretch to exact size", "Every image gets exactly this size; proportions may change."),
        new(ResizeMode.FillAndCrop, "Fill and crop", "Every image gets exactly this size; what hangs over is cropped equally from both sides."),
        new(ResizeMode.Percentage, "Percentage", "Relative to each image's own size; keeps proportions."),
    ];

    private readonly ProcessorSettings<ResizeOptions> _settings;

    /// <summary>True while copying incoming settings into the properties, so they aren't re-applied piecemeal.</summary>
    private bool _syncing;

    /// <summary>Bound to a NumericUpDown that commits on Enter, focus loss, or spin (decision 15b).</summary>
    [ObservableProperty]
    private decimal? _maxWidth;

    [ObservableProperty]
    private decimal? _maxHeight;

    [ObservableProperty]
    private decimal? _percent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesDimensions), nameof(WidthLabel), nameof(HeightLabel), nameof(Hint))]
    private ResizeModeOption _selectedMode = ModeOptions[0];

    public ResizeSettingsViewModel(ProcessorSettings<ResizeOptions> settings)
    {
        _settings = settings;
        CopyFrom(settings.Current);
        _settings.Changed += OnSettingsChanged;
    }

    public IReadOnlyList<ResizeModeOption> Modes => ModeOptions;

    /// <summary>Whether the width and height are shown, or the percentage instead.</summary>
    public bool UsesDimensions => SelectedMode.Mode != ResizeMode.Percentage;

    public string WidthLabel => IsLimit ? "Max width" : "Width";

    public string HeightLabel => IsLimit ? "Max height" : "Height";

    public string Hint => SelectedMode.Hint;

    private bool IsLimit => SelectedMode.Mode is ResizeMode.Fit or ResizeMode.FitAllowEnlarging;

    public decimal MinimumPercent => ResizeOptions.MinPercent;

    public decimal MaximumPercent => ResizeOptions.MaxPercent;

    public decimal Minimum => ResizeOptions.MinDimension;

    public decimal Maximum => ResizeOptions.MaxDimension;

    partial void OnMaxWidthChanged(decimal? value) => Apply();

    partial void OnMaxHeightChanged(decimal? value) => Apply();

    partial void OnPercentChanged(decimal? value) => Apply();

    partial void OnSelectedModeChanged(ResizeModeOption value) => Apply();

    private void Apply()
    {
        if (_syncing)
        {
            return;
        }

        var current = _settings.Current;

        // A cleared field keeps the last valid value rather than applying nothing or throwing.
        var width = MaxWidth is { } w ? Clamp(w, ResizeOptions.MinDimension, ResizeOptions.MaxDimension) : current.MaxWidth;
        var height = MaxHeight is { } h ? Clamp(h, ResizeOptions.MinDimension, ResizeOptions.MaxDimension) : current.MaxHeight;
        var percent = Percent is { } p ? Clamp(p, ResizeOptions.MinPercent, ResizeOptions.MaxPercent) : current.Percent;
        _settings.Update(new ResizeOptions(width, height, SelectedMode.Mode, percent));
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, ResizeOptions options) => CopyFrom(options);

    private void CopyFrom(ResizeOptions options)
    {
        _syncing = true;
        try
        {
            MaxWidth = options.MaxWidth;
            MaxHeight = options.MaxHeight;
            Percent = options.Percent;
            SelectedMode = ModeOptions.Single(o => o.Mode == options.Mode);
        }
        finally
        {
            _syncing = false;
        }
    }

    private static int Clamp(decimal value, int minimum, int maximum) => (int)Math.Clamp(Math.Round(value), minimum, maximum);

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
