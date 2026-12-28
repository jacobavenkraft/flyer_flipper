using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

/// <summary>One row of the palette: a colour of the image and what it becomes.</summary>
public sealed partial class PaletteEntryViewModel : ObservableObject
{
    [ObservableProperty]
    private Color _source;

    /// <summary>The new colour. Remembered, and saved, while <see cref="IsUnchanged"/> is on, so turning it off brings it back.</summary>
    [ObservableProperty]
    private Color _target;

    /// <summary>True to leave this colour as it is.</summary>
    [ObservableProperty]
    private bool _isUnchanged;

    public PaletteEntryViewModel(PaletteEntry entry)
    {
        _source = ToColor(entry.Source);
        _target = ToColor(entry.Target ?? entry.Source);
        _isUnchanged = entry.Keep;
    }

    // A kept colour whose new colour is still its own has none picked.
    public PaletteEntry ToEntry() => new(ToRgb(Source), IsUnchanged && Target == Source ? null : ToRgb(Target), IsUnchanged);

    private static Color ToColor(RgbColor color) => Color.FromRgb(color.R, color.G, color.B);

    private static RgbColor ToRgb(Color color) => new(color.R, color.G, color.B);
}

public sealed partial class PaletteRemapSettingsViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// How long a colour has to rest before it is applied. A picker reports every step of a drag, and each
    /// applied change renders the images again.
    /// </summary>
    private static readonly TimeSpan ColorRest = TimeSpan.FromMilliseconds(200);

    private readonly ProcessorSettings<PaletteRemapOptions> _settings;
    private readonly DispatcherTimer _colorTimer;
    private bool _applying;

    [ObservableProperty]
    private double _tolerancePercent;

    [ObservableProperty]
    private PaletteBrightness _brightness;

    [ObservableProperty]
    private PaletteMatching _matchColorsIn;

    public PaletteRemapSettingsViewModel(ProcessorSettings<PaletteRemapOptions> settings)
    {
        _settings = settings;
        _colorTimer = new DispatcherTimer { Interval = ColorRest };
        _colorTimer.Tick += OnColorRested;
        var current = settings.Current;
        _tolerancePercent = current.TolerancePercent;
        _brightness = current.Brightness;
        _matchColorsIn = current.MatchColorsIn;
        ShowColors(current);
        _settings.Changed += OnSettingsChanged;
    }

    public ObservableCollection<PaletteEntryViewModel> Colors { get; } = [];

    // Spinner span only; the options accept anything from 0 up.
    public double ToleranceMinimum => 0;

    public double ToleranceMaximum => 100;

    public bool IsMatchNewColor => Brightness == PaletteBrightness.MatchNewColor;

    public bool IsKeepOriginal => Brightness == PaletteBrightness.KeepOriginal;

    public bool IsMatchOriginalImage => MatchColorsIn == PaletteMatching.OriginalImage;

    public bool IsMatchImageSoFar => MatchColorsIn == PaletteMatching.ImageSoFar;

    [RelayCommand]
    private void SetBrightness(PaletteBrightness brightness) => Brightness = brightness;

    [RelayCommand]
    private void SetMatchColorsIn(PaletteMatching matching) => MatchColorsIn = matching;

    /// <summary>Adds a row that changes nothing until its colours are picked.</summary>
    [RelayCommand]
    private void AddColor()
    {
        AddRow(new PaletteEntry(new RgbColor(128, 128, 128)));
        Apply();
    }

    [RelayCommand]
    private void RemoveColor(PaletteEntryViewModel row)
    {
        row.PropertyChanged -= OnRowChanged;
        Colors.Remove(row);
        Apply();
    }

    partial void OnTolerancePercentChanged(double value) => Apply();

    partial void OnBrightnessChanged(PaletteBrightness value)
    {
        OnPropertyChanged(nameof(IsMatchNewColor));
        OnPropertyChanged(nameof(IsKeepOriginal));
        Apply();
    }

    partial void OnMatchColorsInChanged(PaletteMatching value)
    {
        OnPropertyChanged(nameof(IsMatchOriginalImage));
        OnPropertyChanged(nameof(IsMatchImageSoFar));
        Apply();
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaletteEntryViewModel.IsUnchanged))
        {
            Apply();
        }
        else
        {
            _colorTimer.Stop();
            _colorTimer.Start();
        }
    }

    private void OnColorRested(object? sender, EventArgs e) => Apply();

    private void Apply()
    {
        if (_applying)
        {
            return;
        }

        _colorTimer.Stop();
        _applying = true; // the rows already show what is being applied
        try
        {
            _settings.Update(new PaletteRemapOptions([.. Colors.Select(static c => c.ToEntry())], TolerancePercent, Brightness, MatchColorsIn));
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, PaletteRemapOptions options)
    {
        if (_applying)
        {
            return;
        }

        _colorTimer.Stop();
        _applying = true;
        try
        {
            TolerancePercent = options.TolerancePercent;
            Brightness = options.Brightness;
            MatchColorsIn = options.MatchColorsIn;
            ShowColors(options);
        }
        finally
        {
            _applying = false;
        }
    }

    private void ShowColors(PaletteRemapOptions options)
    {
        foreach (var row in Colors)
        {
            row.PropertyChanged -= OnRowChanged;
        }

        Colors.Clear();
        foreach (var entry in options.Colors)
        {
            AddRow(entry);
        }
    }

    private void AddRow(PaletteEntry entry)
    {
        var row = new PaletteEntryViewModel(entry);
        row.PropertyChanged += OnRowChanged;
        Colors.Add(row);
    }

    public void Dispose()
    {
        if (_colorTimer.IsEnabled)
        {
            Apply(); // a colour picked just before the step was left
        }

        _colorTimer.Tick -= OnColorRested;
        _settings.Changed -= OnSettingsChanged;
    }
}
