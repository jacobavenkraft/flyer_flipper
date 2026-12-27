using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

public sealed partial class GlitchBandsSettingsViewModel : ObservableObject, IDisposable
{
    private readonly ProcessorSettings<GlitchBandsOptions> _settings;
    private bool _applying;

    [ObservableProperty]
    private BandOrientation _orientation;

    [ObservableProperty]
    private double _coveragePercent;

    [ObservableProperty]
    private double _bandSizePercent;

    [ObservableProperty]
    private double _shiftPercent;

    [ObservableProperty]
    private double _colorSplitPercent;

    [ObservableProperty]
    private int _seed;

    public GlitchBandsSettingsViewModel(ProcessorSettings<GlitchBandsOptions> settings)
    {
        _settings = settings;
        var current = settings.Current;
        _orientation = current.Orientation;
        _coveragePercent = current.CoveragePercent;
        _bandSizePercent = current.BandSizePercent;
        _shiftPercent = current.ShiftPercent;
        _colorSplitPercent = current.ColorSplitPercent;
        _seed = current.Seed;
        _settings.Changed += OnSettingsChanged;
    }

    public IReadOnlyList<BandOrientation> Orientations { get; } = [BandOrientation.Horizontal, BandOrientation.Vertical];

    // Spinner spans only; the options accept more.
    public double PercentMinimum => 0;

    public double PercentMaximum => 100;

    public double ShiftMinimum => -GlitchBandsOptions.SuggestedShiftRange;

    public double ShiftMaximum => GlitchBandsOptions.SuggestedShiftRange;

    public int SeedMinimum => int.MinValue;

    public int SeedMaximum => int.MaxValue;

    partial void OnOrientationChanged(BandOrientation value) => Apply();

    partial void OnCoveragePercentChanged(double value) => Apply();

    partial void OnBandSizePercentChanged(double value) => Apply();

    partial void OnShiftPercentChanged(double value) => Apply();

    partial void OnColorSplitPercentChanged(double value) => Apply();

    partial void OnSeedChanged(int value) => Apply();

    private void Apply()
    {
        if (!_applying)
        {
            _settings.Update(new GlitchBandsOptions(
                CoveragePercent, BandSizePercent, ShiftPercent, ColorSplitPercent, Orientation, Seed));
        }
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, GlitchBandsOptions options)
    {
        // Setting the properties one by one would otherwise push half-updated options back.
        _applying = true;
        try
        {
            Orientation = options.Orientation;
            CoveragePercent = options.CoveragePercent;
            BandSizePercent = options.BandSizePercent;
            ShiftPercent = options.ShiftPercent;
            ColorSplitPercent = options.ColorSplitPercent;
            Seed = options.Seed;
        }
        finally
        {
            _applying = false;
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
