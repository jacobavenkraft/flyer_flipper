using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

public sealed partial class GrainSettingsViewModel : ObservableObject, IDisposable
{
    private readonly ProcessorSettings<GrainOptions> _settings;
    private bool _applying;

    [ObservableProperty]
    private double _amountPercent;

    [ObservableProperty]
    private double _sizePercent;

    [ObservableProperty]
    private bool _isColored;

    [ObservableProperty]
    private int _seed;

    public GrainSettingsViewModel(ProcessorSettings<GrainOptions> settings)
    {
        _settings = settings;
        var current = settings.Current;
        _amountPercent = current.AmountPercent;
        _sizePercent = current.SizePercent;
        _isColored = current.IsColored;
        _seed = current.Seed;
        _settings.Changed += OnSettingsChanged;
    }

    // Spinner spans only; the options accept any finite amount and any size from 0 up.
    public double AmountMinimum => -GrainOptions.SuggestedAmountRange;

    public double AmountMaximum => GrainOptions.SuggestedAmountRange;

    public double SizeMinimum => 0;

    /// <summary>At 100% one grain is as wide as the image's shorter side; there is little left to see beyond it.</summary>
    public double SizeMaximum => 100;

    public int SeedMinimum => int.MinValue;

    public int SeedMaximum => int.MaxValue;

    partial void OnAmountPercentChanged(double value) => Apply();

    partial void OnSizePercentChanged(double value) => Apply();

    partial void OnIsColoredChanged(bool value) => Apply();

    partial void OnSeedChanged(int value) => Apply();

    private void Apply()
    {
        if (!_applying)
        {
            _settings.Update(new GrainOptions(AmountPercent, SizePercent, IsColored, Seed));
        }
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, GrainOptions options)
    {
        // Setting the properties one by one would otherwise push half-updated options back.
        _applying = true;
        try
        {
            AmountPercent = options.AmountPercent;
            SizePercent = options.SizePercent;
            IsColored = options.IsColored;
            Seed = options.Seed;
        }
        finally
        {
            _applying = false;
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
