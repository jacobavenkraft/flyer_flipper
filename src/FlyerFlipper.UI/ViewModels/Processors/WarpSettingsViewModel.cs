using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

public sealed partial class WarpSettingsViewModel : ObservableObject, IDisposable
{
    private readonly ProcessorSettings<WarpOptions> _settings;
    private bool _applying;

    [ObservableProperty]
    private double _horizontalOffsetPercent;

    [ObservableProperty]
    private double _verticalOffsetPercent;

    [ObservableProperty]
    private double _radiusPercent;

    [ObservableProperty]
    private int _intensityDegrees;

    public WarpSettingsViewModel(ProcessorSettings<WarpOptions> settings)
    {
        _settings = settings;
        var current = settings.Current;
        _horizontalOffsetPercent = current.HorizontalOffsetPercent;
        _verticalOffsetPercent = current.VerticalOffsetPercent;
        _radiusPercent = current.RadiusPercent;
        _intensityDegrees = current.IntensityDegrees;
        _settings.Changed += OnSettingsChanged;
    }

    // Spinner spans only. The options accept any finite percentage; these just keep the arrows usable.
    public double OffsetMinimum => -WarpOptions.SuggestedPercentRange;

    public double OffsetMaximum => WarpOptions.SuggestedPercentRange;

    public double RadiusMinimum => 1;

    public double RadiusMaximum => WarpOptions.SuggestedPercentRange;

    /// <summary>The twist is deliberately unbounded; the spinner simply spans the whole int range.</summary>
    public int IntensityMinimum => int.MinValue;

    public int IntensityMaximum => int.MaxValue;

    partial void OnHorizontalOffsetPercentChanged(double value) => Apply();

    partial void OnVerticalOffsetPercentChanged(double value) => Apply();

    partial void OnRadiusPercentChanged(double value) => Apply();

    partial void OnIntensityDegreesChanged(int value) => Apply();

    /// <summary>
    /// Pushes all four values at once. WarpOptions validates its ranges, so its properties are get-only
    /// and a new instance is built rather than `with`-ed.
    /// </summary>
    private void Apply()
    {
        if (_applying)
        {
            return;
        }

        _settings.Update(new WarpOptions(
            HorizontalOffsetPercent, VerticalOffsetPercent, RadiusPercent, IntensityDegrees));
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, WarpOptions options)
    {
        // Setting four properties would otherwise push four half-updated option sets back at the store.
        _applying = true;
        try
        {
            HorizontalOffsetPercent = options.HorizontalOffsetPercent;
            VerticalOffsetPercent = options.VerticalOffsetPercent;
            RadiusPercent = options.RadiusPercent;
            IntensityDegrees = options.IntensityDegrees;
        }
        finally
        {
            _applying = false;
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
