using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

public sealed partial class BlockDisplacementSettingsViewModel : ObservableObject, IDisposable
{
    private readonly ProcessorSettings<BlockDisplacementOptions> _settings;
    private bool _applying;

    [ObservableProperty]
    private double _coveragePercent;

    [ObservableProperty]
    private double _blockWidthPercent;

    [ObservableProperty]
    private double _blockHeightPercent;

    [ObservableProperty]
    private double _distancePercent;

    [ObservableProperty]
    private int _seed;

    public BlockDisplacementSettingsViewModel(ProcessorSettings<BlockDisplacementOptions> settings)
    {
        _settings = settings;
        var current = settings.Current;
        _coveragePercent = current.CoveragePercent;
        _blockWidthPercent = current.BlockWidthPercent;
        _blockHeightPercent = current.BlockHeightPercent;
        _distancePercent = current.DistancePercent;
        _seed = current.Seed;
        _settings.Changed += OnSettingsChanged;
    }

    // Spinner spans only; the options accept anything from 0 up.
    public double PercentMinimum => 0;

    public double PercentMaximum => 100;

    public double CoverageMaximum => BlockDisplacementOptions.SuggestedCoverageRange;

    public int SeedMinimum => int.MinValue;

    public int SeedMaximum => int.MaxValue;

    partial void OnCoveragePercentChanged(double value) => Apply();

    partial void OnBlockWidthPercentChanged(double value) => Apply();

    partial void OnBlockHeightPercentChanged(double value) => Apply();

    partial void OnDistancePercentChanged(double value) => Apply();

    partial void OnSeedChanged(int value) => Apply();

    private void Apply()
    {
        if (!_applying)
        {
            _settings.Update(new BlockDisplacementOptions(
                CoveragePercent, BlockWidthPercent, BlockHeightPercent, DistancePercent, Seed));
        }
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, BlockDisplacementOptions options)
    {
        // Setting the properties one by one would otherwise push half-updated options back.
        _applying = true;
        try
        {
            CoveragePercent = options.CoveragePercent;
            BlockWidthPercent = options.BlockWidthPercent;
            BlockHeightPercent = options.BlockHeightPercent;
            DistancePercent = options.DistancePercent;
            Seed = options.Seed;
        }
        finally
        {
            _applying = false;
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
